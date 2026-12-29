using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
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
        [SerializeField] private Button shareScoreButton;
        [SerializeField] private Text shareScoreLabel;

        private bool _isAnimatingIn;
        private float _animElapsed;
        private bool _subscribedLoc;
        private Text _titleLabel;
        private Text _newBestLabel;
        private Text _playAgainLabel;
        private Action _onShareClicked;
        private int _lastFinalScore;
        private int _lastBestScore;
        private bool _lastIsGravityMode;
        private float _copiedTimer;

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

        public void Initialize(BoardThemeSO theme, Action onPlayAgain, Action onShareClicked = null)
        {
            _onShareClicked = onShareClicked;

            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveAllListeners();
                if (onPlayAgain != null)
                {
                    playAgainButton.onClick.AddListener(() => onPlayAgain());
                }
            }

            EnsureShareButtonBuilt(theme);
            if (shareScoreButton != null)
            {
                shareScoreButton.onClick.RemoveAllListeners();
                shareScoreButton.onClick.AddListener(() => TriggerShareScore());
            }

            if (cardRect != null && _titleLabel == null)
            {
                _titleLabel = (cardRect.Find("Title") ?? cardRect.Find("Header"))?.GetComponent<Text>();
            }
            if (newBestBadge != null && _newBestLabel == null)
            {
                _newBestLabel = newBestBadge.GetComponentInChildren<Text>(true);
            }
            if (playAgainButton != null && _playAgainLabel == null)
            {
                _playAgainLabel = (playAgainButton.transform.Find("Label") ?? playAgainButton.transform.Find("Text"))?.GetComponent<Text>()
                    ?? playAgainButton.GetComponentInChildren<Text>(true);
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
            if (_titleLabel != null) _titleLabel.text = Loc.Get("gameover.title");
            if (_newBestLabel != null) _newBestLabel.text = Loc.Get("gameover.new_best");
            if (_playAgainLabel != null) _playAgainLabel.text = Loc.Get("gameover.play_again");
            if (shareScoreLabel != null && _copiedTimer <= 0f)
            {
                shareScoreLabel.text = Loc.Get("share.btn");
            }
        }

        private void EnsureShareButtonBuilt(BoardThemeSO theme)
        {
            if (cardRect == null) return;
            if (shareScoreButton == null)
            {
                Transform existing = cardRect.Find("ShareScoreBtn");
                if (existing != null)
                {
                    shareScoreButton = existing.GetComponent<Button>();
                    shareScoreLabel = existing.GetComponentInChildren<Text>(true);
                }
                else
                {
                    Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    Sprite panelSp = theme != null ? theme.roundedPanelSprite : null;
                    var go = new GameObject("ShareScoreBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                    go.transform.SetParent(cardRect, false);
                    var rt = go.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.14f, 0.21f);
                    rt.anchorMax = new Vector2(0.86f, 0.315f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    var bg = go.GetComponent<Image>();
                    bg.sprite = panelSp;
                    bg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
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
                    shareScoreLabel.fontSize = 20;
                    shareScoreLabel.resizeTextForBestFit = true;
                    shareScoreLabel.resizeTextMinSize = 12;
                    shareScoreLabel.resizeTextMaxSize = 20;
                    shareScoreLabel.alignment = TextAnchor.MiddleCenter;
                    shareScoreLabel.color = Color.white;
                    shareScoreLabel.text = Loc.Get("share.btn");
                    shareScoreLabel.raycastTarget = false;

                    shareScoreButton = go.GetComponent<Button>();
                }
            }
        }

        public string TriggerShareScore()
        {
            string summary = _lastIsGravityMode
                ? Loc.Format("share.gravity_fmt", _lastFinalScore.ToString("N0"), _lastBestScore.ToString("N0"))
                : Loc.Format("share.endless_fmt", _lastFinalScore.ToString("N0"), _lastBestScore.ToString("N0"));

            GUIUtility.systemCopyBuffer = summary;
            _onShareClicked?.Invoke();
            _copiedTimer = 2.0f;
            if (shareScoreLabel != null)
            {
                shareScoreLabel.text = Loc.Get("share.copied");
            }
            return summary;
        }

        public void Show(int finalScore, int bestScore, int goldEarned, bool isNewBest, bool isGravityMode = false)
        {
            _lastFinalScore = finalScore;
            _lastBestScore = bestScore;
            _lastIsGravityMode = isGravityMode;
            _copiedTimer = 0f;
            RefreshLocalizedTexts();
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
