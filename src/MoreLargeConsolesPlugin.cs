// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts.Networking;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using LaunchPadBooster;
using LaunchPadBooster.Networking;
using MoreLargeConsoles.Core;
using MoreLargeConsoles.Prefabs;
using Stationeers.ModKit;
using Stationeers.PrefabKit;
using StationeersMods.Interface;

namespace MoreLargeConsoles;

/// <summary>
/// BepInEx / StationeersLaunchPad entry point for More Large Consoles.
/// </summary>
[StationeersMod(PluginGuid, PluginName, PluginVersion)]
[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class MoreLargeConsolesPlugin : BaseUnityPlugin {
	/// <summary>Unique BepInEx / LaunchPad plugin GUID.</summary>
	public const string PluginGuid = ThisAssembly.ModInfo.AssemblyGuid;

	/// <summary>Human-readable mod name.</summary>
	public const string PluginName = ThisAssembly.ModInfo.AssemblyName;

	/// <summary>Semantic version string stamped from git tags.</summary>
	public const string PluginVersion = ThisAssembly.ModInfo.Version;

	/// <summary>Full git-describe version string including commit hash and dirty state.</summary>
	public const string PluginVersionGit = ThisAssembly.ModInfo.VersionGit;

	/// <summary>ISO-8601 local build timestamp.</summary>
	public static readonly string PluginBuildTime = ThingLifetime.FormatLocalBuildTime(ThisAssembly.ModInfo.BuiltTime);

	/// <summary>BepInEx log source bound during <see cref="Awake"/>.</summary>
	internal static ManualLogSource Log { get; private set; }

	/// <summary>LaunchPadBooster mod handle declaring multiplayer requirements.</summary>
	internal static Mod BoosterMod { get; private set; }

	/// <summary>Harmony instance owning this mod's patches.</summary>
	internal static Harmony HarmonyInstance { get; private set; }

	/// <summary>Registry of world, prefab, and shutdown teardown callbacks.</summary>
	internal static ModLifecycle Lifecycle { get; } = new();

	/// <summary>
	/// Initialises configuration, LaunchPadBooster multiplayer requirements, lifecycle hooks, and Harmony patches.
	/// </summary>
	private void Awake() {
		Log = Logger;

		try {
			Log.LogInfo(
				$"Awake (Guid: {PluginGuid}, Version: {PluginVersionGit}, BuildTime: {PluginBuildTime})"
			);

			MoreLargeConsolesConfig.Bind(Config);

			BoosterMod = new Mod(PluginGuid, PluginVersion);
			BoosterMod.Networking.Required = true;
			BoosterMod.Networking.VersionValidator = VersionValidators.SameMinor(BoosterMod);
			BoosterMod.Networking.JoinValidator = new MoreLargeConsolesJoinValidator();

			Lifecycle.Clear();
			Lifecycle.OnPrefabsLoaded(ConsolePrefabBuilder.RegisterAll);
			Lifecycle.OnAfterLoadDataFiles(ConsolePrefabBuilder.RegisterAll);
			Lifecycle.OnBeforePopulateInputPrefabs(ConsolePrefabBuilder.RegisterAll);
			Lifecycle.OnBeforeStationpediaInitialize(ConsolePrefabBuilder.RegisterAll);
			Lifecycle.OnGenerateRecipeList(Patches.KitRetirementPatches.HandleGenerateRecipeList);
			Lifecycle.OnClearPrefabs(ConsolePrefabBuilder.Reset);
			Lifecycle.OnShutdown(ConsolePrefabBuilder.Reset);
			Lifecycle.OnShutdown(PrefabLocalization.Reset);
			Lifecycle.OnShutdown(ConsoleAssets.Shutdown);

			HarmonyInstance = new Harmony(PluginGuid);
			HarmonyInstance.PatchAll();
			Lifecycle.Patch(HarmonyInstance, ex => Log?.LogError($"Error during lifecycle callback: {ex}"));
		} catch (Exception ex) {
			Log.LogError($"Error during Awake: {ex}");
		}
	}

	/// <summary>
	/// Runs shutdown cleanup and removes all Harmony patches when the plugin unloads.
	/// </summary>
	private void OnDestroy() {
		Logger?.LogInfo($"OnDestroy (Version: {PluginVersionGit})");
		Lifecycle.RunShutdown(ex => Logger?.LogError($"Error during shutdown: {ex}"));
		Lifecycle.Clear();
		HarmonyInstance?.UnpatchSelf();
		HarmonyInstance = null;
	}
}

/// <summary>Validates restart-required <see cref="MoreLargeConsolesConfig.KitMergeMode"/> parity on multiplayer join.</summary>
internal sealed class MoreLargeConsolesJoinValidator : IJoinValidator {
	/// <inheritdoc />
	public void SerializeJoinValidate(RocketBinaryWriter writer) =>
		writer.WriteInt32((int)MoreLargeConsolesConfig.KitMergeMode);

	/// <inheritdoc />
	public bool ProcessJoinValidate(RocketBinaryReader reader, out string error) {
		LargeConsoleKitMergeMode clientMode = (LargeConsoleKitMergeMode)reader.ReadInt32();
		LargeConsoleKitMergeMode hostMode = MoreLargeConsolesConfig.KitMergeMode;
		if (clientMode != hostMode) {
			error = $"More Large Consoles config mismatch: LargeConsoleKitMergeMode (host: {hostMode}, yours: {clientMode}). Update your config and restart to match the server.";
			return false;
		}
		error = null;
		return true;
	}
}
