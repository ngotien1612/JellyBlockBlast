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
        [SerializeField] private Button shareScoreButton;
        [SerializeField] private Text shareScoreLabel;

        private Action _primaryAction;
        private Action _homeAction;
        private Action _onShareClicked;
        private bool _isAnimatingIn;
        private float _animElapsed;
        private bool _subscribedLoc;
        private Text _homeButtonLabel;
        private string _lastDailyDate = "";
        private int _lastDailyScore;
        private int _lastDailyStreak;
        private float _copiedTimer;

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

        public void Initialize(Action onHomeClicked, Action onShareClicked = null)
        {
            _homeAction = onHomeClicked;
            _onShareClicked = onShareClicked;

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

            EnsureShareButtonBuilt();
            if (shareScoreButton != null)
            {
                shareScoreButton.onClick.RemoveAllListeners();
                shareScoreButton.onClick.AddListener(() => TriggerShareScore());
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
            if (shareScoreLabel != null && _copiedTimer <= 0f)
            {
                shareScoreLabel.text = Loc.Get("share.btn");
            }
        }

        private void EnsureShareButtonBuilt()
        {
            if (cardRect == null || shareScoreButton != null) return;
            Transform existing = cardRect.Find("ShareScoreBtn");
            if (existing != null)
            {
                shareScoreButton = existing.GetComponent<Button>();
                shareScoreLabel = existing.GetComponentInChildren<Text>(true);
                return;
            }

            Font font = UIFontProvider.DisplayFont;
            var go = new GameObject("ShareScoreBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(cardRect, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.18f, 0.255f);
            rt.anchorMax = new Vector2(0.82f, 0.345f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var bg = go.GetComponent<Image>();
            bg.color = new Color(0.20f, 0.62f, 0.94f, 1f);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(rt, false);
            var lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0.05f, 0.08f);
            lblRt.anchorMax = new Vector2(0.95f, 0.92f);
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;
            shareScoreLabel = lblGo.GetComponent<Text>();
            shareScoreLabel.font = font;
            shareScoreLabel.fontStyle = FontStyle.Bold;
            shareScoreLabel.fontSize = 18;
            shareScoreLabel.resizeTextForBestFit = true;
            shareScoreLabel.resizeTextMinSize = 11;
            shareScoreLabel.resizeTextMaxSize = 19;
            shareScoreLabel.alignment = TextAnchor.MiddleCenter;
            shareScoreLabel.color = Color.white;
            shareScoreLabel.text = Loc.Get("share.btn");
            shareScoreLabel.raycastTarget = false;

            shareScoreButton = go.GetComponent<Button>();
            go.SetActive(false);
        }

        public string TriggerShareScore()
        {
            string summary = Loc.Format("share.daily_fmt", _lastDailyDate, _lastDailyScore.ToString("N0"), _lastDailyStreak);
            GUIUtility.systemCopyBuffer = summary;
            _onShareClicked?.Invoke();
            _copiedTimer = 2.0f;
            if (shareScoreLabel != null)
            {
                shareScoreLabel.text = Loc.Get("share.copied");
            }
            return summary;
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
            if (shareScoreButton != null) shareScoreButton.gameObject.SetActive(false);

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
                starsDisplayText.text = Loc.Format("result.stars_fmt", starsEarned);
                starsDisplayText.color = new Color(1.0f, 0.85f, 0.22f, 1f);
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
            if (shareScoreButton != null) shareScoreButton.gameObject.SetActive(false);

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
                starsDisplayText.text = Loc.Format("result.stars_fmt", 0);
                starsDisplayText.color = new Color(0.66f, 0.64f, 0.82f, 0.82f);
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
            _lastDailyDate = dateKey;
            _lastDailyScore = finalScore;
            _lastDailyStreak = streak;
            _copiedTimer = 0f;
            if (shareScoreButton != null) shareScoreButton.gameObject.SetActive(true);
            RefreshLocalizedTexts();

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
                starsDisplayText.text = firstCompletionToday ? Loc.Format("result.bonus_stars_fmt", bonusStars) : Loc.Get("menu.daily_done");
                starsDisplayText.color = new Color(0.42f, 0.96f, 0.64f, 1f);
            }
            if (scoreValueText != null)
            {
                scoreValueText.text = finalScore.ToString("N0");
            }
            if (rewardValueText != null)
            {
                rewardValueText.text = firstCompletionToday
                    ? $"{Loc.Format("result.gold_fmt", goldReward.ToString("N0"))}  •  {Loc.Format("result.bonus_stars_fmt", bonusStars)}"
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
            if (shareScoreButton != null) shareScoreButton.gameObject.SetActive(false);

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
            if (_copiedTimer > 0f)
            {
                _copiedTimer -= Time.unscaledDeltaTime;
                if (_copiedTimer <= 0f && shareScoreLabel != null)
                {
                    shareScoreLabel.text = Loc.Get("share.btn");
                }
            }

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
