// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts;
using Assets.Scripts.UI;
using Assets.Scripts.UI.ImGuiUi;
using Assets.Scripts.Util;
using HarmonyLib;
using MoreLargeConsoles.Compat;
using MoreLargeConsoles.Prefabs;

namespace MoreLargeConsoles.Patches;

/// <summary>
/// Hooks fabricator UI, recipe generation, Creative Spawn Menu, and Stationpedia initialisation so Console
/// variants are always registered in time and retired merged kits stay hidden regardless of load order.
/// </summary>
[HarmonyPatch]
internal static class PrefabPatches {
	[HarmonyPrefix]
	[HarmonyPatch(typeof(InputPrefabs), nameof(InputPrefabs.PopulateList))]
	private static void InputPrefabsPopulatePrefix() => ConsolePrefabBuilder.RegisterAll();

	[HarmonyPrefix]
	[HarmonyPatch(typeof(Stationpedia), nameof(Stationpedia.Initialize))]
	private static void StationpediaInitializePrefix() => ConsolePrefabBuilder.RegisterAll();

	[HarmonyPrefix]
	[HarmonyPatch(typeof(DynamicThingRecipeComparable), nameof(DynamicThingRecipeComparable.GenerateRecipieList))]
	private static void GenerateRecipieListPrefix(DynamicThingRecipeComparable __instance) {
		LargeConsoleCompat.StripRecipeFromComparable(__instance);
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(ImguiCreativeSpawnMenu), nameof(ImguiCreativeSpawnMenu.AddDynamicItem))]
	private static bool AddDynamicItemPrefix(ICreativeSpawnable spawnable) {
		if (LargeConsoleCompat.ShouldSuppressLargeKit
			&& spawnable != null
			&& string.Equals(spawnable.SpawnableName, LargeConsoleCompat.KitLargeConsoleName, StringComparison.Ordinal)) {
			return false;
		}
		return true;
	}
}
