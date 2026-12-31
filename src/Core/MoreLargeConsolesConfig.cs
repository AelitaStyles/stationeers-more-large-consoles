// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using BepInEx.Configuration;
using Stationeers.ModKit;

namespace MoreLargeConsoles.Core;

/// <summary>
/// Controls how More Large Consoles (1x2, 2x1) and the optional Large Consoles mod (2x2, 3x3)
/// are grouped across construction kits.
/// </summary>
public enum LargeConsoleKitMergeMode {
	/// <summary>
	/// Places 1x2, 2x1, and (when installed) Large Consoles' 2x2 and 3x3 variants onto vanilla Kit (Console).
	/// </summary>
	MergeIntoConsoleKit = 0,

	/// <summary>
	/// Places 1x2 and 2x1 onto Kit (Large Console) when the Large Consoles mod is installed.
	/// </summary>
	MergeIntoLargeConsoleKit = 1
}

/// <summary>
/// BepInEx configuration for More Large Consoles.
/// </summary>
internal static class MoreLargeConsolesConfig {
	private static ConfigEntry<LargeConsoleKitMergeMode> _kitMergeMode;

	/// <summary>
	/// Active kit merge mode when the optional Large Consoles mod is installed.
	/// </summary>
	public static LargeConsoleKitMergeMode KitMergeMode =>
		ConfigHelper.Read(_kitMergeMode, fallback: LargeConsoleKitMergeMode.MergeIntoConsoleKit);

	/// <summary>
	/// Binds all configuration entries to <paramref name="config"/>.
	/// </summary>
	public static void Bind(ConfigFile config) {
		if (config == null) {
			return;
		}
		_kitMergeMode = config.Bind(
			"Compatibility",
			"LargeConsoleKitMergeMode",
			LargeConsoleKitMergeMode.MergeIntoConsoleKit,
			"Kit grouping when Large Consoles is installed. "
			+ "MergeIntoConsoleKit: put 1x2, 2x1, 2x2, and 3x3 on Kit (Console). "
			+ "MergeIntoLargeConsoleKit: put 1x2 and 2x1 on Kit (Large Console). "
			+ "Restart required."
		);
	}
}
