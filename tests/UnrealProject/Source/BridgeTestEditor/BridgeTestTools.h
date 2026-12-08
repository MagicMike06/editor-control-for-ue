#pragma once

#include "Kismet/BlueprintFunctionLibrary.h"
#include "BridgeTestTools.generated.h"

// Example project tools: static, parameterless UFUNCTIONs marked with EditorControlsAction show up in the Logi
// plugin's Project Tools folder and as their own actions in the Options+ side panel.
UCLASS()
class UBridgeTestTools : public UBlueprintFunctionLibrary
{
	GENERATED_BODY()

public:
	UFUNCTION(meta = (EditorControlsAction = "Say Hello", EditorControlsGroup = "Debug"))
	static void SayHello();

	UFUNCTION(meta = (EditorControlsAction = "Spawn Cube", EditorControlsGroup = "Level"))
	static void SpawnCube();

	UFUNCTION(meta = (EditorControlsAction = "Spawn Light", EditorControlsGroup = "Level"))
	static void SpawnLight();

	UFUNCTION(meta = (EditorControlsAction = "Spawn Cine Camera", EditorControlsGroup = "Level"))
	static void SpawnCineCamera();

	// Opens a new, unsaved Level Sequence in Sequencer (for the Sequencer keys).
	UFUNCTION(meta = (EditorControlsAction = "Open Test Sequence", EditorControlsGroup = "Debug"))
	static void OpenTestSequence();

	// Switches the level editor to Landscape mode (for the brush dials).
	UFUNCTION(meta = (EditorControlsAction = "Landscape Mode", EditorControlsGroup = "Debug"))
	static void LandscapeMode();
};
