// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.UI;
using HarmonyLib;
using MoreLargeConsoles.Prefabs;

namespace MoreLargeConsoles.Patches;

/// <summary>
/// Hooks fabricator UI and Stationpedia initialisation so Console variants are always registered in time.
/// </summary>
[HarmonyPatch]
internal static class PrefabPatches {
	[HarmonyPrefix]
	[HarmonyPatch(typeof(InputPrefabs), nameof(InputPrefabs.PopulateList))]
	private static void InputPrefabsPopulatePrefix() => ConsolePrefabBuilder.RegisterAll();

	[HarmonyPrefix]
	[HarmonyPatch(typeof(Stationpedia), nameof(Stationpedia.Initialize))]
	private static void StationpediaInitializePrefix() => ConsolePrefabBuilder.RegisterAll();
}
