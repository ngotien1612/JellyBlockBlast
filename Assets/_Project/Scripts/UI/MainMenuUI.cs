using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Root & Panels")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private GameObject levelSelectOverlay;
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

        [Header("Level Select Grid (20 Buttons)")]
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
        private int _highestUnlocked = 1;

        public bool IsVisible => rootPanel != null && rootPanel.activeSelf;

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

            if (levelButtons != null)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    int lvlNum = i + 1;
                    if (levelButtons[i] != null)
                    {
                        levelButtons[i].onClick.RemoveAllListeners();
                        levelButtons[i].onClick.AddListener(() =>
                        {
                            CloseLevelSelect();
                            _onPlayLevel?.Invoke(lvlNum);
                        });
                    }
                }
            }

            CloseLevelSelect();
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
            if (levelSelectOverlay != null)
            {
                levelSelectOverlay.SetActive(true);
            }
        }

        public void CloseLevelSelect()
        {
            if (levelSelectOverlay != null)
            {
                levelSelectOverlay.SetActive(false);
            }
        }

        public void Refresh(SaveManager saveManager)
        {
            if (saveManager == null || saveManager.Data == null)
            {
                return;
            }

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

            if (levelButtons != null)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    int lvlNum = i + 1;
                    bool unlocked = lvlNum <= _highestUnlocked;
                    int stars = saveManager.GetLevelStars(lvlNum);

                    if (levelButtons[i] != null)
                    {
                        levelButtons[i].interactable = unlocked;
                    }
                    if (levelButtonBgs != null && i < levelButtonBgs.Length && levelButtonBgs[i] != null)
                    {
                        if (!unlocked)
                        {
                            levelButtonBgs[i].color = new Color(0.14f, 0.16f, 0.28f, 0.72f);
                        }
                        else if (lvlNum == _highestUnlocked)
                        {
                            levelButtonBgs[i].color = new Color(0.24f, 0.62f, 0.96f, 1f);
                        }
                        else
                        {
                            levelButtonBgs[i].color = new Color(0.22f, 0.28f, 0.54f, 0.98f);
                        }
                    }
                    if (levelNumberTexts != null && i < levelNumberTexts.Length && levelNumberTexts[i] != null)
                    {
                        levelNumberTexts[i].text = unlocked ? lvlNum.ToString() : $"LVL {lvlNum}";
                        levelNumberTexts[i].color = unlocked ? Color.white : new Color(0.55f, 0.60f, 0.76f, 0.78f);
                    }
                    if (levelStarTexts != null && i < levelStarTexts.Length && levelStarTexts[i] != null)
                    {
                        if (!unlocked)
                        {
                            levelStarTexts[i].text = "LOCKED";
                            levelStarTexts[i].color = new Color(0.48f, 0.52f, 0.68f, 0.65f);
                        }
                        else
                        {
                            levelStarTexts[i].text = stars == 3 ? "★★★" : (stars == 2 ? "★★☆" : (stars == 1 ? "★☆☆" : "☆☆☆"));
                            levelStarTexts[i].color = stars > 0 ? new Color(1.0f, 0.84f, 0.22f, 1f) : new Color(0.66f, 0.74f, 0.92f, 0.75f);
                        }
                    }
                }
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
