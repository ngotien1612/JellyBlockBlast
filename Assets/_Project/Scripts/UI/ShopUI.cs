using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.UI
{
    public class ShopUI : MonoBehaviour
    {
        public enum ShopTab
        {
            Skins = 0,
            Themes = 1
        }

        [Header("Root & Header")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Text goldBalanceText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button closeButton;

        [Header("Tabs")]
        [SerializeField] private Button skinsTabButton;
        [SerializeField] private Image skinsTabBg;
        [SerializeField] private Button themesTabButton;
        [SerializeField] private Image themesTabBg;

        [Header("Item Cards (Up to 8: 4 Skins, 8 Themes incl. 4 Room Bonuses)")]
        [SerializeField] private GameObject[] cardRoots = new GameObject[8];
        [SerializeField] private Image[] cardSwatchBg = new Image[8];
        [SerializeField] private Image[] cardSwatchIcon = new Image[8];
        [SerializeField] private Text[] cardTitleTexts = new Text[8];
        [SerializeField] private Text[] cardSubtitleTexts = new Text[8];
        [SerializeField] private Button[] cardActionButtons = new Button[8];
        [SerializeField] private Image[] cardActionButtonBgs = new Image[8];
        [SerializeField] private Text[] cardActionButtonTexts = new Text[8];

        private ShopTab _activeTab = ShopTab.Skins;
        private BlockSkinSO[] _skins;
        private BoardThemeSO[] _themes;
        private SaveManager _save;
        private Func<BlockSkinSO, bool> _onSelectOrBuySkin;
        private Func<BoardThemeSO, bool> _onSelectOrBuyTheme;
        private Action _onClose;
        private float _feedbackTimer;
        private bool _subscribedLoc;
        private Text _shopTitleLabel;
        private Text _closeBtnLabel;
        private Text _skinsTabLabel;
        private Text _themesTabLabel;

        public bool IsVisible => rootPanel != null && rootPanel.activeSelf;
        public ShopTab ActiveTab => _activeTab;

        public void SetReferences(
            GameObject root,
            Text goldTxt,
            Text feedbackTxt,
            Button closeBtn,
            Button skinsBtn,
            Image skinsBg,
            Button themesBtn,
            Image themesBg,
            GameObject[] cards,
            Image[] swatchBgs,
            Image[] swatchIcons,
            Text[] titles,
            Text[] subtitles,
            Button[] actionBtns,
            Image[] actionBgs,
            Text[] actionTxts)
        {
            rootPanel = root;
            goldBalanceText = goldTxt;
            feedbackText = feedbackTxt;
            closeButton = closeBtn;
            skinsTabButton = skinsBtn;
            skinsTabBg = skinsBg;
            themesTabButton = themesBtn;
            themesTabBg = themesBg;
            cardRoots = cards;
            cardSwatchBg = swatchBgs;
            cardSwatchIcon = swatchIcons;
            cardTitleTexts = titles;
            cardSubtitleTexts = subtitles;
            cardActionButtons = actionBtns;
            cardActionButtonBgs = actionBgs;
            cardActionButtonTexts = actionTxts;
        }

        public void Initialize(
            SaveManager save,
            BlockSkinSO[] skins,
            BoardThemeSO[] themes,
            Func<BlockSkinSO, bool> onSelectOrBuySkin,
            Func<BoardThemeSO, bool> onSelectOrBuyTheme,
            Action onClose)
        {
            _save = save;
            _skins = skins;
            _themes = themes;
            _onSelectOrBuySkin = onSelectOrBuySkin;
            _onSelectOrBuyTheme = onSelectOrBuyTheme;
            _onClose = onClose;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() =>
                {
                    Hide();
                    _onClose?.Invoke();
                });
            }
            if (skinsTabButton != null)
            {
                skinsTabButton.onClick.RemoveAllListeners();
                skinsTabButton.onClick.AddListener(() => SelectTab(ShopTab.Skins));
            }
            if (themesTabButton != null)
            {
                themesTabButton.onClick.RemoveAllListeners();
                themesTabButton.onClick.AddListener(() => SelectTab(ShopTab.Themes));
            }

            EnsureCardCapacity(8);

            if (cardActionButtons != null)
            {
                for (int i = 0; i < cardActionButtons.Length; i++)
                {
                    int idx = i;
                    if (cardActionButtons[i] != null)
                    {
                        cardActionButtons[i].onClick.RemoveAllListeners();
                        cardActionButtons[i].onClick.AddListener(() => OnCardClicked(idx));
                    }
                }
            }

            ResolveStaticLabels();
            if (!_subscribedLoc)
            {
                Loc.OnLanguageChanged += HandleLanguageChanged;
                _subscribedLoc = true;
            }
            RefreshStaticLabels();

            Hide();
        }

        private void OnDestroy()
        {
            if (_subscribedLoc)
            {
                Loc.OnLanguageChanged -= HandleLanguageChanged;
                _subscribedLoc = false;
            }
        }

        private void HandleLanguageChanged()
        {
            RefreshStaticLabels();
            Refresh();
        }

        private void ResolveStaticLabels()
        {
            if (rootPanel != null)
            {
                Transform card = rootPanel.transform.Find("ShopCard");
                if (card != null && _shopTitleLabel == null)
                {
                    _shopTitleLabel = (card.Find("ShopTitle") ?? card.Find("Title"))?.GetComponent<Text>();
                }
            }
            if (closeButton != null && _closeBtnLabel == null)
                _closeBtnLabel = (closeButton.transform.Find("Label") ?? closeButton.transform.Find("Text"))?.GetComponent<Text>() ?? closeButton.GetComponentInChildren<Text>(true);
            if (skinsTabButton != null && _skinsTabLabel == null)
                _skinsTabLabel = (skinsTabButton.transform.Find("Label") ?? skinsTabButton.transform.Find("Text"))?.GetComponent<Text>() ?? skinsTabButton.GetComponentInChildren<Text>(true);
            if (themesTabButton != null && _themesTabLabel == null)
                _themesTabLabel = (themesTabButton.transform.Find("Label") ?? themesTabButton.transform.Find("Text"))?.GetComponent<Text>() ?? themesTabButton.GetComponentInChildren<Text>(true);
        }

        private void RefreshStaticLabels()
        {
            ResolveStaticLabels();
            if (_shopTitleLabel != null) _shopTitleLabel.text = Loc.Get("shop.title");
            if (_closeBtnLabel != null) _closeBtnLabel.text = Loc.Get("shop.close");
            if (_skinsTabLabel != null) _skinsTabLabel.text = Loc.Get("shop.tab_skins");
            if (_themesTabLabel != null) _themesTabLabel.text = Loc.Get("shop.tab_themes");
        }

        public void Show(ShopTab initialTab = ShopTab.Skins)
        {
            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
            }
            SetFeedback(string.Empty);
            SelectTab(initialTab);
        }

        public void Hide()
        {
            if (rootPanel != null)
            {
                rootPanel.SetActive(false);
            }
        }

        public void SelectTab(ShopTab tab)
        {
            _activeTab = tab;
            Refresh();
        }

        public void Refresh()
        {
            if (_save == null || _save.Data == null)
            {
                return;
            }

            if (goldBalanceText != null)
            {
                goldBalanceText.text = Loc.Format("shop.gold_fmt", _save.Data.gold.ToString("N0"));
            }

            Color activeTabCol = new Color(0.24f, 0.72f, 0.98f, 1f);
            Color inactiveTabCol = new Color(0.18f, 0.21f, 0.38f, 0.95f);

            if (skinsTabBg != null) skinsTabBg.color = _activeTab == ShopTab.Skins ? activeTabCol : inactiveTabCol;
            if (themesTabBg != null) themesTabBg.color = _activeTab == ShopTab.Themes ? activeTabCol : inactiveTabCol;

            if (_activeTab == ShopTab.Skins)
            {
                RefreshSkinsCards();
            }
            else
            {
                RefreshThemesCards();
            }
        }

        private void RefreshSkinsCards()
        {
            int count = _skins != null ? _skins.Length : 0;

            if (cardRoots != null && cardRoots.Length > 0 && cardRoots[0] != null)
            {
                GridLayoutGroup glg = cardRoots[0].transform.parent?.GetComponent<GridLayoutGroup>();
                if (glg != null)
                {
                    glg.cellSize = new Vector2(glg.cellSize.x, 120f);
                }
            }

            for (int i = 0; i < cardRoots.Length; i++)
            {
                bool hasItem = i < count && _skins[i] != null;
                if (cardRoots[i] != null) cardRoots[i].SetActive(hasItem);
                if (!hasItem) continue;

                BlockSkinSO skin = _skins[i];
                bool unlocked = _save.IsSkinUnlocked(skin.skinId);
                bool equipped = _save.Data.equippedSkinId == skin.skinId;
                bool affordable = _save.Data.gold >= skin.price;

                if (cardSwatchBg[i] != null)
                {
                    cardSwatchBg[i].color = new Color(0.12f, 0.14f, 0.28f, 1f);
                }
                if (cardSwatchIcon[i] != null)
                {
                    cardSwatchIcon[i].sprite = skin.GetCellSprite(0);
                    cardSwatchIcon[i].color = skin.GetTileTint(0);
                }
                if (cardTitleTexts[i] != null) cardTitleTexts[i].text = Loc.GetOrFallback($"shop.skin.{skin.skinId}.name", skin.displayName);
                if (cardSubtitleTexts[i] != null) cardSubtitleTexts[i].text = Loc.GetOrFallback($"shop.skin.{skin.skinId}.sub", skin.subtitle);

                ConfigureActionButton(i, unlocked, equipped, affordable, skin.price);
            }
        }

        private void EnsureCardCapacity(int desiredCount)
        {
            if (cardRoots == null || cardRoots.Length == 0 || cardRoots[0] == null) return;
            if (cardRoots.Length >= desiredCount && cardRoots[desiredCount - 1] != null) return;

            int oldLen = cardRoots.Length;
            GameObject template = cardRoots[oldLen - 1] != null ? cardRoots[oldLen - 1] : cardRoots[0];
            Transform parent = template.transform.parent;

            Array.Resize(ref cardRoots, desiredCount);
            Array.Resize(ref cardSwatchBg, desiredCount);
            Array.Resize(ref cardSwatchIcon, desiredCount);
            Array.Resize(ref cardTitleTexts, desiredCount);
            Array.Resize(ref cardSubtitleTexts, desiredCount);
            Array.Resize(ref cardActionButtons, desiredCount);
            Array.Resize(ref cardActionButtonBgs, desiredCount);
            Array.Resize(ref cardActionButtonTexts, desiredCount);

            for (int i = 0; i < desiredCount; i++)
            {
                if (cardRoots[i] != null) continue;
                GameObject cloned = Instantiate(template, parent, false);
                cloned.name = $"ShopCard_{i}";
                cardRoots[i] = cloned;
                cardSwatchBg[i] = cloned.transform.Find("SwatchBg")?.GetComponent<Image>();
                cardSwatchIcon[i] = cloned.transform.Find("SwatchBg/Icon")?.GetComponent<Image>();
                cardTitleTexts[i] = cloned.transform.Find("Title")?.GetComponent<Text>();
                cardSubtitleTexts[i] = cloned.transform.Find("Subtitle")?.GetComponent<Text>();
                Transform actTr = cloned.transform.Find("ActionBtn");
                if (actTr != null)
                {
                    cardActionButtons[i] = actTr.GetComponent<Button>();
                    cardActionButtonBgs[i] = actTr.GetComponent<Image>();
                    cardActionButtonTexts[i] = actTr.GetComponentInChildren<Text>(true);
                }
            }
        }

        private void RefreshThemesCards()
        {
            int count = _themes != null ? _themes.Length : 0;
            EnsureCardCapacity(Mathf.Max(6, count));

            if (cardRoots != null && cardRoots.Length > 0 && cardRoots[0] != null)
            {
                GridLayoutGroup glg = cardRoots[0].transform.parent?.GetComponent<GridLayoutGroup>();
                if (glg != null)
                {
                    glg.cellSize = count > 6 ? new Vector2(glg.cellSize.x, 96f) : new Vector2(glg.cellSize.x, 120f);
                }
            }

            for (int i = 0; i < cardRoots.Length; i++)
            {
                bool hasItem = i < count && _themes[i] != null;
                if (cardRoots[i] != null) cardRoots[i].SetActive(hasItem);
                if (!hasItem) continue;

                BoardThemeSO theme = _themes[i];
                bool unlocked = _save.IsThemeUnlocked(theme.themeId);
                bool equipped = _save.Data.equippedThemeId == theme.themeId;
                bool affordable = _save.Data.gold >= theme.price;

                if (cardSwatchBg[i] != null)
                {
                    cardSwatchBg[i].color = theme.boardFrameColor;
                }
                if (cardSwatchIcon[i] != null)
                {
                    cardSwatchIcon[i].sprite = theme.emptyCellSprite != null ? theme.emptyCellSprite : theme.roundedPanelSprite;
                    cardSwatchIcon[i].color = theme.emptyCellColor;
                }
                if (cardTitleTexts[i] != null) cardTitleTexts[i].text = Loc.GetOrFallback($"shop.theme.{theme.themeId}.name", theme.displayName);
                if (cardSubtitleTexts[i] != null) cardSubtitleTexts[i].text = Loc.GetOrFallback($"shop.theme.{theme.themeId}.sub", theme.subtitle);

                ConfigureThemeActionButton(i, unlocked, equipped, affordable, theme);
            }
        }

        private void ConfigureThemeActionButton(int idx, bool unlocked, bool equipped, bool affordable, BoardThemeSO theme)
        {
            if (!unlocked && theme.isRoomBonusReward)
            {
                SetButtonInteractiveKeepBrightness(cardActionButtons[idx], false);
                cardActionButtonBgs[idx].color = new Color(0.46f, 0.30f, 0.68f, 0.96f);
                string fallbackReq = string.IsNullOrEmpty(theme.unlockRequirementLabel)
                    ? Loc.Get("shop.room_bonus")
                    : theme.unlockRequirementLabel;
                cardActionButtonTexts[idx].text = Loc.GetOrFallback($"shop.theme.{theme.themeId}.req", fallbackReq);
                cardActionButtonTexts[idx].color = Color.white;
                SetLabelOutlineEnabled(cardActionButtonTexts[idx], true);
                return;
            }

            ConfigureActionButton(idx, unlocked, equipped, affordable, theme.price);
        }

        private void ConfigureActionButton(int idx, bool unlocked, bool equipped, bool affordable, int price)
        {
            SetButtonInteractiveKeepBrightness(cardActionButtons[idx], !equipped);

            if (equipped)
            {
                cardActionButtonBgs[idx].color = new Color(0.18f, 0.78f, 0.45f, 1f);
                cardActionButtonTexts[idx].text = Loc.Get("shop.equipped");
                cardActionButtonTexts[idx].color = Color.white;
                SetLabelOutlineEnabled(cardActionButtonTexts[idx], true);
            }
            else if (unlocked)
            {
                cardActionButtonBgs[idx].color = new Color(0.24f, 0.64f, 0.98f, 1f);
                cardActionButtonTexts[idx].text = Loc.Get("shop.equip");
                cardActionButtonTexts[idx].color = Color.white;
                SetLabelOutlineEnabled(cardActionButtonTexts[idx], true);
            }
            else if (affordable)
            {
                cardActionButtonBgs[idx].color = new Color(1.00f, 0.78f, 0.20f, 1f);
                cardActionButtonTexts[idx].text = Loc.Format("shop.buy_fmt", price);
                cardActionButtonTexts[idx].color = new Color(0.18f, 0.10f, 0.03f, 1f);
                SetLabelOutlineEnabled(cardActionButtonTexts[idx], false);
            }
            else
            {
                cardActionButtonBgs[idx].color = new Color(0.30f, 0.26f, 0.48f, 0.92f);
                cardActionButtonTexts[idx].text = $"{price} G";
                cardActionButtonTexts[idx].color = new Color(0.84f, 0.86f, 0.96f, 0.92f);
                SetLabelOutlineEnabled(cardActionButtonTexts[idx], false);
            }
        }

        private static void SetButtonInteractiveKeepBrightness(Button btn, bool interactable)
        {
            if (btn == null) return;
            ColorBlock cb = btn.colors;
            cb.disabledColor = Color.white;
            btn.colors = cb;
            btn.interactable = interactable;
        }

        private static void SetLabelOutlineEnabled(Text txt, bool enabled)
        {
            if (txt == null) return;
            Outline ol = txt.GetComponent<Outline>();
            if (ol != null) ol.enabled = enabled;
        }

        private void OnCardClicked(int idx)
        {
            if (_activeTab == ShopTab.Skins)
            {
                if (_skins == null || idx < 0 || idx >= _skins.Length || _skins[idx] == null) return;
                BlockSkinSO skin = _skins[idx];
                bool ok = _onSelectOrBuySkin != null && _onSelectOrBuySkin(skin);
                string locName = Loc.GetOrFallback($"shop.skin.{skin.skinId}.name", skin.displayName);
                SetFeedback(ok ? Loc.Format("shop.equipped_msg_fmt", locName.ToUpperInvariant()) : Loc.Format("booster.need_gold_fmt", skin.price));
            }
            else
            {
                if (_themes == null || idx < 0 || idx >= _themes.Length || _themes[idx] == null) return;
                BoardThemeSO theme = _themes[idx];
                bool ok = _onSelectOrBuyTheme != null && _onSelectOrBuyTheme(theme);
                string locName = Loc.GetOrFallback($"shop.theme.{theme.themeId}.name", theme.displayName);
                SetFeedback(ok ? Loc.Format("shop.equipped_msg_fmt", locName.ToUpperInvariant()) : Loc.Format("booster.need_gold_fmt", theme.price));
            }

            Refresh();
        }

        private void SetFeedback(string message)
        {
            if (feedbackText == null) return;
            feedbackText.text = message;
            feedbackText.gameObject.SetActive(!string.IsNullOrEmpty(message));
            _feedbackTimer = string.IsNullOrEmpty(message) ? 0f : 1.8f;
        }

        private void Update()
        {
            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= Time.unscaledDeltaTime;
                if (_feedbackTimer <= 0f && feedbackText != null)
                {
                    feedbackText.gameObject.SetActive(false);
                }
            }
        }
    }
}
