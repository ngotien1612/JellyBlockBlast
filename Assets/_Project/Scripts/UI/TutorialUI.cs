using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.UI
{
    /// <summary>
    /// Interactive 3-step onboarding tutorial overlay (Step 1: Place a Piece, Step 2: Hold Slot, Step 3: Boosters & Fever x3).
    /// Non-blocking visual cues (raycastTarget = false) track live UI RectTransforms cleanly across Portrait, Landscape, and iPad.
    /// </summary>
    public class TutorialUI : MonoBehaviour
    {
        [Header("Scene References (Auto-built if null)")]
        [SerializeField] private RectTransform overlayRoot;
        [SerializeField] private RectTransform bannerRect;
        [SerializeField] private Text stepTagText;
        [SerializeField] private Text instructionText;
        [SerializeField] private Button skipButton;
        [SerializeField] private Button actionButton;
        [SerializeField] private Image actionButtonBg;
        [SerializeField] private Text actionButtonLabel;

        [SerializeField] private RectTransform primaryHighlightRect;
        [SerializeField] private Image[] primaryHighlightEdges;
        [SerializeField] private RectTransform secondaryHighlightRect;
        [SerializeField] private Image[] secondaryHighlightEdges;
        [SerializeField] private RectTransform pointerRect;
        [SerializeField] private Image pointerBg;
        [SerializeField] private Text pointerText;

        private GridManager _grid;
        private BlockSpawner _spawner;
        private RectTransform _hudContainerRect;
        private RectTransform _trayRect;
        private RectTransform _holdRect;
        private RectTransform _boosterRect;
        private RectTransform _feverRect;

        private Action _onCompleted;
        private bool _isBuilt;
        private bool _isActive;
        private int _currentStep; // 0 = inactive, 1, 2, 3
        private bool _isLandscape;
        private float _animTime;
        private bool _subscribedLoc;
        private Text _skipButtonLabel;

        public bool IsActive => _isActive;
        public int CurrentStep => _currentStep;

        public void SetReferences(
            RectTransform root,
            RectTransform banner,
            Text stepTag,
            Text instruction,
            Button skipBtn,
            Button actBtn,
            Image actBg,
            Text actLbl,
            RectTransform primaryHl,
            Image[] primaryEdges,
            RectTransform secondaryHl,
            Image[] secondaryEdges,
            RectTransform ptr,
            Image ptrBg,
            Text ptrTxt)
        {
            overlayRoot = root;
            bannerRect = banner;
            stepTagText = stepTag;
            instructionText = instruction;
            skipButton = skipBtn;
            actionButton = actBtn;
            actionButtonBg = actBg;
            actionButtonLabel = actLbl;
            primaryHighlightRect = primaryHl;
            primaryHighlightEdges = primaryEdges;
            secondaryHighlightRect = secondaryHl;
            secondaryHighlightEdges = secondaryEdges;
            pointerRect = ptr;
            pointerBg = ptrBg;
            pointerText = ptrTxt;
            _isBuilt = root != null && banner != null && primaryHl != null && ptr != null;
        }

        public void Initialize(
            BoardThemeSO theme,
            GridManager grid,
            BlockSpawner spawner,
            RectTransform trayRect,
            RectTransform holdRect,
            RectTransform boosterRect,
            RectTransform feverRect,
            Action onCompleted)
        {
            _grid = grid;
            _spawner = spawner;
            _trayRect = trayRect;
            _holdRect = holdRect;
            _boosterRect = boosterRect;
            _feverRect = feverRect;
            _hudContainerRect = feverRect != null ? feverRect.parent as RectTransform : null;
            _onCompleted = onCompleted;

            EnsureBuilt(theme);
            ApplyWarmAllAgesCardStyle();

            if (skipButton != null)
            {
                skipButton.onClick.RemoveAllListeners();
                skipButton.onClick.AddListener(CompleteTutorial);
            }

            if (actionButton != null)
            {
                actionButton.onClick.RemoveAllListeners();
                actionButton.onClick.AddListener(HandleActionButtonClicked);
            }

            if (_skipButtonLabel == null && skipButton != null)
            {
                Transform lbl = skipButton.transform.Find("Label") ?? skipButton.transform.Find("Text");
                _skipButtonLabel = lbl != null ? lbl.GetComponent<Text>() : skipButton.GetComponentInChildren<Text>(true);
            }

            if (!_subscribedLoc)
            {
                Loc.OnLanguageChanged += RefreshLocalizedTexts;
                _subscribedLoc = true;
            }
            RefreshLocalizedTexts();

            HideWithoutCompleting();
        }

        private void OnDestroy()
        {
            if (_subscribedLoc)
            {
                Loc.OnLanguageChanged -= RefreshLocalizedTexts;
                _subscribedLoc = false;
            }
        }

        public void RefreshLocalizedTexts()
        {
            if (_skipButtonLabel != null)
            {
                _skipButtonLabel.text = Loc.Get("tut.skip");
            }
            if (_isActive && _currentStep >= 1)
            {
                SetStep(_currentStep);
            }
        }

        public void RefreshTargetRects(RectTransform feverRect)
        {
            if (feverRect != null)
            {
                _feverRect = feverRect;
                if (_feverRect.parent is RectTransform hudRt)
                {
                    _hudContainerRect = hudRt;
                }
            }
        }

        public void NotifyBoosterActivated()
        {
            if (_isActive && _currentStep >= 3)
            {
                CompleteTutorial();
            }
        }

        public void StartTutorial()
        {
            if (!_isBuilt) return;
            _isActive = true;
            _animTime = 0f;
            if (overlayRoot != null) overlayRoot.gameObject.SetActive(true);
            SetStep(1);
        }

        public void HideWithoutCompleting()
        {
            _isActive = false;
            _currentStep = 0;
            if (overlayRoot != null) overlayRoot.gameObject.SetActive(false);
        }

        public void NotifyPiecePlacedOnBoard()
        {
            if (_isActive && _currentStep == 1)
            {
                SetStep(2);
            }
        }

        public void NotifyPieceDroppedOnHold()
        {
            if (_isActive && _currentStep == 2)
            {
                SetStep(3);
            }
        }

        public void CompleteTutorial()
        {
            if (!_isActive && _currentStep == 0)
            {
                return;
            }

            _isActive = false;
            _currentStep = 0;
            if (overlayRoot != null) overlayRoot.gameObject.SetActive(false);
            _onCompleted?.Invoke();
        }

        public void ApplyResponsiveLayout(bool isLandscape)
        {
            _isLandscape = isLandscape;
            if (bannerRect == null || overlayRoot == null) return;

            PositionBannerCleanlyBelowHud(isLandscape);

            if (_isActive)
            {
                UpdateDynamicTracking(0f);
            }
        }

        private void PositionBannerCleanlyBelowHud(bool isLandscape)
        {
            if (bannerRect == null || overlayRoot == null) return;

            if (_hudContainerRect == null && _feverRect != null)
            {
                _hudContainerRect = _feverRect.parent as RectTransform;
            }

            Rect ovRect = overlayRoot.rect;
            if (ovRect.width < 10f || ovRect.height < 10f)
            {
                return;
            }

            bannerRect.anchorMin = new Vector2(0.5f, 0.5f);
            bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
            bannerRect.pivot = new Vector2(0.5f, 1.0f);

            if (!isLandscape)
            {
                // Portrait & iPad: position cleanly 12px BELOW HudContainer / ObjectiveBanner
                // so HOME / SCORE / GOLD, FeverMeterBar (and its yellow highlight frame), and ObjectiveBanner are 100% uncovered!
                float topLocalY = ovRect.yMax - 230f;
                if (_hudContainerRect != null && _hudContainerRect.gameObject.activeInHierarchy)
                {
                    _hudContainerRect.GetWorldCorners(_cornersBuf);
                    Vector2 hudBottomLeft = overlayRoot.InverseTransformPoint(_cornersBuf[0]);
                    topLocalY = hudBottomLeft.y - 12f;
                }

                float cardW = Mathf.Min(ovRect.width - 36f, 690f);
                float cardH = 92f;
                bannerRect.sizeDelta = new Vector2(Mathf.Max(260f, cardW), cardH);
                bannerRect.anchoredPosition = new Vector2(0f, topLocalY);
            }
            else
            {
                // Landscape:
                // In Steps 1 & 2, place right below HudContainer on the right column (above Hold/Tray, clear of board & HUD).
                // In Step 3 (when BoosterContainer & FeverMeterBar on the right column are highlighted), place neatly at the top
                // of the left column so zero HUD, zero Fever highlight, and zero Booster highlight ever overlap or peek behind!
                if (_currentStep == 3 && _grid != null && _grid.BoardFrameRect != null)
                {
                    _grid.BoardFrameRect.GetWorldCorners(_cornersBuf);
                    Vector2 bMin = overlayRoot.InverseTransformPoint(_cornersBuf[0]);
                    Vector2 bMax = overlayRoot.InverseTransformPoint(_cornersBuf[2]);
                    float leftColCenterX = (bMin.x + bMax.x) * 0.5f;
                    float cardW = Mathf.Clamp((bMax.x - bMin.x) * 1.02f, 360f, 680f);
                    bannerRect.sizeDelta = new Vector2(cardW, 90f);
                    bannerRect.anchoredPosition = new Vector2(leftColCenterX, Mathf.Min(ovRect.yMax - 12f, bMax.y));
                }
                else if (_hudContainerRect != null && _hudContainerRect.gameObject.activeInHierarchy)
                {
                    _hudContainerRect.GetWorldCorners(_cornersBuf);
                    Vector2 hMin = overlayRoot.InverseTransformPoint(_cornersBuf[0]);
                    Vector2 hMax = overlayRoot.InverseTransformPoint(_cornersBuf[2]);
                    float rightCenterX = (hMin.x + hMax.x) * 0.5f;
                    float cardW = Mathf.Clamp(hMax.x - hMin.x, 320f, 640f);
                    bannerRect.sizeDelta = new Vector2(cardW, 88f);
                    bannerRect.anchoredPosition = new Vector2(rightCenterX, hMin.y - 8f);
                }
                else
                {
                    bannerRect.sizeDelta = new Vector2(520f, 90f);
                    bannerRect.anchoredPosition = new Vector2(ovRect.width * 0.24f, ovRect.yMax - 190f);
                }
            }
        }

        private void ApplyWarmAllAgesCardStyle()
        {
            if (bannerRect != null)
            {
                Image banImg = bannerRect.GetComponent<Image>();
                if (banImg != null)
                {
                    banImg.sprite = null;
                    banImg.type = Image.Type.Simple;
                    banImg.color = new Color(0.24f, 0.18f, 0.44f, 1.00f);
                }
                Outline ol = bannerRect.GetComponent<Outline>();
                if (ol == null) ol = bannerRect.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(1.00f, 0.84f, 0.38f, 0.96f);
                ol.effectDistance = new Vector2(2f, -2f);

                Shadow sh = bannerRect.GetComponent<Shadow>();
                if (sh == null) sh = bannerRect.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.07f, 0.04f, 0.15f, 0.58f);
                sh.effectDistance = new Vector2(0f, -5f);
            }

            UIFontProvider.ApplyToText(stepTagText, isDisplay: true);
            UIFontProvider.ApplyToText(instructionText, isDisplay: false);
            UIFontProvider.ApplyToText(actionButtonLabel, isDisplay: true);
            UIFontProvider.ApplyToText(pointerText, isDisplay: true);
            if (_skipButtonLabel != null) UIFontProvider.ApplyToText(_skipButtonLabel, isDisplay: true);

            if (skipButton != null)
            {
                Image skipBg = skipButton.GetComponent<Image>();
                if (skipBg != null) skipBg.color = new Color(0.92f, 0.36f, 0.48f, 0.98f);
            }

            if (instructionText != null)
            {
                RectTransform insRt = instructionText.rectTransform;
                insRt.anchorMin = new Vector2(0.03f, 0.15f);
                insRt.anchorMax = new Vector2(0.74f, 0.48f);
                insRt.offsetMin = Vector2.zero;
                insRt.offsetMax = Vector2.zero;
                instructionText.resizeTextForBestFit = true;
                instructionText.resizeTextMinSize = 11;
                instructionText.resizeTextMaxSize = 18;
            }
        }

        private void HandleActionButtonClicked()
        {
            if (!_isActive) return;

            if (_currentStep == 2)
            {
                SetStep(3);
            }
            else if (_currentStep >= 3)
            {
                CompleteTutorial();
            }
        }

        private void SetStep(int step)
        {
            _currentStep = step;
            _animTime = 0f;

            if (_skipButtonLabel != null)
            {
                _skipButtonLabel.text = Loc.Get("tut.skip");
            }

            if (stepTagText != null)
            {
                stepTagText.text = Loc.Format("tut.step_fmt", step);
            }

            if (step == 1)
            {
                if (instructionText != null)
                {
                    instructionText.text = Loc.Get("tut.step1");
                }
                if (actionButton != null) actionButton.gameObject.SetActive(false);
                if (pointerRect != null) pointerRect.gameObject.SetActive(true);
                if (secondaryHighlightRect != null) secondaryHighlightRect.gameObject.SetActive(true);
            }
            else if (step == 2)
            {
                if (instructionText != null)
                {
                    instructionText.text = Loc.Get("tut.step2");
                }
                if (actionButton != null)
                {
                    actionButton.gameObject.SetActive(true);
                    if (actionButtonBg != null) actionButtonBg.color = new Color(0.22f, 0.54f, 0.88f, 1f);
                    if (actionButtonLabel != null) actionButtonLabel.text = Loc.Get("tut.next");
                }
                if (pointerRect != null) pointerRect.gameObject.SetActive(true);
                if (secondaryHighlightRect != null) secondaryHighlightRect.gameObject.SetActive(true);
            }
            else
            {
                if (instructionText != null)
                {
                    instructionText.text = Loc.Get("tut.step3");
                }
                if (actionButton != null)
                {
                    actionButton.gameObject.SetActive(true);
                    if (actionButtonBg != null) actionButtonBg.color = new Color(0.18f, 0.80f, 0.44f, 1f);
                    if (actionButtonLabel != null) actionButtonLabel.text = Loc.Get("tut.got_it");
                }
                if (pointerRect != null) pointerRect.gameObject.SetActive(false);
                if (secondaryHighlightRect != null) secondaryHighlightRect.gameObject.SetActive(_feverRect != null);
            }

            ApplyResponsiveLayout(_isLandscape);
            UpdateDynamicTracking(0f);
        }

        private void Update()
        {
            if (!_isActive)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            _animTime += dt;
            UpdateDynamicTracking(dt);
        }

        private void UpdateDynamicTracking(float dt)
        {
            if (overlayRoot == null) return;
            PositionBannerCleanlyBelowHud(_isLandscape);

            float pulse = 0.5f + 0.5f * Mathf.Sin(_animTime * 5.2f);
            Color primaryCol = Color.Lerp(
                new Color(0.26f, 0.88f, 1.00f, 0.72f),
                new Color(1.00f, 0.88f, 0.28f, 1.00f),
                pulse);
            Color secondaryCol = Color.Lerp(
                new Color(1.00f, 0.42f, 0.78f, 0.68f),
                new Color(1.00f, 0.88f, 0.28f, 0.98f),
                pulse);

            if (_currentStep == 1)
            {
                // Highlight Tray + Board
                TrackRect(primaryHighlightRect, _trayRect, 5f);
                TrackRect(secondaryHighlightRect, _grid != null ? _grid.BoardFrameRect : null, 5f);
                TintEdges(primaryHighlightEdges, primaryCol);
                TintEdges(secondaryHighlightEdges, secondaryCol);

                if (pointerRect != null && TryGetStep1Endpoints(out Vector3 fromW, out Vector3 toW))
                {
                    AnimateSlidingPointer(fromW, toW, ">>");
                }
            }
            else if (_currentStep == 2)
            {
                // Highlight Hold Slot (primary) + Tray (secondary)
                TrackRect(primaryHighlightRect, _holdRect, 5f);
                TrackRect(secondaryHighlightRect, _trayRect, 5f);
                TintEdges(primaryHighlightEdges, primaryCol);
                TintEdges(secondaryHighlightEdges, secondaryCol);

                if (pointerRect != null && TryGetFirstActiveTrayWorld(out Vector3 fromW) && _holdRect != null)
                {
                    AnimateSlidingPointer(fromW, _holdRect.position, Loc.Get("tut.hold_ptr"));
                }
            }
            else if (_currentStep == 3)
            {
                // Highlight Booster Bar + Fever Meter Bar
                TrackRect(primaryHighlightRect, _boosterRect, 5f);
                TrackRect(secondaryHighlightRect, _feverRect, 4f);
                TintEdges(primaryHighlightEdges, primaryCol);
                TintEdges(secondaryHighlightEdges, secondaryCol);
            }
        }

        private void AnimateSlidingPointer(Vector3 fromWorld, Vector3 toWorld, string badgeText)
        {
            Vector2 fromLocal = overlayRoot.InverseTransformPoint(fromWorld);
            Vector2 toLocal = overlayRoot.InverseTransformPoint(toWorld);

            const float cycle = 1.55f;
            float phase = Mathf.Repeat(_animTime, cycle) / cycle;

            float moveT = Mathf.Clamp01(phase / 0.74f);
            float ease = moveT * moveT * (3f - 2f * moveT);

            Vector2 mid = (fromLocal + toLocal) * 0.5f + new Vector2(0f, 36f);
            float inv = 1f - ease;
            Vector2 pos = inv * inv * fromLocal + 2f * inv * ease * mid + ease * ease * toLocal;

            pointerRect.anchoredPosition = pos;
            float alpha = phase < 0.10f ? (phase / 0.10f) : (phase > 0.82f ? (1f - (phase - 0.82f) / 0.18f) : 1f);
            float scale = phase > 0.74f ? Mathf.Lerp(1.0f, 1.18f, Mathf.PingPong((phase - 0.74f) * 8f, 1f)) : 1.0f;
            pointerRect.localScale = new Vector3(scale, scale, 1f);

            if (pointerBg != null)
            {
                pointerBg.color = new Color(0.18f, 0.84f, 1.00f, 0.94f * alpha);
            }
            if (pointerText != null)
            {
                pointerText.text = badgeText;
                pointerText.color = new Color(0.04f, 0.10f, 0.22f, alpha);
            }
        }

        private bool TryGetStep1Endpoints(out Vector3 fromWorld, out Vector3 toWorld)
        {
            fromWorld = Vector3.zero;
            toWorld = _grid != null && _grid.GridAreaRect != null ? _grid.GridAreaRect.position : Vector3.zero;

            if (_spawner == null) return false;
            for (int i = 0; i < BlockSpawner.TraySlotCount; i++)
            {
                BlockPieceInstance piece = _spawner.GetPiece(i);
                RectTransform slotRt = _spawner.GetSlotRect(i);
                if (piece == null || slotRt == null) continue;

                fromWorld = slotRt.position;

                // Pick a valid placement cell near center of board if available
                if (_grid != null)
                {
                    int bestCol = -1, bestRow = -1;
                    float bestDist = float.MaxValue;
                    for (int r = 0; r <= GridManager.GridSize - piece.Shape.Height; r++)
                    {
                        for (int c = 0; c <= GridManager.GridSize - piece.Shape.Width; c++)
                        {
                            if (!_grid.CanPlace(piece.Shape, c, r)) continue;
                            float cx = c + (piece.Shape.Width - 1) * 0.5f - 3.5f;
                            float cy = r + (piece.Shape.Height - 1) * 0.5f - 3.5f;
                            float d = cx * cx + cy * cy;
                            if (d < bestDist)
                            {
                                bestDist = d;
                                bestCol = c;
                                bestRow = r;
                            }
                        }
                    }

                    if (bestCol >= 0)
                    {
                        toWorld = _grid.GetCellWorldPosition(bestCol, bestRow);
                    }
                }
                return true;
            }

            return false;
        }

        private bool TryGetFirstActiveTrayWorld(out Vector3 pos)
        {
            pos = _trayRect != null ? _trayRect.position : Vector3.zero;
            if (_spawner == null) return _trayRect != null;

            for (int i = 0; i < BlockSpawner.TraySlotCount; i++)
            {
                if (_spawner.GetPiece(i) != null && _spawner.GetSlotRect(i) != null)
                {
                    pos = _spawner.GetSlotRect(i).position;
                    return true;
                }
            }
            return _trayRect != null;
        }

        private readonly Vector3[] _cornersBuf = new Vector3[4];

        private void TrackRect(RectTransform frame, RectTransform target, float pad)
        {
            if (frame == null) return;
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                frame.gameObject.SetActive(false);
                return;
            }

            if (!frame.gameObject.activeSelf) frame.gameObject.SetActive(true);
            target.GetWorldCorners(_cornersBuf);

            Vector2 min = overlayRoot.InverseTransformPoint(_cornersBuf[0]);
            Vector2 max = min;
            for (int i = 1; i < 4; i++)
            {
                Vector2 pt = overlayRoot.InverseTransformPoint(_cornersBuf[i]);
                min.x = Mathf.Min(min.x, pt.x);
                min.y = Mathf.Min(min.y, pt.y);
                max.x = Mathf.Max(max.x, pt.x);
                max.y = Mathf.Max(max.y, pt.y);
            }

            frame.anchorMin = new Vector2(0.5f, 0.5f);
            frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.pivot = new Vector2(0.5f, 0.5f);
            frame.anchoredPosition = (min + max) * 0.5f;
            frame.sizeDelta = new Vector2(
                Mathf.Max(20f, (max.x - min.x) + pad * 2f),
                Mathf.Max(20f, (max.y - min.y) + pad * 2f));
        }

        private static void TintEdges(Image[] edges, Color c)
        {
            if (edges == null) return;
            for (int i = 0; i < edges.Length; i++)
            {
                if (edges[i] != null) edges[i].color = c;
            }
        }

        private void EnsureBuilt(BoardThemeSO theme)
        {
            if (overlayRoot != null && bannerRect != null && primaryHighlightRect != null && pointerRect != null)
            {
                _isBuilt = true;
                return;
            }

            Sprite panelSp = theme != null ? theme.roundedPanelSprite : null;
            Sprite circleSp = theme != null ? theme.circleParticleSprite : null;
            Font font = UIFontProvider.DisplayFont;

            overlayRoot = GetComponent<RectTransform>();
            if (overlayRoot == null) overlayRoot = gameObject.AddComponent<RectTransform>();
            overlayRoot.anchorMin = Vector2.zero;
            overlayRoot.anchorMax = Vector2.one;
            overlayRoot.offsetMin = Vector2.zero;
            overlayRoot.offsetMax = Vector2.zero;

            // Hollow highlight frames (raycastTarget = false)
            primaryHighlightRect = BuildHollowFrame(overlayRoot, "PrimaryHighlightFrame", 5f, out primaryHighlightEdges);
            secondaryHighlightRect = BuildHollowFrame(overlayRoot, "SecondaryHighlightFrame", 4f, out secondaryHighlightEdges);

            // Sliding pointer badge (raycastTarget = false)
            var ptrGo = new GameObject("SlidingPointer", typeof(RectTransform), typeof(Image));
            ptrGo.transform.SetParent(overlayRoot, false);
            pointerRect = ptrGo.GetComponent<RectTransform>();
            pointerRect.anchorMin = new Vector2(0.5f, 0.5f);
            pointerRect.anchorMax = new Vector2(0.5f, 0.5f);
            pointerRect.pivot = new Vector2(0.5f, 0.5f);
            pointerRect.sizeDelta = new Vector2(68f, 44f);
            pointerBg = ptrGo.GetComponent<Image>();
            pointerBg.sprite = panelSp != null ? panelSp : circleSp;
            pointerBg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
            pointerBg.color = new Color(0.18f, 0.84f, 1.00f, 0.95f);
            pointerBg.raycastTarget = false;

            var ptrTxtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            ptrTxtGo.transform.SetParent(pointerRect, false);
            var ptrTxtRt = ptrTxtGo.GetComponent<RectTransform>();
            ptrTxtRt.anchorMin = Vector2.zero;
            ptrTxtRt.anchorMax = Vector2.one;
            ptrTxtRt.offsetMin = Vector2.zero;
            ptrTxtRt.offsetMax = Vector2.zero;
            pointerText = ptrTxtGo.GetComponent<Text>();
            pointerText.font = font;
            pointerText.fontStyle = FontStyle.Bold;
            pointerText.fontSize = 18;
            pointerText.resizeTextForBestFit = true;
            pointerText.resizeTextMinSize = 11;
            pointerText.resizeTextMaxSize = 19;
            pointerText.alignment = TextAnchor.MiddleCenter;
            pointerText.text = ">>";
            pointerText.raycastTarget = false;

            // Floating Instruction Banner Card
            var banGo = new GameObject("TutorialBanner", typeof(RectTransform), typeof(Image));
            banGo.transform.SetParent(overlayRoot, false);
            bannerRect = banGo.GetComponent<RectTransform>();
            var banImg = banGo.GetComponent<Image>();
            banImg.sprite = panelSp;
            banImg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
            banImg.color = new Color(0.09f, 0.12f, 0.26f, 1.00f);

            // Step Tag Pill (top-left of banner)
            var tagGo = new GameObject("StepTag", typeof(RectTransform), typeof(Image));
            tagGo.transform.SetParent(bannerRect, false);
            var tagRt = tagGo.GetComponent<RectTransform>();
            tagRt.anchorMin = new Vector2(0.025f, 0.56f);
            tagRt.anchorMax = new Vector2(0.24f, 0.90f);
            tagRt.offsetMin = Vector2.zero;
            tagRt.offsetMax = Vector2.zero;
            var tagBg = tagGo.GetComponent<Image>();
            tagBg.sprite = panelSp;
            tagBg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
            tagBg.color = new Color(0.18f, 0.72f, 0.96f, 1f);
            tagBg.raycastTarget = false;

            var tagTxtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tagTxtGo.transform.SetParent(tagRt, false);
            var tagTxtRt = tagTxtGo.GetComponent<RectTransform>();
            tagTxtRt.anchorMin = Vector2.zero;
            tagTxtRt.anchorMax = Vector2.one;
            tagTxtRt.offsetMin = Vector2.zero;
            tagTxtRt.offsetMax = Vector2.zero;
            stepTagText = tagTxtGo.GetComponent<Text>();
            stepTagText.font = font;
            stepTagText.fontStyle = FontStyle.Bold;
            stepTagText.fontSize = 17;
            stepTagText.resizeTextForBestFit = true;
            stepTagText.resizeTextMinSize = 11;
            stepTagText.resizeTextMaxSize = 18;
            stepTagText.alignment = TextAnchor.MiddleCenter;
            stepTagText.color = new Color(0.04f, 0.10f, 0.20f, 1f);
            stepTagText.text = "STEP 1/3";
            stepTagText.raycastTarget = false;

            // SKIP Button (top-right of banner)
            skipButton = BuildBannerButton(bannerRect, "SkipBtn", "SKIP",
                new Vector2(0.81f, 0.56f), new Vector2(0.975f, 0.90f),
                new Color(0.32f, 0.24f, 0.44f, 0.95f), panelSp, font, out _, out _);

            // Action Button (bottom-right of banner: NEXT on Step 2, GOT IT! on Step 3)
            actionButton = BuildBannerButton(bannerRect, "ActionBtn", "GOT IT!",
                new Vector2(0.75f, 0.10f), new Vector2(0.975f, 0.50f),
                new Color(0.18f, 0.80f, 0.44f, 1f), panelSp, font, out actionButtonBg, out actionButtonLabel);

            // Instruction Text (bottom-left / main area of banner)
            var insGo = new GameObject("InstructionText", typeof(RectTransform), typeof(Text));
            insGo.transform.SetParent(bannerRect, false);
            var insRt = insGo.GetComponent<RectTransform>();
            insRt.anchorMin = new Vector2(0.03f, 0.08f);
            insRt.anchorMax = new Vector2(0.73f, 0.52f);
            insRt.offsetMin = Vector2.zero;
            insRt.offsetMax = Vector2.zero;
            instructionText = insGo.GetComponent<Text>();
            instructionText.font = font;
            instructionText.fontStyle = FontStyle.Bold;
            instructionText.fontSize = 19;
            instructionText.resizeTextForBestFit = true;
            instructionText.resizeTextMinSize = 12;
            instructionText.resizeTextMaxSize = 20;
            instructionText.alignment = TextAnchor.MiddleLeft;
            instructionText.color = Color.white;
            instructionText.text = "DRAG A PIECE ONTO THE BOARD TO CLEAR LINES";
            instructionText.raycastTarget = false;

            _isBuilt = true;
        }

        public static RectTransform BuildHollowFrame(Transform parent, string name, float thickness, out Image[] edges)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            edges = new Image[4];
            edges[0] = CreateEdge(rt, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero);
            edges[1] = CreateEdge(rt, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness));
            edges[2] = CreateEdge(rt, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f));
            edges[3] = CreateEdge(rt, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero);
            return rt;
        }

        private static Image CreateEdge(Transform parent, string name, Vector2 minA, Vector2 maxA, Vector2 offMin, Vector2 offMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
            var img = go.GetComponent<Image>();
            img.color = new Color(0.28f, 0.90f, 1.00f, 0.95f);
            img.raycastTarget = false;
            return img;
        }

        public static Button BuildBannerButton(
            Transform parent,
            string name,
            string label,
            Vector2 minA,
            Vector2 maxA,
            Color bgColor,
            Sprite panelSp,
            Font font,
            out Image bgImg,
            out Text lblTxt)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            bgImg = go.GetComponent<Image>();
            bgImg.sprite = panelSp;
            bgImg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
            bgImg.color = bgColor;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(rt, false);
            var lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0.06f, 0.06f);
            lblRt.anchorMax = new Vector2(0.94f, 0.94f);
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;
            lblTxt = lblGo.GetComponent<Text>();
            lblTxt.font = font;
            lblTxt.fontStyle = FontStyle.Bold;
            lblTxt.fontSize = 17;
            lblTxt.resizeTextForBestFit = true;
            lblTxt.resizeTextMinSize = 11;
            lblTxt.resizeTextMaxSize = 18;
            lblTxt.alignment = TextAnchor.MiddleCenter;
            lblTxt.color = Color.white;
            lblTxt.text = label;
            lblTxt.raycastTarget = false;

            return go.GetComponent<Button>();
        }
    }
}
