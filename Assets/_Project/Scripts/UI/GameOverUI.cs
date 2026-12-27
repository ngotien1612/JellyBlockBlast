using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.UI
{
    public class GameOverUI : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private Text finalScoreText;
        [SerializeField] private Text bestScoreText;
        [SerializeField] private Text goldEarnedText;
        [SerializeField] private GameObject newBestBadge;
        [SerializeField] private Button playAgainButton;

        private bool _isAnimatingIn;
        private float _animElapsed;

        public void SetReferences(
            GameObject root,
            CanvasGroup group,
            RectTransform card,
            Text finalScore,
            Text bestScore,
            Text goldEarned,
            GameObject newBest,
            Button playAgain)
        {
            rootPanel = root;
            canvasGroup = group;
            cardRect = card;
            finalScoreText = finalScore;
            bestScoreText = bestScore;
            goldEarnedText = goldEarned;
            newBestBadge = newBest;
            playAgainButton = playAgain;
        }

        public void Initialize(BoardThemeSO theme, Action onPlayAgain)
        {
            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveAllListeners();
                if (onPlayAgain != null)
                {
                    playAgainButton.onClick.AddListener(() => onPlayAgain());
                }
            }

            Hide();
        }

        public void Show(int finalScore, int bestScore, int goldEarned, bool isNewBest)
        {
            if (finalScoreText != null)
            {
                finalScoreText.text = finalScore.ToString("N0");
            }
            if (bestScoreText != null)
            {
                bestScoreText.text = bestScore.ToString("N0");
            }
            if (goldEarnedText != null)
            {
                goldEarnedText.text = $"+{goldEarned:N0}";
            }
            if (newBestBadge != null)
            {
                newBestBadge.SetActive(isNewBest);
            }

            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
            }

            _isAnimatingIn = true;
            _animElapsed = 0f;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
            if (cardRect != null)
            {
                cardRect.localScale = Vector3.one * 0.82f;
            }
        }

        public void Hide()
        {
            _isAnimatingIn = false;
            if (rootPanel != null)
            {
                rootPanel.SetActive(false);
            }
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

            if (canvasGroup != null)
            {
                canvasGroup.alpha = easeOut;
            }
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
