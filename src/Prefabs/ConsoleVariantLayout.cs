// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Assets.Scripts.Objects;
using Stationeers.PrefabKit;
using UnityEngine;
using ConsoleStructure = Assets.Scripts.Objects.Electrical.Console;

namespace MoreLargeConsoles.Prefabs;

/// <summary>
/// Configures mesh swaps, colliders, screen geometry, build-state renderers, and SmallGrid bounds
/// for cloned 1x2 and 2x1 Console structure prefabs (supporting both clients and headless servers).
/// </summary>
internal static class ConsoleVariantLayout {
	// Measured directly from vanilla StructureConsole__StructureConsole and Glass__ConsoleScreen meshes.
	private static readonly Bounds FallbackVanillaBodyBounds =
		CreateBounds(new Vector3(-0.2082f, -0.2500f, -0.0482f), new Vector3(0.2082f, 0.2121f, 0.2027f));

	private static readonly Bounds FallbackVanillaGlassBounds =
		CreateBounds(new Vector3(-0.2064f, -0.2062f, -0.01f), new Vector3(0.2064f, 0.2062f, 0.01f));

	/// <summary>
	/// Applies <paramref name="spec"/>'s geometry and optional client meshes (<paramref name="bodyMesh"/>,
	/// <paramref name="glassMesh"/>) to <paramref name="console"/>, rebinds power/data <c>OpenEnds</c>,
	/// runs <paramref name="beforeRegister"/> (such as thumbnail rendering), registers the structure prefab,
	/// and commits deterministic <see cref="Thing.Bounds"/>, <see cref="Thing.SurfaceArea"/>, and
	/// <see cref="Structure.GridBounds"/> after <c>OnPrefabLoad()</c> so client and headless server footprints match.
	/// </summary>
	public static void ApplyAndRegister(
		ConsoleStructure console,
		ConsoleStructure source,
		ConsoleVariantSpec spec,
		Mesh bodyMesh,
		Mesh glassMesh,
		Action beforeRegister = null
	) {
		Bounds variantBounds = Apply(console, spec, bodyMesh, glassMesh);

		// Rebind OpenEnds explicitly to the cloned console and its power/data trigger so cables always connect.
		if (!PrefabRegistryHelper.RebindOpenEnd(console, source, "SphereColliderPowerDataConnectionTrigger")) {
			MoreLargeConsolesPlugin.Log?.LogWarning($"{console.PrefabName}: missing SphereColliderPowerDataConnectionTrigger child.");
		}

		beforeRegister?.Invoke();
		PrefabRegistryHelper.RegisterStructurePrefab(console);
		FinaliseGridBounds(console, variantBounds);
	}

	/// <summary>
	/// Applies <paramref name="spec"/>'s geometry and optional client meshes (<paramref name="bodyMesh"/>,
	/// <paramref name="glassMesh"/>) to <paramref name="console"/>, fitting colliders, power switch,
	/// screen layout, interactable bounds, and build-state visuals.
	/// Returns the final local-space bounds to commit via <see cref="FinaliseGridBounds"/> after prefab registration.
	/// </summary>
	private static Bounds Apply(ConsoleStructure console, ConsoleVariantSpec spec, Mesh bodyMesh, Mesh glassMesh) {
		GameObject go = console.gameObject;

		Bounds origBodyBounds = SwapBodyMesh(go, bodyMesh);
		Transform glassTf = SwapGlassMesh(go, glassMesh, out Bounds origGlassBounds);

		Bounds newBodyBounds = bodyMesh != null
			? bodyMesh.bounds
			: ExtendBounds(origBodyBounds, spec.MinExtension, spec.MaxExtension);
		Bounds newGlassBounds = glassMesh != null
			? glassMesh.bounds
			: ExtendBounds(origGlassBounds, spec.MinExtension, spec.MaxExtension);

		// Exclude the bottom power/data stub (below y = -0.211) equally on both vanilla and custom body bounds
		// so bezel centre and size deltas are exact (+0.50 m along the extended axis, 0 along the other).
		Bounds origBezelBounds = ClampBottomStub(origBodyBounds);
		Bounds newBezelBounds = ClampBottomStub(newBodyBounds);

		AlignPowerSwitch(go.transform, origBodyBounds, newBodyBounds);
		Bounds variantBounds = ConfigureCollider(go, newBezelBounds);
		ConfigureGlassAndScreen(glassTf, origBezelBounds, newBezelBounds, newGlassBounds);
		ConfigureBuildStates(console, go, glassTf, hasClientVisuals: bodyMesh != null && !PrefabRegistryHelper.IsHeadless);
		PrefabRegistryHelper.RefreshInteractableBounds(console);
		return variantBounds;
	}

	/// <summary>
	/// Commits deterministic <see cref="Thing.Bounds"/>, <see cref="Thing.SurfaceArea"/>, and
	/// <see cref="Structure.GridBounds"/> after <see cref="Prefab.RegisterExisting"/> finishes its
	/// <c>OnPrefabLoad()</c> / <c>CachePrefabBounds()</c> pass, ensuring identical SmallGrid footprints
	/// on both clients and headless servers.
	/// </summary>
	public static void FinaliseGridBounds(ConsoleStructure console, Bounds variantBounds) {
		if (console == null) {
			return;
		}

		console.Bounds = variantBounds;
		Vector3 size = variantBounds.size;
		console.SurfaceArea = 2f * (size.x * size.y + size.y * size.z + size.z * size.x) * console.SurfaceAreaScale;
		console.GridBounds = new GridBounds(console);
	}

	/// <summary>Replaces the root body mesh when supplied and returns the original vanilla body bounds.</summary>
	private static Bounds SwapBodyMesh(GameObject go, Mesh bodyMesh) {
		MeshFilter bodyMf = go.GetComponent<MeshFilter>();
		Bounds origBodyBounds = bodyMf != null && bodyMf.sharedMesh != null
			? bodyMf.sharedMesh.bounds
			: FallbackVanillaBodyBounds;
		if (bodyMf != null && bodyMesh != null) {
			bodyMf.sharedMesh = bodyMesh;
		}
		return origBodyBounds;
	}

	/// <summary>Replaces the child <c>Glass</c> mesh when supplied and returns the <c>Glass</c> transform and original bounds.</summary>
	private static Transform SwapGlassMesh(GameObject go, Mesh glassMesh, out Bounds origGlassBounds) {
		Transform glassTf = go.transform.Find("Glass");
		MeshFilter glassMf = glassTf != null ? glassTf.GetComponent<MeshFilter>() : null;
		origGlassBounds = glassMf != null && glassMf.sharedMesh != null
			? glassMf.sharedMesh.bounds
			: FallbackVanillaGlassBounds;
		if (glassMf != null && glassMesh != null) {
			glassMf.sharedMesh = glassMesh;
		}
		return glassTf;
	}

	/// <summary>Keeps the power switch flush with the outer -X bezel when the console widens along -X.</summary>
	private static void AlignPowerSwitch(Transform root, Bounds origBodyBounds, Bounds newBodyBounds) {
		Transform switchTf = root.Find("SwitchOnOff");
		if (switchTf == null) {
			return;
		}

		float minXDelta = newBodyBounds.min.x - origBodyBounds.min.x;
		if (Mathf.Abs(minXDelta) > 0.001f) {
			Vector3 pos = switchTf.localPosition;
			switchTf.localPosition = new Vector3(pos.x + minXDelta, pos.y, pos.z);
		}
	}

	/// <summary>
	/// Fits the root collider X/Y to the resized bezel while preserving vanilla Z depth so
	/// <c>BoxColliderSlot1Trigger</c> stays in front for circuitboard slot raycasts.
	/// </summary>
	private static Bounds ConfigureCollider(GameObject go, Bounds newBezelBounds) {
		BoxCollider rootCol = go.GetComponent<BoxCollider>();
		Vector3 origColCenter = rootCol != null ? rootCol.center : new Vector3(0f, 0.0007f, 0.0646f);
		Vector3 origColSize = rootCol != null ? rootCol.size : new Vector3(0.4161f, 0.4239f, 0.2348f);

		Bounds colliderBounds = CreateBounds(
			new Vector3(newBezelBounds.min.x, newBezelBounds.min.y, origColCenter.z - origColSize.z * 0.5f),
			new Vector3(newBezelBounds.max.x, newBezelBounds.max.y, origColCenter.z + origColSize.z * 0.5f)
		);

		if (rootCol != null) {
			rootCol.center = colliderBounds.center;
			rootCol.size = colliderBounds.size;
		}
		return colliderBounds;
	}

	/// <summary>
	/// Shifts and expands <c>ComputerScreen</c> by the exact bezel delta so the vanilla bezel margin
	/// stays uniform on all four edges, and fits the glass collider to the resized glass bounds.
	/// </summary>
	private static void ConfigureGlassAndScreen(
		Transform glassTf,
		Bounds origBezelBounds,
		Bounds newBezelBounds,
		Bounds newGlassBounds
	) {
		if (glassTf == null) {
			return;
		}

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

	/// <summary>
	/// Binds <c>Glass</c> onto BuildState 1 on all runtimes, and on clients disables vanilla GPU batch
	/// DrawData, rebuilds <see cref="ThingRenderer"/> lists, and binds BuildStates[0]/[1] to body and glass.
	/// </summary>
	private static void ConfigureBuildStates(ConsoleStructure console, GameObject go, Transform glassTf, bool hasClientVisuals) {
		if (hasClientVisuals) {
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

			MeshRenderer glassMr = glassTf != null ? glassTf.GetComponent<MeshRenderer>() : null;
			PrefabRegistryHelper.BindBuildStateRenderers(console, bodyMr, glassMr);
		}

		if (glassTf != null && console.BuildStates != null && console.BuildStates.Count > 1 && console.BuildStates[1] != null) {
			console.BuildStates[1].LinkedGameObjects ??= new List<GameObject>();
			if (!console.BuildStates[1].LinkedGameObjects.Contains(glassTf.gameObject)) {
				console.BuildStates[1].LinkedGameObjects.Add(glassTf.gameObject);
			}
		}
	}

	/// <summary>Creates a <see cref="Bounds"/> from explicit minimum and maximum corners.</summary>
	private static Bounds CreateBounds(Vector3 min, Vector3 max) {
		Bounds bounds = new();
		bounds.SetMinMax(min, max);
		return bounds;
	}

	/// <summary>Extends <paramref name="source"/> bounds by <paramref name="minExtension"/> and <paramref name="maxExtension"/>.</summary>
	private static Bounds ExtendBounds(Bounds source, Vector3 minExtension, Vector3 maxExtension) =>
		CreateBounds(source.min + minExtension, source.max + maxExtension);

	/// <summary>Clamps the lower Y bound above the bottom power/data stub so bezel deltas stay exact.</summary>
	private static Bounds ClampBottomStub(Bounds bodyBounds) =>
		CreateBounds(
			new Vector3(bodyBounds.min.x, Mathf.Max(bodyBounds.min.y, -0.211f), bodyBounds.min.z),
			bodyBounds.max
		);
}
