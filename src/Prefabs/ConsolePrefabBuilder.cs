// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using MoreLargeConsoles.Compat;
using MoreLargeConsoles.Consoles;
using Stationeers.PrefabKit;
using UnityEngine;
using ConsoleStructure = Assets.Scripts.Objects.Electrical.Console;
using Object = UnityEngine.Object;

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

		AssetBundle bundle = ConsoleAssetBundle.Load();
		if (bundle == null) {
			MoreLargeConsolesPlugin.Log?.LogError("Failed to load embedded morelargeconsoles.assets bundle; skipping Console variants.");
			return;
		}

		_registered = true;

		try {
			Mesh body1x2 = ConsoleAssetBundle.LoadMesh(bundle, "Console1x2", "Console1x2.fbx");
			Mesh glass1x2 = ConsoleAssetBundle.LoadMesh(bundle, "Glass1x2", "Glass1x2.fbx");
			Mesh body2x1 = ConsoleAssetBundle.LoadMesh(bundle, "Console2x1", "Console2x1.fbx");
			Mesh glass2x1 = ConsoleAssetBundle.LoadMesh(bundle, "Glass2x1", "Glass2x1.fbx");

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
				if (clone.gameObject.GetComponent<BadSignalOverlay>() == null) {
					clone.gameObject.AddComponent<BadSignalOverlay>();
				}
			}
		);
		if (console == null) {
			return null;
		}
		GameObject go = console.gameObject;
		PrefabLocalization.RegisterThing(console.PrefabHash, displayName);

		// Capture vanilla body/glass bounds before swapping meshes so child offsets and screen scaling stay exact.
		MeshFilter bodyMf = go.GetComponent<MeshFilter>();
		Bounds origBodyBounds = bodyMf != null && bodyMf.sharedMesh != null
			? bodyMf.sharedMesh.bounds
			: new Bounds(Vector3.zero, new Vector3(0.4164f, 0.4621f, 0.2509f));
		if (bodyMf != null) {
			bodyMf.sharedMesh = bodyMesh;
		}

		Transform glassTf = go.transform.Find("Glass");
		MeshFilter glassMf = glassTf != null ? glassTf.GetComponent<MeshFilter>() : null;
		if (glassMf != null) {
			glassMf.sharedMesh = glassMesh;
		}

		Bounds newBodyBounds = bodyMesh.bounds;
		Bounds newGlassBounds = glassMesh.bounds;

		// Exclude the bottom power/data stub (below y = -0.211) equally on both vanilla and custom body bounds
		// so bezel centre and size deltas are exact (+0.50 m along the extended axis, 0 along the other).
		Bounds origBezelBounds = ClampBottomStub(origBodyBounds);
		Bounds newBezelBounds = ClampBottomStub(newBodyBounds);

		// Keep the power switch flush with the outer -X bezel when the console widens along -X.
		Transform switchTf = go.transform.Find("SwitchOnOff");
		if (switchTf != null) {
			float minXDelta = newBodyBounds.min.x - origBodyBounds.min.x;
			if (Mathf.Abs(minXDelta) > 0.001f) {
				Vector3 pos = switchTf.localPosition;
				switchTf.localPosition = new Vector3(pos.x + minXDelta, pos.y, pos.z);
			}
		}

		// Fit the root collider X/Y to the new bezel bounds while preserving vanilla Z depth (stopping at
		// max.z = 0.182 behind BoxColliderSlot1Trigger's front at 0.189 so raycasts hit the circuitboard slot).
		BoxCollider rootCol = go.GetComponent<BoxCollider>();
		Vector3 origColCenter = rootCol != null ? rootCol.center : new Vector3(0f, 0.0007f, 0.0646f);
		Vector3 origColSize = rootCol != null ? rootCol.size : new Vector3(0.4161f, 0.4239f, 0.2348f);

		Bounds colliderBounds = new();
		Vector3 colMin = new(
			newBezelBounds.min.x,
			newBezelBounds.min.y,
			origColCenter.z - origColSize.z * 0.5f
		);
		Vector3 colMax = new(
			newBezelBounds.max.x,
			newBezelBounds.max.y,
			origColCenter.z + origColSize.z * 0.5f
		);
		colliderBounds.SetMinMax(colMin, colMax);

		if (rootCol != null) {
			rootCol.center = colliderBounds.center;
			rootCol.size = colliderBounds.size;
		}
		console.Bounds = colliderBounds;
		console.CachePrefabBounds();

		// Shift ComputerScreen by the exact bezel centre delta and add the extra physical width/height in
		// virtual pixels so the vanilla 2.1 cm bezel margin stays identical on all four edges.
		if (glassTf != null) {
			Transform screenTf = glassTf.Find("ComputerScreen");
			if (screenTf != null) {
				Vector3 screenPos = screenTf.localPosition;
				Vector3 centerDelta = newBezelBounds.center - origBezelBounds.center;
				screenTf.localPosition = new Vector3(
					screenPos.x + centerDelta.x,
					screenPos.y + centerDelta.y,
					screenPos.z
				);

				if (screenTf is RectTransform screenRt) {
					float sx = Mathf.Abs(screenTf.localScale.x) > 1e-6f ? Mathf.Abs(screenTf.localScale.x) : 0.0008134f;
					float sy = Mathf.Abs(screenTf.localScale.y) > 1e-6f ? Mathf.Abs(screenTf.localScale.y) : 0.0008134f;
					Vector3 sizeDeltaMetres = newBezelBounds.size - origBezelBounds.size;
					Vector2 origSize = screenRt.sizeDelta;
					screenRt.sizeDelta = new Vector2(
						Mathf.Max(origSize.x, origSize.x + sizeDeltaMetres.x / sx),
						Mathf.Max(origSize.y, origSize.y + sizeDeltaMetres.y / sy)
					);
				}
			}

			BoxCollider glassCol = glassTf.GetComponent<BoxCollider>();
			if (glassCol != null) {
				glassCol.center = newGlassBounds.center;
				glassCol.size = new Vector3(
					Mathf.Max(newGlassBounds.size.x, 0.02f),
					Mathf.Max(newGlassBounds.size.y, 0.02f),
					Mathf.Max(glassCol.size.z, 0.02f)
				);
			}
		}

		// Rebind OpenEnds explicitly to the cloned console and its power/data trigger so cables always connect.
		if (!PrefabRegistryHelper.RebindOpenEnd(console, source, "SphereColliderPowerDataConnectionTrigger")) {
			MoreLargeConsolesPlugin.Log?.LogWarning($"{console.PrefabName}: missing SphereColliderPowerDataConnectionTrigger child.");
		}

		// Switch off vanilla GPU batch DrawData so Unity renders our swapped body/glass MeshRenderers directly,
		// while preserving BuildStates.LinkedGameObjects (Glass) and regenerating the placement wireframe.
		MeshRenderer bodyMr = go.GetComponent<MeshRenderer>();
		if (bodyMr != null) {
			bodyMr.enabled = true;
		}
		PrefabRegistryHelper.ClearVanillaBuildStateVisuals(
			console,
			bodyMr,
			preserveLinkedObjects: true,
			visualizerOnAllStates: true,
			clearBlueprint: true
		);

		MeshRenderer[] allRenderers = go.GetComponentsInChildren<MeshRenderer>(true);
		PrefabRegistryHelper.RebuildThingRenderers(console, allRenderers);
		PrefabRegistryHelper.EnsureRendererPropertyDictionaries(console);

		// Bind BuildStates[0] (frame) and BuildStates[1] (glass) to the rebuilt ThingRenderers so
		// Structure.UpdateStateVisualizer toggles Glass, Colliders, and Interactables across build states.
		MeshRenderer glassMr = glassTf != null ? glassTf.GetComponent<MeshRenderer>() : null;
		PrefabRegistryHelper.BindBuildStateRenderers(console, bodyMr, glassMr);
		if (glassTf != null && console.BuildStates != null && console.BuildStates.Count > 1 && console.BuildStates[1] != null) {
			console.BuildStates[1].LinkedGameObjects ??= new List<GameObject>();
			if (!console.BuildStates[1].LinkedGameObjects.Contains(glassTf.gameObject)) {
				console.BuildStates[1].LinkedGameObjects.Add(glassTf.gameObject);
			}
		}

		Sprite thumb = PrefabThumbnailRenderer.AssignRenderedThumbnail(
			console,
			padRatio: 0.08f,
			renderSize: 256,
			softShadows: false,
			ambientLight: new Color(0.24f, 0.25f, 0.28f)
		);
		if (thumb == null && !PrefabRegistryHelper.IsHeadless && source.Thumbnail != null) {
			console.Thumbnail = source.Thumbnail;
			console.Thumbnails = new[] { source.Thumbnail };
		}

		Prefab.RegisterExisting(console);
		PrefabRegistryHelper.RegisterSourcePrefab(console);
		return console;
	}

	private static Bounds ClampBottomStub(Bounds bodyBounds) {
		Bounds clamped = new();
		Vector3 min = new(bodyBounds.min.x, Mathf.Max(bodyBounds.min.y, -0.211f), bodyBounds.min.z);
		clamped.SetMinMax(min, bodyBounds.max);
		return clamped;
	}
}
