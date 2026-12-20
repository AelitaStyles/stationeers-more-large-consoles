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
		if (consoleKit == null) {
			return;
		}

		MultiConstructor largeKit = Prefab.Find<MultiConstructor>(KitLargeConsoleName);
		if (largeKit == null) {
			if (!isDeferredRetry) {
				PrefabRegistryHelper.AttachConstructable(consoleKit, console1x2);
				PrefabRegistryHelper.AttachConstructable(consoleKit, console2x1);
				PrefabKitRetirer.RebindConstructorLookup(console1x2, addKit: consoleKit);
				PrefabKitRetirer.RebindConstructorLookup(console2x1, addKit: consoleKit);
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
			PrefabKitRetirer.RebindConstructorLookup(console1x2, addKit: largeKit, removeKit: consoleKit);
			PrefabKitRetirer.RebindConstructorLookup(console2x1, addKit: largeKit, removeKit: consoleKit);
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
		PrefabKitRetirer.RebindConstructorLookup(console1x2, addKit: consoleKit);
		PrefabKitRetirer.RebindConstructorLookup(console2x1, addKit: consoleKit);

		int mergedCount = PrefabRegistryHelper.MergeConstructables(largeKit, consoleKit);
		PrefabKitRetirer.RetireKit(largeKit, consoleKit, ElectronicsPrinter.RecipeComparable);

		MoreLargeConsolesPlugin.Log?.LogInfo(
			$"Large Consoles detected: registered Console 1x2, Console 2x1, and {mergedCount} Large Console variant(s) on ItemKitConsole; retired ItemKitLargeConsole."
		);
	}
}
