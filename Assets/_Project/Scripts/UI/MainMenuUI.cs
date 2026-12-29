using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        public const int LevelsPerPage = 20;

        [Header("Root & Panels")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private GameObject levelSelectOverlay;
        [SerializeField] private RectTransform levelSelectCardRect;
        [SerializeField] private GridLayoutGroup levelsGridLayout;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text goldText;
        [SerializeField] private Text starsText;

        [Header("Primary Buttons")]
        [SerializeField] private Button levelModeButton;
        [SerializeField] private Text levelModeButtonLabel;
        [SerializeField] private Button selectLevelButton;
        [SerializeField] private Button endlessModeButton;
        [SerializeField] private Button gravityModeButton;
        [SerializeField] private Button dailyChallengeButton;
        [SerializeField] private Text dailyChallengeLabel;
        [SerializeField] private GameObject dailyCompletedBadge;
        [SerializeField] private Button decorRoomButton;
        [SerializeField] private GameObject decorRoomBadge;
        [SerializeField] private Button questsChestButton;
        [SerializeField] private GameObject questsChestBadge;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button closeLevelSelectButton;

        [Header("Phase 7: Level Select Pagination")]
        [SerializeField] private Button prevPageButton;
        [SerializeField] private Button nextPageButton;
        [SerializeField] private Text pageIndicatorText;

        [Header("Level Select Grid (20 Pooled Buttons)")]
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private Image[] levelButtonBgs;
        [SerializeField] private Text[] levelNumberTexts;
        [SerializeField] private Text[] levelStarTexts;

        private Action<int> _onPlayLevel;
        private Action _onPlayEndless;
        private Action _onPlayGravity;
        private Action _onPlayDaily;
        private Action _onOpenDecorRoom;
        private Action _onOpenQuestsChest;
        private Action _onOpenShop;
        private Action _onOpenSettings;
        private SaveManager _cachedSaveManager;
        private int _highestUnlocked = 1;
        private int _currentPage;
        private bool _subscribedLoc;

        private Text _selectLevelBtnLabel;
        private Text _endlessBtnLabel;
        private Text _gravityBtnLabel;
        private Text _decorBtnLabel;
        private Text _decorBadgeLabel;
        private Text _questsBtnLabel;
        private Text _questsBadgeLabel;
        private Text _dailyDoneBadgeLabel;
        private Text _shopBtnLabel;
        private Text _settingsBtnLabel;
        private Text _lvlSelectTitleLabel;
        private Text _closeLvlSelectLabel;
        private Text _prevPageLabel;
        private Text _nextPageLabel;
        private Text _goldCapLabel;
        private Text _starsCapLabel;

        public bool IsVisible => rootPanel != null && rootPanel.activeSelf;
        public bool IsLevelSelectOpen => levelSelectOverlay != null && levelSelectOverlay.activeSelf;
        public int CurrentPage => _currentPage;
        public int TotalPages => Mathf.Max(1, Mathf.CeilToInt(SaveManager.TotalLevelCount / (float)LevelsPerPage));

        public void SetReferences(
            GameObject root,
            GameObject levelSelect,
            Text title,
            Text subtitle,
            Text gold,
            Text stars,
            Button levelBtn,
            Text levelBtnLabel,
            Button selectLvlBtn,
            Button endlessBtn,
            Button shopBtn,
            Button closeLvlSelectBtn,
            Button[] lvlBtns,
            Image[] lvlBgs,
            Text[] lvlNumTxts,
            Text[] lvlStarTxts)
        {
            rootPanel = root;
            levelSelectOverlay = levelSelect;
            titleText = title;
            subtitleText = subtitle;
            goldText = gold;
            starsText = stars;
            levelModeButton = levelBtn;
            levelModeButtonLabel = levelBtnLabel;
            selectLevelButton = selectLvlBtn;
            endlessModeButton = endlessBtn;
            shopButton = shopBtn;
            closeLevelSelectButton = closeLvlSelectBtn;
            levelButtons = lvlBtns;
            levelButtonBgs = lvlBgs;
            levelNumberTexts = lvlNumTxts;
            levelStarTexts = lvlStarTxts;
        }

        public void SetPhase3References(Button decorBtn, GameObject decorBadge, Button settingsBtn)
        {
            decorRoomButton = decorBtn;
            decorRoomBadge = decorBadge;
            settingsButton = settingsBtn;
        }

        public void SetPhase9BReferences(Button questsBtn, GameObject questsBadge)
        {
            questsChestButton = questsBtn;
            questsChestBadge = questsBadge;
        }

        public void SetPhase4BReferences(
            Button gravityBtn,
            Button dailyBtn,
            Text dailyLabel,
            GameObject dailyDoneBadge)
        {
            gravityModeButton = gravityBtn;
            dailyChallengeButton = dailyBtn;
            dailyChallengeLabel = dailyLabel;
            dailyCompletedBadge = dailyDoneBadge;
        }

        public void SetPhase7PaginationReferences(
            Button prevBtn,
            Button nextBtn,
            Text pageTxt,
            RectTransform lvlSelectCard,
            GridLayoutGroup gridLayout)
        {
            prevPageButton = prevBtn;
            nextPageButton = nextBtn;
            pageIndicatorText = pageTxt;
            levelSelectCardRect = lvlSelectCard;
            levelsGridLayout = gridLayout;
        }

        public void Initialize(
            Action<int> onPlayLevel,
            Action onPlayEndless,
            Action onOpenShop,
            Action onOpenDecorRoom = null,
            Action onOpenSettings = null,
            Action onPlayGravity = null,
            Action onPlayDaily = null,
            Action onOpenQuestsChest = null)
        {
            _onPlayLevel = onPlayLevel;
            _onPlayEndless = onPlayEndless;
            _onPlayGravity = onPlayGravity;
            _onPlayDaily = onPlayDaily;
            _onOpenShop = onOpenShop;
            _onOpenDecorRoom = onOpenDecorRoom;
            _onOpenSettings = onOpenSettings;
            _onOpenQuestsChest = onOpenQuestsChest;

            if (levelModeButton != null)
            {
                levelModeButton.onClick.RemoveAllListeners();
                levelModeButton.onClick.AddListener(() => _onPlayLevel?.Invoke(_highestUnlocked));
            }
            if (selectLevelButton != null)
            {
                selectLevelButton.onClick.RemoveAllListeners();
                selectLevelButton.onClick.AddListener(OpenLevelSelect);
            }
            if (endlessModeButton != null)
            {
                endlessModeButton.onClick.RemoveAllListeners();
                endlessModeButton.onClick.AddListener(() => _onPlayEndless?.Invoke());
            }
            if (gravityModeButton != null)
            {
                gravityModeButton.onClick.RemoveAllListeners();
                gravityModeButton.onClick.AddListener(() => _onPlayGravity?.Invoke());
            }
            if (dailyChallengeButton != null)
            {
                dailyChallengeButton.onClick.RemoveAllListeners();
                dailyChallengeButton.onClick.AddListener(() => _onPlayDaily?.Invoke());
            }
            if (decorRoomButton != null)
            {
                decorRoomButton.onClick.RemoveAllListeners();
                decorRoomButton.onClick.AddListener(() => _onOpenDecorRoom?.Invoke());
            }
            if (questsChestButton == null && rootPanel != null)
            {
                Transform qTr = rootPanel.transform.Find("MenuCenterCard/MenuButtons/MetaRow/QuestsChestBtn")
                    ?? rootPanel.transform.Find("MenuCard/QuestsChestBtn");
                if (qTr == null && decorRoomButton != null && decorRoomButton.transform.parent != null)
                {
                    GameObject cloned = Instantiate(decorRoomButton.gameObject, decorRoomButton.transform.parent, false);
                    cloned.name = "QuestsChestBtn";
                    cloned.transform.SetSiblingIndex(decorRoomButton.transform.GetSiblingIndex() + 1);
                    Transform oldBadge = cloned.transform.Find("DecorBadge") ?? cloned.transform.Find("Badge");
                    if (oldBadge != null) oldBadge.name = "QuestsBadge";
                    Image qImg = cloned.GetComponent<Image>();
                    if (qImg != null) qImg.color = new Color(0.98f, 0.66f, 0.15f, 1f);
                    qTr = cloned.transform;
                }
                if (qTr != null)
                {
                    questsChestButton = qTr.GetComponent<Button>();
                    questsChestBadge = (qTr.Find("QuestsBadge") ?? qTr.Find("DecorBadge") ?? qTr.Find("Badge"))?.gameObject;
                }
            }
            if (questsChestButton != null)
            {
                questsChestButton.onClick.RemoveAllListeners();
                questsChestButton.onClick.AddListener(() => _onOpenQuestsChest?.Invoke());
            }
            if (shopButton != null)
            {
                shopButton.onClick.RemoveAllListeners();
                shopButton.onClick.AddListener(() => _onOpenShop?.Invoke());
            }
            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(() => _onOpenSettings?.Invoke());
            }
            if (closeLevelSelectButton != null)
            {
                closeLevelSelectButton.onClick.RemoveAllListeners();
                closeLevelSelectButton.onClick.AddListener(CloseLevelSelect);
            }

            EnsurePaginationResolved();
            if (prevPageButton != null)
            {
                prevPageButton.onClick.RemoveAllListeners();
                prevPageButton.onClick.AddListener(PrevPage);
            }
            if (nextPageButton != null)
            {
                nextPageButton.onClick.RemoveAllListeners();
                nextPageButton.onClick.AddListener(NextPage);
            }

            if (levelButtons != null)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    int slotIdx = i;
                    if (levelButtons[i] != null)
                    {
                        levelButtons[i].onClick.RemoveAllListeners();
                        levelButtons[i].onClick.AddListener(() =>
                        {
                            int lvlNum = _currentPage * LevelsPerPage + slotIdx + 1;
                            if (lvlNum <= SaveManager.TotalLevelCount)
                            {
                                CloseLevelSelect();
                                _onPlayLevel?.Invoke(lvlNum);
                            }
                        });
                    }
                }
            }

            CloseLevelSelect();

            ResolveStaticLabels();
            if (!_subscribedLoc)
            {
                Loc.OnLanguageChanged += HandleLanguageChanged;
                _subscribedLoc = true;
            }
            RefreshStaticLocalizedTexts();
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
            RefreshStaticLocalizedTexts();
            if (_cachedSaveManager != null)
            {
                Refresh(_cachedSaveManager);
            }
            else
            {
                RefreshLevelSelectPage();
            }
        }

        private static Text FindButtonDirectLabel(Button btn)
        {
            if (btn == null) return null;
            Transform t = btn.transform.Find("Label") ?? btn.transform.Find("Text") ?? btn.transform.Find("Title");
            return t != null ? t.GetComponent<Text>() : btn.GetComponentInChildren<Text>(true);
        }

        private void ResolveStaticLabels()
        {
            EnsurePaginationResolved();
            _selectLevelBtnLabel = FindButtonDirectLabel(selectLevelButton);
            _endlessBtnLabel = FindButtonDirectLabel(endlessModeButton);
            _gravityBtnLabel = FindButtonDirectLabel(gravityModeButton);
            _decorBtnLabel = FindButtonDirectLabel(decorRoomButton);
            _questsBtnLabel = FindButtonDirectLabel(questsChestButton);
            _shopBtnLabel = FindButtonDirectLabel(shopButton);
            _settingsBtnLabel = FindButtonDirectLabel(settingsButton);
            _closeLvlSelectLabel = FindButtonDirectLabel(closeLevelSelectButton);
            _prevPageLabel = FindButtonDirectLabel(prevPageButton);
            _nextPageLabel = FindButtonDirectLabel(nextPageButton);

            if (decorRoomBadge != null) _decorBadgeLabel = decorRoomBadge.GetComponentInChildren<Text>(true);
            if (questsChestBadge != null) _questsBadgeLabel = questsChestBadge.GetComponentInChildren<Text>(true);
            if (dailyCompletedBadge != null) _dailyDoneBadgeLabel = dailyCompletedBadge.GetComponentInChildren<Text>(true);
            if (levelSelectCardRect != null)
            {
                Transform titleTr = levelSelectCardRect.Find("Header") ?? levelSelectCardRect.Find("Title") ?? levelSelectCardRect.Find("HeaderTitle");
                if (titleTr != null) _lvlSelectTitleLabel = titleTr.GetComponent<Text>();
            }
            if (rootPanel != null)
            {
                _goldCapLabel = rootPanel.transform.Find("MenuCenterCard/BalanceRow/GoldPill/Caption")?.GetComponent<Text>();
                _starsCapLabel = rootPanel.transform.Find("MenuCenterCard/BalanceRow/StarsPill/Caption")?.GetComponent<Text>();
            }
        }

        private static void ApplyBestFitText(Text txt, string value, int minSz = 11, int maxSz = 22)
        {
            if (txt == null) return;
            txt.text = value;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSz;
            txt.resizeTextMaxSize = Mathf.Max(minSz + 2, Mathf.Max(txt.fontSize, maxSz));
        }

        public void RefreshStaticLocalizedTexts()
        {
            ResolveStaticLabels();
            if (subtitleText != null) subtitleText.text = Loc.Get("menu.subtitle");
            if (_goldCapLabel != null) _goldCapLabel.text = Loc.Get("menu.gold");
            if (_starsCapLabel != null) _starsCapLabel.text = Loc.Get("menu.stars");
            ApplyBestFitText(_selectLevelBtnLabel, Loc.Get("menu.levels"), 11, 18);
            ApplyBestFitText(_endlessBtnLabel, Loc.Get("menu.endless"), 12, 22);
            ApplyBestFitText(_gravityBtnLabel, Loc.Get("menu.gravity"), 12, 22);
            ApplyBestFitText(_decorBtnLabel, Loc.Get("menu.decor"), 11, 19);
            ApplyBestFitText(_decorBadgeLabel, Loc.Get("menu.new_badge"), 9, 14);
            ApplyBestFitText(_questsBtnLabel, Loc.Get("menu.quests_chest"), 11, 19);
            ApplyBestFitText(_questsBadgeLabel, Loc.Get("menu.new_badge"), 9, 14);
            ApplyBestFitText(_dailyDoneBadgeLabel, Loc.Get("menu.daily_done"), 9, 15);
            ApplyBestFitText(_shopBtnLabel, Loc.Get("menu.shop"), 12, 20);
            ApplyBestFitText(_settingsBtnLabel, Loc.Get("menu.set"), 10, 17);
            ApplyBestFitText(_lvlSelectTitleLabel, Loc.Get("lvlselect.title"), 16, 28);
            ApplyBestFitText(_closeLvlSelectLabel, Loc.Get("lvlselect.close"), 11, 18);
            ApplyBestFitText(_prevPageLabel, Loc.Get("lvlselect.prev"), 11, 18);
            ApplyBestFitText(_nextPageLabel, Loc.Get("lvlselect.next"), 11, 18);
        }

        private void EnsurePaginationResolved()
        {
            if (levelSelectOverlay == null) return;
            Transform card = levelSelectCardRect != null
                ? levelSelectCardRect
                : levelSelectOverlay.transform.Find("LevelSelectCard");
            if (card == null) return;

            if (levelSelectCardRect == null) levelSelectCardRect = card as RectTransform;
            if (levelsGridLayout == null)
            {
                Transform gridTr = card.Find("LevelsGrid");
                if (gridTr != null) levelsGridLayout = gridTr.GetComponent<GridLayoutGroup>();
            }
            Transform pagBar = card.Find("PaginationBar");
            if (pagBar != null)
            {
                if (prevPageButton == null) prevPageButton = pagBar.Find("PrevPageBtn")?.GetComponent<Button>();
                if (nextPageButton == null) nextPageButton = pagBar.Find("NextPageBtn")?.GetComponent<Button>();
                if (pageIndicatorText == null) pageIndicatorText = pagBar.Find("PageIndicatorText")?.GetComponent<Text>();
            }
        }

        public void Show()
        {
            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
            }
            CloseLevelSelect();
            RefreshStaticLocalizedTexts();
        }

        public void Hide()
        {
            CloseLevelSelect();
            if (rootPanel != null)
            {
                rootPanel.SetActive(false);
            }
        }

        public void OpenLevelSelect()
        {
            // Auto-jump to the page containing the player's current highest unlocked level
            _currentPage = Mathf.Clamp((_highestUnlocked - 1) / LevelsPerPage, 0, TotalPages - 1);
            if (levelSelectOverlay != null)
            {
                levelSelectOverlay.SetActive(true);
            }
            RefreshLevelSelectPage();
        }

        public void CloseLevelSelect()
        {
            if (levelSelectOverlay != null)
            {
                levelSelectOverlay.SetActive(false);
            }
        }

        public void GoToPage(int pageIndex)
        {
            _currentPage = Mathf.Clamp(pageIndex, 0, TotalPages - 1);
            RefreshLevelSelectPage();
        }

        public void PrevPage()
        {
            if (_currentPage > 0)
            {
                _currentPage--;
                RefreshLevelSelectPage();
            }
        }

        public void NextPage()
        {
            if (_currentPage < TotalPages - 1)
            {
                _currentPage++;
                RefreshLevelSelectPage();
            }
        }

        public void Refresh(SaveManager saveManager)
        {
            if (saveManager == null || saveManager.Data == null)
            {
                return;
            }

            _cachedSaveManager = saveManager;
            SaveData data = saveManager.Data;
            _highestUnlocked = Mathf.Clamp(data.highestUnlockedLevel, 1, SaveManager.TotalLevelCount);

            if (goldText != null)
            {
                goldText.text = data.gold.ToString("N0");
            }
            if (starsText != null)
            {
                starsText.text = saveManager.AvailableStars.ToString("N0");
            }
            if (decorRoomBadge != null)
            {
                decorRoomBadge.SetActive(RoomCatalog.HasAnyAffordableItem(saveManager));
            }
            if (questsChestBadge != null)
            {
                questsChestBadge.SetActive(saveManager.HasAnyClaimableQuestOrChest());
            }
            if (levelModeButtonLabel != null)
            {
                ApplyBestFitText(levelModeButtonLabel, Loc.Format("menu.level_mode_fmt", _highestUnlocked), 14, 24);
            }
            if (dailyChallengeLabel != null)
            {
                string today = SaveManager.GetTodayDateKey();
                string dailyTxt = data.dailyStreak > 0
                    ? Loc.Format("menu.daily_streak_fmt", today, data.dailyStreak)
                    : Loc.Format("menu.daily_fmt", today);
                ApplyBestFitText(dailyChallengeLabel, dailyTxt, 12, 20);
            }
            if (dailyCompletedBadge != null)
            {
                dailyCompletedBadge.SetActive(saveManager.IsDailyCompletedToday());
            }

            RefreshLevelSelectPage();
        }

        public void RefreshLevelSelectPage()
        {
            EnsurePaginationResolved();
            int totalPages = TotalPages;
            _currentPage = Mathf.Clamp(_currentPage, 0, totalPages - 1);

            int startLvl = _currentPage * LevelsPerPage + 1;
            int endLvl = Mathf.Min(SaveManager.TotalLevelCount, startLvl + LevelsPerPage - 1);

            if (pageIndicatorText != null)
            {
                pageIndicatorText.text = Loc.Format("lvlselect.page_fmt", _currentPage + 1, totalPages, startLvl, endLvl);
            }
            if (prevPageButton != null)
            {
                prevPageButton.interactable = _currentPage > 0;
            }
            if (nextPageButton != null)
            {
                nextPageButton.interactable = _currentPage < totalPages - 1;
            }

            if (levelButtons == null)
            {
                return;
            }

            for (int i = 0; i < levelButtons.Length; i++)
            {
                int lvlNum = startLvl + i;
                bool inRange = lvlNum <= SaveManager.TotalLevelCount;

                if (levelButtons[i] != null)
                {
                    levelButtons[i].gameObject.SetActive(inRange);
                }
                if (!inRange)
                {
                    continue;
                }

                bool unlocked = lvlNum <= _highestUnlocked;
                bool isBoss = (lvlNum % 5 == 0);
                int stars = _cachedSaveManager != null ? _cachedSaveManager.GetLevelStars(lvlNum) : 0;

                if (levelButtons[i] != null)
                {
                    levelButtons[i].interactable = unlocked;
                }

                if (levelButtonBgs != null && i < levelButtonBgs.Length && levelButtonBgs[i] != null)
                {
                    if (!unlocked)
                    {
                        levelButtonBgs[i].color = isBoss
                            ? new Color(0.28f, 0.18f, 0.40f, 0.84f)
                            : new Color(0.21f, 0.17f, 0.35f, 0.78f);
                    }
                    else if (lvlNum == _highestUnlocked)
                    {
                        levelButtonBgs[i].color = isBoss
                            ? new Color(0.84f, 0.32f, 0.72f, 1f)
                            : new Color(0.18f, 0.76f, 0.48f, 1f);
                    }
                    else if (isBoss)
                    {
                        levelButtonBgs[i].color = new Color(0.52f, 0.28f, 0.72f, 0.98f);
                    }
                    else
                    {
                        levelButtonBgs[i].color = new Color(0.30f, 0.26f, 0.56f, 0.98f);
                    }
                }

                if (levelNumberTexts != null && i < levelNumberTexts.Length && levelNumberTexts[i] != null)
                {
                    levelNumberTexts[i].text = unlocked ? lvlNum.ToString() : Loc.Format("lvlselect.lvl_fmt", lvlNum);
                    levelNumberTexts[i].color = unlocked
                        ? Color.white
                        : (isBoss ? new Color(0.84f, 0.66f, 0.92f, 0.85f) : new Color(0.55f, 0.60f, 0.76f, 0.78f));
                }

                if (levelStarTexts != null && i < levelStarTexts.Length && levelStarTexts[i] != null)
                {
                    if (!unlocked)
                    {
                        levelStarTexts[i].text = isBoss ? Loc.Get("lvlselect.boss") : Loc.Get("lvlselect.locked");
                        levelStarTexts[i].color = isBoss
                            ? new Color(1.00f, 0.70f, 0.40f, 0.88f)
                            : new Color(0.62f, 0.58f, 0.78f, 0.72f);
                    }
                    else if (stars > 0)
                    {
                        levelStarTexts[i].text = Loc.Format("lvlselect.stars_fmt", stars);
                        levelStarTexts[i].color = new Color(1.0f, 0.86f, 0.26f, 1f);
                    }
                    else
                    {
                        levelStarTexts[i].text = isBoss ? Loc.Get("lvlselect.boss") : Loc.Get("lvlselect.zero_stars");
                        levelStarTexts[i].color = isBoss
                            ? new Color(1.0f, 0.78f, 0.36f, 1f)
                            : new Color(0.76f, 0.80f, 0.96f, 0.82f);
                    }
                }
            }
        }

        public void ApplyLevelSelectResponsiveLayout(bool isLandscape, Vector2 safeRootSize)
        {
            EnsurePaginationResolved();
            if (levelSelectCardRect == null) return;

            float availW = Mathf.Max(220f, safeRootSize.x - 40f);
            float availH = Mathf.Max(240f, safeRootSize.y - 44f);
            float cw = isLandscape
                ? Mathf.Clamp(availW, Mathf.Min(640f, availW), 780f)
                : Mathf.Clamp(availW, Mathf.Min(520f, availW), 700f);
            float ch = isLandscape
                ? Mathf.Clamp(availH, Mathf.Min(560f, availH), 680f)
                : Mathf.Clamp(availH, Mathf.Min(620f, availH), 780f);
            levelSelectCardRect.sizeDelta = new Vector2(cw, ch);

            if (levelsGridLayout != null)
            {
                const int cols = 5;
                const int rows = 4;
                float gridW = cw * 0.90f;
                float gridH = ch * 0.72f;
                float spX = 10f;
                float spY = 10f;
                levelsGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                levelsGridLayout.constraintCount = cols;
                levelsGridLayout.spacing = new Vector2(spX, spY);
                float cellW = Mathf.Max(52f, (gridW - spX * (cols - 1)) / cols);
                float cellH = Mathf.Max(52f, (gridH - spY * (rows - 1)) / rows);
                levelsGridLayout.cellSize = new Vector2(cellW, cellH);
            }
        }

        public void ApplyTheme(BoardThemeSO theme)
        {
            if (theme == null)
            {
                return;
            }

            if (titleText != null)
            {
                titleText.color = theme.primaryTextColor;
            }
            if (subtitleText != null)
            {
                subtitleText.color = theme.accentTextColor;
            }
        }
    }
}
