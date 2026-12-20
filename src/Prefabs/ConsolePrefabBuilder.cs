// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts.Objects;
using MoreLargeConsoles.Compat;
using MoreLargeConsoles.Consoles;
using Stationeers.ModKit;
using Stationeers.PrefabKit;
using UnityEngine;
using ConsoleStructure = Assets.Scripts.Objects.Electrical.Console;

namespace MoreLargeConsoles.Prefabs;

/// <summary>
/// Clones vanilla <c>StructureConsole</c> to register 1x2 (wide) and 2x1 (tall) Console variants
/// and appends them to <c>ItemKitConsole</c>.
/// </summary>
public static class ConsolePrefabBuilder {
	/// <summary>Vanilla Console kit prefab name.</summary>
	public const string KitConsoleName = "ItemKitConsole";

	/// <summary>Vanilla 1x1 Console structure prefab name.</summary>
	public const string BaseConsoleName = "StructureConsole";

	/// <summary>Registered prefab name for the 1x2 wide Console.</summary>
	public const string Console1x2Name = "StructureConsole1x2";

	/// <summary>Registered prefab name for the 2x1 tall Console.</summary>
	public const string Console2x1Name = "StructureConsole2x1";

	private static bool _registered;
	private static ConsoleStructure _console1x2;
	private static ConsoleStructure _console2x1;

	/// <summary>
	/// Registers the 1x2 and 2x1 Console variants if vanilla prefabs are loaded. Safe to invoke multiple times;
	/// subsequent calls also retry the optional Large Consoles kit merge if <c>ItemKitLargeConsole</c> loaded later.
	/// </summary>
	public static void RegisterAll() {
		if (_registered) {
			if (!LargeConsoleCompat.LargeKitMerged) {
				MultiConstructor kit = Prefab.Find<MultiConstructor>(KitConsoleName);
				if (kit != null) {
					LargeConsoleCompat.ApplyKitMerge(kit, _console1x2, _console2x1, isDeferredRetry: true);
				}
			}
			return;
		}

		MultiConstructor consoleKit = Prefab.Find<MultiConstructor>(KitConsoleName);
		ConsoleStructure baseConsole = Prefab.Find<ConsoleStructure>(BaseConsoleName);
		if (consoleKit == null || baseConsole == null || Prefab.PrefabsGameObject == null) {
			return;
		}

		if (!ConsoleAssets.HasModels()) {
			MoreLargeConsolesPlugin.Log?.LogError("Embedded console .glb models not found; skipping Console variants.");
			return;
		}

		_registered = true;

		try {
			Mesh body1x2 = ConsoleAssets.LoadMesh("Console1x2");
			Mesh glass1x2 = ConsoleAssets.LoadMesh("Glass1x2");
			Mesh body2x1 = ConsoleAssets.LoadMesh("Console2x1");
			Mesh glass2x1 = ConsoleAssets.LoadMesh("Glass2x1");

			_console1x2 = BuildVariant(baseConsole, Console1x2Name, "Console 1x2", body1x2, glass1x2);
			_console2x1 = BuildVariant(baseConsole, Console2x1Name, "Console 2x1", body2x1, glass2x1);

			LargeConsoleCompat.ApplyKitMerge(consoleKit, _console1x2, _console2x1);
		} catch (Exception ex) {
			MoreLargeConsolesPlugin.Log?.LogError($"Failed while registering More Large Consoles prefabs: {ex}");
		}
	}

	/// <summary>
	/// Resets registration state and PrefabKit caches on <see cref="Prefab.Clear"/>.
	/// </summary>
	internal static void Reset() {
		_registered = false;
		_console1x2 = null;
		_console2x1 = null;
		LargeConsoleCompat.Reset();
		PrefabCloneHelper.Reset();
	}

	/// <summary>
	/// Clones <paramref name="source"/>, swaps in the variant's body and glass meshes, fits colliders
	/// and screen layout to the new bezel dimensions, and registers the resulting structure prefab.
	/// </summary>
	private static ConsoleStructure BuildVariant(
		ConsoleStructure source,
		string prefabName,
		string displayName,
		Mesh bodyMesh,
		Mesh glassMesh
	) {
		if (bodyMesh == null || glassMesh == null) {
			MoreLargeConsolesPlugin.Log?.LogError($"Missing body or glass mesh in bundle for {prefabName}.");
			return null;
		}

		ConsoleStructure existing = Prefab.Find<ConsoleStructure>(prefabName);
		if (existing != null) {
			return existing;
		}

		ConsoleStructure console = PrefabCloneHelper.CloneDormant(
			source,
			prefabName,
			clone => {
				clone.CustomName = displayName;
				ComponentLookup.GetOrAdd<BadSignalOverlay>(clone);
			}
		);
		if (console == null) {
			return null;
		}

		PrefabLocalization.RegisterThing(console.PrefabHash, displayName);
		ConsoleVariantLayout.Apply(console, bodyMesh, glassMesh);

		// Rebind OpenEnds explicitly to the cloned console and its power/data trigger so cables always connect.
		if (!PrefabRegistryHelper.RebindOpenEnd(console, source, "SphereColliderPowerDataConnectionTrigger")) {
			MoreLargeConsolesPlugin.Log?.LogWarning($"{console.PrefabName}: missing SphereColliderPowerDataConnectionTrigger child.");
		}

		AssignThumbnail(console, source);

		PrefabRegistryHelper.RegisterStructurePrefab(console);
		return console;
	}

	/// <summary>Renders an inventory thumbnail for <paramref name="console"/>, falling back to <paramref name="source"/>'s icon.</summary>
	private static void AssignThumbnail(ConsoleStructure console, ConsoleStructure source) {
		PrefabThumbnailRenderer.AssignRenderedThumbnail(
			console,
			padRatio: 0.08f,
			renderSize: 256,
			softShadows: false,
			ambientLight: new Color(0.24f, 0.25f, 0.28f),
			fallbackSource: source
		);
	}
}
