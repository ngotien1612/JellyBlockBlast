using System;
using UnityEngine;
using UnityEngine.UI;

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

            Hide();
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
                headerText.text = $"LEVEL {levelNumber} CLEAR!";
                headerText.color = new Color(0.42f, 0.96f, 0.64f, 1f);
            }
            if (subHeaderText != null)
            {
                subHeaderText.text = newStars > 0 ? $"+{newStars} NEW STAR{(newStars > 1 ? "S" : "")}!" : "WELL PLAYED!";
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
                rewardValueText.text = $"+{goldReward:N0} GOLD";
            }
            if (primaryButtonLabel != null)
            {
                primaryButtonLabel.text = hasNextLevel ? "NEXT LEVEL" : "REPLAY LVL 20";
            }

            OpenWithAnimation();
        }

        public void ShowFailure(int levelNumber, string reason, int finalScore, Action onRetryAction)
        {
            _primaryAction = onRetryAction;

            if (headerText != null)
            {
                headerText.text = $"LEVEL {levelNumber} FAILED";
                headerText.color = new Color(1.0f, 0.42f, 0.45f, 1f);
            }
            if (subHeaderText != null)
            {
                subHeaderText.text = string.IsNullOrEmpty(reason) ? "NO MOVES LEFT" : reason;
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
                rewardValueText.text = "TRY AGAIN";
            }
            if (primaryButtonLabel != null)
            {
                primaryButtonLabel.text = "RETRY LEVEL";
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
