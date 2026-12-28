using System;
using UnityEngine;
using UnityEngine.UI;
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
        private Action _onOpenShop;
        private Action _onOpenSettings;
        private SaveManager _cachedSaveManager;
        private int _highestUnlocked = 1;
        private int _currentPage;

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
            Action onPlayDaily = null)
        {
            _onPlayLevel = onPlayLevel;
            _onPlayEndless = onPlayEndless;
            _onPlayGravity = onPlayGravity;
            _onPlayDaily = onPlayDaily;
            _onOpenShop = onOpenShop;
            _onOpenDecorRoom = onOpenDecorRoom;
            _onOpenSettings = onOpenSettings;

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
                starsText.text = $"★ {saveManager.AvailableStars}";
            }
            if (decorRoomBadge != null)
            {
                decorRoomBadge.SetActive(RoomCatalog.HasAnyAffordableItem(saveManager));
            }
            if (levelModeButtonLabel != null)
            {
                levelModeButtonLabel.text = $"LEVEL MODE  (LVL {_highestUnlocked})";
            }
            if (dailyChallengeLabel != null)
            {
                string today = SaveManager.GetTodayDateKey();
                dailyChallengeLabel.text = data.dailyStreak > 0
                    ? $"DAILY CHALLENGE  •  {today}  (STREAK {data.dailyStreak})"
                    : $"DAILY CHALLENGE  •  {today}";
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
                pageIndicatorText.text = $"PAGE {_currentPage + 1} / {totalPages}  •  LVL {startLvl}-{endLvl}";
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
                            ? new Color(0.22f, 0.14f, 0.32f, 0.80f)
                            : new Color(0.14f, 0.16f, 0.28f, 0.72f);
                    }
                    else if (lvlNum == _highestUnlocked)
                    {
                        levelButtonBgs[i].color = isBoss
                            ? new Color(0.72f, 0.24f, 0.78f, 1f)
                            : new Color(0.24f, 0.62f, 0.96f, 1f);
                    }
                    else if (isBoss)
                    {
                        levelButtonBgs[i].color = new Color(0.40f, 0.20f, 0.56f, 0.98f);
                    }
                    else
                    {
                        levelButtonBgs[i].color = new Color(0.22f, 0.28f, 0.54f, 0.98f);
                    }
                }

                if (levelNumberTexts != null && i < levelNumberTexts.Length && levelNumberTexts[i] != null)
                {
                    levelNumberTexts[i].text = unlocked ? lvlNum.ToString() : $"LVL {lvlNum}";
                    levelNumberTexts[i].color = unlocked
                        ? Color.white
                        : (isBoss ? new Color(0.84f, 0.66f, 0.92f, 0.85f) : new Color(0.55f, 0.60f, 0.76f, 0.78f));
                }

                if (levelStarTexts != null && i < levelStarTexts.Length && levelStarTexts[i] != null)
                {
                    if (!unlocked)
                    {
                        levelStarTexts[i].text = isBoss ? "BOSS" : "LOCKED";
                        levelStarTexts[i].color = isBoss
                            ? new Color(0.95f, 0.62f, 0.34f, 0.82f)
                            : new Color(0.48f, 0.52f, 0.68f, 0.65f);
                    }
                    else if (stars > 0)
                    {
                        levelStarTexts[i].text = stars == 3 ? "★★★" : (stars == 2 ? "★★☆" : "★☆☆");
                        levelStarTexts[i].color = new Color(1.0f, 0.84f, 0.22f, 1f);
                    }
                    else
                    {
                        levelStarTexts[i].text = isBoss ? "BOSS" : "☆☆☆";
                        levelStarTexts[i].color = isBoss
                            ? new Color(1.0f, 0.74f, 0.32f, 1f)
                            : new Color(0.66f, 0.74f, 0.92f, 0.75f);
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
