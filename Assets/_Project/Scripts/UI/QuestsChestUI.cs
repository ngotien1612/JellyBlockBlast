using System;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.UI
{
    /// <summary>
    /// Responsive modal showing the Repeatable Star Chest (every 15 Total Stars -> +120 Gold)
    /// and 3 Daily Quests (+40G, +50G, +60G) with live bilingual VI/EN localization.
    /// </summary>
    public class QuestsChestUI : MonoBehaviour
    {
        [Header("Root & Header")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private Text titleText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text closeButtonLabel;
        [SerializeField] private Text feedbackText;

        [Header("Star Chest Section")]
        [SerializeField] private Text chestTitleText;
        [SerializeField] private Text chestNextText;
        [SerializeField] private RectTransform chestProgressFillRect;
        [SerializeField] private Image chestProgressFillImage;
        [SerializeField] private Text chestProgressText;
        [SerializeField] private Button chestClaimButton;
        [SerializeField] private Image chestClaimBg;
        [SerializeField] private Text chestClaimLabel;

        [Header("3 Daily Quest Rows")]
        [SerializeField] private Text dailyHeaderText;
        [SerializeField] private Text[] questTitleTexts = new Text[3];
        [SerializeField] private Text[] questProgressTexts = new Text[3];
        [SerializeField] private RectTransform[] questFillRects = new RectTransform[3];
        [SerializeField] private Button[] questClaimButtons = new Button[3];
        [SerializeField] private Image[] questClaimBgs = new Image[3];
        [SerializeField] private Text[] questClaimLabels = new Text[3];

        private SaveManager _save;
        private AudioManager _audio;
        private Action _onClose;
        private float _feedbackTimer;
        private bool _subscribed;

        public bool IsVisible => rootPanel != null && rootPanel.activeSelf;

        public void Initialize(SaveManager save, AudioManager audio, BoardThemeSO theme, Action onClose)
        {
            _save = save;
            _audio = audio;
            _onClose = onClose;

            EnsureBuilt(theme);

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() =>
                {
                    _audio?.PlayBoosterClick();
                    Hide();
                    _onClose?.Invoke();
                });
            }

            if (chestClaimButton != null)
            {
                chestClaimButton.onClick.RemoveAllListeners();
                chestClaimButton.onClick.AddListener(() => TryClaimChest());
            }

            if (questClaimButtons != null)
            {
                for (int i = 0; i < questClaimButtons.Length; i++)
                {
                    int idx = i;
                    if (questClaimButtons[i] != null)
                    {
                        questClaimButtons[i].onClick.RemoveAllListeners();
                        questClaimButtons[i].onClick.AddListener(() => TryClaimQuest(idx));
                    }
                }
            }

            if (!_subscribed)
            {
                Loc.OnLanguageChanged += Refresh;
                if (_save != null) _save.OnQuestsOrChestChanged += Refresh;
                _subscribed = true;
            }

            Hide();
        }

        private void OnDestroy()
        {
            if (_subscribed)
            {
                Loc.OnLanguageChanged -= Refresh;
                if (_save != null) _save.OnQuestsOrChestChanged -= Refresh;
                _subscribed = false;
            }
        }

        public void Show()
        {
            _save?.EnsureDailyQuestsFresh();
            if (rootPanel != null) rootPanel.SetActive(true);
            SetFeedback(string.Empty);
            Refresh();
        }

        public void Hide()
        {
            if (rootPanel != null) rootPanel.SetActive(false);
        }

        public bool TryClaimChest()
        {
            if (_save == null) return false;
            if (!_save.TryClaimStarChest(out int goldAwarded))
            {
                return false;
            }

            _audio?.PlayLevelWin();
            SetFeedback(Loc.Format("quests.chest_claimed_msg_fmt", goldAwarded));
            Refresh();
            return true;
        }

        public bool TryClaimQuest(int questIndex)
        {
            if (_save == null) return false;
            if (!_save.TryClaimDailyQuest(questIndex, out int goldAwarded))
            {
                return false;
            }

            _audio?.PlayPurchaseOrDecorPop();
            SetFeedback(Loc.Format("quests.claimed_msg_fmt", goldAwarded));
            Refresh();
            return true;
        }

        public void Refresh()
        {
            if (_save == null || _save.Data == null) return;
            _save.EnsureDailyQuestsFresh(saveIfReset: false);

            if (titleText != null) titleText.text = Loc.Get("quests.title");
            if (closeButtonLabel != null) closeButtonLabel.text = Loc.Get("quests.close");
            if (dailyHeaderText != null) dailyHeaderText.text = Loc.Get("quests.daily_header");

            // Star Chest section
            int chestProg = _save.StarChestProgressInCycle;
            int chestMax = SaveManager.StarChestInterval;
            int nextThresh = _save.NextStarChestThreshold;
            bool chestReady = _save.CanClaimStarChest;
            float chestNorm = Mathf.Clamp01(chestProg / (float)chestMax);

            if (chestTitleText != null) chestTitleText.text = Loc.Get("quests.chest_title");
            if (chestNextText != null) chestNextText.text = Loc.Format("quests.chest_next_fmt", nextThresh);
            if (chestProgressText != null)
            {
                chestProgressText.text = Loc.Format("quests.chest_progress_fmt", chestProg, chestMax, _save.Data.totalStars);
            }
            if (chestProgressFillRect != null)
            {
                chestProgressFillRect.anchorMin = Vector2.zero;
                chestProgressFillRect.anchorMax = new Vector2(chestNorm, 1f);
                chestProgressFillRect.offsetMin = Vector2.zero;
                chestProgressFillRect.offsetMax = Vector2.zero;
            }
            if (chestProgressFillImage != null)
            {
                chestProgressFillImage.color = chestReady
                    ? new Color(1.00f, 0.80f, 0.18f, 1f)
                    : new Color(0.24f, 0.78f, 0.98f, 1f);
            }
            if (chestClaimButton != null) chestClaimButton.interactable = chestReady;
            if (chestClaimBg != null)
            {
                chestClaimBg.color = chestReady
                    ? new Color(1.00f, 0.78f, 0.18f, 1f)
                    : new Color(0.22f, 0.25f, 0.42f, 0.90f);
            }
            if (chestClaimLabel != null)
            {
                chestClaimLabel.text = chestReady
                    ? Loc.Format("quests.chest_claim_fmt", SaveManager.StarChestGoldReward)
                    : Loc.Get("quests.chest_locked");
                chestClaimLabel.color = chestReady ? new Color(0.16f, 0.10f, 0.02f, 1f) : new Color(0.74f, 0.78f, 0.90f, 0.88f);
            }

            // 3 Daily Quests
            string[] titleKeys = { "quests.q1_title", "quests.q2_title", "quests.q3_title" };
            for (int i = 0; i < 3; i++)
            {
                int prog = _save.GetQuestProgress(i);
                int target = SaveManager.GetQuestTarget(i);
                int reward = SaveManager.GetQuestGoldReward(i);
                bool claimed = _save.IsQuestClaimed(i);
                bool claimable = _save.IsQuestClaimable(i);
                float norm = Mathf.Clamp01(prog / (float)Mathf.Max(1, target));

                if (questTitleTexts[i] != null) questTitleTexts[i].text = Loc.Get(titleKeys[i]);
                if (questProgressTexts[i] != null) questProgressTexts[i].text = $"{Mathf.Min(prog, target)} / {target}";
                if (questFillRects[i] != null)
                {
                    questFillRects[i].anchorMin = Vector2.zero;
                    questFillRects[i].anchorMax = new Vector2(norm, 1f);
                    questFillRects[i].offsetMin = Vector2.zero;
                    questFillRects[i].offsetMax = Vector2.zero;
                }
                if (questClaimButtons[i] != null) questClaimButtons[i].interactable = claimable;
                if (questClaimBgs[i] != null)
                {
                    if (claimed) questClaimBgs[i].color = new Color(0.18f, 0.58f, 0.40f, 0.92f);
                    else if (claimable) questClaimBgs[i].color = new Color(1.00f, 0.78f, 0.18f, 1f);
                    else questClaimBgs[i].color = new Color(0.22f, 0.25f, 0.42f, 0.88f);
                }
                if (questClaimLabels[i] != null)
                {
                    if (claimed)
                    {
                        questClaimLabels[i].text = Loc.Get("quests.claimed");
                        questClaimLabels[i].color = new Color(0.86f, 1.0f, 0.92f, 1f);
                    }
                    else if (claimable)
                    {
                        questClaimLabels[i].text = Loc.Format("quests.claim_fmt", reward);
                        questClaimLabels[i].color = new Color(0.16f, 0.10f, 0.02f, 1f);
                    }
                    else
                    {
                        questClaimLabels[i].text = $"+{reward} G";
                        questClaimLabels[i].color = new Color(0.76f, 0.82f, 0.94f, 0.88f);
                    }
                }
            }
        }

        public void ApplyResponsiveLayout(Vector2 safeRootSize)
        {
            if (cardRect == null) return;
            float availW = Mathf.Max(220f, safeRootSize.x - 42f);
            float availH = Mathf.Max(240f, safeRootSize.y - 48f);
            float cw = Mathf.Clamp(availW, Mathf.Min(500f, availW), 640f);
            float ch = Mathf.Clamp(availH, Mathf.Min(560f, availH), 690f);
            cardRect.sizeDelta = new Vector2(cw, ch);
        }

        private void SetFeedback(string msg)
        {
            if (feedbackText == null) return;
            feedbackText.text = msg;
            feedbackText.gameObject.SetActive(!string.IsNullOrEmpty(msg));
            _feedbackTimer = string.IsNullOrEmpty(msg) ? 0f : 2.4f;
        }

        private void Update()
        {
            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= Time.unscaledDeltaTime;
                if (_feedbackTimer <= 0f && feedbackText != null)
                {
                    feedbackText.gameObject.SetActive(false);
                }
            }
        }

        private void EnsureBuilt(BoardThemeSO theme)
        {
            if (rootPanel != null && cardRect != null && chestClaimButton != null && questClaimButtons != null && questClaimButtons[0] != null)
            {
                return;
            }

            Font displayFont = UIFontProvider.DisplayFont;
            Font bodyFont = UIFontProvider.BodyFont;
            Sprite panelSp = theme != null ? theme.roundedPanelSprite : null;

            rootPanel = gameObject;
            var rootRt = GetComponent<RectTransform>();
            if (rootRt == null) rootRt = gameObject.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var dim = GetComponent<Image>();
            if (dim == null) dim = gameObject.AddComponent<Image>();
            dim.color = new Color(0.06f, 0.04f, 0.14f, 0.76f);

            var cardGo = new GameObject("QuestsChestCard", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow));
            cardGo.transform.SetParent(rootRt, false);
            cardRect = cardGo.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(580f, 650f);

            var cardImg = cardGo.GetComponent<Image>();
            cardImg.sprite = panelSp;
            cardImg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
            cardImg.color = new Color(0.22f, 0.17f, 0.40f, 0.99f);
            var cardOl = cardGo.GetComponent<Outline>();
            cardOl.effectColor = new Color(1.00f, 0.84f, 0.40f, 0.88f);
            cardOl.effectDistance = new Vector2(2f, -2f);
            var cardSh = cardGo.GetComponent<Shadow>();
            cardSh.effectColor = new Color(0.06f, 0.03f, 0.14f, 0.55f);
            cardSh.effectDistance = new Vector2(0f, -6f);

            // Header row
            titleText = CreateTxt(cardRect, "Title", "QUESTS & STAR CHEST", displayFont, 26, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.88f), new Vector2(0.72f, 0.96f));
            closeButton = CreateBtn(cardRect, "CloseBtn", "CLOSE", displayFont, panelSp,
                new Color(0.94f, 0.34f, 0.44f, 1f), Color.white,
                new Vector2(0.75f, 0.885f), new Vector2(0.95f, 0.955f), out _, out closeButtonLabel);

            // Star Chest Panel (Y: 0.58 .. 0.85)
            var chestGo = new GameObject("StarChestPanel", typeof(RectTransform), typeof(Image));
            chestGo.transform.SetParent(cardRect, false);
            var chestRt = chestGo.GetComponent<RectTransform>();
            chestRt.anchorMin = new Vector2(0.05f, 0.575f);
            chestRt.anchorMax = new Vector2(0.95f, 0.855f);
            chestRt.offsetMin = Vector2.zero;
            chestRt.offsetMax = Vector2.zero;
            var chestBg = chestGo.GetComponent<Image>();
            chestBg.sprite = panelSp;
            chestBg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
            chestBg.color = new Color(0.29f, 0.22f, 0.50f, 0.98f);

            chestTitleText = CreateTxt(chestRt, "ChestTitle", "STAR CHEST  •  +120 GOLD", displayFont, 22, new Color(1.0f, 0.88f, 0.30f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.94f));
            chestNextText = CreateTxt(chestRt, "ChestNext", "NEXT CHEST AT 15 STARS", bodyFont, 16, new Color(0.92f, 0.94f, 1.0f, 0.95f), TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.55f), new Vector2(0.96f, 0.72f));

            // Chest progress bar
            var barGo = new GameObject("ChestBarTrack", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(chestRt, false);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.04f, 0.31f);
            barRt.anchorMax = new Vector2(0.96f, 0.51f);
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;
            var barImg = barGo.GetComponent<Image>();
            barImg.sprite = panelSp;
            barImg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
            barImg.color = new Color(0.14f, 0.11f, 0.28f, 1f);

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(barRt, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(3f, 3f);
            faRt.offsetMax = new Vector2(-3f, -3f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(faRt, false);
            chestProgressFillRect = fillGo.GetComponent<RectTransform>();
            chestProgressFillRect.anchorMin = Vector2.zero;
            chestProgressFillRect.anchorMax = new Vector2(0f, 1f);
            chestProgressFillRect.offsetMin = Vector2.zero;
            chestProgressFillRect.offsetMax = Vector2.zero;
            chestProgressFillImage = fillGo.GetComponent<Image>();
            chestProgressFillImage.sprite = panelSp;
            chestProgressFillImage.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
            chestProgressFillImage.color = new Color(0.24f, 0.78f, 0.98f, 1f);

            chestProgressText = CreateTxt(barRt, "BarText", "0 / 15 STARS", displayFont, 16, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one);
            var barTextOutline = chestProgressText.gameObject.AddComponent<Outline>();
            barTextOutline.effectColor = new Color(0.12f, 0.06f, 0.24f, 0.88f);
            barTextOutline.effectDistance = new Vector2(1.4f, -1.4f);

            chestClaimButton = CreateBtn(chestRt, "ChestClaimBtn", "OPEN CHEST (+120 G)", displayFont, panelSp,
                new Color(1.0f, 0.76f, 0.18f, 1f), new Color(0.20f, 0.11f, 0.02f, 1f),
                new Vector2(0.14f, 0.06f), new Vector2(0.86f, 0.27f), out chestClaimBg, out chestClaimLabel);

            // Daily Quests subheader
            dailyHeaderText = CreateTxt(cardRect, "DailyHeader", "TODAY'S DAILY QUESTS", displayFont, 18, new Color(1.0f, 0.88f, 0.44f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.505f), new Vector2(0.95f, 0.560f));

            // 3 Quest Rows
            questTitleTexts = new Text[3];
            questProgressTexts = new Text[3];
            questFillRects = new RectTransform[3];
            questClaimButtons = new Button[3];
            questClaimBgs = new Image[3];
            questClaimLabels = new Text[3];

            float rowH = 0.125f;
            float rowGap = 0.018f;
            float topY = 0.495f;

            for (int i = 0; i < 3; i++)
            {
                float maxY = topY - i * (rowH + rowGap);
                float minY = maxY - rowH;

                var rowGo = new GameObject($"QuestRow_{i}", typeof(RectTransform), typeof(Image));
                rowGo.transform.SetParent(cardRect, false);
                var rowRt = rowGo.GetComponent<RectTransform>();
                rowRt.anchorMin = new Vector2(0.05f, minY);
                rowRt.anchorMax = new Vector2(0.95f, maxY);
                rowRt.offsetMin = Vector2.zero;
                rowRt.offsetMax = Vector2.zero;
                var rowImg = rowGo.GetComponent<Image>();
                rowImg.sprite = panelSp;
                rowImg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
                rowImg.color = new Color(0.28f, 0.22f, 0.48f, 0.96f);

                questTitleTexts[i] = CreateTxt(rowRt, "Title", $"Quest {i + 1}", bodyFont, 18, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.03f, 0.52f), new Vector2(0.64f, 0.92f));

                // Mini progress track
                var qTrackGo = new GameObject("Track", typeof(RectTransform), typeof(Image));
                qTrackGo.transform.SetParent(rowRt, false);
                var qTrackRt = qTrackGo.GetComponent<RectTransform>();
                qTrackRt.anchorMin = new Vector2(0.03f, 0.14f);
                qTrackRt.anchorMax = new Vector2(0.62f, 0.46f);
                qTrackRt.offsetMin = Vector2.zero;
                qTrackRt.offsetMax = Vector2.zero;
                var qTrackImg = qTrackGo.GetComponent<Image>();
                qTrackImg.sprite = panelSp;
                qTrackImg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
                qTrackImg.color = new Color(0.14f, 0.11f, 0.28f, 1f);

                var qFillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                qFillGo.transform.SetParent(qTrackRt, false);
                questFillRects[i] = qFillGo.GetComponent<RectTransform>();
                questFillRects[i].anchorMin = Vector2.zero;
                questFillRects[i].anchorMax = new Vector2(0f, 1f);
                questFillRects[i].offsetMin = new Vector2(2f, 2f);
                questFillRects[i].offsetMax = new Vector2(-2f, -2f);
                var qFillImg = qFillGo.GetComponent<Image>();
                qFillImg.sprite = panelSp;
                qFillImg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
                qFillImg.color = new Color(0.20f, 0.82f, 0.54f, 1f);

                questProgressTexts[i] = CreateTxt(qTrackRt, "Prog", "0 / 10", displayFont, 14, Color.white, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one);

                questClaimButtons[i] = CreateBtn(rowRt, "ClaimBtn", "+40 G", displayFont, panelSp,
                    new Color(0.22f, 0.25f, 0.42f, 0.90f), Color.white,
                    new Vector2(0.65f, 0.16f), new Vector2(0.97f, 0.84f), out questClaimBgs[i], out questClaimLabels[i]);
            }

            feedbackText = CreateTxt(cardRect, "FeedbackText", "", displayFont, 17, new Color(0.42f, 0.96f, 0.64f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.015f), new Vector2(0.95f, 0.075f));
            feedbackText.gameObject.SetActive(false);
        }

        private static Text CreateTxt(Transform parent, string name, string val, Font font, int maxSz, Color col, TextAnchor align, Vector2 minA, Vector2 maxA)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontStyle = FontStyle.Bold;
            txt.fontSize = maxSz;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 11;
            txt.resizeTextMaxSize = maxSz;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.alignment = align;
            txt.color = col;
            txt.text = val;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateBtn(
            Transform parent,
            string name,
            string label,
            Font font,
            Sprite panelSp,
            Color bgCol,
            Color txtCol,
            Vector2 minA,
            Vector2 maxA,
            out Image bgImg,
            out Text lblTxt)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            bgImg = go.GetComponent<Image>();
            bgImg.sprite = panelSp;
            bgImg.type = panelSp != null ? Image.Type.Sliced : Image.Type.Simple;
            bgImg.color = bgCol;

            lblTxt = CreateTxt(rt, "Label", label, font, 17, txtCol, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));
            return go.GetComponent<Button>();
        }
    }
}