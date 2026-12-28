using System;
using UnityEngine;

namespace JellyBlockBlast.UI
{
    /// <summary>
    /// Responsive layout controller respecting Screen.safeArea and adapting seamlessly between
    /// Portrait (9:16, 9:20), iPad/Square (3:4, 4:3), and Landscape (16:9, Desktop) at runtime,
    /// including HUD, 8x8 Board, 3-Button Booster Bar, Hold Slot, and 3-Piece Tray.
    /// </summary>
    public class ResponsiveLayoutController : MonoBehaviour
    {
        private const float LandscapeAspectThreshold = 1.15f;

        [Header("Layout Containers")]
        [SerializeField] private RectTransform safeAreaRoot;
        [SerializeField] private RectTransform hudContainer;
        [SerializeField] private RectTransform boardContainer;
        [SerializeField] private RectTransform boosterContainer;
        [SerializeField] private RectTransform holdContainer;
        [SerializeField] private RectTransform trayContainer;
        [SerializeField] private RectTransform[] traySlotRects = new RectTransform[3];

        [Header("Modal Overlays (Safe-Area Responsive)")]
        [SerializeField] private RoomDecorUI roomDecorUI;
        [SerializeField] private SettingsUI settingsUI;
        [SerializeField] private RectTransform shopCardRect;
        [SerializeField] private RectTransform menuCardRect;

        private int _lastScreenWidth = -1;
        private int _lastScreenHeight = -1;
        private Rect _lastSafeArea;
        private Vector2 _lastSafeRootSize;

        public bool IsLandscape { get; private set; }
        public event Action OnLayoutUpdated;

        public void SetReferences(
            RectTransform safeRoot,
            RectTransform hud,
            RectTransform board,
            RectTransform booster,
            RectTransform hold,
            RectTransform tray,
            RectTransform[] traySlots)
        {
            safeAreaRoot = safeRoot;
            hudContainer = hud;
            boardContainer = board;
            boosterContainer = booster;
            holdContainer = hold;
            trayContainer = tray;
            traySlotRects = traySlots;
        }

        public void SetModalReferences(RoomDecorUI decor, SettingsUI settings, RectTransform shopCard, RectTransform menuCard)
        {
            roomDecorUI = decor;
            settingsUI = settings;
            shopCardRect = shopCard;
            menuCardRect = menuCard;
        }

        public void Initialize()
        {
            ForceRebuildLayout();
        }

        private void Update()
        {
            if (Screen.width != _lastScreenWidth ||
                Screen.height != _lastScreenHeight ||
                Screen.safeArea != _lastSafeArea)
            {
                ForceRebuildLayout();
                return;
            }

            if (safeAreaRoot != null && safeAreaRoot.rect.size != _lastSafeRootSize)
            {
                ApplyLayoutToSafeRect();
            }
        }

        public void ForceRebuildLayout()
        {
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            _lastSafeArea = Screen.safeArea;

            ApplySafeAreaAnchors();
            Canvas.ForceUpdateCanvases();
            ApplyLayoutToSafeRect();
        }

        private void ApplySafeAreaAnchors()
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            Rect safe = Screen.safeArea;
            Vector2 anchorMin = new Vector2(
                Mathf.Clamp01(safe.x / Screen.width),
                Mathf.Clamp01(safe.y / Screen.height));
            Vector2 anchorMax = new Vector2(
                Mathf.Clamp01((safe.x + safe.width) / Screen.width),
                Mathf.Clamp01((safe.y + safe.height) / Screen.height));

            safeAreaRoot.anchorMin = anchorMin;
            safeAreaRoot.anchorMax = anchorMax;
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;
        }

        private void ApplyLayoutToSafeRect()
        {
            if (safeAreaRoot == null)
            {
                return;
            }

            Rect safeRect = safeAreaRoot.rect;
            _lastSafeRootSize = safeRect.size;
            if (safeRect.width < 10f || safeRect.height < 10f)
            {
                return;
            }

            float w = safeRect.width;
            float h = safeRect.height;
            float aspect = w / h;
            IsLandscape = aspect >= LandscapeAspectThreshold;

            if (!IsLandscape)
            {
                ApplyPortraitOrSquareLayout(w, h);
            }
            else
            {
                ApplyLandscapeLayout(w, h);
            }

            LayoutTraySlotsInsideTray();
            ApplyModalResponsiveSizing(w, h);
            Canvas.ForceUpdateCanvases();
            OnLayoutUpdated?.Invoke();
        }

        private void ApplyModalResponsiveSizing(float w, float h)
        {
            Vector2 safeSize = new Vector2(w, h);
            roomDecorUI?.ApplyResponsiveLayout(IsLandscape, safeSize);
            settingsUI?.ApplyResponsiveLayout(safeSize);

            if (shopCardRect != null)
            {
                float sw = Mathf.Clamp(w - 40f, 520f, 700f);
                float sh = Mathf.Clamp(h - 48f, 620f, 720f);
                shopCardRect.sizeDelta = new Vector2(sw, sh);
            }

            if (menuCardRect != null)
            {
                float mw = IsLandscape ? Mathf.Clamp(w - 140f, 640f, 820f) : Mathf.Clamp(w - 40f, 520f, 700f);
                float mh = IsLandscape ? Mathf.Clamp(h - 44f, 580f, 700f) : Mathf.Clamp(h - 48f, 660f, 780f);
                menuCardRect.sizeDelta = new Vector2(mw, mh);
            }
        }

        private void ApplyPortraitOrSquareLayout(float w, float h)
        {
            float pad = Mathf.Clamp(Mathf.Min(w, h) * 0.026f, 14f, 30f);
            float gap = Mathf.Clamp(pad * 0.68f, 10f, 18f);
            float usableW = w - pad * 2f;

            // Top HUD bar (Nav + Score/Best/Gold + Level Objective / Combo strip)
            float hudH = Mathf.Clamp(h * 0.135f, 134f, 192f);
            SetBoxFromTopLeft(hudContainer, w, h, pad, pad, usableW, hudH);

            // Bottom Dock: Hold Slot (left) + 3-Piece Tray (right)
            float dockH = Mathf.Clamp(h * 0.190f, 168f, 255f);
            float dockTopY = h - pad - dockH;

            float holdW = Mathf.Clamp(usableW * 0.245f, 140f, 210f);
            float trayW = usableW - holdW - gap;

            SetBoxFromTopLeft(holdContainer, w, h, pad, dockTopY, holdW, dockH);
            SetBoxFromTopLeft(trayContainer, w, h, pad + holdW + gap, dockTopY, trayW, dockH);

            // 3-Button Booster Bar directly above Bottom Dock
            float boosterH = Mathf.Clamp(h * 0.062f, 66f, 84f);
            float boosterTopY = dockTopY - gap - boosterH;
            SetBoxFromTopLeft(boosterContainer, w, h, pad, boosterTopY, usableW, boosterH);

            // Centered 8x8 Square Board strictly between Top HUD and Booster Bar
            float midTop = pad + hudH + gap;
            float midBottom = boosterTopY - gap;
            float availBoardH = Mathf.Max(120f, midBottom - midTop);
            float boardSize = Mathf.Min(usableW, availBoardH);

            float boardX = (w - boardSize) * 0.5f;
            float boardY = midTop + (availBoardH - boardSize) * 0.5f;
            SetBoxFromTopLeft(boardContainer, w, h, boardX, boardY, boardSize, boardSize);
        }

        private void ApplyLandscapeLayout(float w, float h)
        {
            float pad = Mathf.Clamp(Mathf.Min(w, h) * 0.030f, 16f, 32f);
            float gap = Mathf.Clamp(pad * 0.72f, 12f, 20f);
            float usableH = h - pad * 2f;

            // Left/Center: 8x8 Square Board
            float leftRegionW = (w - pad * 2f - gap) * 0.53f;
            float boardSize = Mathf.Min(leftRegionW, usableH);
            float boardX = pad + (leftRegionW - boardSize) * 0.5f;
            float boardY = pad + (usableH - boardSize) * 0.5f;
            SetBoxFromTopLeft(boardContainer, w, h, boardX, boardY, boardSize, boardSize);

            // Right Panel: HUD (top) -> Booster Bar -> Hold Slot -> 3-Piece Tray (bottom)
            float rightX = pad + leftRegionW + gap;
            float rightW = w - rightX - pad;

            float hudH = Mathf.Clamp(usableH * 0.21f, 134f, 178f);
            float boosterH = Mathf.Clamp(usableH * 0.11f, 66f, 82f);
            float holdH = Mathf.Clamp(usableH * 0.22f, 136f, 180f);
            float trayH = Mathf.Max(150f, usableH - hudH - boosterH - holdH - gap * 3f);

            float curY = pad;
            SetBoxFromTopLeft(hudContainer, w, h, rightX, curY, rightW, hudH);
            curY += hudH + gap;

            SetBoxFromTopLeft(boosterContainer, w, h, rightX, curY, rightW, boosterH);
            curY += boosterH + gap;

            float holdW = Mathf.Min(rightW, Mathf.Max(holdH * 1.15f, rightW * 0.48f));
            float holdX = rightX + (rightW - holdW) * 0.5f;
            SetBoxFromTopLeft(holdContainer, w, h, holdX, curY, holdW, holdH);
            curY += holdH + gap;

            SetBoxFromTopLeft(trayContainer, w, h, rightX, curY, rightW, trayH);
        }

        private void LayoutTraySlotsInsideTray()
        {
            if (trayContainer == null || traySlotRects == null || traySlotRects.Length == 0)
            {
                return;
            }

            Rect trayRect = trayContainer.rect;
            float innerPad = 12f;
            float gap = 10f;
            float usableW = Mathf.Max(60f, trayRect.width - innerPad * 2f - gap * (traySlotRects.Length - 1));
            float slotW = usableW / traySlotRects.Length;
            float slotH = Mathf.Max(60f, trayRect.height - innerPad * 2f);

            for (int i = 0; i < traySlotRects.Length; i++)
            {
                RectTransform slot = traySlotRects[i];
                if (slot == null)
                {
                    continue;
                }

                float left = innerPad + i * (slotW + gap);
                slot.anchorMin = new Vector2(0.5f, 0.5f);
                slot.anchorMax = new Vector2(0.5f, 0.5f);
                slot.pivot = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(slotW, slotH);

                float centerX = -trayRect.width * 0.5f + left + slotW * 0.5f;
                slot.anchoredPosition = new Vector2(centerX, 0f);
            }
        }

        private static void SetBoxFromTopLeft(
            RectTransform rt,
            float parentW,
            float parentH,
            float left,
            float top,
            float width,
            float height)
        {
            if (rt == null)
            {
                return;
            }

            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);

            float centerX = -parentW * 0.5f + left + width * 0.5f;
            float centerY = parentH * 0.5f - top - height * 0.5f;
            rt.anchoredPosition = new Vector2(centerX, centerY);
        }
    }
}
