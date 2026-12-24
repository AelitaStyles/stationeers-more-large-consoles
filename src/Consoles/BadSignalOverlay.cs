// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using Assets.Scripts.Objects.Items;
using Stationeers.ModKit;
using Stationeers.PrefabKit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ConsoleStructure = Assets.Scripts.Objects.Electrical.Console;

namespace MoreLargeConsoles.Consoles;

/// <summary>
/// Displays a bouncing cheap-VGA-monitor "BAD SIGNAL" OSD overlay on 1x2 and 2x1 Consoles whenever
/// a circuitboard is inserted that does not use <c>Stationeers.UiKit</c>'s
/// <c>ScreenViewportScaler</c> (such as unadapted vanilla or third-party boards).
/// </summary>
internal sealed class BadSignalOverlay : MonoBehaviour {
	private const string ScalerTypeName = "ScreenViewportScaler";
	private const float SupportRecheckIntervalSeconds = 0.25f;
	private const float MaxAnimateDistance = 32f;
	private const float BoxWidth = 260f;
	private const float BoxHeight = 84f;
	private const float BorderThickness = 4f;
	private const float EdgePadding = 18f;
	private const float BounceSpeed = 95f;

	private static readonly Color BackdropColor = new(0.03f, 0.04f, 0.06f, 1f);
	private static readonly Color OsdBorderColor = new(0.78f, 0.85f, 0.94f, 1f);
	private static readonly Color OsdFillColor = new(0.08f, 0.16f, 0.34f, 1f);
	private static readonly Color OsdTitleColor = new(0.95f, 0.97f, 1f, 1f);

	private static readonly List<MonoBehaviour> BehaviourBuffer = new();

	private ConsoleStructure _console;
	private Motherboard _lastBoard;
	private bool _lastBoardSupported;
	private float _nextSupportCheckTime;

	private GameObject _overlayRoot;
	private RectTransform _screenRect;
	private RectTransform _osdBox;
	private Vector2 _boxPos;
	private Vector2 _velocity;
	private bool _positionInitialised;

	/// <summary>Caches the parent console component and disables updates on headless servers.</summary>
	private void Awake() {
		if (PrefabRegistryHelper.IsHeadless) {
			enabled = false;
			return;
		}
		_console = GetComponent<ConsoleStructure>();
	}

	/// <summary>Destroys the runtime overlay object when the console is torn down.</summary>
	private void OnDestroy() {
		if (_overlayRoot != null) {
			Destroy(_overlayRoot);
			_overlayRoot = null;
		}
	}

	/// <summary>Toggles the overlay based on inserted motherboard support and animates the OSD while visible.</summary>
	private void Update() {
		if (PrefabRegistryHelper.IsHeadless || _console == null) {
			return;
		}

		Motherboard board = _console.CurrentMotherboard;
		if (!_console.ShowComputerScreen || board == null) {
			_lastBoard = null;
			_lastBoardSupported = false;
			SetOverlayActive(false);
			return;
		}

		RefreshBoardSupport(board);
		if (_lastBoardSupported) {
			SetOverlayActive(false);
			return;
		}

		ShowAndAnimateOverlay();
	}

	/// <summary>
	/// Re-evaluates whether <paramref name="board"/> mounts a <c>ScreenViewportScaler</c>.
	/// Stops polling once confirmed supported; rechecks periodically while unsupported in case
	/// a modded board mounts its scaler a frame after insertion.
	/// </summary>
	private void RefreshBoardSupport(Motherboard board) {
		bool shouldCheck = board != _lastBoard
			|| (!_lastBoardSupported && Time.unscaledTime >= _nextSupportCheckTime);
		if (!shouldCheck) {
			return;
		}

		_lastBoard = board;
		_lastBoardSupported = HasUiKitScaler(board, _console.Screen);
		_nextSupportCheckTime = Time.unscaledTime + SupportRecheckIntervalSeconds;
	}

	/// <summary>Ensures the overlay is built, visible, ordered on top, and animated when in camera view.</summary>
	private void ShowAndAnimateOverlay() {
		EnsureOverlayBuilt();
		if (_overlayRoot == null || _osdBox == null || _screenRect == null) {
			return;
		}

		SetOverlayActive(true);
		BringOverlayToFront();

		if (_console.IsVisibleToCamera(MaxAnimateDistance)) {
			StepBounce(Time.deltaTime);
		}
	}

	/// <summary>Keeps the overlay as the last sibling under the console screen so it renders on top.</summary>
	private void BringOverlayToFront() {
		Transform overlayParent = _overlayRoot.transform.parent;
		if (overlayParent != null && _overlayRoot.transform.GetSiblingIndex() != overlayParent.childCount - 1) {
			_overlayRoot.transform.SetAsLastSibling();
		}
	}

	/// <summary>Activates or deactivates the overlay root without redundant Unity state flips.</summary>
	private void SetOverlayActive(bool active) {
		if (_overlayRoot != null && _overlayRoot.activeSelf != active) {
			_overlayRoot.SetActive(active);
		}
	}

	/// <summary>Advances the bouncing OSD box within the console screen's padded bounds.</summary>
	private void StepBounce(float dt) {
		if (dt <= 0f || dt > 0.25f) {
			return;
		}

		Rect bounds = _screenRect.rect;
		float maxX = Mathf.Max(0f, (bounds.width - BoxWidth) * 0.5f - EdgePadding);
		float maxY = Mathf.Max(0f, (bounds.height - BoxHeight) * 0.5f - EdgePadding);

		if (!_positionInitialised) {
			_positionInitialised = true;
			// Deterministic per-console initial angle so adjacent consoles do not bounce in lockstep.
			int seed = GetInstanceID() & int.MaxValue;
			float sx = (seed & 1) == 0 ? 1f : -1f;
			float sy = (seed & 2) == 0 ? 1f : -1f;
			float angle = (28f + (seed % 25)) * Mathf.Deg2Rad;
			_velocity = new Vector2(Mathf.Cos(angle) * BounceSpeed * sx, Mathf.Sin(angle) * BounceSpeed * sy);
			_boxPos = Vector2.zero;
		}

		_boxPos += _velocity * dt;

		if (_boxPos.x > maxX) {
			_boxPos.x = maxX;
			_velocity.x = -Mathf.Abs(_velocity.x);
		} else if (_boxPos.x < -maxX) {
			_boxPos.x = -maxX;
			_velocity.x = Mathf.Abs(_velocity.x);
		}

		if (_boxPos.y > maxY) {
			_boxPos.y = maxY;
			_velocity.y = -Mathf.Abs(_velocity.y);
		} else if (_boxPos.y < -maxY) {
			_boxPos.y = -maxY;
			_velocity.y = Mathf.Abs(_velocity.y);
		}

		_osdBox.anchoredPosition = _boxPos;
	}

	/// <summary>Lazily builds the backdrop and floating VGA-style OSD box under the console screen.</summary>
	private void EnsureOverlayBuilt() {
		if (_overlayRoot != null || _console == null || _console.Screen == null) {
			return;
		}

		_screenRect = _console.Screen.GetComponent<RectTransform>();
		if (_screenRect == null) {
			return;
		}

		// Full-bleed dark screen backdrop covering the unsupported board non-destructively.
		_overlayRoot = new GameObject("MLC_BadSignalOverlay", typeof(RectTransform), typeof(Image));
		_overlayRoot.layer = _console.Screen.layer;
		_overlayRoot.transform.SetParent(_console.Screen.transform, worldPositionStays: false);

		RectTransform rootRt = _overlayRoot.GetComponent<RectTransform>();
		StretchRect(rootRt, 0f, 0f, 0f, 0f);
		// Position slightly in front of Computer.ZOffset() (-2f) so the backdrop occludes the
		// unsupported board in WorldSpace depth and intercepts GraphicRaycaster clicks cleanly.
		rootRt.anchoredPosition3D = new Vector3(0f, 0f, _console.ZOffset() - 0.5f);

		Image bg = _overlayRoot.GetComponent<Image>();
		bg.color = BackdropColor;
		bg.raycastTarget = true;

		// Outer light border of the floating VGA OSD box.
		GameObject borderGo = new("OsdBorder", typeof(RectTransform), typeof(Image));
		borderGo.layer = _overlayRoot.layer;
		borderGo.transform.SetParent(_overlayRoot.transform, worldPositionStays: false);
		_osdBox = borderGo.GetComponent<RectTransform>();
		_osdBox.anchorMin = new Vector2(0.5f, 0.5f);
		_osdBox.anchorMax = new Vector2(0.5f, 0.5f);
		_osdBox.pivot = new Vector2(0.5f, 0.5f);
		_osdBox.sizeDelta = new Vector2(BoxWidth, BoxHeight);
		_osdBox.anchoredPosition = Vector2.zero;
		Image borderImg = borderGo.GetComponent<Image>();
		borderImg.color = OsdBorderColor;
		borderImg.raycastTarget = false;

		// Inner blue VGA OSD panel.
		GameObject fillGo = new("OsdFill", typeof(RectTransform), typeof(Image));
		fillGo.layer = _overlayRoot.layer;
		fillGo.transform.SetParent(borderGo.transform, worldPositionStays: false);
		RectTransform fillRt = fillGo.GetComponent<RectTransform>();
		StretchRect(fillRt, BorderThickness, BorderThickness, -BorderThickness, -BorderThickness);
		Image fillImg = fillGo.GetComponent<Image>();
		fillImg.color = OsdFillColor;
		fillImg.raycastTarget = false;

		// Main bold error label ("BAD SIGNAL").
		TextMeshProUGUI titleText = CreateText(fillGo.transform, "TitleLabel", "BAD SIGNAL", 32f, OsdTitleColor, FontStyles.Bold);
		StretchRect(titleText.rectTransform, 10f, 0f, -10f, 0f);
		titleText.alignment = TextAlignmentOptions.Center;

		_overlayRoot.SetActive(false);
	}

	/// <summary>Creates a single-line non-raycasted TextMeshPro label parented to <paramref name="parent"/>.</summary>
	private static TextMeshProUGUI CreateText(
		Transform parent,
		string name,
		string text,
		float fontSize,
		Color color,
		FontStyles style
	) {
		GameObject go = new(name, typeof(RectTransform), typeof(TextMeshProUGUI));
		go.layer = parent.gameObject.layer;
		go.transform.SetParent(parent, worldPositionStays: false);
		TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
		tmp.text = text;
		tmp.fontSize = fontSize;
		tmp.color = color;
		tmp.fontStyle = style;
		tmp.enableWordWrapping = false;
		tmp.overflowMode = TextOverflowModes.Ellipsis;
		tmp.raycastTarget = false;
		return tmp;
	}

	/// <summary>Stretches a <see cref="RectTransform"/> across its parent with optional edge insets.</summary>
	private static void StretchRect(RectTransform rt, float left, float bottom, float right, float top) {
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = new Vector2(left, bottom);
		rt.offsetMax = new Vector2(right, top);
	}

	/// <summary>
	/// Detects any <c>Stationeers.UiKit.ScreenViewportScaler</c> mounted by Signage or any other mod
	/// that imports Stationeers.UiKit, regardless of which assembly compiled it.
	/// </summary>
	private static bool HasUiKitScaler(Motherboard board, GameObject screenRoot) {
		if (board != null && board.Screens != null) {
			for (int i = 0; i < board.Screens.Count; i++) {
				GameObject scr = board.Screens[i];
				if (scr != null && ContainsScaler(scr)) {
					return true;
				}
			}
		}
		return screenRoot != null && ContainsScaler(screenRoot);
	}

	/// <summary>Returns <c>true</c> if any behaviour under <paramref name="root"/> is a <c>ScreenViewportScaler</c>.</summary>
	private static bool ContainsScaler(GameObject root) {
		BehaviourBuffer.Clear();
		try {
			root.GetComponentsInChildren(includeInactive: true, BehaviourBuffer);
			for (int i = 0; i < BehaviourBuffer.Count; i++) {
				MonoBehaviour mb = BehaviourBuffer[i];
				if (mb != null && mb.GetType().Name == ScalerTypeName) {
					return true;
				}
			}
			return false;
		} finally {
			BehaviourBuffer.Clear();
		}
	}
}
