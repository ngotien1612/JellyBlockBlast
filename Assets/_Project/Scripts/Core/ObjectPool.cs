using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.Core
{
    /// <summary>
    /// Zero-GC generic component pool for UI cells, piece blocks, floating texts, and burst particles.
    /// </summary>
    public sealed class ObjectPool<T> where T : Component
    {
        private readonly Func<T> _factory;
        private readonly Transform _poolRoot;
        private readonly Stack<T> _inactive;
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;

        public int InactiveCount => _inactive.Count;

        public ObjectPool(
            Func<T> factory,
            Transform poolRoot,
            int initialCapacity,
            Action<T> onGet = null,
            Action<T> onRelease = null)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _poolRoot = poolRoot;
            _onGet = onGet;
            _onRelease = onRelease;
            _inactive = new Stack<T>(Mathf.Max(4, initialCapacity));

            Prewarm(initialCapacity);
        }

        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                T instance = _factory();
                if (instance == null)
                {
                    continue;
                }

                if (_poolRoot != null)
                {
                    instance.transform.SetParent(_poolRoot, false);
                }

                instance.gameObject.SetActive(false);
                _inactive.Push(instance);
            }
        }

        public T Get(Transform parent = null)
        {
            T instance = _inactive.Count > 0 ? _inactive.Pop() : _factory();
            if (parent != null && instance.transform.parent != parent)
            {
                instance.transform.SetParent(parent, false);
            }

            instance.gameObject.SetActive(true);
            _onGet?.Invoke(instance);
            return instance;
        }

        public void Release(T instance)
        {
            if (instance == null)
            {
                return;
            }

            _onRelease?.Invoke(instance);
            instance.gameObject.SetActive(false);
            if (_poolRoot != null && instance.transform.parent != _poolRoot)
            {
                instance.transform.SetParent(_poolRoot, false);
            }

            _inactive.Push(instance);
        }
    }

    /// <summary>
    /// Universal procedural obstacle sprites decoupled from player BlockSkinSO assets.
    /// </summary>
    public struct ObstacleSpriteSet
    {
        public Sprite BossSprite;
        public Sprite IceIntactSprite;
        public Sprite IceCrackedSprite;
        public Sprite IceComboFrameIntactSprite;
        public Sprite IceComboFrameCrackedSprite;
        public Sprite GemPedestalSprite;
        public Sprite CountdownBombSprite;
        public Sprite CountdownBombUrgentSprite;
    }

    /// <summary>
    /// Pooled visual representing a single block cell on the 8x8 board
    /// (supports Special Blocks, universal 2-hit Ice, obsidian Gem pedestals, hazard Countdown Bombs, and Cat-Boss).
    /// </summary>
    public class BlockCellVisual : MonoBehaviour
    {
        public RectTransform RectTransform;
        public Image BodyImage;
        public Image IceOverlayImage;
        public Image GemIconImage;
        public Image BadgeImage;
        public Image SpecialIconImage;
        public Image CountdownBadgeImage;
        public Text CountdownText;

        private bool _isAnimating;
        private bool _isClearing;
        private bool _isMoving;
        private bool _useGravityEase;
        private Vector2 _moveFrom;
        private Vector2 _moveTo;
        private float _moveArcHeight;
        private float _elapsed;
        private float _duration;
        private float _squashX;
        private float _squashY;
        private float _popScale;
        private Color _baseColor;
        private Action<BlockCellVisual> _onClearFinished;

        public bool IsAnimating => _isAnimating;

        public void CancelAnimation()
        {
            if (_isMoving && RectTransform != null)
            {
                RectTransform.anchoredPosition = _moveTo;
            }
            _isAnimating = false;
            _isClearing = false;
            _isMoving = false;
            _onClearFinished = null;
            if (RectTransform != null)
            {
                RectTransform.localScale = Vector3.one;
            }
        }

        public void Configure(
            BlockSkinSO skin,
            BoardThemeSO theme,
            int colorIndex,
            SpecialBlockType specialType,
            int iceHits,
            bool hasGem,
            int countdownMoves,
            Vector2 anchoredPos,
            float size,
            int bossHp = 0,
            ObstacleSpriteSet obstacles = default)
        {
            _isAnimating = false;
            _isClearing = false;
            _isMoving = false;
            _onClearFinished = null;

            RectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            RectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            RectTransform.pivot = new Vector2(0.5f, 0.5f);
            RectTransform.anchoredPosition = anchoredPos;
            RectTransform.sizeDelta = new Vector2(size, size);
            RectTransform.localScale = Vector3.one;

            ApplyAppearance(skin, theme, colorIndex, specialType, iceHits, hasGem, countdownMoves, bossHp, obstacles);
        }

        public void SetLayout(Vector2 anchoredPos, float size)
        {
            if (_isMoving)
            {
                _moveTo = anchoredPos;
            }
            else
            {
                RectTransform.anchoredPosition = anchoredPos;
            }
            RectTransform.sizeDelta = new Vector2(size, size);
        }

        public void ApplyAppearance(
            BlockSkinSO skin,
            BoardThemeSO theme,
            int colorIndex,
            SpecialBlockType specialType,
            int iceHits,
            bool hasGem,
            int countdownMoves,
            int bossHp = 0,
            ObstacleSpriteSet obstacles = default)
        {
            bool isBoss = bossHp > 0;
            bool isIce = !isBoss && iceHits > 0;
            bool isGem = !isBoss && hasGem;
            bool isBomb = !isBoss && countdownMoves > 0;
            bool isObstacle = isBoss || isIce || isGem || isBomb;

            // Universal Obstacle Rendering Rule:
            // Obstacles NEVER render the equipped player skin underneath — they always use dedicated high-contrast visuals.
            if (isBoss)
            {
                BodyImage.sprite = obstacles.BossSprite != null ? obstacles.BossSprite : (skin != null ? skin.GetCellSprite(colorIndex) : null);
                _baseColor = Color.white;
                BodyImage.color = Color.white;
            }
            else if (isGem)
            {
                // Pure Gem OR Combo Ice+Gem: dark obsidian stone pedestal with crisp gold/amber inner frame
                BodyImage.sprite = obstacles.GemPedestalSprite != null ? obstacles.GemPedestalSprite : (skin != null ? skin.GetCellSprite(colorIndex) : null);
                _baseColor = Color.white;
                BodyImage.color = Color.white;
            }
            else if (isIce)
            {
                // Pure Ice Block (2-hit frosted crystal vs 1-hit dark cracked cryo crystal)
                Sprite iceBody = iceHits >= 2 ? obstacles.IceIntactSprite : obstacles.IceCrackedSprite;
                BodyImage.sprite = iceBody != null ? iceBody : (skin != null ? skin.GetCellSprite(colorIndex) : null);
                _baseColor = Color.white;
                BodyImage.color = Color.white;
            }
            else if (isBomb)
            {
                // Dark charcoal hazard-steel body with warning trim (bright crimson when <= 3)
                Sprite bombBody = countdownMoves <= 3 ? obstacles.CountdownBombUrgentSprite : obstacles.CountdownBombSprite;
                BodyImage.sprite = bombBody != null ? bombBody : (skin != null ? skin.GetCellSprite(colorIndex) : null);
                _baseColor = Color.white;
                BodyImage.color = Color.white;
            }
            else
            {
                // Normal player-placed block: uses equipped BlockSkinSO (Jelly, Candy, Sushi, Cozy Cats, etc.)
                Color tileTint = skin != null ? skin.GetTileTint(colorIndex) : Color.white;
                _baseColor = tileTint;
                BodyImage.sprite = skin != null ? skin.GetCellSprite(colorIndex) : null;
                BodyImage.color = tileTint;
            }

            // Frosted Ice overlay: used ONLY on Combo Ice+Gem (so the obsidian pedestal & bright gem shine through crisp frost frame)
            if (IceOverlayImage != null)
            {
                if (isIce && isGem)
                {
                    IceOverlayImage.gameObject.SetActive(true);
                    Sprite frameSp = iceHits >= 2 ? obstacles.IceComboFrameIntactSprite : obstacles.IceComboFrameCrackedSprite;
                    IceOverlayImage.sprite = frameSp != null ? frameSp : (theme != null ? (iceHits >= 2 ? theme.iceOverlaySprite : theme.iceCrackedSprite) : null);
                    IceOverlayImage.color = Color.white;
                }
                else
                {
                    IceOverlayImage.gameObject.SetActive(false);
                }
            }

            // Embedded Gem icon centered on obsidian pedestal
            if (GemIconImage != null)
            {
                if (isGem)
                {
                    GemIconImage.gameObject.SetActive(true);
                    GemIconImage.sprite = theme != null ? theme.gemIconSprite : null;
                    GemIconImage.color = Color.white;
                }
                else
                {
                    GemIconImage.gameObject.SetActive(false);
                }
            }

            // Special Block badge & icon (only on non-obstacle player blocks)
            ApplySpecialVisual(skin, isObstacle ? SpecialBlockType.None : specialType);

            // Corner/Center badge: Boss HP (bottom-right), 2-Hit Ice pip (bottom-right), or Countdown Bomb timer (center)
            if (CountdownBadgeImage != null && CountdownText != null)
            {
                RectTransform badgeRt = CountdownBadgeImage.rectTransform;
                if (isBoss)
                {
                    CountdownBadgeImage.gameObject.SetActive(true);
                    badgeRt.anchorMin = new Vector2(0.50f, 0.02f);
                    badgeRt.anchorMax = new Vector2(0.98f, 0.44f);
                    badgeRt.offsetMin = Vector2.zero;
                    badgeRt.offsetMax = Vector2.zero;
                    CountdownBadgeImage.color = new Color(0.84f, 0.12f, 0.42f, 0.98f);
                    CountdownText.text = $"♥{bossHp}";
                    CountdownText.color = new Color(1.00f, 0.94f, 0.35f, 1f);
                }
                else if (isBomb)
                {
                    CountdownBadgeImage.gameObject.SetActive(true);
                    badgeRt.anchorMin = new Vector2(0.20f, 0.20f);
                    badgeRt.anchorMax = new Vector2(0.80f, 0.80f);
                    badgeRt.offsetMin = Vector2.zero;
                    badgeRt.offsetMax = Vector2.zero;
                    bool urgent = countdownMoves <= 3;
                    CountdownBadgeImage.color = urgent
                        ? new Color(0.90f, 0.14f, 0.18f, 0.98f)
                        : new Color(0.11f, 0.08f, 0.16f, 0.95f);
                    CountdownText.text = countdownMoves.ToString();
                    CountdownText.color = urgent
                        ? new Color(1.00f, 0.98f, 0.84f, 1f)
                        : new Color(1.00f, 0.78f, 0.24f, 1f);
                }
                else if (isIce && iceHits >= 2)
                {
                    // Subtle crisp '2' hit pip in bottom-right corner on 2-hit Ice blocks
                    CountdownBadgeImage.gameObject.SetActive(true);
                    badgeRt.anchorMin = new Vector2(0.64f, 0.05f);
                    badgeRt.anchorMax = new Vector2(0.95f, 0.36f);
                    badgeRt.offsetMin = Vector2.zero;
                    badgeRt.offsetMax = Vector2.zero;
                    CountdownBadgeImage.color = new Color(0.10f, 0.40f, 0.68f, 0.94f);
                    CountdownText.text = "2";
                    CountdownText.color = new Color(0.94f, 0.99f, 1.00f, 1f);
                }
                else
                {
                    CountdownBadgeImage.gameObject.SetActive(false);
                }
            }
        }

        public void ApplySpecialVisual(BlockSkinSO skin, SpecialBlockType specialType)
        {
            if (BadgeImage == null || SpecialIconImage == null)
            {
                return;
            }

            if (specialType == SpecialBlockType.None)
            {
                BadgeImage.gameObject.SetActive(false);
                SpecialIconImage.gameObject.SetActive(false);
                return;
            }

            BadgeImage.gameObject.SetActive(true);
            SpecialIconImage.gameObject.SetActive(true);

            if (specialType == SpecialBlockType.Bomb)
            {
                BadgeImage.color = skin != null ? skin.bombBadgeColor : new Color(0.15f, 0.1f, 0.2f, 0.9f);
                SpecialIconImage.sprite = skin != null ? skin.bombIconSprite : null;
                SpecialIconImage.color = skin != null ? skin.bombGlowColor : new Color(1f, 0.45f, 0.2f, 1f);
            }
            else if (specialType == SpecialBlockType.Lightning)
            {
                BadgeImage.color = skin != null ? skin.lightningBadgeColor : new Color(0.1f, 0.18f, 0.35f, 0.9f);
                SpecialIconImage.sprite = skin != null ? skin.lightningIconSprite : null;
                SpecialIconImage.color = skin != null ? skin.lightningGlowColor : new Color(0.45f, 0.95f, 1f, 1f);
            }
        }

        public void PlayPlaceBounce(BlockSkinSO skin)
        {
            _isAnimating = true;
            _isClearing = false;
            _isMoving = false;
            _elapsed = 0f;
            _duration = skin != null ? skin.placeBounceDuration : 0.22f;
            _squashX = skin != null ? skin.placeSquashX : 1.18f;
            _squashY = skin != null ? skin.placeSquashY : 0.84f;
            RectTransform.localScale = new Vector3(_squashX, _squashY, 1f);
        }

        public void PlayMoveTween(
            Vector2 fromPos,
            Vector2 toPos,
            float duration,
            float arcHeight,
            BlockSkinSO skin,
            bool gravityEase = false)
        {
            _isAnimating = true;
            _isClearing = false;
            _isMoving = true;
            _useGravityEase = gravityEase;
            _moveFrom = fromPos;
            _moveTo = toPos;
            _moveArcHeight = arcHeight;
            _elapsed = 0f;
            _duration = Mathf.Max(0.06f, duration);
            _squashX = skin != null ? skin.placeSquashX : 1.15f;
            _squashY = skin != null ? skin.placeSquashY : 0.86f;
            RectTransform.anchoredPosition = fromPos;
            RectTransform.localScale = Vector3.one;
        }

        public void PlayClearPop(BlockSkinSO skin, Action<BlockCellVisual> onFinished)
        {
            _isAnimating = true;
            _isClearing = true;
            _isMoving = false;
            _elapsed = 0f;
            _duration = skin != null ? skin.clearDuration : 0.20f;
            _popScale = skin != null ? skin.clearPopScale : 1.24f;
            _onClearFinished = onFinished;
        }

        public bool TickAnimation(float dt)
        {
            if (!_isAnimating)
            {
                return true;
            }

            _elapsed += dt;
            float t = _duration > 0.001f ? Mathf.Clamp01(_elapsed / _duration) : 1f;

            if (_isMoving)
            {
                float eased = _useGravityEase ? (t * t) : (1f - Mathf.Pow(1f - t, 2f));
                Vector2 pos = Vector2.Lerp(_moveFrom, _moveTo, eased);
                if (_moveArcHeight > 0.01f)
                {
                    pos.y += Mathf.Sin(t * Mathf.PI) * _moveArcHeight;
                }
                RectTransform.anchoredPosition = pos;

                // Subtle squash on landing / stretch mid-air
                if (t < 0.85f)
                {
                    float stretch = Mathf.Sin((t / 0.85f) * Mathf.PI) * 0.12f;
                    RectTransform.localScale = new Vector3(1f - stretch * 0.6f, 1f + stretch, 1f);
                }
                else
                {
                    float landT = (t - 0.85f) / 0.15f;
                    float s = Mathf.Sin(landT * Mathf.PI);
                    RectTransform.localScale = new Vector3(1f + (_squashX - 1f) * 0.65f * s, 1f + (_squashY - 1f) * 0.65f * s, 1f);
                }

                if (t >= 1f)
                {
                    RectTransform.anchoredPosition = _moveTo;
                    RectTransform.localScale = Vector3.one;
                    _isMoving = false;
                    _isAnimating = false;
                    return true;
                }
                return false;
            }

            if (!_isClearing)
            {
                float damp = Mathf.Exp(-5.5f * t) * Mathf.Cos(t * Mathf.PI * 2.5f);
                float sx = 1f + (_squashX - 1f) * damp;
                float sy = 1f + (_squashY - 1f) * damp;
                RectTransform.localScale = new Vector3(sx, sy, 1f);

                if (t >= 1f)
                {
                    RectTransform.localScale = Vector3.one;
                    _isAnimating = false;
                    return true;
                }
                return false;
            }
            else
            {
                float scale;
                if (t < 0.35f)
                {
                    float p = t / 0.35f;
                    scale = Mathf.Lerp(1f, _popScale, p);
                }
                else
                {
                    float p = (t - 0.35f) / 0.65f;
                    scale = Mathf.Lerp(_popScale, 0f, p * p);
                }

                RectTransform.localScale = new Vector3(scale, scale, 1f);
                Color c = _baseColor;
                c.a = Mathf.Lerp(1f, 0f, Mathf.Max(0f, (t - 0.25f) / 0.75f));
                BodyImage.color = c;

                if (t >= 1f)
                {
                    _isAnimating = false;
                    _isClearing = false;
                    Action<BlockCellVisual> cb = _onClearFinished;
                    _onClearFinished = null;
                    cb?.Invoke(this);
                    return true;
                }
                return false;
            }
        }

        public static BlockCellVisual CreateInstance(Transform parent, Sprite defaultBadgeSprite, Font font)
        {
            var go = new GameObject("BlockCellVisual", typeof(RectTransform), typeof(Image), typeof(BlockCellVisual));
            go.transform.SetParent(parent, false);

            var visual = go.GetComponent<BlockCellVisual>();
            visual.RectTransform = go.GetComponent<RectTransform>();
            visual.BodyImage = go.GetComponent<Image>();
            visual.BodyImage.raycastTarget = false;

            // Embedded Gem icon
            var gemGo = new GameObject("GemIcon", typeof(RectTransform), typeof(Image));
            gemGo.transform.SetParent(go.transform, false);
            var gemRect = gemGo.GetComponent<RectTransform>();
            gemRect.anchorMin = new Vector2(0.18f, 0.18f);
            gemRect.anchorMax = new Vector2(0.82f, 0.82f);
            gemRect.offsetMin = Vector2.zero;
            gemRect.offsetMax = Vector2.zero;
            visual.GemIconImage = gemGo.GetComponent<Image>();
            visual.GemIconImage.preserveAspect = true;
            visual.GemIconImage.raycastTarget = false;
            gemGo.SetActive(false);

            // Frosted Ice overlay (covers tile + gem when frozen)
            var iceGo = new GameObject("IceOverlay", typeof(RectTransform), typeof(Image));
            iceGo.transform.SetParent(go.transform, false);
            var iceRect = iceGo.GetComponent<RectTransform>();
            iceRect.anchorMin = Vector2.zero;
            iceRect.anchorMax = Vector2.one;
            iceRect.offsetMin = Vector2.zero;
            iceRect.offsetMax = Vector2.zero;
            visual.IceOverlayImage = iceGo.GetComponent<Image>();
            visual.IceOverlayImage.raycastTarget = false;
            iceGo.SetActive(false);

            // Special block center badge
            var badgeGo = new GameObject("SpecialBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(go.transform, false);
            var badgeRect = badgeGo.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0.16f, 0.16f);
            badgeRect.anchorMax = new Vector2(0.84f, 0.84f);
            badgeRect.offsetMin = Vector2.zero;
            badgeRect.offsetMax = Vector2.zero;
            visual.BadgeImage = badgeGo.GetComponent<Image>();
            visual.BadgeImage.sprite = defaultBadgeSprite;
            visual.BadgeImage.raycastTarget = false;
            badgeGo.SetActive(false);

            // Special block crisp icon
            var iconGo = new GameObject("SpecialIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(go.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.20f, 0.20f);
            iconRect.anchorMax = new Vector2(0.80f, 0.80f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            visual.SpecialIconImage = iconGo.GetComponent<Image>();
            visual.SpecialIconImage.preserveAspect = true;
            visual.SpecialIconImage.raycastTarget = false;
            iconGo.SetActive(false);

            // Countdown Bomb circular turn badge
            var cdGo = new GameObject("CountdownBadge", typeof(RectTransform), typeof(Image));
            cdGo.transform.SetParent(go.transform, false);
            var cdRect = cdGo.GetComponent<RectTransform>();
            cdRect.anchorMin = new Vector2(0.14f, 0.14f);
            cdRect.anchorMax = new Vector2(0.86f, 0.86f);
            cdRect.offsetMin = Vector2.zero;
            cdRect.offsetMax = Vector2.zero;
            visual.CountdownBadgeImage = cdGo.GetComponent<Image>();
            visual.CountdownBadgeImage.sprite = defaultBadgeSprite;
            visual.CountdownBadgeImage.raycastTarget = false;

            var cdTxtGo = new GameObject("CountdownText", typeof(RectTransform), typeof(Text));
            cdTxtGo.transform.SetParent(cdGo.transform, false);
            var cdTxtRect = cdTxtGo.GetComponent<RectTransform>();
            cdTxtRect.anchorMin = Vector2.zero;
            cdTxtRect.anchorMax = Vector2.one;
            cdTxtRect.offsetMin = Vector2.zero;
            cdTxtRect.offsetMax = Vector2.zero;
            visual.CountdownText = cdTxtGo.GetComponent<Text>();
            visual.CountdownText.font = font;
            visual.CountdownText.fontStyle = FontStyle.Bold;
            visual.CountdownText.fontSize = 30;
            visual.CountdownText.resizeTextForBestFit = true;
            visual.CountdownText.resizeTextMinSize = 14;
            visual.CountdownText.resizeTextMaxSize = 32;
            visual.CountdownText.alignment = TextAnchor.MiddleCenter;
            visual.CountdownText.raycastTarget = false;
            cdGo.SetActive(false);

            return visual;
        }
    }

    /// <summary>
    /// Pooled floating popup text for combo multipliers, score gains, and special block announcements.
    /// </summary>
    public class FloatingPopupView : MonoBehaviour
    {
        public RectTransform RectTransform;
        public Text Label;
        public Outline Outline;

        private float _elapsed;
        private float _duration;
        private Vector2 _startPos;
        private float _riseDistance;
        private Color _baseColor;
        private float _targetScale;

        public void Show(string message, Color color, Vector2 startPos, int fontSize = 44, float duration = 0.85f, float rise = 95f)
        {
            RectTransform.anchoredPosition = startPos;
            RectTransform.localScale = Vector3.one * 0.5f;
            Label.text = message;
            Label.fontSize = fontSize;
            Label.color = color;

            _baseColor = color;
            _startPos = startPos;
            _duration = duration;
            _riseDistance = rise;
            _elapsed = 0f;
            _targetScale = 1f;
        }

        public bool Tick(float dt)
        {
            _elapsed += dt;
            float t = _duration > 0.001f ? Mathf.Clamp01(_elapsed / _duration) : 1f;

            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            RectTransform.anchoredPosition = _startPos + new Vector2(0f, _riseDistance * easeOut);

            float scale = t < 0.2f
                ? Mathf.Lerp(0.55f, _targetScale * 1.15f, t / 0.2f)
                : Mathf.Lerp(_targetScale * 1.15f, _targetScale, Mathf.Clamp01((t - 0.2f) / 0.2f));
            RectTransform.localScale = new Vector3(scale, scale, 1f);

            Color c = _baseColor;
            c.a = t > 0.55f ? Mathf.Lerp(1f, 0f, (t - 0.55f) / 0.45f) : 1f;
            Label.color = c;

            if (Outline != null)
            {
                Color oc = Outline.effectColor;
                oc.a = c.a * 0.85f;
                Outline.effectColor = oc;
            }

            return t >= 1f;
        }

        public static FloatingPopupView CreateInstance(Transform parent, Font font)
        {
            var go = new GameObject("FloatingPopup", typeof(RectTransform), typeof(Text), typeof(Outline), typeof(FloatingPopupView));
            go.transform.SetParent(parent, false);

            var view = go.GetComponent<FloatingPopupView>();
            view.RectTransform = go.GetComponent<RectTransform>();
            view.RectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            view.RectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            view.RectTransform.pivot = new Vector2(0.5f, 0.5f);
            view.RectTransform.sizeDelta = new Vector2(540f, 96f);

            view.Label = go.GetComponent<Text>();
            view.Label.font = font;
            view.Label.fontStyle = FontStyle.Bold;
            view.Label.alignment = TextAnchor.MiddleCenter;
            view.Label.horizontalOverflow = HorizontalWrapMode.Overflow;
            view.Label.verticalOverflow = VerticalWrapMode.Overflow;
            view.Label.raycastTarget = false;

            view.Outline = go.GetComponent<Outline>();
            view.Outline.effectColor = new Color(0.05f, 0.05f, 0.12f, 0.85f);
            view.Outline.effectDistance = new Vector2(2.5f, -2.5f);

            return view;
        }
    }

    /// <summary>
    /// Pooled lightweight UI burst particle (zero ParticleSystem/GC overhead on low-end mobile).
    /// </summary>
    public class BurstParticleView : MonoBehaviour
    {
        public RectTransform RectTransform;
        public Image DotImage;

        private Vector2 _position;
        private Vector2 _velocity;
        private float _elapsed;
        private float _lifetime;
        private float _startSize;
        private Color _baseColor;

        public void Launch(Sprite sprite, Color color, Vector2 startPos, Vector2 velocity, float size, float lifetime)
        {
            _position = startPos;
            _velocity = velocity;
            _elapsed = 0f;
            _lifetime = lifetime;
            _startSize = size;
            _baseColor = color;

            DotImage.sprite = sprite;
            DotImage.color = color;
            RectTransform.anchoredPosition = startPos;
            RectTransform.sizeDelta = new Vector2(size, size);
            RectTransform.localScale = Vector3.one;
        }

        public bool Tick(float dt)
        {
            _elapsed += dt;
            float t = _lifetime > 0.001f ? Mathf.Clamp01(_elapsed / _lifetime) : 1f;

            _velocity.y -= 520f * dt;
            _velocity *= Mathf.Clamp01(1f - 2.4f * dt);
            _position += _velocity * dt;

            RectTransform.anchoredPosition = _position;
            float s = Mathf.Lerp(1f, 0.1f, t);
            RectTransform.localScale = new Vector3(s, s, 1f);

            Color c = _baseColor;
            c.a = 1f - t * t;
            DotImage.color = c;

            return t >= 1f;
        }

        public static BurstParticleView CreateInstance(Transform parent)
        {
            var go = new GameObject("BurstParticle", typeof(RectTransform), typeof(Image), typeof(BurstParticleView));
            go.transform.SetParent(parent, false);

            var view = go.GetComponent<BurstParticleView>();
            view.RectTransform = go.GetComponent<RectTransform>();
            view.RectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            view.RectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            view.RectTransform.pivot = new Vector2(0.5f, 0.5f);

            view.DotImage = go.GetComponent<Image>();
            view.DotImage.raycastTarget = false;
            return view;
        }
    }
}
