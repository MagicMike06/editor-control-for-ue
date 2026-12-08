#include "EditorBridge.h"

#include "AssetRegistry/AssetRegistryModule.h"
#include "AssetRegistry/IAssetRegistry.h"
#include "Bookmarks/IBookmarkTypeTools.h"
#include "Editor.h"
#include "Editor/EditorEngine.h"
#include "EditorControlsBridgeLog.h"
#include "EditorModeManager.h"
#include "FileHelpers.h"
#include "Framework/Application/SlateApplication.h"
#include "Framework/Commands/InputBindingManager.h"
#include "Framework/Commands/UICommandList.h"
#include "Framework/Docking/TabManager.h"
#include "GameFramework/WorldSettings.h"
#include "HAL/PlatformApplicationMisc.h"
#include "Interfaces/IMainFrameModule.h"
#include "Kismet2/DebuggerCommands.h"
#include "LevelEditor.h"
#include "LevelEditorViewport.h"
#include "Misc/OutputDevice.h"
#include "Misc/PackageName.h"
#include "Modules/ModuleManager.h"
#include "Policies/CondensedJsonPrintPolicy.h"
#include "Serialization/JsonSerializer.h"
#include "Serialization/JsonWriter.h"
#include "Settings/EditorViewportSettings.h"
#include "Settings/LevelEditorViewportSettings.h"
#include "ShaderCompiler.h"
#include "SLevelViewport.h"
#include "UnrealWidgetFwd.h"
#include "ProfilingDebugging/TraceAuxiliary.h"
#include "Subsystems/AssetEditorSubsystem.h"
#include "UObject/UObjectGlobals.h"

#if WITH_EDITOR_CONTROLS_LIVE_CODING
#include "ILiveCodingModule.h"
#endif

DEFINE_LOG_CATEGORY(LogEditorControlsBridge);

// Counts errors and warnings written to the log, from any thread.
class FLogCounter : public FOutputDevice
{
public:
	FLogCounter() { GLog->AddOutputDevice(this); }
	virtual ~FLogCounter() override { if (GLog) { GLog->RemoveOutputDevice(this); } }

	virtual bool CanBeUsedOnAnyThread() const override { return true; }
	virtual bool CanBeUsedOnMultipleThreads() const override { return true; }

	virtual void Serialize(const TCHAR* Message, ELogVerbosity::Type Verbosity, const FName& Category) override
	{
		const ELogVerbosity::Type Level = static_cast<ELogVerbosity::Type>(Verbosity & ELogVerbosity::VerbosityMask);
		if (Category == LogEditorControlsBridge.GetCategoryName())
		{
			return;
		}

		if (Level == ELogVerbosity::Error || Level == ELogVerbosity::Fatal)
		{
			++Errors;
			if (Category == LiveCodingCategory)
			{
				++LiveCodingErrors;
			}
		}
		else if (Level == ELogVerbosity::Warning)
		{
			++Warnings;
		}
	}

	void Reset()
	{
		Errors = 0;
		Warnings = 0;
	}

	std::atomic<int32> Errors{0};
	std::atomic<int32> Warnings{0};
	std::atomic<int32> LiveCodingErrors{0};

private:
	const FName LiveCodingCategory{TEXT("LogLiveCoding")};
};

namespace
{
	constexpr double StateInterval = 0.1;
	const float TimeDilationSteps[] = {0.05f, 0.1f, 0.25f, 0.5f, 0.75f, 1.f, 1.5f, 2.f, 4.f, 8.f};

	const TCHAR* WidgetName(UE::Widget::EWidgetMode Mode)
	{
		switch (Mode)
		{
		case UE::Widget::WM_Translate:
		case UE::Widget::WM_TranslateRotateZ:
		case UE::Widget::WM_2D:
			return TEXT("translate");
		case UE::Widget::WM_Rotate:
			return TEXT("rotate");
		case UE::Widget::WM_Scale:
			return TEXT("scale");
		default:
			return TEXT("none");
		}
	}

	const TCHAR* ViewModeName(EViewModeIndex Mode)
	{
		switch (Mode)
		{
		case VMI_Lit: return TEXT("Lit");
		case VMI_Unlit: return TEXT("Unlit");
		case VMI_BrushWireframe: return TEXT("Wireframe");
		case VMI_Lit_DetailLighting: return TEXT("DetailLighting");
		case VMI_LightingOnly: return TEXT("LightingOnly");
		case VMI_LightComplexity: return TEXT("LightComplexity");
		case VMI_ShaderComplexity: return TEXT("ShaderComplexity");
		case VMI_LightmapDensity: return TEXT("LightmapDensity");
		default: return TEXT("Other");
		}
	}

	const TCHAR* ViewName(ELevelViewportType Type)
	{
		switch (Type)
		{
		case LVT_Perspective: return TEXT("perspective");
		case LVT_OrthoTop: return TEXT("top");
		case LVT_OrthoBottom: return TEXT("bottom");
		case LVT_OrthoFront: return TEXT("front");
		case LVT_OrthoBack: return TEXT("back");
		case LVT_OrthoLeft: return TEXT("left");
		case LVT_OrthoRight: return TEXT("right");
		default: return TEXT("other");
		}
	}

	UWorld* PlayWorld()
	{
		return GEditor ? GEditor->PlayWorld.Get() : nullptr;
	}

	FString ToJson(const TSharedRef<FJsonObject>& Object)
	{
		FString Text;
		FJsonSerializer::Serialize(Object, TJsonWriterFactory<TCHAR, TCondensedJsonPrintPolicy<TCHAR>>::Create(&Text));
		return Text;
	}
}

FEditorBridge::FEditorBridge()
	: Log(MakeUnique<FLogCounter>())
{
	TickHandle = FTSTicker::GetCoreTicker().AddTicker(FTickerDelegate::CreateRaw(this, &FEditorBridge::Tick), 0.0f);

	IAssetRegistry& Registry = FModuleManager::LoadModuleChecked<FAssetRegistryModule>(TEXT("AssetRegistry")).Get();
	Registry.OnAssetAdded().AddRaw(this, &FEditorBridge::OnAssetsChanged);
	Registry.OnAssetRemoved().AddRaw(this, &FEditorBridge::OnAssetsChanged);
	Registry.OnAssetRenamed().AddLambda([this](const FAssetData& Asset, const FString&) { OnAssetsChanged(Asset); });
	Registry.OnFilesLoaded().AddLambda([this] { bLevelsDirty = true; bToolsDirty = true; });

	LoadRecentAssets();
	if (UAssetEditorSubsystem* Editors = GEditor ? GEditor->GetEditorSubsystem<UAssetEditorSubsystem>() : nullptr)
	{
		AssetOpenedHandle = Editors->OnAssetOpenedInEditor().AddRaw(this, &FEditorBridge::OnAssetOpened);
	}

	// New or changed C++ tools after Live Coding / hot reload.
	ReloadHandle = FCoreUObjectDelegates::ReloadCompleteDelegate.AddLambda([this](EReloadCompleteReason) { bToolsDirty = true; });

#if WITH_EDITOR_CONTROLS_LIVE_CODING
	if (ILiveCodingModule* LiveCoding = FModuleManager::LoadModulePtr<ILiveCodingModule>(LIVE_CODING_MODULE_NAME))
	{
		PatchHandle = LiveCoding->GetOnPatchCompleteDelegate().AddLambda([this] { bLiveCodingPatched = true; });
	}
#endif

	StartLive();
}

FEditorBridge::~FEditorBridge()
{
	StopLive();
	FTSTicker::GetCoreTicker().RemoveTicker(TickHandle);
	FCoreUObjectDelegates::ReloadCompleteDelegate.Remove(ReloadHandle);
	if (UAssetEditorSubsystem* Editors = GEditor ? GEditor->GetEditorSubsystem<UAssetEditorSubsystem>() : nullptr)
	{
		Editors->OnAssetOpenedInEditor().Remove(AssetOpenedHandle);
	}

	if (FAssetRegistryModule* Module = FModuleManager::GetModulePtr<FAssetRegistryModule>(TEXT("AssetRegistry")))
	{
		IAssetRegistry& Registry = Module->Get();
		Registry.OnAssetAdded().RemoveAll(this);
		Registry.OnAssetRemoved().RemoveAll(this);
		Registry.OnAssetRenamed().RemoveAll(this);
		Registry.OnFilesLoaded().RemoveAll(this);
	}

#if WITH_EDITOR_CONTROLS_LIVE_CODING
	if (ILiveCodingModule* LiveCoding = FModuleManager::GetModulePtr<ILiveCodingModule>(LIVE_CODING_MODULE_NAME))
	{
		LiveCoding->GetOnPatchCompleteDelegate().Remove(PatchHandle);
	}
#endif
}

bool FEditorBridge::Tick(float)
{
	const bool bConnected = Connection.Poll([this](const TSharedRef<FJsonObject>& Message) { OnMessage(Message); });
	if (bConnected)
	{
		LastState.Reset(); // a new connection gets the full state and lists
		bLevelsDirty = true;
		bToolsDirty = true;
		bRecentDirty = true;
	}

	UpdateLiveCoding();

	if (!Connection.IsConnected())
	{
		return true;
	}

	const double Now = FPlatformTime::Seconds();
	if (Now >= NextStateTime)
	{
		NextStateTime = Now + StateInterval;
		const TSharedRef<FJsonObject> State = BuildState();
		const FString Text = ToJson(State);
		if (Text != LastState)
		{
			LastState = Text;
			Connection.Send(State);
		}

		if (bLevelsDirty)
		{
			bLevelsDirty = false;
			SendLevels();
		}

		if (bToolsDirty)
		{
			bToolsDirty = false;
			SendTools();
		}

		if (bRecentDirty)
		{
			bRecentDirty = false;
			SendRecentAssets();
		}
	}

	return true;
}

void FEditorBridge::OnMessage(const TSharedRef<FJsonObject>& Message)
{
	const FString Type = Message->GetStringField(TEXT("type"));
	if (Type == TEXT("command"))
	{
		FString Error;
		if (!RunCommand(Message->GetStringField(TEXT("id")), Error))
		{
			const TSharedRef<FJsonObject> Result = MakeShared<FJsonObject>();
			Result->SetStringField(TEXT("type"), TEXT("result"));
			Result->SetNumberField(TEXT("seq"), Message->GetNumberField(TEXT("seq")));
			Result->SetBoolField(TEXT("ok"), false);
			Result->SetStringField(TEXT("error"), Error);
			Connection.Send(Result);
		}
	}
	else if (Type == TEXT("action"))
	{
		RunAction(Message->GetStringField(TEXT("name")), Message->TryGetField(TEXT("value")));
	}
	else if (Type == TEXT("listLevels"))
	{
		SendLevels();
	}
	else if (Type == TEXT("listTools"))
	{
		SendTools();
	}

	NextStateTime = 0; // report the effect right away
}

// ---------------------------------------------------------------------------------------------------------------------
// Commands

bool FEditorBridge::RunCommand(const FString& Id, FString& Error)
{
	if (Id == TEXT("LiveCoding.Compile"))
	{
#if WITH_EDITOR_CONTROLS_LIVE_CODING
		ILiveCodingModule* LiveCoding = FModuleManager::GetModulePtr<ILiveCodingModule>(LIVE_CODING_MODULE_NAME);
		if (LiveCoding && LiveCoding->IsEnabledForSession())
		{
			LiveCoding->Compile();
			return true;
		}
#endif
		Error = TEXT("Live Coding is not enabled");
		return false;
	}

	FString Context, Name;
	if (!Id.Split(TEXT("."), &Context, &Name))
	{
		Error = TEXT("malformed command id");
		return false;
	}

	const TSharedPtr<FUICommandInfo> Command = FInputBindingManager::Get().FindCommandInContext(FName(*Context), FName(*Name));
	if (!Command.IsValid())
	{
		Error = FString::Printf(TEXT("unknown command %s"), *Id);
		return false;
	}

	// The lists a keystroke would reach, most specific first: the active level viewport, the level editor, the play
	// world controls, the main frame. Appended child lists are searched by TryExecuteAction itself.
	TArray<TSharedPtr<FUICommandList>> Lists;
	FLevelEditorModule& LevelEditor = FModuleManager::LoadModuleChecked<FLevelEditorModule>(TEXT("LevelEditor"));
	if (const TSharedPtr<SLevelViewport> Viewport = LevelEditor.GetFirstActiveLevelViewport())
	{
		Lists.Add(Viewport->GetCommandList());
	}

	if (const TSharedPtr<ILevelEditor> Instance = LevelEditor.GetFirstLevelEditor())
	{
		Lists.Add(Instance->GetLevelEditorActions());
	}

	Lists.Add(LevelEditor.GetGlobalLevelEditorActions());
	Lists.Add(FPlayWorldCommands::GlobalPlayWorldActions);
	if (FModuleManager::Get().IsModuleLoaded(TEXT("MainFrame")))
	{
		Lists.Add(FModuleManager::GetModuleChecked<IMainFrameModule>(TEXT("MainFrame")).GetMainFrameCommandBindings());
	}

	for (const TSharedPtr<FUICommandList>& List : Lists)
	{
		if (List.IsValid() && List->TryExecuteAction(Command.ToSharedRef()))
		{
			return true;
		}
	}

	Error = FString::Printf(TEXT("%s cannot run here"), *Id);
	return false;
}

void FEditorBridge::RunAction(const FString& Name, const TSharedPtr<FJsonValue>& Value)
{
	const double Number = Value.IsValid() && Value->Type == EJson::Number ? Value->AsNumber() : 0;
	const FString Text = Value.IsValid() && Value->Type == EJson::String ? Value->AsString() : FString();

	if (Name == TEXT("timeDilation")) { SetTimeDilation(static_cast<float>(Number)); }
	else if (Name == TEXT("timeDilationStep")) { StepTimeDilation(FMath::Sign(static_cast<int32>(Number))); }
	else if (Name == TEXT("cameraSpeed")) { SetCameraSpeed(static_cast<float>(Number)); }
	else if (Name == TEXT("cameraSpeedStep")) { StepCameraSpeed(FMath::Sign(static_cast<int32>(Number))); }
	else if (Name == TEXT("snap")) { ToggleSnap(Text); }
	else if (Name == TEXT("openTab")) { OpenTab(Text); }
	else if (Name == TEXT("openLevel")) { OpenLevel(Text); }
	else if (Name == TEXT("console")) { RunConsoleCommand(Text); }
	else if (Name == TEXT("resetErrors")) { Log->Reset(); }
	else if (Name == TEXT("runTool")) { RunTool(Text); }
	else if (Name == TEXT("openAsset")) { OpenAsset(Text); }
	else if (Name == TEXT("nudgeX")) { NudgeSelection(0, static_cast<int32>(Number)); }
	else if (Name == TEXT("nudgeY")) { NudgeSelection(1, static_cast<int32>(Number)); }
	else if (Name == TEXT("nudgeZ")) { NudgeSelection(2, static_cast<int32>(Number)); }
	else if (Name == TEXT("rotateYaw")) { RotateSelection(0, static_cast<int32>(Number)); }
	else if (Name == TEXT("rotatePitch")) { RotateSelection(1, static_cast<int32>(Number)); }
	else if (Name == TEXT("rotateRoll")) { RotateSelection(2, static_cast<int32>(Number)); }
	else if (Name == TEXT("trace")) { ToggleTrace(); }
	else if (RunLiveAction(Name, Number, Text)) {}
	else { UE_LOG(LogEditorControlsBridge, Verbose, TEXT("Unknown action %s"), *Name); }
}

void FEditorBridge::SetTimeDilation(float Value)
{
	UWorld* World = PlayWorld();
	AWorldSettings* Settings = World ? World->GetWorldSettings() : nullptr;
	if (Settings && Value > 0)
	{
		Settings->TimeDilation = FMath::Clamp(Value, Settings->MinGlobalTimeDilation, Settings->MaxGlobalTimeDilation);
	}
}

void FEditorBridge::StepTimeDilation(int32 Direction)
{
	UWorld* World = PlayWorld();
	AWorldSettings* Settings = World ? World->GetWorldSettings() : nullptr;
	if (!Settings || Direction == 0)
	{
		return;
	}

	const float Current = Settings->TimeDilation;
	float Next = Current;
	if (Direction > 0)
	{
		for (const float Step : TimeDilationSteps) { if (Step > Current + KINDA_SMALL_NUMBER) { Next = Step; break; } }
	}
	else
	{
		for (int32 i = UE_ARRAY_COUNT(TimeDilationSteps) - 1; i >= 0; --i) { if (TimeDilationSteps[i] < Current - KINDA_SMALL_NUMBER) { Next = TimeDilationSteps[i]; break; } }
	}

	SetTimeDilation(Next);
}

// Camera speed is continuous since UE 5.7 (FEditorViewportCameraSpeedSettings); a dial tick moves the viewport
// toolbar's speed slider by 5 % of its range.
void FEditorBridge::SetCameraSpeed(float Speed)
{
	if (FLevelEditorViewportClient* Client = ActiveViewport(); Client && Speed > 0)
	{
		FEditorViewportCameraSpeedSettings Settings = Client->GetCameraSpeedSettings();
		Settings.SetCurrentSpeed(Speed);
		Client->SetCameraSpeedSettings(Settings);
	}
}

void FEditorBridge::StepCameraSpeed(int32 Direction)
{
	if (FLevelEditorViewportClient* Client = ActiveViewport(); Client && Direction != 0)
	{
		FEditorViewportCameraSpeedSettings Settings = Client->GetCameraSpeedSettings();
		Settings.SetRelativeUISpeed(FMath::Clamp(Settings.GetRelativeUISpeed() + 0.05f * Direction, 0.f, 1.f));
		Client->SetCameraSpeedSettings(Settings);
	}
}

void FEditorBridge::ToggleSnap(const FString& Kind)
{
	ULevelEditorViewportSettings* Settings = GetMutableDefault<ULevelEditorViewportSettings>();
	if (Kind == TEXT("position")) { Settings->GridEnabled = !Settings->GridEnabled; }
	else if (Kind == TEXT("rotation")) { Settings->RotGridEnabled = !Settings->RotGridEnabled; }
	else if (Kind == TEXT("scale")) { Settings->SnapScaleEnabled = !Settings->SnapScaleEnabled; }
	else { return; }

	Settings->PostEditChange();
	Settings->SaveConfig();
}

void FEditorBridge::OpenTab(const FString& TabId)
{
	const FName Tab(*TabId);
	FLevelEditorModule& LevelEditor = FModuleManager::LoadModuleChecked<FLevelEditorModule>(TEXT("LevelEditor"));
	if (const TSharedPtr<FTabManager> Tabs = LevelEditor.GetLevelEditorTabManager())
	{
		if (Tabs->HasTabSpawner(Tab) && Tabs->TryInvokeTab(Tab).IsValid())
		{
			return;
		}
	}

	FGlobalTabmanager::Get()->TryInvokeTab(Tab);
}

void FEditorBridge::OpenLevel(const FString& PackagePath)
{
	if (PlayWorld() || !FPackageName::IsValidLongPackageName(PackagePath))
	{
		return;
	}

	FString Filename;
	if (!FPackageName::TryConvertLongPackageNameToFilename(PackagePath, Filename, FPackageName::GetMapPackageExtension()))
	{
		return;
	}

	// Same prompt as File → Open Level for unsaved changes; cancelling keeps the current level.
	if (FEditorFileUtils::SaveDirtyPackages(true, true, true))
	{
		FEditorFileUtils::LoadMap(Filename, false, true);
	}
}

void FEditorBridge::RunConsoleCommand(const FString& Command)
{
	if (Command.IsEmpty() || !GEditor)
	{
		return;
	}

	UWorld* World = PlayWorld() ? PlayWorld() : GEditor->GetEditorWorldContext().World();
	UE_LOG(LogEditorControlsBridge, Log, TEXT("Console command from Logi Options+: %s"), *Command);
	GEditor->Exec(World, *Command, *GLog);
}

// ---------------------------------------------------------------------------------------------------------------------
// State

FLevelEditorViewportClient* FEditorBridge::ActiveViewport()
{
	if (GCurrentLevelEditingViewportClient)
	{
		return GCurrentLevelEditingViewportClient;
	}

	return GEditor && GEditor->GetLevelViewportClients().Num() > 0 ? GEditor->GetLevelViewportClients()[0] : nullptr;
}

void FEditorBridge::UpdateLiveCoding()
{
#if WITH_EDITOR_CONTROLS_LIVE_CODING
	ILiveCodingModule* LiveCoding = FModuleManager::GetModulePtr<ILiveCodingModule>(LIVE_CODING_MODULE_NAME);
	if (!LiveCoding || !LiveCoding->IsEnabledForSession())
	{
		LiveCodingState = TEXT("unavailable");
		return;
	}

	const bool bCompiling = LiveCoding->IsCompiling();
	if (bCompiling && !bLiveCodingWasCompiling)
	{
		bLiveCodingPatched = false;
		LiveCodingErrorsAtStart = Log->LiveCodingErrors;
		LiveCodingState = TEXT("compiling");
	}
	else if (!bCompiling && bLiveCodingWasCompiling)
	{
		const bool bFailed = !bLiveCodingPatched && Log->LiveCodingErrors > LiveCodingErrorsAtStart;
		LiveCodingState = bFailed ? TEXT("failed") : TEXT("succeeded");
	}
	else if (LiveCodingState == TEXT("unavailable"))
	{
		LiveCodingState = TEXT("idle");
	}

	bLiveCodingWasCompiling = bCompiling;
#endif
}

TSharedRef<FJsonObject> FEditorBridge::BuildState()
{
	const TSharedRef<FJsonObject> State = MakeShared<FJsonObject>();
	State->SetStringField(TEXT("type"), TEXT("state"));
	State->SetBoolField(TEXT("focused"), FPlatformApplicationMisc::IsThisApplicationForeground());

	UWorld* Play = PlayWorld();
	State->SetStringField(TEXT("play"), !Play ? TEXT("none") : GEditor->bIsSimulatingInEditor ? TEXT("simulating") : TEXT("playing"));
	State->SetBoolField(TEXT("paused"), Play && Play->bDebugPauseExecution);
	State->SetNumberField(TEXT("timeDilation"), Play && Play->GetWorldSettings() ? Play->GetWorldSettings()->TimeDilation : 1.0);

	State->SetStringField(TEXT("liveCoding"), LiveCodingState);
	State->SetNumberField(TEXT("errors"), Log->Errors);
	State->SetNumberField(TEXT("warnings"), Log->Warnings);
	State->SetNumberField(TEXT("shaders"), GShaderCompilingManager ? GShaderCompilingManager->GetNumRemainingJobs() : 0);
	State->SetBoolField(TEXT("tracing"), FTraceAuxiliary::IsConnected());
	State->SetNumberField(TEXT("selected"), GEditor->GetSelectedActorCount());

	FEditorModeTools& Modes = GLevelEditorModeTools();
	State->SetStringField(TEXT("widget"), WidgetName(Modes.GetWidgetMode()));
	State->SetStringField(TEXT("coord"), Modes.GetCoordSystem() == COORD_Local ? TEXT("local") : TEXT("world"));

	const ULevelEditorViewportSettings* Snap = GetDefault<ULevelEditorViewportSettings>();
	State->SetBoolField(TEXT("gridSnap"), Snap->GridEnabled);
	State->SetBoolField(TEXT("rotSnap"), Snap->RotGridEnabled);
	State->SetBoolField(TEXT("scaleSnap"), Snap->SnapScaleEnabled);
	State->SetNumberField(TEXT("gridSize"), GEditor->GetGridSize());
	State->SetNumberField(TEXT("rotGridSize"), GEditor->GetRotGridSize().Yaw);

	if (FLevelEditorViewportClient* Client = ActiveViewport())
	{
		State->SetStringField(TEXT("viewMode"), ViewModeName(Client->GetViewMode()));
		State->SetStringField(TEXT("view"), ViewName(Client->GetViewportType()));
		State->SetBoolField(TEXT("gameView"), Client->IsInGameView());
		State->SetBoolField(TEXT("realtime"), Client->IsRealtime());
		State->SetNumberField(TEXT("cameraSpeed"), FMath::RoundToFloat(Client->GetCameraSpeed() * 100.f) / 100.f);

		int32 Bookmarks = 0;
		const IBookmarkTypeTools& Tools = IBookmarkTypeTools::Get();
		for (uint32 i = 0; i < 10; ++i)
		{
			if (Tools.CheckBookmark(i, Client))
			{
				Bookmarks |= 1 << i;
			}
		}

		State->SetNumberField(TEXT("bookmarks"), Bookmarks);
	}

	if (UWorld* World = GEditor->GetEditorWorldContext().World())
	{
		State->SetStringField(TEXT("level"), World->GetMapName());
	}

	AddLiveState(State);

	return State;
}

void FEditorBridge::OnAssetsChanged(const FAssetData& Asset)
{
	if (Asset.AssetClassPath == UWorld::StaticClass()->GetClassPathName())
	{
		bLevelsDirty = true;
	}
	else if (Asset.AssetClassPath.GetPackageName() == FName(TEXT("/Script/Blutility")))
	{
		bToolsDirty = true; // an Editor Utility Blueprint or Widget
	}
}

void FEditorBridge::SendLevels()
{
	if (!Connection.IsConnected())
	{
		return;
	}

	TArray<FAssetData> Worlds;
	IAssetRegistry::GetChecked().GetAssetsByClass(UWorld::StaticClass()->GetClassPathName(), Worlds);
	Worlds.Sort([](const FAssetData& A, const FAssetData& B) { return A.AssetName.LexicalLess(B.AssetName); });

	TArray<TSharedPtr<FJsonValue>> Items;
	for (const FAssetData& World : Worlds)
	{
		const FString Path = World.PackageName.ToString();
		if (!Path.StartsWith(TEXT("/Game/")))
		{
			continue; // engine and plugin maps
		}

		const TSharedRef<FJsonObject> Item = MakeShared<FJsonObject>();
		Item->SetStringField(TEXT("path"), Path);
		Item->SetStringField(TEXT("name"), World.AssetName.ToString());
		Items.Add(MakeShared<FJsonValueObject>(Item));
	}

	const TSharedRef<FJsonObject> Message = MakeShared<FJsonObject>();
	Message->SetStringField(TEXT("type"), TEXT("levels"));
	Message->SetArrayField(TEXT("items"), Items);
	Connection.Send(Message);
}
