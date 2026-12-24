// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts;
using Assets.Scripts.UI.ImGuiUi;
using Assets.Scripts.Util;
using HarmonyLib;
using MoreLargeConsoles.Compat;
using Stationeers.PrefabKit;

namespace MoreLargeConsoles.Patches;

/// <summary>
/// Hooks fabricator recipe generation and the Creative Spawn Menu so retired merged
/// <c>ItemKitLargeConsole</c> kits stay hidden regardless of mod load order.
/// </summary>
[HarmonyPatch]
internal static class KitRetirementPatches {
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
