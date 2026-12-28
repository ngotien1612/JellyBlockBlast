using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;
using JellyBlockBlast.Gameplay;

namespace JellyBlockBlast.UI
{
    public class HudUI : MonoBehaviour
    {
        [Header("HUD Text Fields")]
        [SerializeField] private Text scoreValueText;
        [SerializeField] private Text bestLabelText;
        [SerializeField] private Text bestValueText;
        [SerializeField] private Text goldValueText;
        [SerializeField] private Text comboBadgeText;
        [SerializeField] private RectTransform comboBadgeRect;
        [SerializeField] private Image[] comboGracePips;
        [SerializeField] private Button restartButton;

        [Header("Phase 2 & 3: Navigation, Objective & Boosters")]
        [SerializeField] private Button homeButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private GameObject objectiveBannerObj;
        [SerializeField] private Text objectiveBannerText;
        [SerializeField] private Button rotateButton;
        [SerializeField] private Image rotateButtonBg;
        [SerializeField] private Text rotateCostText;
        [SerializeField] private Button refreshButton;
        [SerializeField] private Image refreshButtonBg;
        [SerializeField] private Text refreshCostText;
        [SerializeField] private Button hammerButton;
        [SerializeField] private Image hammerButtonBg;
        [SerializeField] private Text hammerCostText;
        [SerializeField] private GameObject targetingBannerObj;
        [SerializeField] private Text targetingBannerText;
        [SerializeField] private Button cancelTargetingButton;

        [Header("Phase 4A: Fever Mode UI")]
        [SerializeField] private RectTransform feverBarFillRect;
        [SerializeField] private Image feverBarFillImage;
        [SerializeField] private Text feverStatusText;
        [SerializeField] private Image feverBoardGlowImage;

        [Header("Effects & Pooling")]
        [SerializeField] private RectTransform effectsLayer;
        [SerializeField] private RectTransform poolRoot;

        private ObjectPool<FloatingPopupView> _popupPool;
        private ObjectPool<BurstParticleView> _particlePool;
        private ObjectPool<LightningArcView> _lightningPool;
        private ObjectPool<LineFlashView> _lineFlashPool;
        private ObjectPool<ShockwaveRingView> _shockwavePool;
        private ObjectPool<FlyingOrbView> _flyingOrbPool;

        private readonly List<FloatingPopupView> _activePopups = new List<FloatingPopupView>(16);
        private readonly List<BurstParticleView> _activeParticles = new List<BurstParticleView>(140);
        private readonly List<LightningArcView> _activeLightningArcs = new List<LightningArcView>(16);
        private readonly List<LineFlashView> _activeLineFlashes = new List<LineFlashView>(12);
        private readonly List<ShockwaveRingView> _activeShockwaves = new List<ShockwaveRingView>(12);
        private readonly List<FlyingOrbView> _activeFlyingOrbs = new List<FlyingOrbView>(18);

        private Texture2D _shockwaveRingTexture;
        private Sprite _shockwaveRingSprite;

        public RectTransform FeverBarRect => feverBarFillRect != null && feverBarFillRect.parent != null
            ? feverBarFillRect.parent.parent as RectTransform
            : null;
        public int ActiveLightningCount => _activeLightningArcs.Count;
        public int ActiveLineFlashCount => _activeLineFlashes.Count;
        public int ActiveShockwaveCount => _activeShockwaves.Count;
        public int ActiveFlyingOrbCount => _activeFlyingOrbs.Count;
        public int ActiveVfxCount => _activeLightningArcs.Count + _activeLineFlashes.Count + _activeShockwaves.Count + _activeFlyingOrbs.Count;

        private BoardThemeSO _theme;
        private RectTransform _shakeTarget;
        private Vector2 _shakeBasePos;
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;
        private bool _isShaking;
        private bool _screenShakeEnabled = true;

        private float _displayedScore;
        private int _targetScore;
        private float _goldPunchTimer;
        private bool _isFeverActive;
        private float _feverPulseTime;
        private bool _isInitialized;
        private Image _comboBadgeBg;

        public void SetReferences(
            Text scoreText,
            Text bestText,
            Text goldText,
            Text comboText,
            RectTransform comboRect,
            Image[] gracePips,
            Button restartBtn,
            RectTransform fxLayer,
            RectTransform fxPoolRoot)
        {
            scoreValueText = scoreText;
            bestValueText = bestText;
            goldValueText = goldText;
            comboBadgeText = comboText;
            comboBadgeRect = comboRect;
            comboGracePips = gracePips;
            restartButton = restartBtn;
            effectsLayer = fxLayer;
            poolRoot = fxPoolRoot;
        }

        public void SetPhase2References(
            Button homeBtn,
            Button shopBtn,
            GameObject objBanner,
            Text objText,
            Button rotBtn,
            Image rotBg,
            Text rotCost,
            Button refBtn,
            Image refBg,
            Text refCost,
            Button hamBtn,
            Image hamBg,
            Text hamCost,
            GameObject targetBanner,
            Text targetText,
            Button cancelBtn)
        {
            homeButton = homeBtn;
            shopButton = shopBtn;
            objectiveBannerObj = objBanner;
            objectiveBannerText = objText;
            rotateButton = rotBtn;
            rotateButtonBg = rotBg;
            rotateCostText = rotCost;
            refreshButton = refBtn;
            refreshButtonBg = refBg;
            refreshCostText = refCost;
            hammerButton = hamBtn;
            hammerButtonBg = hamBg;
            hammerCostText = hamCost;
            targetingBannerObj = targetBanner;
            targetingBannerText = targetText;
            cancelTargetingButton = cancelBtn;
        }

        public void SetSettingsButton(Button settingsBtn)
        {
            settingsButton = settingsBtn;
        }

        public void SetBestLabelText(Text labelText)
        {
            bestLabelText = labelText;
        }

        public void SetFeverReferences(RectTransform fillRect, Image fillImg, Text statusTxt, Image boardGlow)
        {
            feverBarFillRect = fillRect;
            feverBarFillImage = fillImg;
            feverStatusText = statusTxt;
            feverBoardGlowImage = boardGlow;
        }

        public void SetScreenShakeEnabled(bool enabled)
        {
            _screenShakeEnabled = enabled;
            if (!enabled && _isShaking && _shakeTarget != null)
            {
                _shakeTarget.anchoredPosition = _shakeBasePos;
                _isShaking = false;
            }
        }

        public void Initialize(
            BoardThemeSO theme,
            RectTransform boardShakeTarget,
            Action onRestartClicked,
            Action onHomeClicked = null,
            Action onShopClicked = null,
            Action onRotateClicked = null,
            Action onRefreshClicked = null,
            Action onHammerClicked = null,
            Action onCancelTargeting = null,
            Action onSettingsClicked = null)
        {
            _theme = theme;
            _shakeTarget = boardShakeTarget;

            BindButton(restartButton, onRestartClicked);
            BindButton(homeButton, onHomeClicked);
            BindButton(shopButton, onShopClicked);
            BindButton(settingsButton, onSettingsClicked);
            BindButton(rotateButton, onRotateClicked);
            BindButton(refreshButton, onRefreshClicked);
            BindButton(hammerButton, onHammerClicked);
            BindButton(cancelTargetingButton, onCancelTargeting);

            if (!_isInitialized)
            {
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _popupPool = new ObjectPool<FloatingPopupView>(
                    () => FloatingPopupView.CreateInstance(poolRoot, font),
                    poolRoot,
                    initialCapacity: 16);

                _particlePool = new ObjectPool<BurstParticleView>(
                    () => BurstParticleView.CreateInstance(poolRoot),
                    poolRoot,
                    initialCapacity: 140);

                _lightningPool = new ObjectPool<LightningArcView>(
                    () => LightningArcView.CreateInstance(poolRoot),
                    poolRoot,
                    initialCapacity: 16);

                _lineFlashPool = new ObjectPool<LineFlashView>(
                    () => LineFlashView.CreateInstance(poolRoot),
                    poolRoot,
                    initialCapacity: 12);

                _shockwavePool = new ObjectPool<ShockwaveRingView>(
                    () => ShockwaveRingView.CreateInstance(poolRoot),
                    poolRoot,
                    initialCapacity: 12);

                _flyingOrbPool = new ObjectPool<FlyingOrbView>(
                    () => FlyingOrbView.CreateInstance(poolRoot),
                    poolRoot,
                    initialCapacity: 18);

                BuildProceduralShockwaveRingSprite();

                _isInitialized = true;
            }

            EnsureBestLabelResolved();
            ApplyStatValuePadding(bestValueText);
            ApplyStatValuePadding(scoreValueText);
            ApplyStatValuePadding(goldValueText);
            if (comboBadgeRect != null)
            {
                _comboBadgeBg = comboBadgeRect.GetComponent<Image>();
            }
            EnsureFeverUiBuilt();

            SetComboState(0, 0);
            SetFeverState(0f, false, 0);
            SetTargetingMode(BoosterTargetingMode.None);
            SetLevelObjectiveText(string.Empty);
        }

        private void EnsureBestLabelResolved()
        {
            if (bestLabelText == null && bestValueText != null && bestValueText.transform.parent != null)
            {
                Transform cap = bestValueText.transform.parent.Find("Caption");
                if (cap != null)
                {
                    bestLabelText = cap.GetComponent<Text>();
                }
            }
        }

        private static void ApplyStatValuePadding(Text valueText)
        {
            if (valueText == null) return;
            RectTransform rt = valueText.rectTransform;
            rt.offsetMin = new Vector2(6f, rt.offsetMin.y);
            rt.offsetMax = new Vector2(-6f, rt.offsetMax.y);
            valueText.resizeTextForBestFit = true;
            valueText.resizeTextMinSize = 15;
            valueText.resizeTextMaxSize = 28;
        }

        private void EnsureFeverUiBuilt()
        {
            if (feverBarFillRect != null && feverStatusText != null)
            {
                return;
            }

            RectTransform hudContainer = objectiveBannerObj != null
                ? objectiveBannerObj.transform.parent as RectTransform
                : (comboBadgeRect != null ? comboBadgeRect.parent as RectTransform : null);
            if (hudContainer == null) return;

            Sprite panelSprite = _theme != null ? _theme.roundedPanelSprite : null;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Transform topRow = hudContainer.Find("HudTopRow");
            if (topRow is RectTransform topRt)
            {
                topRt.anchorMin = new Vector2(0f, 0.50f);
                topRt.anchorMax = new Vector2(1f, 1.00f);
            }
            if (objectiveBannerObj != null && objectiveBannerObj.transform is RectTransform objRt)
            {
                objRt.anchorMin = new Vector2(0.01f, 0.00f);
                objRt.anchorMax = new Vector2(0.99f, 0.21f);
            }
            if (comboBadgeRect != null)
            {
                comboBadgeRect.anchorMin = new Vector2(0.64f, 0.25f);
                comboBadgeRect.anchorMax = new Vector2(0.99f, 0.46f);
            }

            var trackGo = new GameObject("FeverMeterBar", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(hudContainer, false);
            var trackRt = trackGo.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0.01f, 0.25f);
            trackRt.anchorMax = new Vector2(0.62f, 0.46f);
            trackRt.offsetMin = Vector2.zero;
            trackRt.offsetMax = Vector2.zero;
            var trackImg = trackGo.GetComponent<Image>();
            trackImg.sprite = panelSprite;
            trackImg.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            trackImg.color = new Color(0.10f, 0.13f, 0.28f, 0.94f);
            trackImg.raycastTarget = false;

            var fillAreaGo = new GameObject("FillArea", typeof(RectTransform));
            fillAreaGo.transform.SetParent(trackRt, false);
            var fillAreaRt = fillAreaGo.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = new Vector2(3f, 3f);
            fillAreaRt.offsetMax = new Vector2(-3f, -3f);

            var fillGo = new GameObject("FeverFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillAreaRt, false);
            feverBarFillRect = fillGo.GetComponent<RectTransform>();
            feverBarFillRect.anchorMin = Vector2.zero;
            feverBarFillRect.anchorMax = new Vector2(0f, 1f);
            feverBarFillRect.offsetMin = Vector2.zero;
            feverBarFillRect.offsetMax = Vector2.zero;
            feverBarFillImage = fillGo.GetComponent<Image>();
            feverBarFillImage.sprite = panelSprite;
            feverBarFillImage.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            feverBarFillImage.color = new Color(0.22f, 0.80f, 0.98f, 1f);
            feverBarFillImage.raycastTarget = false;

            var lblGo = new GameObject("FeverLabel", typeof(RectTransform), typeof(Text), typeof(Outline));
            lblGo.transform.SetParent(trackRt, false);
            var lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;
            feverStatusText = lblGo.GetComponent<Text>();
            feverStatusText.font = font;
            feverStatusText.fontStyle = FontStyle.Bold;
            feverStatusText.fontSize = 18;
            feverStatusText.resizeTextForBestFit = true;
            feverStatusText.resizeTextMinSize = 12;
            feverStatusText.resizeTextMaxSize = 19;
            feverStatusText.alignment = TextAnchor.MiddleCenter;
            feverStatusText.text = "FEVER";
            feverStatusText.raycastTarget = false;
            var ol = lblGo.GetComponent<Outline>();
            ol.effectColor = new Color(0.05f, 0.06f, 0.14f, 0.85f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            if (feverBoardGlowImage == null && _shakeTarget != null && _shakeTarget.parent is RectTransform boardContainer)
            {
                var glowGo = new GameObject("FeverBoardGlow", typeof(RectTransform), typeof(Image));
                glowGo.transform.SetParent(boardContainer, false);
                glowGo.transform.SetAsFirstSibling();
                var glowRt = glowGo.GetComponent<RectTransform>();
                glowRt.anchorMin = Vector2.zero;
                glowRt.anchorMax = Vector2.one;
                glowRt.offsetMin = new Vector2(-7f, -7f);
                glowRt.offsetMax = new Vector2(7f, 7f);
                feverBoardGlowImage = glowGo.GetComponent<Image>();
                feverBoardGlowImage.sprite = panelSprite;
                feverBoardGlowImage.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                feverBoardGlowImage.color = new Color(1.0f, 0.34f, 0.76f, 0.85f);
                feverBoardGlowImage.raycastTarget = false;
                glowGo.SetActive(false);
            }
        }

        public void SetFeverState(float normalized01, bool isActive, int movesRemaining)
        {
            _isFeverActive = isActive;
            float clamped = Mathf.Clamp01(normalized01);

            if (feverBarFillRect != null)
            {
                feverBarFillRect.anchorMin = Vector2.zero;
                feverBarFillRect.anchorMax = new Vector2(isActive ? 1f : clamped, 1f);
                feverBarFillRect.offsetMin = Vector2.zero;
                feverBarFillRect.offsetMax = Vector2.zero;
            }

            if (feverBarFillImage != null)
            {
                if (isActive)
                {
                    feverBarFillImage.color = new Color(1.0f, 0.36f, 0.72f, 1f);
                }
                else
                {
                    feverBarFillImage.color = Color.Lerp(
                        new Color(0.22f, 0.80f, 0.98f, 1f),
                        new Color(1.00f, 0.78f, 0.18f, 1f),
                        clamped);
                }
            }

            if (feverStatusText != null)
            {
                if (isActive)
                {
                    feverStatusText.text = $"FEVER x3! ({movesRemaining} LEFT)";
                    feverStatusText.color = new Color(1.0f, 0.96f, 0.72f, 1f);
                }
                else
                {
                    int pct = Mathf.RoundToInt(clamped * 100f);
                    feverStatusText.text = pct > 0 ? $"FEVER {pct}%" : "FEVER";
                    feverStatusText.color = new Color(0.90f, 0.96f, 1.0f, 0.95f);
                }
            }

            if (feverBoardGlowImage != null)
            {
                feverBoardGlowImage.gameObject.SetActive(isActive);
            }
        }

        public void ApplyTheme(BoardThemeSO theme)
        {
            _theme = theme;
        }

        private static void BindButton(Button btn, Action handler)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            if (handler != null)
            {
                btn.onClick.AddListener(() => handler());
            }
        }

        public void SetScore(int score, bool instant)
        {
            _targetScore = score;
            if (instant)
            {
                _displayedScore = score;
                if (scoreValueText != null)
                {
                    scoreValueText.text = score.ToString("N0");
                }
            }
        }

        public void SetStatCard(string label, int value, Color? valueColor = null)
        {
            EnsureBestLabelResolved();
            if (bestLabelText != null && !string.IsNullOrEmpty(label))
            {
                bestLabelText.text = label;
            }
            if (bestValueText != null)
            {
                bestValueText.text = value.ToString("N0");
                bestValueText.color = valueColor ?? Color.white;
            }
        }

        public void SetBestScore(int best)
        {
            SetStatCard("BEST", best, Color.white);
        }

        public void SetGold(int gold, bool animate)
        {
            if (goldValueText != null)
            {
                goldValueText.text = gold.ToString("N0");
            }

            if (animate)
            {
                _goldPunchTimer = 0.24f;
            }
        }

        public void SetLevelObjectiveText(string objectiveText)
        {
            bool hasObj = !string.IsNullOrEmpty(objectiveText);
            if (objectiveBannerObj != null)
            {
                objectiveBannerObj.SetActive(hasObj);
            }
            if (objectiveBannerText != null && hasObj)
            {
                objectiveBannerText.text = objectiveText;
            }
        }

        public void RefreshBoosterButtons(BoosterManager boosters, int playerGold)
        {
            if (boosters == null)
            {
                return;
            }

            UpdateBoosterVisual(
                rotateButtonBg,
                rotateCostText,
                boosters.FreeRotatesLeft,
                BoosterManager.RotateGoldCost,
                playerGold,
                boosters.ActiveMode == BoosterTargetingMode.Rotate);

            UpdateBoosterVisual(
                refreshButtonBg,
                refreshCostText,
                boosters.FreeRefreshesLeft,
                BoosterManager.RefreshGoldCost,
                playerGold,
                false);

            UpdateBoosterVisual(
                hammerButtonBg,
                hammerCostText,
                boosters.FreeHammersLeft,
                BoosterManager.HammerGoldCost,
                playerGold,
                boosters.ActiveMode == BoosterTargetingMode.Hammer);
        }

        private static void UpdateBoosterVisual(Image bg, Text costText, int freeLeft, int goldCost, int playerGold, bool isSelected)
        {
            bool affordable = freeLeft > 0 || playerGold >= goldCost;

            if (bg != null)
            {
                if (isSelected)
                {
                    bg.color = new Color(0.25f, 0.82f, 0.98f, 1f);
                }
                else if (affordable)
                {
                    bg.color = new Color(0.21f, 0.26f, 0.48f, 0.96f);
                }
                else
                {
                    bg.color = new Color(0.14f, 0.16f, 0.28f, 0.78f);
                }
            }

            if (costText != null)
            {
                if (freeLeft > 0)
                {
                    costText.text = $"FREE x{freeLeft}";
                    costText.color = isSelected ? new Color(0.05f, 0.12f, 0.20f, 1f) : new Color(0.42f, 0.95f, 0.64f, 1f);
                }
                else
                {
                    costText.text = $"{goldCost} G";
                    costText.color = isSelected
                        ? new Color(0.05f, 0.12f, 0.20f, 1f)
                        : (affordable ? new Color(1.0f, 0.84f, 0.24f, 1f) : new Color(0.60f, 0.64f, 0.76f, 0.8f));
                }
            }
        }

        public void SetTargetingMode(BoosterTargetingMode mode)
        {
            if (targetingBannerObj == null)
            {
                return;
            }

            bool active = mode != BoosterTargetingMode.None;
            targetingBannerObj.SetActive(active);
            if (!active || targetingBannerText == null)
            {
                return;
            }

            targetingBannerText.text = mode == BoosterTargetingMode.Rotate
                ? "TAP ANY PIECE TO ROTATE 90°"
                : "TAP BOARD CELL TO SMASH 3×3";
        }

        public void SetComboState(int combo, int graceMovesRemaining)
        {
            if (comboBadgeRect == null)
            {
                return;
            }

            if (_comboBadgeBg == null)
            {
                _comboBadgeBg = comboBadgeRect.GetComponent<Image>();
            }

            // Always keep the middle-right Combo pill visible for symmetrical HUD balance
            if (!comboBadgeRect.gameObject.activeSelf)
            {
                comboBadgeRect.gameObject.SetActive(true);
            }

            bool active = combo >= 1;

            if (_comboBadgeBg != null)
            {
                _comboBadgeBg.color = !active
                    ? new Color(0.11f, 0.14f, 0.28f, 0.80f)
                    : (combo >= 4
                        ? new Color(0.14f, 0.28f, 0.44f, 0.96f)
                        : (combo >= 2 ? new Color(0.24f, 0.21f, 0.44f, 0.96f) : new Color(0.17f, 0.21f, 0.40f, 0.92f)));
            }

            if (comboBadgeText != null)
            {
                if (!active)
                {
                    comboBadgeText.text = "COMBO x0";
                    comboBadgeText.color = new Color(0.62f, 0.68f, 0.84f, 0.72f);
                }
                else
                {
                    comboBadgeText.text = combo >= 2 ? $"COMBO x{combo}" : "STREAK READY";
                    comboBadgeText.color = combo >= 4
                        ? new Color(0.45f, 0.95f, 1.0f, 1f)
                        : (combo >= 2 ? new Color(1.0f, 0.85f, 0.25f, 1f) : new Color(0.90f, 0.94f, 1.0f, 1f));
                }
            }

            if (comboGracePips != null)
            {
                for (int i = 0; i < comboGracePips.Length; i++)
                {
                    if (comboGracePips[i] != null)
                    {
                        bool lit = active && i < graceMovesRemaining;
                        comboGracePips[i].color = lit
                            ? new Color(1.0f, 0.85f, 0.25f, 1f)
                            : (!active
                                ? new Color(0.24f, 0.28f, 0.44f, 0.52f)
                                : new Color(0.32f, 0.36f, 0.55f, 0.68f));
                    }
                }
            }
        }

        public void ShowPopupAtWorld(string message, Color color, Vector3 worldPos, int fontSize = 46, float yOffset = 0f)
        {
            if (!_isInitialized || effectsLayer == null)
            {
                return;
            }

            Vector2 localPos = effectsLayer.InverseTransformPoint(worldPos);
            localPos.y += yOffset;

            FloatingPopupView popup = _popupPool.Get(effectsLayer);
            popup.Show(message, color, localPos, fontSize);
            _activePopups.Add(popup);
        }

        public void SpawnBurstAtWorld(Vector3 worldPos, Color color, int count)
        {
            if (!_isInitialized || effectsLayer == null)
            {
                return;
            }

            Vector2 localPos = effectsLayer.InverseTransformPoint(worldPos);
            Sprite sprite = _theme != null ? _theme.circleParticleSprite : null;

            for (int i = 0; i < count; i++)
            {
                BurstParticleView p = _particlePool.Get(effectsLayer);
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float speed = UnityEngine.Random.Range(140f, 380f);
                Vector2 velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 90f);
                float size = UnityEngine.Random.Range(12f, 24f);
                float life = UnityEngine.Random.Range(0.28f, 0.52f);

                Color tint = Color.Lerp(color, Color.white, UnityEngine.Random.Range(0f, 0.35f));
                p.Launch(sprite, tint, localPos, velocity, size, life);
                _activeParticles.Add(p);
            }
        }

        public void SpawnDragMicroSparkle(Vector3 worldPos, Color color)
        {
            if (!_isInitialized || effectsLayer == null || _particlePool == null) return;
            Vector2 localPos = effectsLayer.InverseTransformPoint(worldPos);
            Sprite sprite = _theme != null ? _theme.circleParticleSprite : null;
            BurstParticleView p = _particlePool.Get(effectsLayer);
            Vector2 vel = new Vector2(UnityEngine.Random.Range(-28f, 28f), UnityEngine.Random.Range(-15f, 35f));
            Color tint = Color.Lerp(color, Color.white, 0.45f);
            tint.a = 0.72f;
            p.Launch(sprite, tint, localPos + UnityEngine.Random.insideUnitCircle * 10f, vel, UnityEngine.Random.Range(8f, 13f), 0.24f);
            _activeParticles.Add(p);
        }

        public void SpawnLightningArc(Vector3 fromWorld, Vector3 toWorld)
        {
            if (!_isInitialized || effectsLayer == null || _lightningPool == null) return;
            Vector2 fromLocal = effectsLayer.InverseTransformPoint(fromWorld);
            Vector2 toLocal = effectsLayer.InverseTransformPoint(toWorld);
            LightningArcView arc = _lightningPool.Get(effectsLayer);
            arc.Launch(fromLocal, toLocal, 0.26f);
            _activeLightningArcs.Add(arc);
        }

        public void SpawnLineFlash(RectTransform gridArea, int lineIndex, bool isRow, float cellSize, float cellGap, Color color)
        {
            if (!_isInitialized || effectsLayer == null || gridArea == null || _lineFlashPool == null) return;

            float step = cellSize + cellGap;
            float coord = (lineIndex - 3.5f) * step;
            Vector2 gridLocalCenter = isRow ? new Vector2(0f, coord) : new Vector2(coord, 0f);
            Vector3 worldCenter = gridArea.TransformPoint(gridLocalCenter);
            Vector2 fxCenter = effectsLayer.InverseTransformPoint(worldCenter);

            // Convert grid-space strip span into effectsLayer local scale cleanly
            float spanGrid = GridManager.GridSize * cellSize + (GridManager.GridSize - 1) * cellGap + cellGap * 0.6f;
            float thickGrid = cellSize + cellGap * 0.45f;
            Vector2 fxAxisX = (Vector2)effectsLayer.InverseTransformPoint(gridArea.TransformPoint(new Vector2(spanGrid * 0.5f, 0f)))
                            - (Vector2)effectsLayer.InverseTransformPoint(gridArea.TransformPoint(new Vector2(-spanGrid * 0.5f, 0f)));
            float scaleRatio = spanGrid > 1f ? (fxAxisX.magnitude / spanGrid) : 1f;
            float spanFx = spanGrid * scaleRatio;
            float thickFx = thickGrid * scaleRatio;

            Vector2 size = isRow ? new Vector2(spanFx, thickFx) : new Vector2(thickFx, spanFx);
            Sprite panelSprite = _theme != null ? _theme.roundedPanelSprite : null;

            LineFlashView flash = _lineFlashPool.Get(effectsLayer);
            flash.Launch(panelSprite, color, fxCenter, size, isRow, 0.24f);
            _activeLineFlashes.Add(flash);
        }

        public void SpawnShockwaveAtWorld(Vector3 worldPos, Color color, float startSize = 52f, float endSize = 320f, float duration = 0.30f)
        {
            if (!_isInitialized || effectsLayer == null || _shockwavePool == null) return;
            if (_shockwaveRingSprite == null) BuildProceduralShockwaveRingSprite();

            Vector2 localPos = effectsLayer.InverseTransformPoint(worldPos);
            ShockwaveRingView ring = _shockwavePool.Get(effectsLayer);
            ring.Launch(_shockwaveRingSprite, color, localPos, startSize, endSize, duration);
            _activeShockwaves.Add(ring);
        }

        public void SpawnFlyingGoldOrbs(Vector3 fromWorld, int count)
        {
            if (!_isInitialized || effectsLayer == null || _flyingOrbPool == null || goldValueText == null || count <= 0) return;

            int clampedCount = Mathf.Clamp(count, 1, 6);
            Vector2 startLocal = effectsLayer.InverseTransformPoint(fromWorld);
            Vector2 targetLocal = effectsLayer.InverseTransformPoint(goldValueText.rectTransform.position);
            Sprite orbSprite = _theme != null ? _theme.circleParticleSprite : null;
            Color goldCol = new Color(1.00f, 0.84f, 0.22f, 1f);

            for (int i = 0; i < clampedCount; i++)
            {
                FlyingOrbView orb = _flyingOrbPool.Get(effectsLayer);
                Vector2 jitterStart = startLocal + UnityEngine.Random.insideUnitCircle * 26f;
                float arcOffset = UnityEngine.Random.Range(-150f, 150f);
                if (Mathf.Abs(arcOffset) < 40f) arcOffset = arcOffset < 0f ? -65f : 65f;
                float dur = UnityEngine.Random.Range(0.42f, 0.56f);
                orb.Launch(orbSprite, goldCol, jitterStart, targetLocal, arcOffset, dur, OnGoldOrbArrived);
                _activeFlyingOrbs.Add(orb);
            }
        }

        private void OnGoldOrbArrived()
        {
            _goldPunchTimer = 0.24f;
        }

        private void BuildProceduralShockwaveRingSprite()
        {
            if (_shockwaveRingSprite != null) return;
            const int size = 128;
            _shockwaveRingTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size - 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size - 0.5f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    // Anti-aliased bright glowing ring at radius 0.42 (thickness ~0.07)
                    float band = Mathf.Abs(dist - 0.42f);
                    float alpha = Mathf.Clamp01(1f - band / 0.055f);
                    alpha = alpha * alpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            _shockwaveRingTexture.SetPixels(pixels);
            _shockwaveRingTexture.Apply();
            _shockwaveRingSprite = Sprite.Create(_shockwaveRingTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private void OnDestroy()
        {
            if (_shockwaveRingSprite != null) Destroy(_shockwaveRingSprite);
            if (_shockwaveRingTexture != null) Destroy(_shockwaveRingTexture);
        }

        public void ClearActiveEffects()
        {
            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                _popupPool?.Release(_activePopups[i]);
            }
            _activePopups.Clear();

            for (int i = _activeParticles.Count - 1; i >= 0; i--)
            {
                _particlePool?.Release(_activeParticles[i]);
            }
            _activeParticles.Clear();

            for (int i = _activeLightningArcs.Count - 1; i >= 0; i--)
            {
                _lightningPool?.Release(_activeLightningArcs[i]);
            }
            _activeLightningArcs.Clear();

            for (int i = _activeLineFlashes.Count - 1; i >= 0; i--)
            {
                _lineFlashPool?.Release(_activeLineFlashes[i]);
            }
            _activeLineFlashes.Clear();

            for (int i = _activeShockwaves.Count - 1; i >= 0; i--)
            {
                _shockwavePool?.Release(_activeShockwaves[i]);
            }
            _activeShockwaves.Clear();

            for (int i = _activeFlyingOrbs.Count - 1; i >= 0; i--)
            {
                _activeFlyingOrbs[i]?.CancelCallback();
                _flyingOrbPool?.Release(_activeFlyingOrbs[i]);
            }
            _activeFlyingOrbs.Clear();

            if (_isShaking && _shakeTarget != null)
            {
                _shakeTarget.anchoredPosition = _shakeBasePos;
            }
            _isShaking = false;
            _shakeIntensity = 0f;
            _shakeTimer = 0f;
        }

        public void TriggerBoardShake(float intensity, float duration = 0.16f)
        {
            if (!_screenShakeEnabled || _shakeTarget == null)
            {
                return;
            }

            if (!_isShaking)
            {
                _shakeBasePos = _shakeTarget.anchoredPosition;
            }

            _isShaking = true;
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeDuration = duration;
            _shakeTimer = duration;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (Mathf.Abs(_displayedScore - _targetScore) > 0.5f)
            {
                _displayedScore = Mathf.MoveTowards(
                    _displayedScore,
                    _targetScore,
                    Mathf.Max(220f, Mathf.Abs(_targetScore - _displayedScore) * 8f) * dt);
                if (scoreValueText != null)
                {
                    scoreValueText.text = Mathf.RoundToInt(_displayedScore).ToString("N0");
                }
            }
            else if (scoreValueText != null && _displayedScore != _targetScore)
            {
                _displayedScore = _targetScore;
                scoreValueText.text = _targetScore.ToString("N0");
            }

            if (_goldPunchTimer > 0f && goldValueText != null)
            {
                _goldPunchTimer -= dt;
                float s = 1f + Mathf.Sin(Mathf.Clamp01(_goldPunchTimer / 0.24f) * Mathf.PI) * 0.22f;
                goldValueText.rectTransform.localScale = new Vector3(s, s, 1f);
                if (_goldPunchTimer <= 0f)
                {
                    goldValueText.rectTransform.localScale = Vector3.one;
                }
            }

            if (_isShaking && _shakeTarget != null)
            {
                _shakeTimer -= dt;
                if (_shakeTimer <= 0f)
                {
                    _shakeTarget.anchoredPosition = _shakeBasePos;
                    _isShaking = false;
                    _shakeIntensity = 0f;
                }
                else
                {
                    float factor = _shakeTimer / Mathf.Max(0.01f, _shakeDuration);
                    Vector2 offset = UnityEngine.Random.insideUnitCircle * (_shakeIntensity * factor);
                    _shakeTarget.anchoredPosition = _shakeBasePos + offset;
                }
            }

            if (_isFeverActive)
            {
                _feverPulseTime += dt * 6.5f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(_feverPulseTime);
                if (feverBoardGlowImage != null)
                {
                    Color c = Color.Lerp(
                        new Color(1.00f, 0.30f, 0.72f, 0.65f),
                        new Color(1.00f, 0.86f, 0.22f, 0.92f),
                        pulse);
                    feverBoardGlowImage.color = c;
                }
                if (feverBarFillImage != null)
                {
                    feverBarFillImage.color = Color.Lerp(
                        new Color(1.00f, 0.30f, 0.72f, 1f),
                        new Color(1.00f, 0.78f, 0.20f, 1f),
                        pulse);
                }
            }

            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                if (_activePopups[i].Tick(dt))
                {
                    _popupPool.Release(_activePopups[i]);
                    _activePopups.RemoveAt(i);
                }
            }

            for (int i = _activeParticles.Count - 1; i >= 0; i--)
            {
                if (_activeParticles[i].Tick(dt))
                {
                    _particlePool.Release(_activeParticles[i]);
                    _activeParticles.RemoveAt(i);
                }
            }

            for (int i = _activeLightningArcs.Count - 1; i >= 0; i--)
            {
                if (_activeLightningArcs[i].Tick(dt))
                {
                    _lightningPool.Release(_activeLightningArcs[i]);
                    _activeLightningArcs.RemoveAt(i);
                }
            }

            for (int i = _activeLineFlashes.Count - 1; i >= 0; i--)
            {
                if (_activeLineFlashes[i].Tick(dt))
                {
                    _lineFlashPool.Release(_activeLineFlashes[i]);
                    _activeLineFlashes.RemoveAt(i);
                }
            }

            for (int i = _activeShockwaves.Count - 1; i >= 0; i--)
            {
                if (_activeShockwaves[i].Tick(dt))
                {
                    _shockwavePool.Release(_activeShockwaves[i]);
                    _activeShockwaves.RemoveAt(i);
                }
            }

            for (int i = _activeFlyingOrbs.Count - 1; i >= 0; i--)
            {
                if (_activeFlyingOrbs[i].Tick(dt))
                {
                    _flyingOrbPool.Release(_activeFlyingOrbs[i]);
                    _activeFlyingOrbs.RemoveAt(i);
                }
            }
        }
    }
}
