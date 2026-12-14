// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Reflection;
using Stationeers.PrefabKit;
using UnityEngine;

namespace MoreLargeConsoles.Prefabs;

/// <summary>
/// Loads and caches the embedded More Large Consoles AssetBundle
/// (<c>MoreLargeConsoles.Assets.morelargeconsoles.assets</c>) via <see cref="EmbeddedBundleLoader"/>.
/// </summary>
internal static class ConsoleAssetBundle {
	private const string BundleFileName = "morelargeconsoles.assets";
	private const string EmbeddedBundleResource = "MoreLargeConsoles.Assets." + BundleFileName;

	private static readonly EmbeddedBundleHandle Handle = new(
		Assembly.GetExecutingAssembly(),
		BundleFileName,
		EmbeddedBundleResource
	);

	/// <summary>
	/// Returns the loaded AssetBundle, loading from the embedded assembly resource once.
	/// </summary>
	public static AssetBundle Load() => Handle.Load();

	/// <summary>
	/// Finds a model prefab in <paramref name="bundle"/> by name and returns its first <see cref="Mesh"/>.
	/// </summary>
	public static Mesh LoadMesh(AssetBundle bundle, params string[] candidates) {
		GameObject prefab = EmbeddedBundleLoader.FindAssetByNames(bundle, candidates);
		if (prefab == null) {
			return null;
		}
		MeshFilter mf = prefab.GetComponentInChildren<MeshFilter>(true);
		return mf != null ? mf.sharedMesh : null;
	}

	/// <summary>
	/// Unloads the cached AssetBundle on plugin teardown.
	/// </summary>
	internal static void Shutdown() => Handle.Unload(unloadAllLoadedObjects: false);
}
