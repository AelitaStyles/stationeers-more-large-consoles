// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using UnityEngine;

namespace MoreLargeConsoles.Prefabs;

/// <summary>
/// Immutable layout and metadata definition for a custom large Console variant.
/// </summary>
internal readonly struct ConsoleVariantSpec {
	/// <summary>Registered Stationeers prefab name.</summary>
	public readonly string PrefabName;

	/// <summary>Localised display name shown in build menus and Stationpedia.</summary>
	public readonly string DisplayName;

	/// <summary>Stationpedia description text for this console variant.</summary>
	public readonly string Description;

	/// <summary>Embedded body mesh asset stem.</summary>
	public readonly string BodyAsset;

	/// <summary>Embedded glass mesh asset stem.</summary>
	public readonly string GlassAsset;

	/// <summary>Local-space lower-bound extension relative to vanilla <c>StructureConsole</c> (metres).</summary>
	public readonly Vector3 MinExtension;

	/// <summary>Local-space upper-bound extension relative to vanilla <c>StructureConsole</c> (metres).</summary>
	public readonly Vector3 MaxExtension;

	/// <summary>Creates a console variant specification.</summary>
	public ConsoleVariantSpec(
		string prefabName,
		string displayName,
		string description,
		string bodyAsset,
		string glassAsset,
		Vector3 minExtension,
		Vector3 maxExtension
	) {
		PrefabName = prefabName;
		DisplayName = displayName;
		Description = description;
		BodyAsset = bodyAsset;
		GlassAsset = glassAsset;
		MinExtension = minExtension;
		MaxExtension = maxExtension;
	}
}
