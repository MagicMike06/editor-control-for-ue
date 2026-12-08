// Phase 4 features of the bridge: Blueprint debugging, events for haptics, brush settings, Sequencer, and light and
// camera properties of the selection.
#include "EditorBridge.h"

#include "Blueprint/BlueprintExceptionInfo.h"
#include "CineCameraComponent.h"
#include "Components/LightComponent.h"
#include "Components/LocalLightComponent.h"
#include "EdMode.h"
#include "Editor.h"
#include "EditorControlsBridgeLog.h"
#include "EditorControlsBridgeSettings.h"
#include "EditorModeManager.h"
#include "EditorModes.h"
#include "Engine/Selection.h"
#include "Framework/Application/SlateApplication.h"
#include "Framework/Commands/InputBindingManager.h"
#include "Framework/Commands/UICommandList.h"
#include "GameFramework/Actor.h"
#include "HAL/IConsoleManager.h"
#include "ISequencer.h"
#include "ISequencerModule.h"
#include "InteractiveTool.h"
#include "InteractiveToolActionSet.h"
#include "InteractiveToolManager.h"
#include "LandscapeEditorModule.h"
#include "LevelEditorViewport.h"
#include "Misc/CoreDelegates.h"
#include "Modules/ModuleManager.h"
#include "ScopedTransaction.h"
#include "UObject/Script.h"
#include "UObject/UObjectIterator.h"

#define LOCTEXT_NAMESPACE "EditorControlsBridge"

namespace
{
	// Sequencer commands a key may run (FSequencerCommands names).
	const TCHAR* const SequencerCommands[] = {
		TEXT("StepForward"), TEXT("StepBackward"), TEXT("StepToNextKey"), TEXT("StepToPreviousKey"),
		TEXT("SetKey"), TEXT("JumpToStart"), TEXT("JumpToEnd"),
	};

	// Brush settings of interactive tools (Modeling sculpting, Mesh Paint...), by property name.
	const TCHAR* const StrengthProperties[] = {TEXT("BrushStrength"), TEXT("Strength"), TEXT("PrimaryBrushSpeed")};
	const TCHAR* const FalloffProperties[] = {TEXT("BrushFalloffAmount"), TEXT("Falloff"), TEXT("BrushFalloff")};

	const float FStops[] = {1.2f, 1.4f, 2.f, 2.8f, 4.f, 5.6f, 8.f, 11.f, 16.f, 22.f};

	AActor* FirstSelectedActor()
	{
		USelection* Selection = GEditor ? GEditor->GetSelectedActors() : nullptr;
		return Selection ? Selection->GetTop<AActor>() : nullptr;
	}

	TArray<AActor*> SelectedActorList()
	{
		TArray<AActor*> Actors;
		if (GEditor)
		{
			GEditor->GetSelectedActors()->GetSelectedObjects<AActor>(Actors);
		}

		return Actors;
	}

	// Sets a float property the way the Details panel does, so lights and cameras update their render state.
	void SetFloatProperty(UObject* Object, FName Name, float Value)
	{
		FFloatProperty* Property = FindFProperty<FFloatProperty>(Object->GetClass(), Name);
		if (!Property)
		{
			return;
		}

		Object->PreEditChange(Property);
		Property->SetPropertyValue_InContainer(Object, Value);
		FPropertyChangedEvent Event(Property, EPropertyChangeType::ValueSet);
		Object->PostEditChangeProperty(Event);
	}

	// A float property of a tool property set, found by any of the names; its range from the UI or clamp metadata.
	FFloatProperty* FindToolFloat(const TArray<UObject*>& PropertySets, TConstArrayView<const TCHAR*> Names, UObject*& OutOwner)
	{
		for (UObject* Set : PropertySets)
		{
			for (const TCHAR* Name : Names)
			{
				if (FFloatProperty* Property = FindFProperty<FFloatProperty>(Set->GetClass(), Name))
				{
					OutOwner = Set;
					return Property;
				}
			}
		}

		return nullptr;
	}

	float MetaFloat(const FProperty* Property, const TCHAR* UiKey, const TCHAR* ClampKey, float Fallback)
	{
		if (Property->HasMetaData(UiKey)) { return FCString::Atof(*Property->GetMetaData(UiKey)); }
		if (Property->HasMetaData(ClampKey)) { return FCString::Atof(*Property->GetMetaData(ClampKey)); }
		return Fallback;
	}
}

// ---------------------------------------------------------------------------------------------------------------------
// Setup

void FEditorBridge::StartLive()
{
	// A Blueprint breakpoint pauses the game thread inside a Slate loop (FSlateApplication::EnterDebuggingMode) where
	// the core ticker stops: keep the bridge running from Slate so the step keys and the state still work.
	if (FSlateApplication::IsInitialized())
	{
		SlatePreTickHandle = FSlateApplication::Get().OnPreTick().AddRaw(this, &FEditorBridge::OnSlatePreTick);
	}

	ScriptExceptionHandle = FBlueprintCoreDelegates::OnScriptException.AddRaw(this, &FEditorBridge::OnScriptException);
	EnsureHandle = FCoreDelegates::OnHandleSystemEnsure.AddLambda([this] { ++Ensures; });
	LightingSucceededHandle = FEditorDelegates::OnLightingBuildSucceeded.AddLambda([this] { ++LightingBuilds; });
	LightingFailedHandle = FEditorDelegates::OnLightingBuildFailed.AddLambda([this] { ++LightingFailures; });

	ISequencerModule& SequencerModule = FModuleManager::LoadModuleChecked<ISequencerModule>(TEXT("Sequencer"));
	SequencerCreatedHandle = SequencerModule.RegisterOnSequencerCreated(
		FOnSequencerCreated::FDelegate::CreateRaw(this, &FEditorBridge::OnSequencerCreated));

	SettingsChangedHandle = GetMutableDefault<UEditorControlsBridgeSettings>()->OnSettingChanged().AddLambda(
		[this](UObject*, FPropertyChangedEvent&) { bToolsDirty = true; });
}

void FEditorBridge::StopLive()
{
	if (FSlateApplication::IsInitialized())
	{
		FSlateApplication::Get().OnPreTick().Remove(SlatePreTickHandle);
	}

	FBlueprintCoreDelegates::OnScriptException.Remove(ScriptExceptionHandle);
	FCoreDelegates::OnHandleSystemEnsure.Remove(EnsureHandle);
	FEditorDelegates::OnLightingBuildSucceeded.Remove(LightingSucceededHandle);
	FEditorDelegates::OnLightingBuildFailed.Remove(LightingFailedHandle);

	if (ISequencerModule* SequencerModule = FModuleManager::GetModulePtr<ISequencerModule>(TEXT("Sequencer")))
	{
		SequencerModule->UnregisterOnSequencerCreated(SequencerCreatedHandle);
	}

	if (UObjectInitialized())
	{
		GetMutableDefault<UEditorControlsBridgeSettings>()->OnSettingChanged().Remove(SettingsChangedHandle);
	}
}

void FEditorBridge::OnSlatePreTick(float DeltaTime)
{
	if ((GIntraFrameDebuggingGameThread || GFirstFrameIntraFrameDebugging) && !bInSlateTick)
	{
		TGuardValue<bool> Guard(bInSlateTick, true);
		Tick(DeltaTime);
	}
}

void FEditorBridge::OnScriptException(const UObject*, const FFrame&, const FBlueprintExceptionInfo& Info)
{
	if (Info.GetType() == EBlueprintExceptionType::Breakpoint)
	{
		++Breakpoints;
		NextStateTime = 0;
	}
}

// ---------------------------------------------------------------------------------------------------------------------
// Actions and state

bool FEditorBridge::RunLiveAction(const FString& Name, double Number, const FString& Text)
{
	const int32 Steps = FMath::Clamp(static_cast<int32>(Number), -8, 8);
	if (Name == TEXT("sequencer")) { RunSequencerCommand(Text); }
	else if (Name == TEXT("sequencerScrub")) { ScrubSequencer(Steps); }
	else if (Name == TEXT("brushSize")) { AdjustBrush(TEXT("size"), Steps); }
	else if (Name == TEXT("brushStrength")) { AdjustBrush(TEXT("strength"), Steps); }
	else if (Name == TEXT("brushFalloff")) { AdjustBrush(TEXT("falloff"), Steps); }
	else if (Name.StartsWith(TEXT("light")) || Name.StartsWith(TEXT("camera"))) { AdjustProperty(Name, Steps); }
	else { return false; }

	return true;
}

void FEditorBridge::AddLiveState(const TSharedRef<FJsonObject>& State)
{
	State->SetBoolField(TEXT("debugging"), GIntraFrameDebuggingGameThread || GFirstFrameIntraFrameDebugging);
	State->SetNumberField(TEXT("breakpoints"), Breakpoints);
	State->SetNumberField(TEXT("ensures"), Ensures);
	State->SetNumberField(TEXT("lightingBuilds"), LightingBuilds);
	State->SetNumberField(TEXT("lightingFailures"), LightingFailures);
	State->SetBoolField(TEXT("recording"), IsTakeRecording());

	// Console toggles of the project (Project Settings › Plugins › Editor Controls) that are on.
	TArray<TSharedPtr<FJsonValue>> Active;
	for (const FEditorControlsConsoleToggle& Toggle : GetDefault<UEditorControlsBridgeSettings>()->ConsoleToggles)
	{
		const IConsoleVariable* Variable = IConsoleManager::Get().FindConsoleVariable(*Toggle.Variable);
		if (Variable && Variable->GetString() == Toggle.OnValue)
		{
			Active.Add(MakeShared<FJsonValueString>(TEXT("cvar:") + Toggle.Variable));
		}
	}
	State->SetArrayField(TEXT("activeTools"), Active);

	UInteractiveTool* Tool = nullptr;
	const FString Brush = BrushTarget(Tool);
	if (!Brush.IsEmpty())
	{
		State->SetStringField(TEXT("brush"), Brush);
	}

	if (const TSharedPtr<ISequencer> Sequencer = ActiveSequencer())
	{
		const bool bPlaying = Sequencer->GetPlaybackStatus() == EMovieScenePlayerStatus::Playing;
		State->SetStringField(TEXT("sequencer"), bPlaying ? TEXT("playing") : TEXT("stopped"));
		const FQualifiedFrameTime Now = Sequencer->GetLocalTime();
		const FFrameTime Display = FFrameRate::TransformTime(Now.Time, Now.Rate, Sequencer->GetFocusedDisplayRate());
		State->SetNumberField(TEXT("sequencerFrame"), Display.FloorToFrame().Value);
	}

	if (const AActor* Actor = FirstSelectedActor())
	{
		if (const ULightComponent* Light = Actor->FindComponentByClass<ULightComponent>())
		{
			State->SetNumberField(TEXT("lightIntensity"), Light->Intensity);
			State->SetNumberField(TEXT("lightTemperature"), Light->bUseTemperature ? Light->Temperature : 0.f);
			if (const ULocalLightComponent* Local = Cast<ULocalLightComponent>(Light))
			{
				State->SetNumberField(TEXT("lightRadius"), Local->AttenuationRadius);
			}
		}

		if (const UCineCameraComponent* Camera = Actor->FindComponentByClass<UCineCameraComponent>())
		{
			State->SetNumberField(TEXT("cameraFocalLength"), Camera->CurrentFocalLength);
			State->SetNumberField(TEXT("cameraAperture"), Camera->CurrentAperture);
			State->SetNumberField(TEXT("cameraFocusDistance"), Camera->FocusSettings.ManualFocusDistance);
		}
	}
}

// Take Recorder is an optional plugin: ask UTakeRecorderBlueprintLibrary::IsRecording through reflection, so the
// bridge does not depend on it.
bool FEditorBridge::IsTakeRecording()
{
	static const TCHAR* LibraryPath = TEXT("/Script/TakeRecorder.TakeRecorderBlueprintLibrary");
	UClass* Library = FindObject<UClass>(nullptr, LibraryPath);
	UFunction* Function = Library ? Library->FindFunctionByName(TEXT("IsRecording")) : nullptr;
	const FBoolProperty* Return = Function ? CastField<FBoolProperty>(Function->GetReturnProperty()) : nullptr;
	if (!Return)
	{
		return false;
	}

	TArray<uint8, TInlineAllocator<16>> Params;
	Params.SetNumZeroed(FMath::Max<int32>(Function->ParmsSize, 1));
	Library->GetDefaultObject()->ProcessEvent(Function, Params.GetData());
	return Return->GetPropertyValue_InContainer(Params.GetData());
}

// ---------------------------------------------------------------------------------------------------------------------
// Sequencer: the most recently opened Sequencer that is still open.

void FEditorBridge::OnSequencerCreated(TSharedRef<ISequencer> Sequencer)
{
	Sequencers.RemoveAll([](const TWeakPtr<ISequencer>& Weak) { return !Weak.IsValid(); });
	Sequencers.Add(Sequencer);
}

TSharedPtr<ISequencer> FEditorBridge::ActiveSequencer()
{
	for (int32 i = Sequencers.Num() - 1; i >= 0; --i)
	{
		if (TSharedPtr<ISequencer> Sequencer = Sequencers[i].Pin())
		{
			if (Sequencer->GetFocusedMovieSceneSequence())
			{
				return Sequencer;
			}
		}
	}

	return nullptr;
}

void FEditorBridge::RunSequencerCommand(const FString& Name)
{
	const TSharedPtr<ISequencer> Sequencer = ActiveSequencer();
	if (!Sequencer)
	{
		return;
	}

	if (Name == TEXT("TogglePlay"))
	{
		Sequencer->OnPlay(true);
		return;
	}

	bool bKnown = false;
	for (const TCHAR* Command : SequencerCommands)
	{
		bKnown |= Name == Command;
	}

	const TSharedPtr<FUICommandInfo> Command = bKnown
		? FInputBindingManager::Get().FindCommandInContext(TEXT("Sequencer"), FName(*Name))
		: nullptr;
	const TSharedPtr<FUICommandList> Bindings = Sequencer->GetCommandBindings(ESequencerCommandBindings::Sequencer);
	if (Command && Bindings)
	{
		Bindings->TryExecuteAction(Command.ToSharedRef());
	}
}

void FEditorBridge::ScrubSequencer(int32 Frames)
{
	const TSharedPtr<ISequencer> Sequencer = ActiveSequencer();
	if (!Sequencer || Frames == 0)
	{
		return;
	}

	Sequencer->Pause();
	const FQualifiedFrameTime Now = Sequencer->GetLocalTime();
	const FFrameTime Step = FFrameRate::TransformTime(FFrameTime(Frames), Sequencer->GetFocusedDisplayRate(), Now.Rate);
	Sequencer->SetLocalTime(Now.Time + Step, ESnapTimeMode::STM_Interval);
}

// ---------------------------------------------------------------------------------------------------------------------
// Brushes: the active interactive tool (Modeling sculpting, Mesh Paint...), else Landscape, else Foliage.

FString FEditorBridge::BrushTarget(UInteractiveTool*& OutTool) const
{
	OutTool = nullptr;
	for (TObjectIterator<UInteractiveToolManager> It; It; ++It)
	{
		UInteractiveToolManager* Manager = *It;
		if (!Manager->HasAnyFlags(RF_ClassDefaultObject) && IsValid(Manager) && Manager->HasActiveTool(EToolSide::Left))
		{
			OutTool = Manager->GetActiveTool(EToolSide::Left);
			if (OutTool && OutTool->GetActionSet()->FindActionByID(static_cast<int32>(EStandardToolActions::IncreaseBrushSize)))
			{
				return OutTool->GetToolInfo().ToolDisplayName.ToString();
			}

			OutTool = nullptr;
		}
	}

	FEditorModeTools& Modes = GLevelEditorModeTools();
	if (Modes.IsModeActive(FBuiltinEditorModes::EM_Landscape)) { return TEXT("Landscape"); }
	if (Modes.IsModeActive(FBuiltinEditorModes::EM_Foliage)) { return TEXT("Foliage"); }
	return FString();
}

void FEditorBridge::AdjustBrush(const FString& Setting, int32 Steps)
{
	UInteractiveTool* Tool = nullptr;
	const FString Target = BrushTarget(Tool);
	if (Target.IsEmpty() || Steps == 0)
	{
		return;
	}

	const bool bUp = Steps > 0;
	if (Tool)
	{
		if (Setting == TEXT("size"))
		{
			const EStandardToolActions Action = bUp ? EStandardToolActions::IncreaseBrushSize : EStandardToolActions::DecreaseBrushSize;
			for (int32 i = 0; i < FMath::Abs(Steps); ++i)
			{
				Tool->GetActionSet()->ExecuteAction(static_cast<int32>(Action));
			}
			return;
		}

		UObject* Owner = nullptr;
		const TArray<UObject*> Sets = Tool->GetToolProperties(true);
		FFloatProperty* Property = Setting == TEXT("strength") ? FindToolFloat(Sets, StrengthProperties, Owner)
			: Setting == TEXT("falloff") ? FindToolFloat(Sets, FalloffProperties, Owner)
			: nullptr;
		if (Property)
		{
			const float Min = MetaFloat(Property, TEXT("UIMin"), TEXT("ClampMin"), 0.f);
			const float Max = MetaFloat(Property, TEXT("UIMax"), TEXT("ClampMax"), 1.f);
			const float Value = Property->GetPropertyValue_InContainer(Owner) + (Max - Min) * 0.05f * Steps;
			SetFloatProperty(Owner, Property->GetFName(), FMath::Clamp(Value, Min, Max));
		}
		return;
	}

	if (Target == TEXT("Landscape"))
	{
		// FLandscapeEditorCommands, mapped by the Landscape mode on the module's viewport command list.
		const FString Name = FString(bUp ? TEXT("Increase") : TEXT("Decrease"))
			+ (Setting == TEXT("size") ? TEXT("BrushSize") : Setting == TEXT("strength") ? TEXT("BrushStrength") : TEXT("BrushFalloff"));
		const TSharedPtr<FUICommandInfo> Command = FInputBindingManager::Get().FindCommandInContext(TEXT("LandscapeEditor"), FName(*Name));
		const TSharedPtr<FUICommandList> List = FModuleManager::GetModuleChecked<ILandscapeEditorModule>(TEXT("LandscapeEditor")).GetLandscapeLevelViewportCommandList();
		for (int32 i = 0; Command && List && i < FMath::Abs(Steps); ++i)
		{
			List->TryExecuteAction(Command.ToSharedRef());
		}
		return;
	}

	// Foliage maps only its brush size commands ([ and ]), on a command list of its own: hand the mode the key.
	FEdMode* Foliage = GLevelEditorModeTools().GetActiveMode(FBuiltinEditorModes::EM_Foliage);
	FLevelEditorViewportClient* Client = ActiveViewport();
	if (Setting == TEXT("size") && Foliage && Client)
	{
		const FKey Key = bUp ? EKeys::RightBracket : EKeys::LeftBracket;
		for (int32 i = 0; i < FMath::Abs(Steps); ++i)
		{
			Foliage->InputKey(Client, Client->Viewport, Key, IE_Pressed);
			Foliage->InputKey(Client, Client->Viewport, Key, IE_Released);
		}
	}
}

// ---------------------------------------------------------------------------------------------------------------------
// Light and camera properties of the selected actors. Each dial event is one undo step.

void FEditorBridge::AdjustProperty(const FString& Name, int32 Steps)
{
	const TArray<AActor*> Actors = SelectedActorList();
	if (Actors.IsEmpty() || Steps == 0)
	{
		return;
	}

	const bool bLight = Name.StartsWith(TEXT("light"));
	FScopedTransaction Transaction(bLight ? LOCTEXT("AdjustLight", "Adjust Light") : LOCTEXT("AdjustCamera", "Adjust Camera"));
	const float Factor = FMath::Pow(1.1f, static_cast<float>(Steps));

	for (AActor* Actor : Actors)
	{
		if (bLight)
		{
			ULightComponent* Light = Actor->FindComponentByClass<ULightComponent>();
			if (!Light)
			{
				continue;
			}

			Light->Modify();
			if (Name == TEXT("lightIntensity"))
			{
				SetFloatProperty(Light, TEXT("Intensity"), FMath::Max(Light->Intensity * Factor, 0.01f));
			}
			else if (Name == TEXT("lightTemperature"))
			{
				if (!Light->bUseTemperature)
				{
					Light->SetUseTemperature(true);
				}
				SetFloatProperty(Light, TEXT("Temperature"), FMath::Clamp(Light->Temperature + 100.f * Steps, 1700.f, 12000.f));
			}
			else if (Name == TEXT("lightRadius"))
			{
				if (ULocalLightComponent* Local = Cast<ULocalLightComponent>(Light))
				{
					SetFloatProperty(Local, TEXT("AttenuationRadius"), FMath::Max(Local->AttenuationRadius * Factor, 1.f));
				}
			}
			continue;
		}

		UCineCameraComponent* Camera = Actor->FindComponentByClass<UCineCameraComponent>();
		if (!Camera)
		{
			continue;
		}

		Camera->Modify();
		if (Name == TEXT("cameraFocalLength"))
		{
			Camera->SetCurrentFocalLength(Camera->CurrentFocalLength + Steps);
		}
		else if (Name == TEXT("cameraAperture"))
		{
			int32 Index = 0;
			for (int32 i = 0; i < UE_ARRAY_COUNT(FStops); ++i)
			{
				if (FMath::Abs(FStops[i] - Camera->CurrentAperture) < FMath::Abs(FStops[Index] - Camera->CurrentAperture)) { Index = i; }
			}
			Camera->SetCurrentAperture(FStops[FMath::Clamp(Index + Steps, 0, UE_ARRAY_COUNT(FStops) - 1)]);
		}
		else if (Name == TEXT("cameraFocusDistance"))
		{
			FStructProperty* Focus = FindFProperty<FStructProperty>(UCineCameraComponent::StaticClass(), TEXT("FocusSettings"));
			UObject* Object = Camera; // PostEditChangeProperty is protected in UCineCameraComponent
			Object->PreEditChange(Focus);
			Camera->FocusSettings.FocusMethod = ECameraFocusMethod::Manual;
			Camera->FocusSettings.ManualFocusDistance = FMath::Max(Camera->FocusSettings.ManualFocusDistance * Factor, 1.f);
			FPropertyChangedEvent Event(Focus, EPropertyChangeType::ValueSet);
			Object->PostEditChangeProperty(Event);
		}
	}

	GEditor->RedrawLevelEditingViewports();
}

#undef LOCTEXT_NAMESPACE
