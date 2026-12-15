// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Reflection;
using Stationeers.PrefabKit;
using UnityEngine;

namespace MoreLargeConsoles.Prefabs;

/// <summary>
/// Loads and caches the embedded More Large Consoles <c>.glb</c> meshes via <see cref="EmbeddedAssetPack"/>.
/// </summary>
internal static class ConsoleAssetBundle {
	private static readonly EmbeddedAssetPack AssetPack = new(
		Assembly.GetExecutingAssembly(),
		"MoreLargeConsoles.Assets."
	);

	/// <summary>Returns <c>true</c> if any embedded console model exists in the assembly.</summary>
	public static bool HasModels() => AssetPack.HasAsset("Console1x2", "Console2x1");

	/// <summary>
	/// Finds an embedded <c>.glb</c> model by candidate names and returns its first <see cref="Mesh"/>.
	/// </summary>
	public static Mesh LoadMesh(params string[] candidates) => AssetPack.LoadMesh(candidates);

	/// <summary>
	/// Unloads cached embedded models and meshes on plugin teardown.
	/// </summary>
	internal static void Shutdown() => AssetPack.Unload();
}
