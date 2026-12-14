// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using LaunchPadBooster;
using LaunchPadBooster.Networking;
using MoreLargeConsoles.Config;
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
	public static readonly string PluginBuildTime =
		ThingLifetime.ParseBuildTime(ThisAssembly.ModInfo.BuiltTime)
			.ToLocalTime()
			.ToString("o", CultureInfo.InvariantCulture);

	internal static ManualLogSource Log { get; private set; }
	internal static Mod BoosterMod { get; private set; }
	internal static Harmony HarmonyInstance { get; private set; }
	internal static ModLifecycle Lifecycle { get; } = new();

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

			Lifecycle.Clear();
			Lifecycle.OnPrefabsLoaded(ConsolePrefabBuilder.RegisterAll);
			Lifecycle.OnClearPrefabs(ConsolePrefabBuilder.Reset);
			Lifecycle.OnShutdown(ConsolePrefabBuilder.Reset);
			Lifecycle.OnShutdown(PrefabLocalization.Reset);
			Lifecycle.OnShutdown(ConsoleAssetBundle.Shutdown);

			HarmonyInstance = new Harmony(PluginGuid);
			HarmonyInstance.PatchAll();
			Lifecycle.Patch(HarmonyInstance, ex => Log?.LogError($"Error during lifecycle callback: {ex}"));

			ConsolePrefabBuilder.RegisterAll();
		} catch (Exception ex) {
			Log.LogError($"Error during Awake: {ex}");
		}
	}

	private void OnDestroy() {
		Log.LogInfo($"OnDestroy (Version: {PluginVersionGit})");
		Lifecycle.RunShutdown(ex => Log?.LogError($"Error during shutdown: {ex}"));
		Lifecycle.Clear();
		HarmonyInstance?.UnpatchSelf();
		HarmonyInstance = null;
	}
}
