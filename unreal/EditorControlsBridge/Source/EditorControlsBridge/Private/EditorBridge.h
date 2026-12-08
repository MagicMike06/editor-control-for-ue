#pragma once

#include "CoreMinimal.h"
#include "BridgeConnection.h"
#include "Containers/Ticker.h"

#include <atomic>

class FLogCounter;
class FLevelEditorViewportClient;
class ISequencer;
class UInteractiveTool;
struct FAssetData;
struct FBlueprintExceptionInfo;
struct FFrame;

// Runs the bridge on the game thread: polls the connection, runs commands and actions from the Logi plugin, and sends
// the editor state whenever it changes (at most 10 times a second).
class FEditorBridge
{
public:
	FEditorBridge();
	~FEditorBridge();

private:
	bool Tick(float DeltaTime);
	void OnMessage(const TSharedRef<FJsonObject>& Message);

	// Commands and actions (docs/bridge-protocol.md).
	bool RunCommand(const FString& Id, FString& Error);
	void RunAction(const FString& Name, const TSharedPtr<FJsonValue>& Value);
	void SetTimeDilation(float Value);
	void StepTimeDilation(int32 Direction);
	void SetCameraSpeed(float Speed);
	void StepCameraSpeed(int32 Direction);
	void ToggleSnap(const FString& Kind);
	void OpenTab(const FString& TabId);
	void OpenLevel(const FString& PackagePath);
	void RunConsoleCommand(const FString& Command);

	// State and lists.
	TSharedRef<FJsonObject> BuildState();
	void SendLevels();
	void OnAssetsChanged(const FAssetData& Asset);
	void UpdateLiveCoding();

	static FLevelEditorViewportClient* ActiveViewport();

	// Phase 3 (EditorBridgeTools.cpp): project tools, recent assets, nudging, Insights trace.
	void SendTools();
	void RunTool(const FString& Id);
	void OnAssetOpened(UObject* Asset, class IAssetEditorInstance* Editor);
	void LoadRecentAssets();
	void SendRecentAssets();
	void OpenAsset(const FString& ObjectPath);
	void NudgeSelection(int32 Axis, int32 Steps);
	void RotateSelection(int32 Axis, int32 Steps);
	void ToggleTrace();
	void SendScriptTools(TArray<TSharedPtr<FJsonValue>>& Items);
	bool RunScriptTool(const FString& Id);

	// Phase 4 (EditorBridgeLive.cpp): Blueprint debugging, events for haptics, brushes, Sequencer, light and camera
	// properties of the selection.
	void StartLive();
	void StopLive();
	bool RunLiveAction(const FString& Name, double Number, const FString& Text);
	void AddLiveState(const TSharedRef<FJsonObject>& State);
	void OnSlatePreTick(float DeltaTime);
	void OnScriptException(const UObject* Object, const FFrame& Frame, const FBlueprintExceptionInfo& Info);
	void OnSequencerCreated(TSharedRef<ISequencer> Sequencer);
	TSharedPtr<ISequencer> ActiveSequencer();
	void RunSequencerCommand(const FString& Name);
	void ScrubSequencer(int32 Frames);
	FString BrushTarget(UInteractiveTool*& OutTool) const;
	void AdjustBrush(const FString& Setting, int32 Steps);
	void AdjustProperty(const FString& Name, int32 Steps);
	bool IsTakeRecording();

	FBridgeConnection Connection;
	bool bToolsDirty = true;
	bool bRecentDirty = true;
	TArray<FString> RecentAssets; // object paths, most recent first
	FDelegateHandle AssetOpenedHandle;
	FDelegateHandle ReloadHandle;
	FTSTicker::FDelegateHandle TickHandle;
	TUniquePtr<FLogCounter> Log;

	FString LastState;
	double NextStateTime = 0;
	bool bLevelsDirty = true;

	// Live Coding: "unavailable", "idle", "compiling", "succeeded", "failed".
	FString LiveCodingState = TEXT("unavailable");
	bool bLiveCodingWasCompiling = false;
	bool bLiveCodingPatched = false;
	int32 LiveCodingErrorsAtStart = 0;
	FDelegateHandle PatchHandle;

	// Phase 4.
	TArray<TWeakPtr<ISequencer>> Sequencers;
	FDelegateHandle SequencerCreatedHandle;
	FDelegateHandle SlatePreTickHandle;
	FDelegateHandle ScriptExceptionHandle;
	FDelegateHandle EnsureHandle;
	FDelegateHandle LightingSucceededHandle;
	FDelegateHandle LightingFailedHandle;
	FDelegateHandle SettingsChangedHandle;
	int32 Breakpoints = 0;
	std::atomic<int32> Ensures{0};
	int32 LightingBuilds = 0;
	int32 LightingFailures = 0;
	bool bInSlateTick = false;
};
