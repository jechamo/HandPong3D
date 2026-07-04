// Copyright Epic Games, Inc. All Rights Reserved.

using UnrealBuildTool;

public class HandPong3D : ModuleRules
{
	public HandPong3D(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;

		PublicDependencyModuleNames.AddRange(new string[] {
			"Core",
			"CoreUObject",
			"Engine",
			"InputCore",
			"EnhancedInput",
			"AIModule",
			"StateTreeModule",
			"GameplayStateTreeModule",
			"UMG",
			"Slate"
		});

		PrivateDependencyModuleNames.AddRange(new string[] { });

		PublicIncludePaths.AddRange(new string[] {
			"HandPong3D",
			"HandPong3D/Variant_Platforming",
			"HandPong3D/Variant_Platforming/Animation",
			"HandPong3D/Variant_Combat",
			"HandPong3D/Variant_Combat/AI",
			"HandPong3D/Variant_Combat/Animation",
			"HandPong3D/Variant_Combat/Gameplay",
			"HandPong3D/Variant_Combat/Interfaces",
			"HandPong3D/Variant_Combat/UI",
			"HandPong3D/Variant_SideScrolling",
			"HandPong3D/Variant_SideScrolling/AI",
			"HandPong3D/Variant_SideScrolling/Gameplay",
			"HandPong3D/Variant_SideScrolling/Interfaces",
			"HandPong3D/Variant_SideScrolling/UI"
		});

		// Uncomment if you are using Slate UI
		// PrivateDependencyModuleNames.AddRange(new string[] { "Slate", "SlateCore" });

		// Uncomment if you are using online features
		// PrivateDependencyModuleNames.Add("OnlineSubsystem");

		// To include OnlineSubsystemSteam, add it to the plugins section in your uproject file with the Enabled attribute set to true
	}
}
