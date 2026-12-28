using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.UI
{
    public class SettingsUI : MonoBehaviour
    {
        [Header("Root & Card")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private Button closeButton;

        [Header("Toggles")]
        [SerializeField] private Button sfxToggleButton;
        [SerializeField] private Image sfxToggleBg;
        [SerializeField] private Text sfxToggleText;

        [SerializeField] private Button musicToggleButton;
        [SerializeField] private Image musicToggleBg;
        [SerializeField] private Text musicToggleText;

        [SerializeField] private Button shakeToggleButton;
        [SerializeField] private Image shakeToggleBg;
        [SerializeField] private Text shakeToggleText;

        [Header("Tutorial & Reset Progress")]
        [SerializeField] private Button replayTutorialButton;
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private Image resetButtonBg;
        [SerializeField] private Text resetButtonText;

        private SaveManager _save;
        private AudioManager _audio;
        private Action _onSettingsApplied;
        private Action _onResetProgressConfirmed;
        private Action _onReplayTutorial;
        private Action _onClose;

        private bool _awaitingResetConfirm;
        private float _confirmTimeout;

        public bool IsVisible => rootPanel != null && rootPanel.activeSelf;

        public void SetReferences(
            GameObject root,
            RectTransform card,
            Button closeBtn,
            Button sfxBtn,
            Image sfxBg,
            Text sfxTxt,
            Button musicBtn,
            Image musicBg,
            Text musicTxt,
            Button shakeBtn,
            Image shakeBg,
            Text shakeTxt,
            Button resetBtn,
            Image resetBg,
            Text resetTxt)
        {
            rootPanel = root;
            cardRect = card;
            closeButton = closeBtn;
            sfxToggleButton = sfxBtn;
            sfxToggleBg = sfxBg;
            sfxToggleText = sfxTxt;
            musicToggleButton = musicBtn;
            musicToggleBg = musicBg;
            musicToggleText = musicTxt;
            shakeToggleButton = shakeBtn;
            shakeToggleBg = shakeBg;
            shakeToggleText = shakeTxt;
            resetProgressButton = resetBtn;
            resetButtonBg = resetBg;
            resetButtonText = resetTxt;
        }

        public void SetReplayTutorialButton(Button replayBtn)
        {
            replayTutorialButton = replayBtn;
        }

        public void Initialize(
            SaveManager save,
            AudioManager audio,
            Action onSettingsApplied,
            Action onResetProgressConfirmed,
            Action onClose,
            Action onReplayTutorial = null)
        {
            _save = save;
            _audio = audio;
            _onSettingsApplied = onSettingsApplied;
            _onResetProgressConfirmed = onResetProgressConfirmed;
            _onReplayTutorial = onReplayTutorial;
            _onClose = onClose;

            if (replayTutorialButton == null && cardRect != null)
            {
                Transform t = cardRect.Find("ReplayTutorialBtn");
                if (t != null) replayTutorialButton = t.GetComponent<Button>();
            }

            Bind(closeButton, () =>
            {
                _audio?.PlayBoosterClick();
                Hide();
                _onClose?.Invoke();
            });
            Bind(sfxToggleButton, ToggleSfx);
            Bind(musicToggleButton, ToggleMusic);
            Bind(shakeToggleButton, ToggleShake);
            Bind(replayTutorialButton, HandleReplayTutorialClicked);
            Bind(resetProgressButton, HandleResetClicked);

            Hide();
        }

        public void TriggerReplayTutorial()
        {
            HandleReplayTutorialClicked();
        }

        private void HandleReplayTutorialClicked()
        {
            _awaitingResetConfirm = false;
            _confirmTimeout = 0f;
            _audio?.PlayBoosterClick();
            Hide();
            _onReplayTutorial?.Invoke();
        }

        private static void Bind(Button btn, Action handler)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => handler());
        }

        public void Show()
        {
            _awaitingResetConfirm = false;
            _confirmTimeout = 0f;
            if (rootPanel != null) rootPanel.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            _awaitingResetConfirm = false;
            _confirmTimeout = 0f;
            if (rootPanel != null) rootPanel.SetActive(false);
        }

        public void ToggleSfx()
        {
            if (_save == null) return;
            _save.SetSfxEnabled(!_save.Data.sfxEnabled);
            _onSettingsApplied?.Invoke();
            _audio?.PlayBoosterClick();
            Refresh();
        }

        public void ToggleMusic()
        {
            if (_save == null) return;
            _save.SetMusicEnabled(!_save.Data.musicEnabled);
            _onSettingsApplied?.Invoke();
            _audio?.PlayBoosterClick();
            Refresh();
        }

        public void ToggleShake()
        {
            if (_save == null) return;
            _save.SetScreenShakeEnabled(!_save.Data.screenShakeEnabled);
            _onSettingsApplied?.Invoke();
            _audio?.PlayBoosterClick();
            Refresh();
        }

        private void HandleResetClicked()
        {
            if (!_awaitingResetConfirm)
            {
                _awaitingResetConfirm = true;
                _confirmTimeout = 4.0f;
                _audio?.PlayBoosterClick();
                Refresh();
                return;
            }

            _awaitingResetConfirm = false;
            _confirmTimeout = 0f;
            _audio?.PlayBoosterClick();
            _onResetProgressConfirmed?.Invoke();
            Hide();
            _onClose?.Invoke();
        }

        public void Refresh()
        {
            if (_save == null || _save.Data == null) return;

            ApplyToggleVisual(sfxToggleBg, sfxToggleText, _save.Data.sfxEnabled);
            ApplyToggleVisual(musicToggleBg, musicToggleText, _save.Data.musicEnabled);
            ApplyToggleVisual(shakeToggleBg, shakeToggleText, _save.Data.screenShakeEnabled);

            if (resetButtonBg != null && resetButtonText != null)
            {
                if (_awaitingResetConfirm)
                {
                    resetButtonBg.color = new Color(0.92f, 0.20f, 0.26f, 1f);
                    resetButtonText.text = "TAP AGAIN TO CONFIRM RESET";
                    resetButtonText.color = Color.white;
                }
                else
                {
                    resetButtonBg.color = new Color(0.32f, 0.18f, 0.28f, 0.96f);
                    resetButtonText.text = "RESET PROGRESS";
                    resetButtonText.color = new Color(1.0f, 0.72f, 0.76f, 1f);
                }
            }
        }

        private static void ApplyToggleVisual(Image bg, Text label, bool isOn)
        {
            if (bg != null)
            {
                bg.color = isOn ? new Color(0.20f, 0.80f, 0.48f, 1f) : new Color(0.24f, 0.27f, 0.42f, 0.92f);
            }
            if (label != null)
            {
                label.text = isOn ? "ON" : "OFF";
                label.color = isOn ? new Color(0.04f, 0.16f, 0.08f, 1f) : new Color(0.75f, 0.80f, 0.92f, 0.90f);
            }
        }

        public void ApplyResponsiveLayout(Vector2 safeRootSize)
        {
            if (cardRect == null) return;
            float availW = Mathf.Max(120f, safeRootSize.x - 48f);
            float availH = Mathf.Max(120f, safeRootSize.y - 60f);
            float cw = Mathf.Clamp(availW, Mathf.Min(440f, availW), 560f);
            float ch = Mathf.Clamp(availH, Mathf.Min(480f, availH), 560f);
            cardRect.sizeDelta = new Vector2(cw, ch);
        }

        private void Update()
        {
            if (_awaitingResetConfirm)
            {
                _confirmTimeout -= Time.unscaledDeltaTime;
                if (_confirmTimeout <= 0f)
                {
                    _awaitingResetConfirm = false;
                    Refresh();
                }
            }
        }
    }
}
