using System;
using UnityEngine;

namespace JellyBlockBlast.UI
{
    /// <summary>
    /// Responsive layout controller respecting Screen.safeArea and adapting seamlessly between
    /// Portrait (9:16, 9:20), iPad/Square (3:4, 4:3), and Landscape (16:9, Desktop) at runtime.
    /// </summary>
    public class ResponsiveLayoutController : MonoBehaviour
    {
        private const float LandscapeAspectThreshold = 1.15f;

        [Header("Layout Containers")]
        [SerializeField] private RectTransform safeAreaRoot;
        [SerializeField] private RectTransform hudContainer;
        [SerializeField] private RectTransform boardContainer;
        [SerializeField] private RectTransform holdContainer;
        [SerializeField] private RectTransform trayContainer;
        [SerializeField] private RectTransform[] traySlotRects = new RectTransform[3];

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
            RectTransform hold,
            RectTransform tray,
            RectTransform[] traySlots)
        {
            safeAreaRoot = safeRoot;
            hudContainer = hud;
            boardContainer = board;
            holdContainer = hold;
            trayContainer = tray;
            traySlotRects = traySlots;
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
            Canvas.ForceUpdateCanvases();
            OnLayoutUpdated?.Invoke();
        }

        private void ApplyPortraitOrSquareLayout(float w, float h)
        {
            float pad = Mathf.Clamp(Mathf.Min(w, h) * 0.03f, 16f, 34f);
            float usableW = w - pad * 2f;

            // Top HUD bar (Score, Best, Gold + Combo strip)
            float hudH = Mathf.Clamp(h * 0.135f, 130f, 200f);
            SetBoxFromTopLeft(hudContainer, w, h, pad, pad, usableW, hudH);

            // Bottom Dock: Hold Slot (left) + 3-Piece Tray (right)
            float dockH = Mathf.Clamp(h * 0.215f, 185f, 285f);
            float dockTopY = h - pad - dockH;
            float gap = Mathf.Clamp(pad * 0.75f, 12f, 24f);

            float holdW = Mathf.Clamp(usableW * 0.245f, 145f, 220f);
            float trayW = usableW - holdW - gap;

            SetBoxFromTopLeft(holdContainer, w, h, pad, dockTopY, holdW, dockH);
            SetBoxFromTopLeft(trayContainer, w, h, pad + holdW + gap, dockTopY, trayW, dockH);

            // Centered 8x8 Square Board strictly between Top HUD and Bottom Dock
            float midTop = pad + hudH + gap;
            float midBottom = dockTopY - gap;
            float availBoardH = Mathf.Max(120f, midBottom - midTop);
            float availBoardW = usableW;
            float boardSize = Mathf.Min(availBoardW, availBoardH);

            float boardX = (w - boardSize) * 0.5f;
            float boardY = midTop + (availBoardH - boardSize) * 0.5f;
            SetBoxFromTopLeft(boardContainer, w, h, boardX, boardY, boardSize, boardSize);
        }

        private void ApplyLandscapeLayout(float w, float h)
        {
            float pad = Mathf.Clamp(Mathf.Min(w, h) * 0.035f, 18f, 36f);
            float gap = Mathf.Clamp(pad * 0.85f, 16f, 30f);
            float usableH = h - pad * 2f;

            // Left/Center: 8x8 Square Board
            float leftRegionW = (w - pad * 2f - gap) * 0.54f;
            float boardSize = Mathf.Min(leftRegionW, usableH);
            float boardX = pad + (leftRegionW - boardSize) * 0.5f;
            float boardY = pad + (usableH - boardSize) * 0.5f;
            SetBoxFromTopLeft(boardContainer, w, h, boardX, boardY, boardSize, boardSize);

            // Right Panel: HUD (top) -> Hold Slot (middle) -> 3-Piece Tray (bottom)
            float rightX = pad + leftRegionW + gap;
            float rightW = w - rightX - pad;

            float hudH = Mathf.Clamp(usableH * 0.23f, 130f, 195f);
            float holdH = Mathf.Clamp(usableH * 0.26f, 145f, 220f);
            float trayH = Mathf.Max(160f, usableH - hudH - holdH - gap * 2f);

            SetBoxFromTopLeft(hudContainer, w, h, rightX, pad, rightW, hudH);

            // Center Hold Slot horizontally inside right panel with nice proportions
            float holdW = Mathf.Min(rightW, Mathf.Max(holdH * 1.15f, rightW * 0.52f));
            float holdX = rightX + (rightW - holdW) * 0.5f;
            SetBoxFromTopLeft(holdContainer, w, h, holdX, pad + hudH + gap, holdW, holdH);

            SetBoxFromTopLeft(trayContainer, w, h, rightX, pad + hudH + gap + holdH + gap, rightW, trayH);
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
