// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.GridSystem;
using Assets.Scripts.Objects;
using HarmonyLib;
using MoreLargeConsoles.Prefabs;
using Stationeers.PrefabKit;
using UnityEngine;
using ConsoleStructure = Assets.Scripts.Objects.Electrical.Console;

namespace MoreLargeConsoles.Patches;

/// <summary>
/// Keeps rectangular 1x2 and 2x1 console screens aligned with their physical bezel when
/// vanilla <see cref="ConsoleStructure.OnRegistered"/> rotates a wall-mounted screen by 90 degrees
/// to keep text upright.
/// </summary>
[HarmonyPatch(typeof(ConsoleStructure), nameof(ConsoleStructure.OnRegistered), typeof(Cell))]
internal static class ConsoleScreenPatches {
	/// <summary>
	/// Swaps <c>ComputerScreen</c>'s <see cref="RectTransform.sizeDelta"/> axes whenever
	/// vanilla <c>FaceMount</c> upright-rotation turned the screen 90 degrees relative to its prefab.
	/// </summary>
	[HarmonyPostfix]
	private static void OnRegisteredPostfix(ConsoleStructure __instance) {
		if (PrefabRegistryHelper.IsHeadless
			|| __instance == null
			|| __instance.PlacementType != PlacementSnap.FaceMount
			|| __instance.Screen == null
			|| !ConsolePrefabBuilder.TryGetVariantPrefab(__instance.PrefabHash, out ConsoleStructure prefab)
			|| prefab.Screen == null) {
			return;
		}

		if (__instance.Screen.transform is not RectTransform screenRt
			|| prefab.Screen.transform is not RectTransform prefabRt) {
			return;
		}

		// Vanilla rotates Screen around local Z by +/-90 deg when placed sideways on a wall,
		// assuming a square 1x1 canvas. Swap X/Y dimensions so rectangular screens fit the rotated bezel.
		Quaternion relativeRotation = Quaternion.Inverse(prefabRt.localRotation) * screenRt.localRotation;
		bool rotatedQuarterTurn = Mathf.Abs(Vector3.Dot(relativeRotation * Vector3.up, Vector3.right)) > 0.5f;
		Vector2 targetSize = ComputeTargetSize(prefabRt, rotatedQuarterTurn);
		if ((screenRt.sizeDelta - targetSize).sqrMagnitude > 0.01f) {
			screenRt.sizeDelta = targetSize;
		}
	}

	/// <summary>Computes the idempotent canvas <c>sizeDelta</c> for normal or quarter-turn wall orientation.</summary>
	private static Vector2 ComputeTargetSize(RectTransform prefabRt, bool rotatedQuarterTurn) {
		Vector2 baseSize = prefabRt.sizeDelta;
		if (!rotatedQuarterTurn) {
			return baseSize;
		}

		float sx = Mathf.Abs(prefabRt.localScale.x);
		float sy = Mathf.Abs(prefabRt.localScale.y);
		float swappedWidth = baseSize.y;
		float swappedHeight = baseSize.x;
		if (sx > 1e-6f && sy > 1e-6f) {
			swappedWidth *= sy / sx;
			swappedHeight *= sx / sy;
		}
		return new Vector2(swappedWidth, swappedHeight);
	}
}
