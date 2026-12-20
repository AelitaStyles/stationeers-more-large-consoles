// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using Stationeers.PrefabKit;
using UnityEngine;
using ConsoleStructure = Assets.Scripts.Objects.Electrical.Console;

namespace MoreLargeConsoles.Prefabs;

/// <summary>
/// Configures mesh swaps, colliders, screen geometry, and build-state renderers for cloned
/// 1x2 and 2x1 Console structure prefabs.
/// </summary>
internal static class ConsoleVariantLayout {
	/// <summary>
	/// Applies <paramref name="bodyMesh"/> and <paramref name="glassMesh"/> to <paramref name="console"/>,
	/// fits colliders, power switch, and screen layout to the resized bezel, and rebuilds build-state visuals.
	/// </summary>
	public static void Apply(ConsoleStructure console, Mesh bodyMesh, Mesh glassMesh) {
		GameObject go = console.gameObject;

		Bounds origBodyBounds = SwapBodyMesh(go, bodyMesh);
		Transform glassTf = SwapGlassMesh(go, glassMesh);

		// Exclude the bottom power/data stub (below y = -0.211) equally on both vanilla and custom body bounds
		// so bezel centre and size deltas are exact (+0.50 m along the extended axis, 0 along the other).
		Bounds origBezelBounds = ClampBottomStub(origBodyBounds);
		Bounds newBezelBounds = ClampBottomStub(bodyMesh.bounds);

		AlignPowerSwitch(go.transform, origBodyBounds, bodyMesh.bounds);
		ConfigureColliderAndBounds(console, go, newBezelBounds);
		ConfigureGlassAndScreen(glassTf, origBezelBounds, newBezelBounds, glassMesh.bounds);
		ConfigureBuildStateVisuals(console, go, glassTf);
	}

	/// <summary>Replaces the root body mesh and returns the original vanilla body bounds.</summary>
	private static Bounds SwapBodyMesh(GameObject go, Mesh bodyMesh) {
		MeshFilter bodyMf = go.GetComponent<MeshFilter>();
		Bounds origBodyBounds = bodyMf != null && bodyMf.sharedMesh != null
			? bodyMf.sharedMesh.bounds
			: new Bounds(Vector3.zero, new Vector3(0.4164f, 0.4621f, 0.2509f));
		if (bodyMf != null) {
			bodyMf.sharedMesh = bodyMesh;
		}
		return origBodyBounds;
	}

	/// <summary>Replaces the child <c>Glass</c> mesh when present and returns the <c>Glass</c> transform.</summary>
	private static Transform SwapGlassMesh(GameObject go, Mesh glassMesh) {
		Transform glassTf = go.transform.Find("Glass");
		MeshFilter glassMf = glassTf != null ? glassTf.GetComponent<MeshFilter>() : null;
		if (glassMf != null) {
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
	private static void ConfigureColliderAndBounds(ConsoleStructure console, GameObject go, Bounds newBezelBounds) {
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
	}

	/// <summary>
	/// Shifts and expands <c>ComputerScreen</c> by the exact bezel delta so the vanilla bezel margin
	/// stays uniform on all four edges, and fits the glass collider to the resized glass mesh.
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
	/// Disables vanilla GPU batch DrawData so Unity renders the swapped meshes directly,
	/// rebuilds <see cref="ThingRenderer"/> lists, and binds BuildStates[0]/[1] to body and glass.
	/// </summary>
	private static void ConfigureBuildStateVisuals(ConsoleStructure console, GameObject go, Transform glassTf) {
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

		MeshRenderer glassMr = glassTf != null ? glassTf.GetComponent<MeshRenderer>() : null;
		PrefabRegistryHelper.BindBuildStateRenderers(console, bodyMr, glassMr);
		if (glassTf != null && console.BuildStates != null && console.BuildStates.Count > 1 && console.BuildStates[1] != null) {
			console.BuildStates[1].LinkedGameObjects ??= new List<GameObject>();
			if (!console.BuildStates[1].LinkedGameObjects.Contains(glassTf.gameObject)) {
				console.BuildStates[1].LinkedGameObjects.Add(glassTf.gameObject);
			}
		}
	}

	/// <summary>Clamps the lower Y bound above the bottom power/data stub so bezel deltas stay exact.</summary>
	private static Bounds ClampBottomStub(Bounds bodyBounds) {
		Bounds clamped = new();
		Vector3 min = new(bodyBounds.min.x, Mathf.Max(bodyBounds.min.y, -0.211f), bodyBounds.min.z);
		clamped.SetMinMax(min, bodyBounds.max);
		return clamped;
	}
}
