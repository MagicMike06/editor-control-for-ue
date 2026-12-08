using UnrealBuildTool;

public class EditorControlsBridge : ModuleRules
{
	public EditorControlsBridge(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;

		PrivateDependencyModuleNames.AddRange(new string[]
		{
			"Core",
			"CoreUObject",
			"Engine",
			"ApplicationCore",
			"InputCore",
			"Slate",
			"SlateCore",
			"Sockets",
			"Networking",
			"Json",
			"AssetRegistry",
			"UnrealEd",
			"EditorFramework",
			"LevelEditor",
			"MainFrame",
			"RenderCore",
			"Projects",
			"Blutility",
			"UMG",
			"UMGEditor",
			"TraceLog",
			"DeveloperSettings",
			"Sequencer",
			"MovieScene",
			"CinematicCamera",
			"InteractiveToolsFramework",
			"LandscapeEditor",
		});

		if (Target.Platform == UnrealTargetPlatform.Win64)
		{
			PrivateDependencyModuleNames.Add("LiveCoding");
			PrivateDefinitions.Add("WITH_EDITOR_CONTROLS_LIVE_CODING=1");
		}
		else
		{
			PrivateDefinitions.Add("WITH_EDITOR_CONTROLS_LIVE_CODING=0");
		}
	}
}
