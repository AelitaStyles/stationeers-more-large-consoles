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

	private static readonly ConsoleVariantSpec Console1x2Spec = new(
		Console1x2Name,
		"Console 1x2",
		"Widescreen 1x2 console housing for wide displays, transit maps, and split-screen kiosks. Accepts compatible circuitboards.",
		"Console1x2",
		"Glass1x2",
		minExtension: new Vector3(-0.50f, 0f, 0f),
		maxExtension: Vector3.zero
	);

	private static readonly ConsoleVariantSpec Console2x1Spec = new(
		Console2x1Name,
		"Console 2x1",
		"Tall 2x1 portrait console housing for arrival boards, directories, and vertical readouts. Accepts compatible circuitboards.",
		"Console2x1",
		"Glass2x1",
		minExtension: Vector3.zero,
		maxExtension: new Vector3(0f, 0.50f, 0f)
	);

	private static bool _registered;
	private static ConsoleStructure _console1x2;
	private static ConsoleStructure _console2x1;

	/// <summary>
	/// Registers the 1x2 and 2x1 Console variants if vanilla prefabs are loaded. Safe to invoke multiple times;
	/// subsequent calls also retry the optional Large Consoles kit merge if <c>ItemKitLargeConsole</c> loaded later.
	/// </summary>
	public static void RegisterAll() {
		if (_registered) {
			RetryDeferredKitMerge();
			return;
		}

		if (!TryResolveSources(out MultiConstructor consoleKit, out ConsoleStructure baseConsole)) {
			return;
		}

		bool headless = PrefabRegistryHelper.IsHeadless;
		if (!headless && !ConsoleAssets.HasModels()) {
			MoreLargeConsolesPlugin.Log?.LogError("Embedded console .glb models not found; skipping Console variants.");
			return;
		}

		try {
			_console1x2 = BuildVariant(baseConsole, Console1x2Spec, headless);
			_console2x1 = BuildVariant(baseConsole, Console2x1Spec, headless);

			if (_console1x2 != null || _console2x1 != null) {
				_registered = true;
				LargeConsoleCompat.ApplyKitMerge(consoleKit, _console1x2, _console2x1);
			}
		} catch (Exception ex) {
			MoreLargeConsolesPlugin.Log?.LogError($"Failed while registering More Large Consoles prefabs: {ex}");
		}
	}

	/// <summary>
	/// Resolves the registered 1x2 or 2x1 console prefab matching <paramref name="prefabHash"/>.
	/// </summary>
	internal static bool TryGetVariantPrefab(int prefabHash, out ConsoleStructure prefab) {
		if (_console1x2 != null && _console1x2.PrefabHash == prefabHash) {
			prefab = _console1x2;
			return true;
		}
		if (_console2x1 != null && _console2x1.PrefabHash == prefabHash) {
			prefab = _console2x1;
			return true;
		}
		prefab = null;
		return false;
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

	/// <summary>Resolves the vanilla console kit, base console prefab, and prefab container if loaded.</summary>
	private static bool TryResolveSources(out MultiConstructor consoleKit, out ConsoleStructure baseConsole) {
		consoleKit = Prefab.Find<MultiConstructor>(KitConsoleName);
		baseConsole = Prefab.Find<ConsoleStructure>(BaseConsoleName);
		return consoleKit != null && baseConsole != null && Prefab.PrefabsGameObject != null;
	}

	/// <summary>Retries the optional Large Consoles kit merge when <c>ItemKitLargeConsole</c> registers later in load order.</summary>
	private static void RetryDeferredKitMerge() {
		if (LargeConsoleCompat.LargeKitMerged) {
			return;
		}

		MultiConstructor kit = Prefab.Find<MultiConstructor>(KitConsoleName);
		if (kit != null) {
			LargeConsoleCompat.ApplyKitMerge(kit, _console1x2, _console2x1, isDeferredRetry: true);
		}
	}

	/// <summary>
	/// Clones <paramref name="source"/>, swaps in the variant's body and glass meshes on clients,
	/// fits colliders, bounds, and screen layout to the variant dimensions, and registers the resulting prefab.
	/// </summary>
	private static ConsoleStructure BuildVariant(ConsoleStructure source, ConsoleVariantSpec spec, bool headless) {
		if (!TryLoadClientMeshes(spec, headless, out Mesh bodyMesh, out Mesh glassMesh)) {
			return null;
		}

		ConsoleStructure existing = Prefab.Find<ConsoleStructure>(spec.PrefabName);
		if (existing != null) {
			return existing;
		}

		ConsoleStructure console = CloneConsole(source, spec, headless);
		if (console == null) {
			return null;
		}

		PrefabLocalization.RegisterThing(console.PrefabHash, spec.DisplayName, spec.Description);
		ConsoleVariantLayout.ApplyAndRegister(
			console,
			source,
			spec,
			bodyMesh,
			glassMesh,
			beforeRegister: !headless ? () => AssignThumbnail(console, source) : null
		);
		return console;
	}

	/// <summary>Loads client body and glass meshes for <paramref name="spec"/>; succeeds with nulls on headless servers.</summary>
	private static bool TryLoadClientMeshes(
		ConsoleVariantSpec spec,
		bool headless,
		out Mesh bodyMesh,
		out Mesh glassMesh
	) {
		bodyMesh = null;
		glassMesh = null;
		if (headless) {
			return true;
		}

		bodyMesh = ConsoleAssets.LoadMesh(spec.BodyAsset);
		glassMesh = ConsoleAssets.LoadMesh(spec.GlassAsset);
		if (bodyMesh == null || glassMesh == null) {
			MoreLargeConsolesPlugin.Log?.LogError($"Missing body or glass mesh in bundle for {spec.PrefabName}.");
			return false;
		}

		return true;
	}

	/// <summary>Clones <paramref name="source"/> dormantly and attaches <see cref="BadSignalOverlay"/> on clients.</summary>
	private static ConsoleStructure CloneConsole(ConsoleStructure source, ConsoleVariantSpec spec, bool headless) {
		return PrefabCloneHelper.CloneDormant(
			source,
			spec.PrefabName,
			clone => {
				clone.CustomName = spec.DisplayName;
				if (!headless) {
					ComponentLookup.GetOrAdd<BadSignalOverlay>(clone);
				}
			}
		);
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
