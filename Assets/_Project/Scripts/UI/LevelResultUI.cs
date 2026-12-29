using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;

namespace JellyBlockBlast.UI
{
    public class LevelResultUI : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private Text headerText;
        [SerializeField] private Text subHeaderText;
        [SerializeField] private Text starsDisplayText;
        [SerializeField] private Text scoreValueText;
        [SerializeField] private Text rewardValueText;
        [SerializeField] private Button primaryButton;
        [SerializeField] private Text primaryButtonLabel;
        [SerializeField] private Button homeButton;

        private Action _primaryAction;
        private Action _homeAction;
        private bool _isAnimatingIn;
        private float _animElapsed;
        private bool _subscribedLoc;
        private Text _homeButtonLabel;

        public void SetReferences(
            GameObject root,
            CanvasGroup group,
            RectTransform card,
            Text header,
            Text subHeader,
            Text starsDisplay,
            Text scoreVal,
            Text rewardVal,
            Button primaryBtn,
            Text primaryLbl,
            Button homeBtn)
        {
            rootPanel = root;
            canvasGroup = group;
            cardRect = card;
            headerText = header;
            subHeaderText = subHeader;
            starsDisplayText = starsDisplay;
            scoreValueText = scoreVal;
            rewardValueText = rewardVal;
            primaryButton = primaryBtn;
            primaryButtonLabel = primaryLbl;
            homeButton = homeBtn;
        }

        public void Initialize(Action onHomeClicked)
        {
            _homeAction = onHomeClicked;

            if (primaryButton != null)
            {
                primaryButton.onClick.RemoveAllListeners();
                primaryButton.onClick.AddListener(() => _primaryAction?.Invoke());
            }
            if (homeButton != null)
            {
                homeButton.onClick.RemoveAllListeners();
                homeButton.onClick.AddListener(() => _homeAction?.Invoke());
            }

            if (homeButton != null && _homeButtonLabel == null)
            {
                _homeButtonLabel = (homeButton.transform.Find("Label") ?? homeButton.transform.Find("Text"))?.GetComponent<Text>()
                    ?? homeButton.GetComponentInChildren<Text>(true);
            }

            if (!_subscribedLoc)
            {
                Loc.OnLanguageChanged += RefreshLocalizedTexts;
                _subscribedLoc = true;
            }
            RefreshLocalizedTexts();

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

        public void RefreshLocalizedTexts()
        {
            if (_homeButtonLabel != null) _homeButtonLabel.text = Loc.Get("result.home");
        }

        public void ShowVictory(
            int levelNumber,
            int starsEarned,
            int finalScore,
            int goldReward,
            int newStars,
            bool hasNextLevel,
            Action onPrimaryAction)
        {
            _primaryAction = onPrimaryAction;

            if (headerText != null)
            {
                headerText.text = Loc.Format("result.win_fmt", levelNumber);
                headerText.color = new Color(0.42f, 0.96f, 0.64f, 1f);
            }
            if (subHeaderText != null)
            {
                subHeaderText.text = newStars > 0 ? Loc.Format("result.new_stars_fmt", newStars) : Loc.Get("result.well_played");
                subHeaderText.color = new Color(1.0f, 0.85f, 0.25f, 1f);
            }
            if (starsDisplayText != null)
            {
                starsDisplayText.gameObject.SetActive(true);
                starsDisplayText.text = starsEarned >= 3 ? "★ ★ ★" : (starsEarned == 2 ? "★ ★ ☆" : "★ ☆ ☆");
                starsDisplayText.color = new Color(1.0f, 0.85f, 0.20f, 1f);
            }
            if (scoreValueText != null)
            {
                scoreValueText.text = finalScore.ToString("N0");
            }
            if (rewardValueText != null)
            {
                rewardValueText.text = Loc.Format("result.gold_fmt", goldReward.ToString("N0"));
            }
            if (primaryButtonLabel != null)
            {
                primaryButtonLabel.text = hasNextLevel ? Loc.Get("result.next_level") : Loc.Format("result.replay_lvl_fmt", levelNumber);
            }

            OpenWithAnimation();
        }

        public void ShowFailure(int levelNumber, string reason, int finalScore, Action onRetryAction)
        {
            _primaryAction = onRetryAction;

            if (headerText != null)
            {
                headerText.text = Loc.Format("result.fail_fmt", levelNumber);
                headerText.color = new Color(1.0f, 0.42f, 0.45f, 1f);
            }
            if (subHeaderText != null)
            {
                subHeaderText.text = string.IsNullOrEmpty(reason) ? Loc.Get("fx.no_moves") : reason;
                subHeaderText.color = new Color(0.95f, 0.78f, 0.80f, 1f);
            }
            if (starsDisplayText != null)
            {
                starsDisplayText.gameObject.SetActive(true);
                starsDisplayText.text = "☆ ☆ ☆";
                starsDisplayText.color = new Color(0.50f, 0.55f, 0.72f, 0.75f);
            }
            if (scoreValueText != null)
            {
                scoreValueText.text = finalScore.ToString("N0");
            }
            if (rewardValueText != null)
            {
                rewardValueText.text = Loc.Get("result.try_again");
            }
            if (primaryButtonLabel != null)
            {
                primaryButtonLabel.text = Loc.Get("result.retry_level");
            }

            OpenWithAnimation();
        }

        public void ShowDailyVictory(
            string dateKey,
            int finalScore,
            int goldReward,
            int bonusStars,
            int streak,
            bool firstCompletionToday,
            Action onReplayAction)
        {
            _primaryAction = onReplayAction;

            if (headerText != null)
            {
                headerText.text = Loc.Get("result.daily_win");
                headerText.color = new Color(0.42f, 0.96f, 0.64f, 1f);
            }
            if (subHeaderText != null)
            {
                subHeaderText.text = firstCompletionToday
                    ? Loc.Format("result.daily_streak_fmt", dateKey, streak)
                    : Loc.Format("result.daily_replay_sub_fmt", dateKey);
                subHeaderText.color = new Color(1.0f, 0.85f, 0.25f, 1f);
            }
            if (starsDisplayText != null)
            {
                starsDisplayText.gameObject.SetActive(true);
                starsDisplayText.text = firstCompletionToday ? $"✓  +{bonusStars} ★" : Loc.Get("menu.daily_done");
                starsDisplayText.color = new Color(0.42f, 0.96f, 0.64f, 1f);
            }
            if (scoreValueText != null)
            {
                scoreValueText.text = finalScore.ToString("N0");
            }
            if (rewardValueText != null)
            {
                rewardValueText.text = firstCompletionToday
                    ? $"{Loc.Format("result.gold_fmt", goldReward.ToString("N0"))}  •  +{bonusStars} ★"
                    : Loc.Get("result.daily_claimed");
            }
            if (primaryButtonLabel != null)
            {
                primaryButtonLabel.text = Loc.Get("gameover.play_again");
            }

            OpenWithAnimation();
        }

        public void ShowDailyFailure(string dateKey, int finalScore, int targetScore, Action onRetryAction)
        {
            _primaryAction = onRetryAction;

            if (headerText != null)
            {
                headerText.text = Loc.Get("result.daily_title");
                headerText.color = new Color(1.0f, 0.48f, 0.42f, 1f);
            }
            if (subHeaderText != null)
            {
                subHeaderText.text = Loc.Format("result.daily_goal_fmt", dateKey, targetScore.ToString("N0"));
                subHeaderText.color = new Color(0.95f, 0.80f, 0.82f, 1f);
            }
            if (starsDisplayText != null)
            {
                starsDisplayText.gameObject.SetActive(true);
                starsDisplayText.text = Loc.Get("fx.no_moves");
                starsDisplayText.color = new Color(0.75f, 0.78f, 0.92f, 0.9f);
            }
            if (scoreValueText != null)
            {
                scoreValueText.text = finalScore.ToString("N0");
            }
            if (rewardValueText != null)
            {
                rewardValueText.text = Loc.Get("result.try_same_seed");
            }
            if (primaryButtonLabel != null)
            {
                primaryButtonLabel.text = Loc.Get("result.retry_daily");
            }

            OpenWithAnimation();
        }

        public void Hide()
        {
            _isAnimatingIn = false;
            if (rootPanel != null)
            {
                rootPanel.SetActive(false);
            }
        }

        private void OpenWithAnimation()
        {
            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
            }

            _isAnimatingIn = true;
            _animElapsed = 0f;
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            if (cardRect != null) cardRect.localScale = Vector3.one * 0.84f;
        }

        private void Update()
        {
            if (!_isAnimatingIn)
            {
                return;
            }

            _animElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_animElapsed / 0.24f);
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            if (canvasGroup != null) canvasGroup.alpha = easeOut;
            if (cardRect != null)
            {
                float s = Mathf.Lerp(0.84f, 1f, easeOut);
                cardRect.localScale = new Vector3(s, s, 1f);
            }

            if (t >= 1f)
            {
                _isAnimatingIn = false;
            }
        }
    }
}
