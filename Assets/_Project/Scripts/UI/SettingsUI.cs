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

        [Header("Phase 9A: Auto-Hint & Bilingual Language Toggle")]
        [SerializeField] private Button autoHintToggleButton;
        [SerializeField] private Image autoHintToggleBg;
        [SerializeField] private Text autoHintToggleText;

        [SerializeField] private Button languageToggleButton;
        [SerializeField] private Image languageToggleBg;
        [SerializeField] private Text languageToggleText;

        [Header("Tutorial & Reset Progress")]
        [SerializeField] private Button replayTutorialButton;
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private Image resetButtonBg;
        [SerializeField] private Text resetButtonText;

        private Text _titleLabel;
        private Text _closeLabel;
        private Text _sfxCaption;
        private Text _musicCaption;
        private Text _shakeCaption;
        private Text _autoHintCaption;
        private Text _languageCaption;
        private Text _replayTutLabel;

        private SaveManager _save;
        private AudioManager _audio;
        private Action _onSettingsApplied;
        private Action _onResetProgressConfirmed;
        private Action _onReplayTutorial;
        private Action _onClose;

        private bool _awaitingResetConfirm;
        private float _confirmTimeout;
        private bool _subscribedLoc;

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

        public void SetPhase9AReferences(
            Button autoHintBtn,
            Image autoHintBg,
            Text autoHintTxt,
            Button langBtn,
            Image langBg,
            Text langTxt)
        {
            autoHintToggleButton = autoHintBtn;
            autoHintToggleBg = autoHintBg;
            autoHintToggleText = autoHintTxt;
            languageToggleButton = langBtn;
            languageToggleBg = langBg;
            languageToggleText = langTxt;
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

            EnsurePhase9ARowsAndLabels();

            Bind(closeButton, () =>
            {
                _audio?.PlayBoosterClick();
                Hide();
                _onClose?.Invoke();
            });
            Bind(sfxToggleButton, ToggleSfx);
            Bind(musicToggleButton, ToggleMusic);
            Bind(shakeToggleButton, ToggleShake);
            Bind(autoHintToggleButton, ToggleAutoHint);
            Bind(languageToggleButton, ToggleLanguage);
            Bind(replayTutorialButton, HandleReplayTutorialClicked);
            Bind(resetProgressButton, HandleResetClicked);

            if (!_subscribedLoc)
            {
                Loc.OnLanguageChanged += Refresh;
                _subscribedLoc = true;
            }

            Hide();
        }

        private void OnDestroy()
        {
            if (_subscribedLoc)
            {
                Loc.OnLanguageChanged -= Refresh;
                _subscribedLoc = false;
            }
        }

        private void EnsurePhase9ARowsAndLabels()
        {
            if (cardRect == null) return;

            if (replayTutorialButton == null)
            {
                Transform t = cardRect.Find("ReplayTutorialBtn");
                if (t != null) replayTutorialButton = t.GetComponent<Button>();
            }

            Transform shakeRowTr = cardRect.Find("ShakeRow");
            EnsureToggleRow("AutoHintRow", shakeRowTr, ref autoHintToggleButton, ref autoHintToggleBg, ref autoHintToggleText, out _autoHintCaption);
            EnsureToggleRow("LanguageRow", shakeRowTr, ref languageToggleButton, ref languageToggleBg, ref languageToggleText, out _languageCaption);

            // Space 5 setting rows + 2 action buttons cleanly inside SettingsCard
            LayoutRowAnchors(cardRect.Find("SfxRow") as RectTransform, 0.755f, 0.845f);
            LayoutRowAnchors(cardRect.Find("MusicRow") as RectTransform, 0.648f, 0.738f);
            LayoutRowAnchors(shakeRowTr as RectTransform, 0.541f, 0.631f);
            LayoutRowAnchors(cardRect.Find("AutoHintRow") as RectTransform, 0.434f, 0.524f);
            LayoutRowAnchors(cardRect.Find("LanguageRow") as RectTransform, 0.327f, 0.417f);

            if (replayTutorialButton != null && replayTutorialButton.transform is RectTransform repRt)
            {
                repRt.anchorMin = new Vector2(0.08f, 0.190f);
                repRt.anchorMax = new Vector2(0.92f, 0.285f);
                repRt.offsetMin = Vector2.zero;
                repRt.offsetMax = Vector2.zero;
            }
            if (resetProgressButton != null && resetProgressButton.transform is RectTransform resRt)
            {
                resRt.anchorMin = new Vector2(0.08f, 0.065f);
                resRt.anchorMax = new Vector2(0.92f, 0.160f);
                resRt.offsetMin = Vector2.zero;
                resRt.offsetMax = Vector2.zero;
            }

            _titleLabel = cardRect.Find("Title")?.GetComponent<Text>();
            if (closeButton != null)
            {
                Transform lbl = closeButton.transform.Find("Label") ?? closeButton.transform.Find("Text");
                _closeLabel = lbl != null ? lbl.GetComponent<Text>() : closeButton.GetComponentInChildren<Text>(true);
            }
            _sfxCaption = cardRect.Find("SfxRow/Caption")?.GetComponent<Text>();
            _musicCaption = cardRect.Find("MusicRow/Caption")?.GetComponent<Text>();
            _shakeCaption = cardRect.Find("ShakeRow/Caption")?.GetComponent<Text>();
            if (_autoHintCaption == null) _autoHintCaption = cardRect.Find("AutoHintRow/Caption")?.GetComponent<Text>();
            if (_languageCaption == null) _languageCaption = cardRect.Find("LanguageRow/Caption")?.GetComponent<Text>();
            if (replayTutorialButton != null)
            {
                Transform lbl = replayTutorialButton.transform.Find("Label") ?? replayTutorialButton.transform.Find("Text");
                _replayTutLabel = lbl != null ? lbl.GetComponent<Text>() : replayTutorialButton.GetComponentInChildren<Text>(true);
            }
        }

        private void EnsureToggleRow(
            string rowName,
            Transform templateRow,
            ref Button btnField,
            ref Image bgField,
            ref Text txtField,
            out Text captionOut)
        {
            captionOut = null;
            Transform row = cardRect.Find(rowName);
            if (row == null && templateRow != null)
            {
                GameObject cloned = Instantiate(templateRow.gameObject, cardRect, false);
                cloned.name = rowName;
                row = cloned.transform;
            }

            if (row == null) return;
            captionOut = row.Find("Caption")?.GetComponent<Text>();
            Transform toggleTr = row.Find("ToggleBtn");
            if (toggleTr != null)
            {
                if (btnField == null) btnField = toggleTr.GetComponent<Button>();
                if (bgField == null) bgField = toggleTr.GetComponent<Image>();
                if (txtField == null)
                {
                    Transform lbl = toggleTr.Find("Label") ?? toggleTr.Find("Text");
                    txtField = lbl != null ? lbl.GetComponent<Text>() : toggleTr.GetComponentInChildren<Text>(true);
                }
            }
        }

        private static void LayoutRowAnchors(RectTransform rowRt, float minY, float maxY)
        {
            if (rowRt == null) return;
            rowRt.anchorMin = new Vector2(0.06f, minY);
            rowRt.anchorMax = new Vector2(0.94f, maxY);
            rowRt.offsetMin = Vector2.zero;
            rowRt.offsetMax = Vector2.zero;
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

        public void ToggleAutoHint()
        {
            if (_save == null) return;
            _save.SetAutoHintEnabled(!_save.Data.autoHintEnabled);
            _onSettingsApplied?.Invoke();
            _audio?.PlayBoosterClick();
            Refresh();
        }

        public void ToggleLanguage()
        {
            if (_save == null) return;
            string nextLang = Loc.IsVi ? Loc.LangEn : Loc.LangVi;
            _save.SetLanguageCode(nextLang);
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

            SetBestFit(_titleLabel, Loc.Get("settings.title"), 16, 28);
            SetBestFit(_closeLabel, Loc.Get("settings.close"), 11, 18);
            SetBestFit(_sfxCaption, Loc.Get("settings.sfx"), 12, 20);
            SetBestFit(_musicCaption, Loc.Get("settings.music"), 12, 20);
            SetBestFit(_shakeCaption, Loc.Get("settings.shake"), 12, 20);
            SetBestFit(_autoHintCaption, Loc.Get("settings.autohint"), 12, 20);
            SetBestFit(_languageCaption, Loc.Get("settings.language"), 12, 20);
            SetBestFit(_replayTutLabel, Loc.Get("settings.replay_tut"), 12, 20);

            ApplyToggleVisual(sfxToggleBg, sfxToggleText, _save.Data.sfxEnabled);
            ApplyToggleVisual(musicToggleBg, musicToggleText, _save.Data.musicEnabled);
            ApplyToggleVisual(shakeToggleBg, shakeToggleText, _save.Data.screenShakeEnabled);
            ApplyToggleVisual(autoHintToggleBg, autoHintToggleText, _save.Data.autoHintEnabled);

            if (languageToggleBg != null)
            {
                languageToggleBg.color = Loc.IsVi
                    ? new Color(0.24f, 0.70f, 0.98f, 1f)
                    : new Color(0.32f, 0.48f, 0.92f, 1f);
            }
            if (languageToggleText != null)
            {
                SetBestFit(languageToggleText, Loc.Get("settings.lang_value"), 11, 18);
                languageToggleText.color = Color.white;
            }

            if (resetButtonBg != null && resetButtonText != null)
            {
                if (_awaitingResetConfirm)
                {
                    resetButtonBg.color = new Color(0.92f, 0.20f, 0.26f, 1f);
                    SetBestFit(resetButtonText, Loc.Get("settings.reset_confirm"), 12, 19);
                    resetButtonText.color = Color.white;
                }
                else
                {
                    resetButtonBg.color = new Color(0.32f, 0.18f, 0.28f, 0.96f);
                    SetBestFit(resetButtonText, Loc.Get("settings.reset"), 12, 20);
                    resetButtonText.color = new Color(1.0f, 0.72f, 0.76f, 1f);
                }
            }
        }

        private static void SetBestFit(Text txt, string value, int minSize, int maxSize)
        {
            if (txt == null) return;
            txt.text = value;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
        }

        private static void ApplyToggleVisual(Image bg, Text label, bool isOn)
        {
            if (bg != null)
            {
                bg.color = isOn ? new Color(0.20f, 0.80f, 0.48f, 1f) : new Color(0.24f, 0.27f, 0.42f, 0.92f);
            }
            if (label != null)
            {
                SetBestFit(label, isOn ? Loc.Get("settings.on") : Loc.Get("settings.off"), 11, 18);
                label.color = isOn ? new Color(0.04f, 0.16f, 0.08f, 1f) : new Color(0.75f, 0.80f, 0.92f, 0.90f);
            }
        }

        public void ApplyResponsiveLayout(Vector2 safeRootSize)
        {
            if (cardRect == null) return;
            float availW = Mathf.Max(120f, safeRootSize.x - 48f);
            float availH = Mathf.Max(120f, safeRootSize.y - 52f);
            float cw = Mathf.Clamp(availW, Mathf.Min(460f, availW), 580f);
            float ch = Mathf.Clamp(availH, Mathf.Min(560f, availH), 660f);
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