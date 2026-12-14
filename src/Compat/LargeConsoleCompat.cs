// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts;
using Assets.Scripts.Inventory;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.UI;
using Assets.Scripts.UI.ImGuiUi;
using Assets.Scripts.Util;
using MoreLargeConsoles.Config;
using Stationeers.PrefabKit;
using UnityEngine;
using ConsoleStructure = Assets.Scripts.Objects.Electrical.Console;
using Object = UnityEngine.Object;

namespace MoreLargeConsoles.Compat;

/// <summary>
/// Soft-compatibility bridge for the optional Large Consoles workshop mod (<c>ItemKitLargeConsole</c>).
/// Uses prefab lookup only (zero compile-time references or hard dependencies).
/// </summary>
internal static class LargeConsoleCompat {
	/// <summary>Prefab name of the optional Large Consoles workshop mod's construction kit.</summary>
	public const string KitLargeConsoleName = "ItemKitLargeConsole";

	private const string NotSpawnableTag = "NotSpawnable";

	private static bool _largeKitMerged;

	/// <summary>
	/// Whether <c>ItemKitLargeConsole</c> has already been detected and merged in the current prefab session.
	/// </summary>
	public static bool LargeKitMerged => _largeKitMerged;

	/// <summary>
	/// <c>true</c> when the active config merges Large Consoles into vanilla <c>ItemKitConsole</c>
	/// and suppresses <c>ItemKitLargeConsole</c> from spawn, craft, and Stationpedia menus.
	/// </summary>
	public static bool ShouldSuppressLargeKit =>
		MoreLargeConsolesConfig.KitMergeMode == LargeConsoleKitMergeMode.MergeIntoConsoleKit;

	/// <summary>
	/// Resets session merge state on <see cref="Prefab.Clear"/>.
	/// </summary>
	public static void Reset() {
		_largeKitMerged = false;
	}

	/// <summary>
	/// Attaches <paramref name="console1x2"/> and <paramref name="console2x1"/> to the appropriate kit
	/// according to <see cref="MoreLargeConsolesConfig.KitMergeMode"/>, merging Large Consoles' variants
	/// when <c>ItemKitLargeConsole</c> is present. Safe to re-invoke if <c>ItemKitLargeConsole</c> is
	/// registered later in the load order.
	/// </summary>
	public static void ApplyKitMerge(
		MultiConstructor consoleKit,
		ConsoleStructure console1x2,
		ConsoleStructure console2x1,
		bool isDeferredRetry = false
	) {
		if (consoleKit == null) {
			return;
		}

		MultiConstructor largeKit = Prefab.Find<MultiConstructor>(KitLargeConsoleName);
		if (largeKit == null) {
			if (!isDeferredRetry) {
				PrefabRegistryHelper.AttachConstructable(consoleKit, console1x2);
				PrefabRegistryHelper.AttachConstructable(consoleKit, console2x1);
				RebindConstructorLookup(console1x2, addKit: consoleKit);
				RebindConstructorLookup(console2x1, addKit: consoleKit);
				MoreLargeConsolesPlugin.Log?.LogInfo("Registered Console 1x2 and Console 2x1 variants on ItemKitConsole.");
			}
			return;
		}

		if (_largeKitMerged) {
			return;
		}
		_largeKitMerged = true;

		if (MoreLargeConsolesConfig.KitMergeMode == LargeConsoleKitMergeMode.MergeIntoLargeConsoleKit) {
			PrefabRegistryHelper.DetachConstructable(consoleKit, console1x2);
			PrefabRegistryHelper.DetachConstructable(consoleKit, console2x1);
			PrefabRegistryHelper.AttachConstructable(largeKit, console1x2);
			PrefabRegistryHelper.AttachConstructable(largeKit, console2x1);
			RebindConstructorLookup(console1x2, addKit: largeKit, removeKit: consoleKit);
			RebindConstructorLookup(console2x1, addKit: largeKit, removeKit: consoleKit);
			MoreLargeConsolesPlugin.Log?.LogInfo(
				"Large Consoles detected: registered Console 1x2 and Console 2x1 on ItemKitLargeConsole."
			);
			return;
		}

		// Default: merge both More Large Consoles (1x2, 2x1) and Large Consoles (2x2, 3x3) into vanilla ItemKitConsole,
		// and retire ItemKitLargeConsole from spawn, fabricator, and Stationpedia menus while keeping the prefab
		// registered so existing saves containing it still load cleanly.
		PrefabRegistryHelper.AttachConstructable(consoleKit, console1x2);
		PrefabRegistryHelper.AttachConstructable(consoleKit, console2x1);
		RebindConstructorLookup(console1x2, addKit: consoleKit);
		RebindConstructorLookup(console2x1, addKit: consoleKit);

		int mergedCount = PrefabRegistryHelper.MergeConstructables(largeKit, consoleKit);
		RetireMergedKit(largeKit, consoleKit);

		MoreLargeConsolesPlugin.Log?.LogInfo(
			$"Large Consoles detected: registered Console 1x2, Console 2x1, and {mergedCount} Large Console variant(s) on ItemKitConsole; retired ItemKitLargeConsole."
		);
	}

	/// <summary>
	/// Strips <c>ItemKitLargeConsole</c> from <paramref name="comparable"/>'s recipe dictionaries.
	/// Returns <c>true</c> if any entry was removed.
	/// </summary>
	public static bool StripRecipeFromComparable(DynamicThingRecipeComparable comparable) {
		if (comparable == null || !ShouldSuppressLargeKit) {
			return false;
		}

		bool removed = RemoveKitFromRecipeDict(comparable.AllRecipes);
		removed |= RemoveKitFromRecipeDict(comparable._initialAllRecipes);
		return removed;
	}

	/// <summary>
	/// Hides <paramref name="largeKit"/> from the Creative Spawn Menu, fabricators, and Stationpedia,
	/// and rebinds Stationpedia constructor lookups for its variants to <paramref name="consoleKit"/>.
	/// Leaves the prefab registered in <see cref="Prefab"/> so existing saves remain loadable.
	/// </summary>
	private static void RetireMergedKit(MultiConstructor largeKit, MultiConstructor consoleKit) {
		if (largeKit == null) {
			return;
		}

		int largeKitHash = largeKit.PrefabHash;
		string largeKitName = largeKit.PrefabName;

		// Tag both the instantiated prefab and the SourcePrefabs entry so later InventoryManager / InputPrefabs
		// passes skip it automatically.
		largeKit.tag = NotSpawnableTag;
		largeKit.HideInStationpedia = true;

		if (WorldManager.Instance?.SourcePrefabs != null) {
			foreach (Thing source in WorldManager.Instance.SourcePrefabs) {
				if (source != null && source.PrefabHash == largeKitHash) {
					source.tag = NotSpawnableTag;
					source.HideInStationpedia = true;
				}
			}
		}

		// Remove from Creative Spawn Menu if InventoryManager already populated it.
		ImguiCreativeSpawnMenu.Spawnable?.RemoveAll(item => IsLargeConsoleKit(item, largeKitHash, largeKitName));
		ImguiCreativeSpawnMenu.Focused?.RemoveAll(item => IsLargeConsoleKit(item, largeKitHash, largeKitName));
		InventoryManager.DynamicThingPrefabs?.RemoveAll(
			name => string.Equals(name, largeKitName, StringComparison.Ordinal)
				|| string.Equals(name, largeKit.name, StringComparison.Ordinal)
		);

		// Remove from DynamicThing list and any already-built InputPrefabs fabricator UI entries.
		DynamicThing.DynamicThingPrefabs?.RemoveAll(dt => dt != null && dt.PrefabHash == largeKitHash);
		if (InputPrefabs.PrefabReferences != null
			&& InputPrefabs.PrefabReferences.TryGetValue(largeKitHash, out PrefabReference prefabRef)) {
			InputPrefabs.PrefabReferences.Remove(largeKitHash);
			InputPrefabs.ActivePrefabReferences?.Remove(largeKitHash);
			if (prefabRef != null && prefabRef.gameObject != null) {
				Object.Destroy(prefabRef.gameObject);
			}
		}

		// Strip fabricator recipe if ElectronicsPrinter already loaded XML recipes before this merge.
		if (ElectronicsPrinter.RecipeComparable != null
			&& StripRecipeFromComparable(ElectronicsPrinter.RecipeComparable)) {
			ElectronicsPrinter.RecipeComparable.GenerateRecipieList();
		}

		// Rebind Stationpedia's "Constructed By" lookup for merged variants from largeKit to consoleKit.
		if (largeKit.Constructables != null) {
			foreach (Structure variant in largeKit.Constructables) {
				RebindConstructorLookup(variant, addKit: consoleKit, removeKit: largeKit);
			}
		}
	}

	private static bool IsLargeConsoleKit(ICreativeSpawnable item, int targetHash, string targetName) {
		if (item == null) {
			return false;
		}
		if (item is Thing thing && thing.PrefabHash == targetHash) {
			return true;
		}
		return string.Equals(item.SpawnableName, targetName, StringComparison.Ordinal);
	}

	private static bool RemoveKitFromRecipeDict(Dictionary<DynamicThing, Reagents.Recipe> dict) {
		if (dict == null || dict.Count == 0) {
			return false;
		}

		List<DynamicThing> toRemove = null;
		foreach (DynamicThing key in dict.Keys) {
			if (key != null && string.Equals(key.PrefabName, KitLargeConsoleName, StringComparison.Ordinal)) {
				toRemove ??= new List<DynamicThing>(1);
				toRemove.Add(key);
			}
		}

		if (toRemove == null) {
			return false;
		}

		for (int i = 0; i < toRemove.Count; i++) {
			dict.Remove(toRemove[i]);
		}
		return true;
	}

	private static void RebindConstructorLookup(
		Structure variant,
		MultiConstructor addKit,
		MultiConstructor removeKit = null
	) {
		if (variant == null || ElectronicReader._constructKitLookup == null) {
			return;
		}

		if (!ElectronicReader._constructKitLookup.TryGetValue(variant.PrefabHash, out List<IConstructionKit> kits)
			|| kits == null) {
			if (addKit == null) {
				return;
			}
			kits = new List<IConstructionKit>(1);
			ElectronicReader._constructKitLookup[variant.PrefabHash] = kits;
		}

		if (removeKit != null) {
			kits.Remove(removeKit);
		}
		if (addKit != null && !kits.Contains(addKit)) {
			kits.Add(addKit);
		}
	}
}
