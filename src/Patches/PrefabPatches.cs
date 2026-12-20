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
using Stationeers.PrefabKit;

namespace MoreLargeConsoles.Patches;

/// <summary>
/// Hooks fabricator UI, recipe generation, Creative Spawn Menu, and Stationpedia initialisation so Console
/// variants are always registered in time and retired merged kits stay hidden regardless of load order.
/// </summary>
[HarmonyPatch]
internal static class PrefabPatches {
	/// <summary>Strips the retired <c>ItemKitLargeConsole</c> recipe before a fabricator rebuilds its recipe list.</summary>
	[HarmonyPrefix]
	[HarmonyPatch(typeof(DynamicThingRecipeComparable), nameof(DynamicThingRecipeComparable.GenerateRecipieList))]
	private static void GenerateRecipieListPrefix(DynamicThingRecipeComparable __instance) {
		if (LargeConsoleCompat.ShouldSuppressLargeKit) {
			PrefabKitRetirer.StripRecipeFromComparable(__instance, LargeConsoleCompat.KitLargeConsoleName);
		}
	}

	/// <summary>Suppresses the retired <c>ItemKitLargeConsole</c> from the Creative Spawn Menu when merged.</summary>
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
