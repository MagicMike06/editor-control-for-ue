#pragma once

#include "CoreMinimal.h"
#include "BridgeConnection.h"
#include "Containers/Ticker.h"

class FLogCounter;
class FLevelEditorViewportClient;
struct FAssetData;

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
};
