using UnrealBuildTool;

public class BridgeTestEditor : ModuleRules
{
	public BridgeTestEditor(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;
		PrivateDependencyModuleNames.AddRange(new string[] { "Core", "CoreUObject", "Engine", "UnrealEd", "EditorFramework", "CinematicCamera", "LevelSequence", "MovieScene" });
	}
}
