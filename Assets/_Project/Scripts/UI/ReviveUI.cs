using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.UI
{
    /// <summary>
    /// Responsive "Second Chance / Revive" modal shown once per run before Game Over / No-Moves failure.
    /// Spending 60 Gold clears the center 4x4 area and spawns a fresh guaranteed-placeable wave of 3 pieces.
    /// </summary>
    public class ReviveUI : MonoBehaviour
    {
        public const int ReviveGoldCost = 60;

        [SerializeField] private GameObject rootPanel;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text goldBalanceText;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Image reviveButtonBg;
        [SerializeField] private Text reviveButtonLabel;
        [SerializeField] private Button useFreeBoosterButton;
        [SerializeField] private Image useFreeBoosterButtonBg;
        [SerializeField] private Text useFreeBoosterButtonLabel;
        [SerializeField] private Button declineButton;
        [SerializeField] private Text declineButtonLabel;

        private Action _onReviveConfirmed;
        private Action _onDeclined;
        private Action _onUseFreeBooster;
        private BoardThemeSO _cachedTheme;
        private Vector2 _lastSafeRootSize = new Vector2(1080f, 1920f);
        private int _currentGold;
        private int _cost = ReviveGoldCost;
        private bool _subscribedLoc;

        public bool IsVisible => rootPanel != null && rootPanel.activeSelf;
        public bool IsFreeBoosterOptionVisible => useFreeBoosterButton != null && useFreeBoosterButton.gameObject.activeSelf;
        public bool IsReviveButtonVisible => reviveButton != null && reviveButton.gameObject.activeSelf;
        public bool IsGoldBalanceVisible => goldBalanceText != null && goldBalanceText.gameObject.activeSelf;
        public string CurrentSubtitleText => subtitleText != null ? subtitleText.text : string.Empty;

        public void SetReferences(
            GameObject root,
            RectTransform card,
            Text title,
            Text subtitle,
            Text goldTxt,
            Button revBtn,
            Image revBg,
            Text revLbl,
            Button decBtn,
            Text decLbl)
        {
            rootPanel = root;
            cardRect = card;
            titleText = title;
            subtitleText = subtitle;
            goldBalanceText = goldTxt;
            reviveButton = revBtn;
            reviveButtonBg = revBg;
            reviveButtonLabel = revLbl;
            declineButton = decBtn;
            declineButtonLabel = decLbl;
        }

        public void Initialize(BoardThemeSO theme)
        {
            _cachedTheme = theme;
            EnsureBuilt(theme);
            EnsureFreeBoosterButtonBuilt(theme);

            if (reviveButton != null)
            {
                reviveButton.onClick.RemoveAllListeners();
                reviveButton.onClick.AddListener(HandleReviveClicked);
            }
            if (useFreeBoosterButton != null)
            {
                useFreeBoosterButton.onClick.RemoveAllListeners();
                useFreeBoosterButton.onClick.AddListener(HandleUseFreeBoosterClicked);
            }
            if (declineButton != null)
            {
                declineButton.onClick.RemoveAllListeners();
                declineButton.onClick.AddListener(HandleDeclineClicked);
            }

            if (!_subscribedLoc)
            {
                Loc.OnLanguageChanged += RefreshLocalizedTexts;
                _subscribedLoc = true;
            }

            Hide();
        }

        private void OnDestroy()
        {
            if (_subscribedLoc)
            {
                Loc.OnLanguageChanged -= RefreshLocalizedTexts;
                _subscribedLoc = false;
            }
        }

        public void Show(int currentGold, int cost, Action onReviveConfirmed, Action onDeclined, Action onUseFreeBooster = null)
        {
            _currentGold = currentGold;
            _cost = Mathf.Max(1, cost);
            _onReviveConfirmed = onReviveConfirmed;
            _onDeclined = onDeclined;
            _onUseFreeBooster = onUseFreeBooster;

            EnsureFreeBoosterButtonBuilt(_cachedTheme);
            UpdateButtonAnchorsForMode(_onReviveConfirmed != null, _onUseFreeBooster != null);
            ApplyResponsiveLayout(_lastSafeRootSize);

            if (rootPanel != null) rootPanel.SetActive(true);
            RefreshLocalizedTexts();
        }

        public void Hide()
        {
            if (rootPanel != null) rootPanel.SetActive(false);
        }

        public void TriggerRevive()
        {
            HandleReviveClicked();
        }

        public void TriggerUseFreeBooster()
        {
            HandleUseFreeBoosterClicked();
        }

        public void TriggerDecline()
        {
            HandleDeclineClicked();
        }

        private void HandleReviveClicked()
        {
            if (_onReviveConfirmed == null || _currentGold < _cost) return;
            Action cb = _onReviveConfirmed;
            Hide();
            cb?.Invoke();
        }

        private void HandleUseFreeBoosterClicked()
        {
            if (_onUseFreeBooster == null) return;
            Action cb = _onUseFreeBooster;
            Hide();
            cb?.Invoke();
        }

        private void HandleDeclineClicked()
        {
            Action cb = _onDeclined;
            Hide();
            cb?.Invoke();
        }

        public void RefreshLocalizedTexts()
        {
            bool reviveAvailable = _onReviveConfirmed != null;
            bool isFreeOnly = !reviveAvailable && _onUseFreeBooster != null;

            if (titleText != null) titleText.text = Loc.Get("revive.title");
            if (subtitleText != null) subtitleText.text = Loc.Get(isFreeOnly ? "revive.subtitle_free_only" : "revive.subtitle");
            if (goldBalanceText != null)
            {
                goldBalanceText.gameObject.SetActive(!isFreeOnly);
                if (!isFreeOnly)
                {
                    goldBalanceText.text = Loc.Format("shop.gold_fmt", _currentGold.ToString("N0"));
                }
            }
            if (declineButtonLabel != null) declineButtonLabel.text = Loc.Get("revive.no_thanks");
            if (useFreeBoosterButtonLabel != null)
            {
                UIFontProvider.ApplyToText(useFreeBoosterButtonLabel, isDisplay: true);
                useFreeBoosterButtonLabel.text = Loc.Get("revive.use_free_booster");
            }

            bool canAfford = reviveAvailable && _currentGold >= _cost;
            if (reviveButton != null)
            {
                reviveButton.gameObject.SetActive(reviveAvailable);
                reviveButton.interactable = canAfford;
            }
            if (reviveButtonBg != null)
            {
                reviveButtonBg.color = canAfford
                    ? new Color(0.18f, 0.80f, 0.46f, 1f)
                    : new Color(0.24f, 0.26f, 0.40f, 0.85f);
            }
            if (reviveButtonLabel != null)
            {
                reviveButtonLabel.text = canAfford
                    ? Loc.Format("revive.btn_fmt", _cost)
                    : Loc.Format("revive.need_gold_fmt", _cost, _currentGold);
                reviveButtonLabel.color = canAfford ? Color.white : new Color(0.80f, 0.82f, 0.94f, 0.88f);
            }
        }

        public void ApplyResponsiveLayout(Vector2 safeRootSize)
        {
            if (safeRootSize.x > 10f && safeRootSize.y > 10f)
            {
                _lastSafeRootSize = safeRootSize;
            }
            if (cardRect == null) return;
            bool showThreeButtons = _onReviveConfirmed != null && _onUseFreeBooster != null;
            float availW = Mathf.Max(180f, _lastSafeRootSize.x - 48f);
            float availH = Mathf.Max(180f, _lastSafeRootSize.y - 60f);
            float cw = Mathf.Clamp(availW, Mathf.Min(440f, availW), 560f);
            float prefMinH = showThreeButtons ? 410f : 350f;
            float maxH = showThreeButtons ? 468f : 420f;
            cardRect.sizeDelta = new Vector2(cw, Mathf.Clamp(availH, Mathf.Min(prefMinH, availH), maxH));
        }

        private void EnsureFreeBoosterButtonBuilt(BoardThemeSO theme)
        {
            if (cardRect == null) return;
            if (useFreeBoosterButton == null)
            {
                Transform existing = cardRect.Find("UseFreeBoosterBtn");
                if (existing != null)
                {
                    useFreeBoosterButton = existing.GetComponent<Button>();
                    useFreeBoosterButtonBg = existing.GetComponent<Image>();
                    useFreeBoosterButtonLabel = existing.GetComponentInChildren<Text>(true);
                }
            }

            if (useFreeBoosterButton == null)
            {
                Sprite panelSp = theme != null ? theme.roundedPanelSprite : (reviveButtonBg != null ? reviveButtonBg.sprite : null);
                useFreeBoosterButton = CreateActionBtn(
                    cardRect,
                    "UseFreeBoosterBtn",
                    "USE FREE BOOSTER",
                    UIFontProvider.DisplayFont,
                    panelSp,
                    new Color(0.18f, 0.68f, 0.98f, 1f),
                    Color.white,
                    new Vector2(0.10f, 0.20f),
                    new Vector2(0.90f, 0.34f),
                    out useFreeBoosterButtonBg,
                    out useFreeBoosterButtonLabel);

                var sh = useFreeBoosterButton.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.08f, 0.04f, 0.18f, 0.48f);
                sh.effectDistance = new Vector2(0f, -3.5f);

                if (useFreeBoosterButtonLabel != null)
                {
                    var ol = useFreeBoosterButtonLabel.gameObject.AddComponent<Outline>();
                    ol.effectColor = new Color(0.08f, 0.05f, 0.20f, 0.62f);
                    ol.effectDistance = new Vector2(1.2f, -1.2f);
                }

                useFreeBoosterButton.onClick.RemoveAllListeners();
                useFreeBoosterButton.onClick.AddListener(HandleUseFreeBoosterClicked);
            }
        }

        private void UpdateButtonAnchorsForMode(bool showRevive, bool showFreeBooster)
        {
            if (reviveButton != null)
            {
                reviveButton.gameObject.SetActive(showRevive);
            }
            if (useFreeBoosterButton != null)
            {
                useFreeBoosterButton.gameObject.SetActive(showFreeBooster);
            }

            bool isFreeOnly = !showRevive && showFreeBooster;
            if (goldBalanceText != null)
            {
                goldBalanceText.gameObject.SetActive(!isFreeOnly);
            }

            if (showRevive && showFreeBooster)
            {
                SetAnchors(titleText != null ? titleText.rectTransform : null, new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.94f));
                SetAnchors(subtitleText != null ? subtitleText.rectTransform : null, new Vector2(0.06f, 0.65f), new Vector2(0.94f, 0.79f));
                SetAnchors(goldBalanceText != null ? goldBalanceText.rectTransform : null, new Vector2(0.20f, 0.54f), new Vector2(0.80f, 0.64f));
                SetAnchors(reviveButton != null ? reviveButton.GetComponent<RectTransform>() : null, new Vector2(0.10f, 0.37f), new Vector2(0.90f, 0.52f));
                SetAnchors(useFreeBoosterButton != null ? useFreeBoosterButton.GetComponent<RectTransform>() : null, new Vector2(0.10f, 0.20f), new Vector2(0.90f, 0.34f));
                SetAnchors(declineButton != null ? declineButton.GetComponent<RectTransform>() : null, new Vector2(0.18f, 0.05f), new Vector2(0.82f, 0.17f));
            }
            else if (isFreeOnly)
            {
                SetAnchors(titleText != null ? titleText.rectTransform : null, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.92f));
                SetAnchors(subtitleText != null ? subtitleText.rectTransform : null, new Vector2(0.06f, 0.47f), new Vector2(0.94f, 0.70f));
                SetAnchors(useFreeBoosterButton != null ? useFreeBoosterButton.GetComponent<RectTransform>() : null, new Vector2(0.10f, 0.25f), new Vector2(0.90f, 0.42f));
                SetAnchors(declineButton != null ? declineButton.GetComponent<RectTransform>() : null, new Vector2(0.18f, 0.08f), new Vector2(0.82f, 0.21f));
            }
            else
            {
                SetAnchors(titleText != null ? titleText.rectTransform : null, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.92f));
                SetAnchors(subtitleText != null ? subtitleText.rectTransform : null, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.73f));
                SetAnchors(goldBalanceText != null ? goldBalanceText.rectTransform : null, new Vector2(0.20f, 0.44f), new Vector2(0.80f, 0.55f));
                SetAnchors(reviveButton != null ? reviveButton.GetComponent<RectTransform>() : null, new Vector2(0.10f, 0.24f), new Vector2(0.90f, 0.41f));
                SetAnchors(declineButton != null ? declineButton.GetComponent<RectTransform>() : null, new Vector2(0.18f, 0.07f), new Vector2(0.82f, 0.20f));
            }
        }

        private static void SetAnchors(RectTransform rt, Vector2 minA, Vector2 maxA)
        {
            if (rt == null) return;
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void EnsureBuilt(BoardThemeSO theme)
        {
            if (rootPanel != null && cardRect != null && reviveButton != null && declineButton != null)
            {
                return;
            }

            Font displayFont = UIFontProvider.DisplayFont;
            Font bodyFont = UIFontProvider.BodyFont;
            Sprite panelSp = theme != null ? theme.roundedPanelSprite : null;

            rootPanel = gameObject;
            var rootRt = GetComponent<RectTransform>();
            if (rootRt == null) rootRt = gameObject.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var dimImg = GetComponent<Image>();
            if (dimImg == null) dimImg = gameObject.AddComponent<Image>();
            dimImg.color = new Color(0.06f, 0.04f, 0.14f, 0.76f);

            var cardGo = new GameObject("ReviveCard", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow));
            cardGo.transform.SetParent(rootRt, false);
            cardRect = cardGo.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(520f, 390f);

            var cardBg = cardGo.GetComponent<Image>();
            cardBg.sprite = panelSp;
            cardBg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
            cardBg.color = new Color(0.22f, 0.17f, 0.40f, 0.99f);
            var cardOl = cardGo.GetComponent<Outline>();
            cardOl.effectColor = new Color(1.00f, 0.84f, 0.40f, 0.92f);
            cardOl.effectDistance = new Vector2(2f, -2f);
            var cardSh = cardGo.GetComponent<Shadow>();
            cardSh.effectColor = new Color(0.06f, 0.03f, 0.14f, 0.55f);
            cardSh.effectDistance = new Vector2(0f, -6f);

            titleText = CreateLabel(cardRect, "Title", "SECOND CHANCE?", displayFont, 32, new Color(1.0f, 0.88f, 0.32f, 1f),
                new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.92f));
            subtitleText = CreateLabel(cardRect, "Subtitle", "Clear the center 4x4 + fresh 3 pieces!", bodyFont, 20, new Color(0.95f, 0.96f, 1.0f, 0.98f),
                new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.73f));
            goldBalanceText = CreateLabel(cardRect, "GoldText", "100 GOLD", displayFont, 20, new Color(1.0f, 0.86f, 0.28f, 1f),
                new Vector2(0.20f, 0.44f), new Vector2(0.80f, 0.55f));

            reviveButton = CreateActionBtn(cardRect, "ReviveBtn", "REVIVE (60 G)", displayFont, panelSp,
                new Color(0.18f, 0.80f, 0.46f, 1f), Color.white,
                new Vector2(0.10f, 0.24f), new Vector2(0.90f, 0.41f), out reviveButtonBg, out reviveButtonLabel);

            declineButton = CreateActionBtn(cardRect, "DeclineBtn", "NO THANKS", displayFont, panelSp,
                new Color(0.34f, 0.28f, 0.54f, 0.96f), new Color(0.92f, 0.94f, 1.0f, 1f),
                new Vector2(0.18f, 0.07f), new Vector2(0.82f, 0.20f), out _, out declineButtonLabel);
        }

        private static Text CreateLabel(Transform parent, string name, string text, Font font, int maxSize, Color color, Vector2 minA, Vector2 maxA)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontStyle = FontStyle.Bold;
            txt.fontSize = maxSize;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 12;
            txt.resizeTextMaxSize = maxSize;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = text;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateActionBtn(
            Transform parent,
            string name,
            string label,
            Font font,
            Sprite panelSp,
            Color bgCol,
            Color txtCol,
            Vector2 minA,
            Vector2 maxA,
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
            bgImg.color = bgCol;

            lblTxt = CreateLabel(rt, "Label", label, font, 22, txtCol, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));
            return go.GetComponent<Button>();
        }
    }
}