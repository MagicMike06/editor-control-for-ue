#pragma once

#include "CoreMinimal.h"
#include "Engine/DeveloperSettings.h"
#include "EditorControlsBridgeSettings.generated.h"

// A console command on a key, e.g. "stat unit".
USTRUCT()
struct FEditorControlsConsoleCommand
{
	GENERATED_BODY()

	// Name on the key.
	UPROPERTY(EditAnywhere, Category = "Console")
	FString Label;

	// Subfolder in the Project Tools folder and group in the Options+ side panel.
	UPROPERTY(EditAnywhere, Category = "Console")
	FString Group = TEXT("Console");

	UPROPERTY(EditAnywhere, Category = "Console")
	FString Command;
};

// A console variable switched between two values by a key; the key lights up while the variable has the On value.
USTRUCT()
struct FEditorControlsConsoleToggle
{
	GENERATED_BODY()

	UPROPERTY(EditAnywhere, Category = "Console")
	FString Label;

	UPROPERTY(EditAnywhere, Category = "Console")
	FString Group = TEXT("Console");

	UPROPERTY(EditAnywhere, Category = "Console")
	FString Variable;

	UPROPERTY(EditAnywhere, Category = "Console")
	FString OnValue = TEXT("1");

	UPROPERTY(EditAnywhere, Category = "Console")
	FString OffValue = TEXT("0");
};

// Project Settings › Plugins › Editor Controls: console commands and variables offered as Project Tools. Saved in
// Config/DefaultEditor.ini, so the whole team gets them.
UCLASS(config = Editor, defaultconfig, meta = (DisplayName = "Editor Controls"))
class UEditorControlsBridgeSettings : public UDeveloperSettings
{
	GENERATED_BODY()

public:
	UEditorControlsBridgeSettings();

	virtual FName GetCategoryName() const override { return TEXT("Plugins"); }

	// Run on a key press, in the play world while playing.
	UPROPERTY(config, EditAnywhere, Category = "Project Tools")
	TArray<FEditorControlsConsoleCommand> ConsoleCommands;

	// Switched on and off by a key press.
	UPROPERTY(config, EditAnywhere, Category = "Project Tools")
	TArray<FEditorControlsConsoleToggle> ConsoleToggles;
};
