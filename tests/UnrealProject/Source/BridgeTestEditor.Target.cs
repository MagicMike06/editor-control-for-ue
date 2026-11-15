using UnrealBuildTool;

public class BridgeTestEditorTarget : TargetRules
{
	public BridgeTestEditorTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Editor;
		DefaultBuildSettings = BuildSettingsVersion.Latest;
		IncludeOrderVersion = EngineIncludeOrderVersion.Latest;
		ExtraModuleNames.Add("BridgeTestEditor");
	}
}
