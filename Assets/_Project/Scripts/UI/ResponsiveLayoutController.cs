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
        [SerializeField] private MainMenuUI mainMenuUI;
        [SerializeField] private TutorialUI tutorialUI;
        [SerializeField] private ReviveUI reviveUI;
        [SerializeField] private QuestsChestUI questsChestUI;
        [SerializeField] private RectTransform shopCardRect;
        [SerializeField] private RectTransform menuCardRect;

        public RectTransform TrayContainerRect => trayContainer;
        public RectTransform HoldContainerRect => holdContainer;
        public RectTransform BoosterContainerRect => boosterContainer;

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

        public void SetTutorialReference(TutorialUI tut)
        {
            tutorialUI = tut;
        }

        public void SetPhase9BModalReferences(ReviveUI rev, QuestsChestUI quests)
        {
            reviveUI = rev;
            questsChestUI = quests;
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

        private static float SafeClamp(float avail, float preferredMin, float max)
        {
            float safeAvail = Mathf.Max(120f, avail);
            return Mathf.Clamp(safeAvail, Mathf.Min(preferredMin, safeAvail), max);
        }

        private void ApplyModalResponsiveSizing(float w, float h)
        {
            Vector2 safeSize = new Vector2(w, h);
            roomDecorUI?.ApplyResponsiveLayout(IsLandscape, safeSize);
            settingsUI?.ApplyResponsiveLayout(safeSize);
            if (mainMenuUI == null && menuCardRect != null)
            {
                mainMenuUI = menuCardRect.GetComponentInParent<MainMenuUI>();
            }
            mainMenuUI?.ApplyLevelSelectResponsiveLayout(IsLandscape, safeSize);
            tutorialUI?.ApplyResponsiveLayout(IsLandscape);
            reviveUI?.ApplyResponsiveLayout(safeSize);
            questsChestUI?.ApplyResponsiveLayout(safeSize);

            if (shopCardRect != null)
            {
                float sw = SafeClamp(w - 40f, 520f, 700f);
                float sh = SafeClamp(h - 48f, 620f, 720f);
                shopCardRect.sizeDelta = new Vector2(sw, sh);
            }

            if (menuCardRect != null)
            {
                float sw = IsLandscape ? SafeClamp(w - 140f, 640f, 820f) : SafeClamp(w - 40f, 520f, 700f);
                float sh = IsLandscape ? SafeClamp(h - 44f, 580f, 700f) : SafeClamp(h - 48f, 660f, 780f);
                menuCardRect.sizeDelta = new Vector2(sw, sh);
            }
        }

        private void ApplyPortraitOrSquareLayout(float w, float h)
        {
            float pad = Mathf.Clamp(Mathf.Min(w, h) * 0.026f, 14f, 30f);
            float gap = Mathf.Clamp(pad * 0.72f, 14f, 20f);
            float usableW = w - pad * 2f;

            // 3-band HUD bar (Top Nav+Stats, Middle Fever+Combo, Bottom Objective)
            float hudH = Mathf.Clamp(h * 0.155f, 152f, 214f);
            float dockH = Mathf.Clamp(h * 0.185f, 162f, 245f);
            float boosterH = Mathf.Clamp(h * 0.060f, 64f, 82f);

            float dockTopY = h - pad - dockH;
            float boosterTopY = dockTopY - gap - boosterH;

            // Compute centered 8x8 Square Board FIRST so iPad/Square content column aligns cohesively
            float midTop = pad + hudH + gap;
            float midBottom = boosterTopY - gap;
            float availBoardH = Mathf.Max(120f, midBottom - midTop);
            float boardSize = Mathf.Min(usableW, availBoardH);

            float contentW = Mathf.Min(usableW, boardSize + 140f);
            float contentX = (w - contentW) * 0.5f;

            SetBoxFromTopLeft(hudContainer, w, h, contentX, pad, contentW, hudH);

            float holdW = Mathf.Clamp(contentW * 0.245f, 136f, 210f);
            float trayW = contentW - holdW - gap;

            SetBoxFromTopLeft(holdContainer, w, h, contentX, dockTopY, holdW, dockH);
            SetBoxFromTopLeft(trayContainer, w, h, contentX + holdW + gap, dockTopY, trayW, dockH);
            SetBoxFromTopLeft(boosterContainer, w, h, contentX, boosterTopY, contentW, boosterH);

            float boardX = (w - boardSize) * 0.5f;
            float boardY = midTop + (availBoardH - boardSize) * 0.5f;
            SetBoxFromTopLeft(boardContainer, w, h, boardX, boardY, boardSize, boardSize);
        }

        private void ApplyLandscapeLayout(float w, float h)
        {
            float pad = Mathf.Clamp(Mathf.Min(w, h) * 0.030f, 16f, 32f);
            float gap = Mathf.Clamp(pad * 0.72f, 14f, 20f);
            float usableH = h - pad * 2f;

            // Left/Center: 8x8 Square Board (with clean margin for Fever glow border)
            float leftRegionW = (w - pad * 2f - gap) * 0.52f;
            float boardSize = Mathf.Min(leftRegionW - 6f, usableH - 6f);
            float boardX = pad + (leftRegionW - boardSize) * 0.5f;
            float boardY = pad + (usableH - boardSize) * 0.5f;
            SetBoxFromTopLeft(boardContainer, w, h, boardX, boardY, boardSize, boardSize);

            // Right Panel: HUD (top) -> Booster Bar -> Hold Slot -> 3-Piece Tray (bottom)
            // Guarantee hudH + boosterH + holdH + trayH + gap * 3f <= usableH even on compact landscape phones
            float rightX = pad + leftRegionW + gap;
            float rightW = w - rightX - pad;

            float hudH = Mathf.Clamp(usableH * 0.24f, 146f, 196f);
            float boosterH = Mathf.Clamp(usableH * 0.105f, 62f, 80f);
            float holdH = Mathf.Clamp(usableH * 0.21f, 124f, 172f);
            float minTrayH = Mathf.Min(150f, usableH * 0.30f);

            float topBudget = usableH - gap * 3f - minTrayH;
            float topSum = hudH + boosterH + holdH;
            if (topSum > topBudget && topSum > 1f)
            {
                float scale = Mathf.Clamp(topBudget / topSum, 0.50f, 1f);
                hudH *= scale;
                boosterH *= scale;
                holdH *= scale;
            }

            float trayH = Mathf.Max(80f, usableH - hudH - boosterH - holdH - gap * 3f);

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
