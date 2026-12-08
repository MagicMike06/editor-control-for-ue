# Project tools on your keys

With the Editor Controls Bridge plugin in a project, the project's own tools become keys: in the **Project Tools**
folder and, one by one, as actions in the Options+ side panel (*Project Tools › group*), ready to drag onto a key.

Five kinds of tools are listed:

| Kind | How to make one | Where it shows |
|---|---|---|
| C++ function | A static, parameterless `UFUNCTION` with `EditorControlsAction` metadata | Its `EditorControlsGroup`, or the top level |
| Editor Utility Blueprint | An *Editor Utility Blueprint* with a `Run` function, under `/Game` | *Editor Utilities* |
| Editor Utility Widget | An *Editor Utility Widget*, under `/Game` (a press opens it as a tab) | *Editor Widgets* |
| Python script | A `.py` file under `Content/Python` with an `# EditorControlsAction:` comment | Its `# EditorControlsGroup:`, or *Python* |
| Console command or variable | An entry in *Project Settings › Plugins › Editor Controls* | Its group (*Stats*, *Rendering*... by default) |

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

## Python scripts

Needs the *Python Editor Script Plugin* in the project. A script becomes a tool when one of its first 30 lines is an
`EditorControlsAction` comment:

```python
# EditorControlsAction: Align To Grid
# EditorControlsGroup: Level Design
import unreal

for actor in unreal.get_editor_subsystem(unreal.EditorActorSubsystem).get_selected_level_actors():
    ...
```

Scripts without the comment (modules, `init_unreal.py`) are not listed. A press runs the file with `py`, in a
transaction named after it. New scripts appear the next time the Project Tools folder opens.

## Console commands and variables

*Project Settings › Plugins › Editor Controls* holds two lists, saved in `Config/DefaultEditor.ini` for the whole team:

- **Console Commands**: a label, a group and a command (`stat unit`, `show collision`, `r.ScreenPercentage 50`). A
  press runs it, in the play world while playing.
- **Console Toggles**: a label, a group, a console variable and its On and Off values. A press switches between them;
  the key lights up while the variable has the On value.

The defaults are examples: *Stat FPS*, *Stat Unit*, *Stat GPU*, and toggles for Nanite and Virtual Shadow Maps.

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
by id (`fn:<class path>:<function>`, the asset path, `py:<script path>`, `cmd:<command>` or `cvar:<variable>`): renaming
the function, class, asset, script, command or variable disconnects the key.
