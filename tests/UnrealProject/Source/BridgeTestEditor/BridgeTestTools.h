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
};
