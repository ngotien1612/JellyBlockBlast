using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.UI
{
    public class HudUI : MonoBehaviour
    {
        [Header("HUD Text Fields")]
        [SerializeField] private Text scoreValueText;
        [SerializeField] private Text bestValueText;
        [SerializeField] private Text goldValueText;
        [SerializeField] private Text comboBadgeText;
        [SerializeField] private RectTransform comboBadgeRect;
        [SerializeField] private Image[] comboGracePips;
        [SerializeField] private Button restartButton;

        [Header("Effects & Pooling")]
        [SerializeField] private RectTransform effectsLayer;
        [SerializeField] private RectTransform poolRoot;

        private ObjectPool<FloatingPopupView> _popupPool;
        private ObjectPool<BurstParticleView> _particlePool;
        private readonly List<FloatingPopupView> _activePopups = new List<FloatingPopupView>(16);
        private readonly List<BurstParticleView> _activeParticles = new List<BurstParticleView>(96);

        private BoardThemeSO _theme;
        private RectTransform _shakeTarget;
        private Vector2 _shakeBasePos;
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;
        private bool _isShaking;

        private float _displayedScore;
        private int _targetScore;
        private float _goldPunchTimer;
        private bool _isInitialized;

        public void SetReferences(
            Text scoreText,
            Text bestText,
            Text goldText,
            Text comboText,
            RectTransform comboRect,
            Image[] gracePips,
            Button restartBtn,
            RectTransform fxLayer,
            RectTransform fxPoolRoot)
        {
            scoreValueText = scoreText;
            bestValueText = bestText;
            goldValueText = goldText;
            comboBadgeText = comboText;
            comboBadgeRect = comboRect;
            comboGracePips = gracePips;
            restartButton = restartBtn;
            effectsLayer = fxLayer;
            poolRoot = fxPoolRoot;
        }

        public void Initialize(BoardThemeSO theme, RectTransform boardShakeTarget, Action onRestartClicked)
        {
            _theme = theme;
            _shakeTarget = boardShakeTarget;

            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                if (onRestartClicked != null)
                {
                    restartButton.onClick.AddListener(() => onRestartClicked());
                }
            }

            if (!_isInitialized)
            {
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _popupPool = new ObjectPool<FloatingPopupView>(
                    () => FloatingPopupView.CreateInstance(poolRoot, font),
                    poolRoot,
                    initialCapacity: 16);

                _particlePool = new ObjectPool<BurstParticleView>(
                    () => BurstParticleView.CreateInstance(poolRoot),
                    poolRoot,
                    initialCapacity: 140);

                _isInitialized = true;
            }

            SetComboState(0, 0);
        }

        public void SetScore(int score, bool instant)
        {
            _targetScore = score;
            if (instant)
            {
                _displayedScore = score;
                if (scoreValueText != null)
                {
                    scoreValueText.text = score.ToString("N0");
                }
            }
        }

        public void SetBestScore(int best)
        {
            if (bestValueText != null)
            {
                bestValueText.text = best.ToString("N0");
            }
        }

        public void SetGold(int gold, bool animate)
        {
            if (goldValueText != null)
            {
                goldValueText.text = gold.ToString("N0");
            }

            if (animate)
            {
                _goldPunchTimer = 0.24f;
            }
        }

        public void SetComboState(int combo, int graceMovesRemaining)
        {
            if (comboBadgeRect == null)
            {
                return;
            }

            bool active = combo >= 1;
            comboBadgeRect.gameObject.SetActive(active);
            if (!active)
            {
                return;
            }

            if (comboBadgeText != null)
            {
                comboBadgeText.text = combo >= 2 ? $"COMBO x{combo}" : "STREAK READY";
                comboBadgeText.color = combo >= 4
                    ? new Color(0.45f, 0.95f, 1.0f, 1f)
                    : (combo >= 2 ? new Color(1.0f, 0.85f, 0.25f, 1f) : new Color(0.85f, 0.90f, 1.0f, 1f));
            }

            if (comboGracePips != null)
            {
                for (int i = 0; i < comboGracePips.Length; i++)
                {
                    if (comboGracePips[i] != null)
                    {
                        bool lit = i < graceMovesRemaining;
                        comboGracePips[i].color = lit
                            ? new Color(1.0f, 0.85f, 0.25f, 1f)
                            : new Color(0.32f, 0.36f, 0.55f, 0.65f);
                    }
                }
            }
        }

        public void ShowPopupAtWorld(string message, Color color, Vector3 worldPos, int fontSize = 46, float yOffset = 0f)
        {
            if (!_isInitialized || effectsLayer == null)
            {
                return;
            }

            Vector2 localPos = effectsLayer.InverseTransformPoint(worldPos);
            localPos.y += yOffset;

            FloatingPopupView popup = _popupPool.Get(effectsLayer);
            popup.Show(message, color, localPos, fontSize);
            _activePopups.Add(popup);
        }

        public void SpawnBurstAtWorld(Vector3 worldPos, Color color, int count)
        {
            if (!_isInitialized || effectsLayer == null)
            {
                return;
            }

            Vector2 localPos = effectsLayer.InverseTransformPoint(worldPos);
            Sprite sprite = _theme != null ? _theme.circleParticleSprite : null;

            for (int i = 0; i < count; i++)
            {
                BurstParticleView p = _particlePool.Get(effectsLayer);
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float speed = UnityEngine.Random.Range(140f, 380f);
                Vector2 velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 90f);
                float size = UnityEngine.Random.Range(12f, 24f);
                float life = UnityEngine.Random.Range(0.28f, 0.52f);

                Color tint = Color.Lerp(color, Color.white, UnityEngine.Random.Range(0f, 0.35f));
                p.Launch(sprite, tint, localPos, velocity, size, life);
                _activeParticles.Add(p);
            }
        }

        public void ClearActiveEffects()
        {
            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                _popupPool?.Release(_activePopups[i]);
            }
            _activePopups.Clear();

            for (int i = _activeParticles.Count - 1; i >= 0; i--)
            {
                _particlePool?.Release(_activeParticles[i]);
            }
            _activeParticles.Clear();

            if (_isShaking && _shakeTarget != null)
            {
                _shakeTarget.anchoredPosition = _shakeBasePos;
            }
            _isShaking = false;
            _shakeIntensity = 0f;
            _shakeTimer = 0f;
        }

        public void TriggerBoardShake(float intensity, float duration = 0.16f)
        {
            if (_shakeTarget == null)
            {
                return;
            }

            if (!_isShaking)
            {
                _shakeBasePos = _shakeTarget.anchoredPosition;
            }

            _isShaking = true;
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeDuration = duration;
            _shakeTimer = duration;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Smooth score counter
            if (Mathf.Abs(_displayedScore - _targetScore) > 0.5f)
            {
                _displayedScore = Mathf.MoveTowards(
                    _displayedScore,
                    _targetScore,
                    Mathf.Max(220f, Mathf.Abs(_targetScore - _displayedScore) * 8f) * dt);
                if (scoreValueText != null)
                {
                    scoreValueText.text = Mathf.RoundToInt(_displayedScore).ToString("N0");
                }
            }
            else if (scoreValueText != null && _displayedScore != _targetScore)
            {
                _displayedScore = _targetScore;
                scoreValueText.text = _targetScore.ToString("N0");
            }

            // Gold text punch animation
            if (_goldPunchTimer > 0f && goldValueText != null)
            {
                _goldPunchTimer -= dt;
                float s = 1f + Mathf.Sin(Mathf.Clamp01(_goldPunchTimer / 0.24f) * Mathf.PI) * 0.22f;
                goldValueText.rectTransform.localScale = new Vector3(s, s, 1f);
                if (_goldPunchTimer <= 0f)
                {
                    goldValueText.rectTransform.localScale = Vector3.one;
                }
            }

            // Board micro-shake
            if (_isShaking && _shakeTarget != null)
            {
                _shakeTimer -= dt;
                if (_shakeTimer <= 0f)
                {
                    _shakeTarget.anchoredPosition = _shakeBasePos;
                    _isShaking = false;
                    _shakeIntensity = 0f;
                }
                else
                {
                    float factor = _shakeTimer / Mathf.Max(0.01f, _shakeDuration);
                    Vector2 offset = UnityEngine.Random.insideUnitCircle * (_shakeIntensity * factor);
                    _shakeTarget.anchoredPosition = _shakeBasePos + offset;
                }
            }

            // Active floating popups
            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                if (_activePopups[i].Tick(dt))
                {
                    _popupPool.Release(_activePopups[i]);
                    _activePopups.RemoveAt(i);
                }
            }

            // Active burst particles
            for (int i = _activeParticles.Count - 1; i >= 0; i--)
            {
                if (_activeParticles[i].Tick(dt))
                {
                    _particlePool.Release(_activeParticles[i]);
                    _activeParticles.RemoveAt(i);
                }
            }
        }
    }
}
