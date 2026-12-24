// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using MoreLargeConsoles.Config;
using Stationeers.PrefabKit;
using ConsoleStructure = Assets.Scripts.Objects.Electrical.Console;

namespace MoreLargeConsoles.Compat;

/// <summary>
/// Soft-compatibility bridge for the optional Large Consoles workshop mod (<c>ItemKitLargeConsole</c>).
/// Uses prefab lookup only (zero compile-time references or hard dependencies).
/// </summary>
internal static class LargeConsoleCompat {
	/// <summary>Prefab name of the optional Large Consoles workshop mod's construction kit.</summary>
	public const string KitLargeConsoleName = "ItemKitLargeConsole";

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
		if (consoleKit == null || (console1x2 == null && console2x1 == null)) {
			return;
		}

		MultiConstructor largeKit = Prefab.Find<MultiConstructor>(KitLargeConsoleName);
		if (largeKit == null) {
			if (!isDeferredRetry) {
				AttachVariants(consoleKit, console1x2, console2x1);
				MoreLargeConsolesPlugin.Log?.LogInfo("Registered Console 1x2 and Console 2x1 variants on ItemKitConsole.");
			}
			return;
		}

		if (_largeKitMerged) {
			return;
		}
		_largeKitMerged = true;

		MergeWithLargeKit(consoleKit, largeKit, console1x2, console2x1);
	}

	/// <summary>Merges variants with <paramref name="largeKit"/> according to <see cref="MoreLargeConsolesConfig.KitMergeMode"/>.</summary>
	private static void MergeWithLargeKit(
		MultiConstructor consoleKit,
		MultiConstructor largeKit,
		ConsoleStructure console1x2,
		ConsoleStructure console2x1
	) {
		if (MoreLargeConsolesConfig.KitMergeMode == LargeConsoleKitMergeMode.MergeIntoLargeConsoleKit) {
			PrefabRegistryHelper.DetachConstructable(consoleKit, console1x2);
			PrefabRegistryHelper.DetachConstructable(consoleKit, console2x1);
			AttachVariants(largeKit, console1x2, console2x1, removeKit: consoleKit);
			MoreLargeConsolesPlugin.Log?.LogInfo(
				"Large Consoles detected: registered Console 1x2 and Console 2x1 on ItemKitLargeConsole."
			);
			return;
		}

		// Default: merge both More Large Consoles (1x2, 2x1) and Large Consoles (2x2, 3x3) into vanilla ItemKitConsole,
		// and retire ItemKitLargeConsole from spawn, fabricator, and Stationpedia menus while keeping the prefab
		// registered so existing saves containing it still load cleanly.
		AttachVariants(consoleKit, console1x2, console2x1);

		int mergedCount = PrefabRegistryHelper.MergeConstructables(largeKit, consoleKit);
		PrefabKitRetirer.RetireKit(largeKit, consoleKit, ElectronicsPrinter.RecipeComparable, Autolathe.RecipeComparable);

		MoreLargeConsolesPlugin.Log?.LogInfo(
			$"Large Consoles detected: registered Console 1x2, Console 2x1, and {mergedCount} Large Console variant(s) on ItemKitConsole; retired ItemKitLargeConsole."
		);
	}

	/// <summary>Attaches both console variants to <paramref name="targetKit"/> and updates Stationpedia constructor lookups.</summary>
	private static void AttachVariants(
		MultiConstructor targetKit,
		ConsoleStructure console1x2,
		ConsoleStructure console2x1,
		MultiConstructor removeKit = null
	) {
		PrefabRegistryHelper.AttachConstructable(targetKit, console1x2);
		PrefabRegistryHelper.AttachConstructable(targetKit, console2x1);
		PrefabKitRetirer.RebindConstructorLookup(console1x2, addKit: targetKit, removeKit: removeKit);
		PrefabKitRetirer.RebindConstructorLookup(console2x1, addKit: targetKit, removeKit: removeKit);
	}
}
