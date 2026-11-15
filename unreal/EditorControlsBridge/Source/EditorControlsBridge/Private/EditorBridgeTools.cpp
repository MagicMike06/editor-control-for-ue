// Phase 3 features of the bridge: project tools, recent assets, nudging the selection, Unreal Insights trace.
#include "EditorBridge.h"

#include "AssetRegistry/IAssetRegistry.h"
#include "Editor.h"
#include "EditorControlsBridgeLog.h"
#include "EditorUtilityBlueprint.h"
#include "EditorUtilitySubsystem.h"
#include "EditorUtilityWidgetBlueprint.h"
#include "Engine/Selection.h"
#include "GameFramework/Actor.h"
#include "Misc/ConfigCacheIni.h"
#include "ProfilingDebugging/TraceAuxiliary.h"
#include "ScopedTransaction.h"
#include "Subsystems/AssetEditorSubsystem.h"
#include "UObject/UObjectIterator.h"

#define LOCTEXT_NAMESPACE "EditorControlsBridge"

namespace
{
	// UFUNCTION(meta = (EditorControlsAction = "Label", EditorControlsGroup = "Group")) on a static, parameterless
	// function of any class (typically a UBlueprintFunctionLibrary in an editor module).
	const FName ActionMeta(TEXT("EditorControlsAction"));
	const FName GroupMeta(TEXT("EditorControlsGroup"));

	const TCHAR* FunctionPrefix = TEXT("fn:");
	const TCHAR* UtilityPrefix = TEXT("eub:");
	const TCHAR* WidgetPrefix = TEXT("euw:");

	const TCHAR* RecentSection = TEXT("EditorControlsBridge");
	const TCHAR* RecentKey = TEXT("RecentAssets");
	constexpr int32 MaxRecent = 20;

	TSharedRef<FJsonObject> Item(const FString& Id, const FString& Label, const FString& Group)
	{
		const TSharedRef<FJsonObject> Object = MakeShared<FJsonObject>();
		Object->SetStringField(TEXT("id"), Id);
		Object->SetStringField(TEXT("label"), Label);
		Object->SetStringField(TEXT("group"), Group);
		return Object;
	}

	FVector AxisVector(int32 Axis)
	{
		return Axis == 0 ? FVector::ForwardVector : Axis == 1 ? FVector::RightVector : FVector::UpVector;
	}

	TArray<AActor*> SelectedActors()
	{
		TArray<AActor*> Actors;
		if (GEditor)
		{
			GEditor->GetSelectedActors()->GetSelectedObjects<AActor>(Actors);
		}

		return Actors;
	}
}

// ---------------------------------------------------------------------------------------------------------------------
// Project tools

void FEditorBridge::SendTools()
{
	TArray<TSharedPtr<FJsonValue>> Items;

	// C++ functions marked with the EditorControlsAction metadata.
	for (TObjectIterator<UClass> It; It; ++It)
	{
		for (TFieldIterator<UFunction> Fn(*It, EFieldIteratorFlags::ExcludeSuper); Fn; ++Fn)
		{
			UFunction* Function = *Fn;
			if (!Function->HasMetaData(ActionMeta) || !Function->HasAnyFunctionFlags(FUNC_Static) || Function->ParmsSize != 0)
			{
				continue;
			}

			FString Label = Function->GetMetaData(ActionMeta);
			if (Label.IsEmpty())
			{
				Label = FName::NameToDisplayString(Function->GetName(), false);
			}

			const FString Group = Function->HasMetaData(GroupMeta) ? Function->GetMetaData(GroupMeta) : FString();
			const FString Id = FString(FunctionPrefix) + It->GetPathName() + TEXT(":") + Function->GetName();
			Items.Add(MakeShared<FJsonValueObject>(Item(Id, Label, Group)));
		}
	}

	// Editor Utility Blueprints (Run) and Editor Utility Widgets (open as a tab) of the project.
	IAssetRegistry& Registry = IAssetRegistry::GetChecked();
	const auto AddAssets = [&](UClass* Class, const TCHAR* Prefix, const FString& Group)
	{
		TArray<FAssetData> Assets;
		Registry.GetAssetsByClass(Class->GetClassPathName(), Assets);
		for (const FAssetData& Asset : Assets)
		{
			if (Asset.PackageName.ToString().StartsWith(TEXT("/Game/")))
			{
				Items.Add(MakeShared<FJsonValueObject>(Item(FString(Prefix) + Asset.GetObjectPathString(), Asset.AssetName.ToString(), Group)));
			}
		}
	};
	AddAssets(UEditorUtilityBlueprint::StaticClass(), UtilityPrefix, TEXT("Editor Utilities"));
	AddAssets(UEditorUtilityWidgetBlueprint::StaticClass(), WidgetPrefix, TEXT("Editor Widgets"));

	const TSharedRef<FJsonObject> Message = MakeShared<FJsonObject>();
	Message->SetStringField(TEXT("type"), TEXT("tools"));
	Message->SetArrayField(TEXT("items"), Items);
	Connection.Send(Message);
}

void FEditorBridge::RunTool(const FString& Id)
{
	if (Id.StartsWith(FunctionPrefix))
	{
		FString ClassPath, FunctionName;
		if (!Id.Mid(FCString::Strlen(FunctionPrefix)).Split(TEXT(":"), &ClassPath, &FunctionName, ESearchCase::CaseSensitive, ESearchDir::FromEnd))
		{
			return;
		}

		UClass* Class = FindObject<UClass>(nullptr, *ClassPath);
		UFunction* Function = Class ? Class->FindFunctionByName(FName(*FunctionName)) : nullptr;
		if (!Function || !Function->HasMetaData(ActionMeta) || !Function->HasAnyFunctionFlags(FUNC_Static) || Function->ParmsSize != 0)
		{
			UE_LOG(LogEditorControlsBridge, Warning, TEXT("Tool %s is not in this project"), *Id);
			return;
		}

		// One press is one undo step.
		FScopedTransaction Transaction(FText::Format(LOCTEXT("RunTool", "Run {0}"), FText::FromString(Function->GetMetaData(ActionMeta))));
		Class->GetDefaultObject()->ProcessEvent(Function, nullptr);
		return;
	}

	const bool bWidget = Id.StartsWith(WidgetPrefix);
	if (!bWidget && !Id.StartsWith(UtilityPrefix))
	{
		return;
	}

	const FString Path = Id.Mid(FCString::Strlen(bWidget ? WidgetPrefix : UtilityPrefix));
	UObject* Asset = FSoftObjectPath(Path).TryLoad();
	UEditorUtilitySubsystem* Utilities = GEditor ? GEditor->GetEditorSubsystem<UEditorUtilitySubsystem>() : nullptr;
	if (!Asset || !Utilities)
	{
		UE_LOG(LogEditorControlsBridge, Warning, TEXT("Tool %s is not in this project"), *Id);
		return;
	}

	if (UEditorUtilityWidgetBlueprint* Widget = Cast<UEditorUtilityWidgetBlueprint>(Asset))
	{
		Utilities->SpawnAndRegisterTab(Widget);
	}
	else
	{
		Utilities->TryRun(Asset);
	}
}

// ---------------------------------------------------------------------------------------------------------------------
// Recent assets: assets opened in an asset editor, kept per project in EditorPerProjectUserSettings.ini.

void FEditorBridge::LoadRecentAssets()
{
	GConfig->GetArray(RecentSection, RecentKey, RecentAssets, GEditorPerProjectIni);
}

void FEditorBridge::OnAssetOpened(UObject* Asset, IAssetEditorInstance*)
{
	if (!Asset || !Asset->IsAsset())
	{
		return;
	}

	const FString Path = FSoftObjectPath(Asset).ToString();
	RecentAssets.Remove(Path);
	RecentAssets.Insert(Path, 0);
	if (RecentAssets.Num() > MaxRecent)
	{
		RecentAssets.SetNum(MaxRecent);
	}

	GConfig->SetArray(RecentSection, RecentKey, RecentAssets, GEditorPerProjectIni);
	bRecentDirty = true;
}

void FEditorBridge::SendRecentAssets()
{
	TArray<TSharedPtr<FJsonValue>> Items;
	for (const FString& Path : RecentAssets)
	{
		const FSoftObjectPath Object(Path);
		const TSharedRef<FJsonObject> Entry = MakeShared<FJsonObject>();
		Entry->SetStringField(TEXT("path"), Path);
		Entry->SetStringField(TEXT("name"), Object.GetAssetName());
		Items.Add(MakeShared<FJsonValueObject>(Entry));
	}

	const TSharedRef<FJsonObject> Message = MakeShared<FJsonObject>();
	Message->SetStringField(TEXT("type"), TEXT("recent"));
	Message->SetArrayField(TEXT("items"), Items);
	Connection.Send(Message);
}

void FEditorBridge::OpenAsset(const FString& ObjectPath)
{
	UObject* Asset = FSoftObjectPath(ObjectPath).TryLoad();
	UAssetEditorSubsystem* Editors = GEditor ? GEditor->GetEditorSubsystem<UAssetEditorSubsystem>() : nullptr;
	if (Asset && Editors)
	{
		Editors->OpenEditorForAsset(Asset);
	}
	else
	{
		UE_LOG(LogEditorControlsBridge, Warning, TEXT("Asset %s no longer exists"), *ObjectPath);
	}
}

// ---------------------------------------------------------------------------------------------------------------------
// Nudging: moves (by the position grid size) or rotates (by the rotation grid size) the selected actors in world
// space. Each dial event is one undo step.

void FEditorBridge::NudgeSelection(int32 Axis, int32 Steps)
{
	const TArray<AActor*> Actors = SelectedActors();
	if (Actors.IsEmpty() || Steps == 0)
	{
		return;
	}

	const FVector Delta = AxisVector(Axis) * GEditor->GetGridSize() * Steps;
	FScopedTransaction Transaction(LOCTEXT("Nudge", "Nudge Actors"));
	for (AActor* Actor : Actors)
	{
		Actor->Modify();
		Actor->AddActorWorldOffset(Delta);
		Actor->PostEditMove(true);
	}

	GEditor->RedrawLevelEditingViewports();
}

void FEditorBridge::RotateSelection(int32 Axis, int32 Steps)
{
	const TArray<AActor*> Actors = SelectedActors();
	if (Actors.IsEmpty() || Steps == 0)
	{
		return;
	}

	const FRotator Grid = GEditor->GetRotGridSize();
	const FRotator Delta = Axis == 0 ? FRotator(0, Grid.Yaw * Steps, 0)
		: Axis == 1 ? FRotator(Grid.Pitch * Steps, 0, 0)
		: FRotator(0, 0, Grid.Roll * Steps);

	FScopedTransaction Transaction(LOCTEXT("Rotate", "Rotate Actors"));
	for (AActor* Actor : Actors)
	{
		Actor->Modify();
		Actor->AddActorWorldRotation(Delta);
		Actor->PostEditMove(true);
	}

	GEditor->RedrawLevelEditingViewports();
}

// ---------------------------------------------------------------------------------------------------------------------
// Unreal Insights: start a trace to a file (default channels) or stop the running one.

void FEditorBridge::ToggleTrace()
{
	if (FTraceAuxiliary::IsConnected())
	{
		GEngine->Exec(nullptr, TEXT("Trace.Stop"));
	}
	else
	{
		GEngine->Exec(nullptr, TEXT("Trace.File"));
	}
}

#undef LOCTEXT_NAMESPACE
