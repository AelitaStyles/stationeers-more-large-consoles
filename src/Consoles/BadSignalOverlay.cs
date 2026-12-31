// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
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
/// a fixed-layout 1x1 circuitboard is inserted that lacks responsive scaling or layout support
/// (such as unadapted vanilla boards). Respects <c>Stationeers.UiKit</c>'s <c>ScreenViewportScaler</c>
/// as well as third-party responsive circuitboards.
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
	// Vanilla SolarControl (-283, -253) and AirControl (-168, -304) carve fixed 1x1 quadrants
	// with large negative sizeDelta; responsive containers use small edge insets.
	private const float MaxResponsiveInset = 80f;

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

	private void Awake() {
		if (PrefabRegistryHelper.IsHeadless) {
			enabled = false;
			return;
		}
		_console = GetComponent<ConsoleStructure>();
	}

	private void OnDestroy() {
		if (_overlayRoot != null) {
			Destroy(_overlayRoot);
			_overlayRoot = null;
		}
	}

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

	private void RefreshBoardSupport(Motherboard board) {
		bool shouldCheck = board != _lastBoard
			|| (!_lastBoardSupported && Time.unscaledTime >= _nextSupportCheckTime);
		if (!shouldCheck) {
			return;
		}

		_lastBoard = board;
		RectTransform screenRect = _console.Screen != null
			? _console.Screen.GetComponent<RectTransform>()
			: null;
		_lastBoardSupported = IsBoardSupported(board, _console.Screen, screenRect, _overlayRoot);
		_nextSupportCheckTime = Time.unscaledTime + SupportRecheckIntervalSeconds;
	}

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

	private void BringOverlayToFront() {
		Transform overlayParent = _overlayRoot.transform.parent;
		if (overlayParent != null && _overlayRoot.transform.GetSiblingIndex() != overlayParent.childCount - 1) {
			_overlayRoot.transform.SetAsLastSibling();
		}
	}

	private void SetOverlayActive(bool active) {
		if (_overlayRoot != null && _overlayRoot.activeSelf != active) {
			_overlayRoot.SetActive(active);
		}
	}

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

	private static void StretchRect(RectTransform rt, float left, float bottom, float right, float top) {
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = new Vector2(left, bottom);
		rt.offsetMax = new Vector2(right, top);
	}

	private static bool IsBoardSupported(
		Motherboard board,
		GameObject screenRoot,
		RectTransform consoleScreenRect,
		GameObject overlayRoot
	) =>
		(board != null && HasResponsiveMarkerOnBoard(board.gameObject))
		|| HasSupportedBoardScreen(board?.Screens, consoleScreenRect, overlayRoot)
		|| HasSupportedMountedScreen(screenRoot, board?.Screens, consoleScreenRect, overlayRoot);

	private static bool HasSupportedBoardScreen(
		List<GameObject> screens,
		RectTransform consoleScreenRect,
		GameObject overlayRoot
	) {
		if (screens == null) {
			return false;
		}
		for (int i = 0; i < screens.Count; i++) {
			GameObject scr = screens[i];
			if (scr != null && scr != overlayRoot && IsScreenRootSupported(scr, consoleScreenRect)) {
				return true;
			}
		}
		return false;
	}

	private static bool HasSupportedMountedScreen(
		GameObject screenRoot,
		List<GameObject> boardScreens,
		RectTransform consoleScreenRect,
		GameObject overlayRoot
	) {
		if (screenRoot == null) {
			return false;
		}
		Transform rootTf = screenRoot.transform;
		for (int i = 0; i < rootTf.childCount; i++) {
			GameObject child = rootTf.GetChild(i).gameObject;
			if (child == overlayRoot || (boardScreens != null && boardScreens.Contains(child))) {
				continue;
			}
			if (IsScreenRootSupported(child, consoleScreenRect)) {
				return true;
			}
		}
		return false;
	}

	private static bool HasResponsiveMarkerOnBoard(GameObject boardObject) {
		BehaviourBuffer.Clear();
		try {
			boardObject.GetComponents(BehaviourBuffer);
			for (int i = 0; i < BehaviourBuffer.Count; i++) {
				MonoBehaviour mb = BehaviourBuffer[i];
				if (mb != null && IsResponsiveBehaviourName(mb.GetType().Name)) {
					return true;
				}
			}
			return false;
		} finally {
			BehaviourBuffer.Clear();
		}
	}

	private static bool IsScreenRootSupported(GameObject screen, RectTransform consoleScreenRect) =>
		HasResponsiveComponent(screen) || HasResponsiveLayout(screen, consoleScreenRect);

	private static bool HasResponsiveComponent(GameObject screen) {
		BehaviourBuffer.Clear();
		try {
			screen.GetComponentsInChildren(includeInactive: true, BehaviourBuffer);
			Transform screenTf = screen.transform;
			for (int i = 0; i < BehaviourBuffer.Count; i++) {
				MonoBehaviour mb = BehaviourBuffer[i];
				if (mb == null) {
					continue;
				}
				if (mb is AspectRatioFitter || mb is CanvasScaler || IsResponsiveBehaviourName(mb.GetType().Name)) {
					return true;
				}
				// Top-level LayoutGroups drive responsive resizing; deeper ones include vanilla ConfigDeviceList/ButtonGrid.
				if (mb is LayoutGroup && (mb.transform == screenTf || mb.transform.parent == screenTf)) {
					return true;
				}
			}
			return false;
		} finally {
			BehaviourBuffer.Clear();
		}
	}

	private static bool HasResponsiveLayout(GameObject screen, RectTransform consoleScreenRect) {
		if (screen.transform is not RectTransform screenRt) {
			return false;
		}

		if (screen.TryGetComponent<RawImage>(out _) && IsStretchedBothAxes(screenRt)) {
			return true;
		}

		if (IsExplicitNonSquareCanvas(screenRt, consoleScreenRect)) {
			return true;
		}

		for (int i = 0; i < screenRt.childCount; i++) {
			Transform child = screenRt.GetChild(i);
			if (child.gameObject.activeSelf
				&& child is RectTransform childRt
				&& IsResponsiveStretchedChild(childRt)) {
				return true;
			}
		}

		return false;
	}

	private static bool IsResponsiveBehaviourName(string typeName) =>
		typeName == ScalerTypeName
		|| typeName.IndexOf("ViewportScaler", StringComparison.OrdinalIgnoreCase) >= 0
		|| typeName.IndexOf("ScreenScaler", StringComparison.OrdinalIgnoreCase) >= 0
		|| typeName.IndexOf("ResponsiveScreen", StringComparison.OrdinalIgnoreCase) >= 0;

	private static bool IsStretchedBothAxes(RectTransform rt) =>
		rt.anchorMax.x - rt.anchorMin.x > 0.5f && rt.anchorMax.y - rt.anchorMin.y > 0.5f;

	private static bool IsResponsiveStretchedChild(RectTransform rt) {
		float spanX = rt.anchorMax.x - rt.anchorMin.x;
		float spanY = rt.anchorMax.y - rt.anchorMin.y;
		return spanX > 0.05f
			&& spanY > 0.05f
			&& rt.sizeDelta.x >= -MaxResponsiveInset
			&& rt.sizeDelta.y >= -MaxResponsiveInset;
	}

	private static bool IsExplicitNonSquareCanvas(RectTransform screenRt, RectTransform consoleScreenRect) {
		if (consoleScreenRect == null) {
			return false;
		}
		bool fixedAnchors = Mathf.Abs(screenRt.anchorMax.x - screenRt.anchorMin.x) < 0.01f
			&& Mathf.Abs(screenRt.anchorMax.y - screenRt.anchorMin.y) < 0.01f;
		if (!fixedAnchors) {
			return false;
		}

		Rect boardRect = screenRt.rect;
		Rect consoleRect = consoleScreenRect.rect;
		if (boardRect.width <= 100f || boardRect.height <= 100f || consoleRect.width <= 1f || consoleRect.height <= 1f) {
			return false;
		}

		float aspect = Mathf.Max(boardRect.width / boardRect.height, boardRect.height / boardRect.width);
		bool sameOrientation = (boardRect.width > boardRect.height) == (consoleRect.width > consoleRect.height);
		return aspect > 1.25f && sameOrientation;
	}
}
