# Project tools on your keys

With the Editor Controls Bridge plugin in a project, the project's own tools become keys: in the **Project Tools**
folder and, one by one, as actions in the Options+ side panel (*Project Tools › group*), ready to drag onto a key.

Three kinds of tools are listed:

| Kind | How to make one | Where it shows |
|---|---|---|
| C++ function | A static, parameterless `UFUNCTION` with `EditorControlsAction` metadata | Its `EditorControlsGroup`, or the top level |
| Editor Utility Blueprint | An *Editor Utility Blueprint* with a `Run` function, under `/Game` | *Editor Utilities* |
| Editor Utility Widget | An *Editor Utility Widget*, under `/Game` (a press opens it as a tab) | *Editor Widgets* |

## C++ functions

Put them in an editor module of the project (a module with `"Type": "Editor"` in the `.uproject`), in any `UCLASS` —
a `UBlueprintFunctionLibrary` is the usual place:

```cpp
#pragma once

#include "Kismet/BlueprintFunctionLibrary.h"
#include "LevelTools.generated.h"

UCLASS()
class ULevelTools : public UBlueprintFunctionLibrary
{
	GENERATED_BODY()

public:
	// Label on the key, and the subfolder / side-panel group it goes in.
	UFUNCTION(meta = (EditorControlsAction = "Snap To Ground", EditorControlsGroup = "Level Design"))
	static void SnapSelectionToGround();
};
```

- The function must be `static` and take no parameters; anything else is skipped. It runs on the editor's game thread.
- The bridge wraps each press in a transaction named after the label, so changes made with `Modify()` undo in one
  Ctrl+Z.
- The metadata is editor-only and costs nothing at runtime; no dependency on the bridge plugin is needed.
- New or changed functions appear after Live Coding or an editor restart.

A complete example is in [tests/UnrealProject](../tests/UnrealProject/Source/BridgeTestEditor/BridgeTestTools.h)
(*Say Hello*, *Spawn Cube*).

## Good keypad tools

- A short label: it has to fit on a key.
- Work from editor context (selection, the open level, the viewport), not parameters.
- Call `Modify()` on what you change, so the press undoes cleanly.
- Log what happened — or why nothing did; a key cannot be greyed out the way a menu entry can.
- No modal dialogs on the main path.

## Several projects

Options+ tells applications apart, not projects: every Unreal project shares the same keys. The **Project Tools
folder** always shows the tools of the project in front. A key holding a single tool stays on its key in every project;
it is dimmed in a project that does not have the tool, and pressing it there does nothing. A key remembers its tool
by id (`fn:<class path>:<function>` or the asset path): renaming the function, class or asset disconnects the key.
