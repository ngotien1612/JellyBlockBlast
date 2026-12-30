using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.UI
{
    public class RoomDecorUI : MonoBehaviour
    {
        [Serializable]
        public struct NamedSprite
        {
            public string Key;
            public Sprite Sprite;
        }

        [Header("Root & Responsive Containers")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private RectTransform roomStageRect;
        [SerializeField] private RectTransform itemsGridRect;
        [SerializeField] private GridLayoutGroup itemsGridLayout;
        [SerializeField] private Text starsBalanceText;
        [SerializeField] private Text roomProgressText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button closeButton;

        [Header("Room Tabs / 4-Room Switcher")]
        [SerializeField] private Button room1TabBtn;
        [SerializeField] private Image room1TabBg;
        [SerializeField] private Button room2TabBtn;
        [SerializeField] private Image room2TabBg;
        [SerializeField] private Button prevRoomBtn;
        [SerializeField] private Button nextRoomBtn;
        [SerializeField] private Text roomIndicatorText;

        [Header("Layered Room Stage")]
        [SerializeField] private Image roomBaseImage;
        [SerializeField] private Image[] roomLayerImages = new Image[6];
        [SerializeField] private RectTransform sparkleLayer;

        [Header("6 Decor Item Cards")]
        [SerializeField] private Button[] itemButtons = new Button[6];
        [SerializeField] private Image[] itemButtonBgs = new Image[6];
        [SerializeField] private Text[] itemTitleTexts = new Text[6];
        [SerializeField] private Text[] itemCostTexts = new Text[6];

        [Header("Packed Room Sprites")]
        [SerializeField] private NamedSprite[] spriteLibrary;
        [SerializeField] private Sprite sparkleSprite;

        private readonly Dictionary<string, Sprite> _spriteMap = new Dictionary<string, Sprite>(16);
        private readonly List<BurstParticleView> _activeSparkles = new List<BurstParticleView>(32);
        private ObjectPool<BurstParticleView> _sparklePool;

        private SaveManager _save;
        private AudioManager _audio;
        private Action<string, int, string> _onRoomCompletedCallback;
        private Action _onCloseCallback;

        private int _activeRoomIndex;
        private int _poppingLayerIndex = -1;
        private float _popElapsed;
        private float _feedbackTimer;
        private bool _isInitialized;
        private bool _subscribedLoc;
        private Text _headerTitleLabel;
        private Text _closeBtnLabel;
        private Text _prevRoomLabel;
        private Text _nextRoomLabel;

        public bool IsVisible => rootPanel != null && rootPanel.activeSelf;
        public int ActiveRoomIndex => _activeRoomIndex;
        public int TotalRooms => RoomCatalog.Rooms.Length;

        public void SetSpriteLibrary(NamedSprite[] sprites)
        {
            spriteLibrary = sprites;
        }

        public void SetRoomNavReferences(Button prevBtn, Button nextBtn, Text indicatorTxt)
        {
            prevRoomBtn = prevBtn;
            nextRoomBtn = nextBtn;
            roomIndicatorText = indicatorTxt;
        }

        public void SetReferences(
            GameObject root,
            RectTransform card,
            RectTransform stageRect,
            RectTransform gridRect,
            GridLayoutGroup gridLayout,
            Text starsTxt,
            Text progressTxt,
            Text fbTxt,
            Button closeBtn,
            Button r1Btn,
            Image r1Bg,
            Button r2Btn,
            Image r2Bg,
            Image baseImg,
            Image[] layerImgs,
            RectTransform fxLayer,
            Button[] btns,
            Image[] btnBgs,
            Text[] titles,
            Text[] costs,
            NamedSprite[] sprites,
            Sprite particleSprite)
        {
            rootPanel = root;
            cardRect = card;
            roomStageRect = stageRect;
            itemsGridRect = gridRect;
            itemsGridLayout = gridLayout;
            starsBalanceText = starsTxt;
            roomProgressText = progressTxt;
            feedbackText = fbTxt;
            closeButton = closeBtn;
            room1TabBtn = r1Btn;
            room1TabBg = r1Bg;
            room2TabBtn = r2Btn;
            room2TabBg = r2Bg;
            roomBaseImage = baseImg;
            roomLayerImages = layerImgs;
            sparkleLayer = fxLayer;
            itemButtons = btns;
            itemButtonBgs = btnBgs;
            itemTitleTexts = titles;
            itemCostTexts = costs;
            spriteLibrary = sprites;
            sparkleSprite = particleSprite;
        }

        public void Initialize(
            SaveManager save,
            AudioManager audio,
            Action<string, int, string> onRoomCompleted,
            Action onClose)
        {
            _save = save;
            _audio = audio;
            _onRoomCompletedCallback = onRoomCompleted;
            _onCloseCallback = onClose;

            _spriteMap.Clear();
            if (spriteLibrary != null)
            {
                for (int i = 0; i < spriteLibrary.Length; i++)
                {
                    if (!string.IsNullOrEmpty(spriteLibrary[i].Key) && spriteLibrary[i].Sprite != null)
                    {
                        _spriteMap[spriteLibrary[i].Key] = spriteLibrary[i].Sprite;
                    }
                }
            }

            if (!_isInitialized && sparkleLayer != null)
            {
                _sparklePool = new ObjectPool<BurstParticleView>(
                    () => BurstParticleView.CreateInstance(sparkleLayer),
                    sparkleLayer,
                    initialCapacity: 32);
                _isInitialized = true;
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() =>
                {
                    _audio?.PlayBoosterClick();
                    Hide();
                    _onCloseCallback?.Invoke();
                });
            }

            EnsureFourRoomNavBar();

            if (room1TabBtn != null)
            {
                room1TabBtn.onClick.RemoveAllListeners();
                room1TabBtn.onClick.AddListener(() => { _audio?.PlayBoosterClick(); SelectRoom(0); });
            }
            if (room2TabBtn != null)
            {
                room2TabBtn.onClick.RemoveAllListeners();
                room2TabBtn.onClick.AddListener(() => { _audio?.PlayBoosterClick(); SelectRoom(1); });
            }
            if (prevRoomBtn != null)
            {
                prevRoomBtn.onClick.RemoveAllListeners();
                prevRoomBtn.onClick.AddListener(() => { _audio?.PlayBoosterClick(); PrevRoom(); });
            }
            if (nextRoomBtn != null)
            {
                nextRoomBtn.onClick.RemoveAllListeners();
                nextRoomBtn.onClick.AddListener(() => { _audio?.PlayBoosterClick(); NextRoom(); });
            }

            if (itemButtons != null)
            {
                for (int i = 0; i < itemButtons.Length; i++)
                {
                    int idx = i;
                    if (itemButtons[i] != null)
                    {
                        itemButtons[i].onClick.RemoveAllListeners();
                        itemButtons[i].onClick.AddListener(() => TryUnlockItemAtIndex(idx));
                    }
                }
            }

            ResolveStaticLabels();
            if (!_subscribedLoc)
            {
                Loc.OnLanguageChanged += HandleLanguageChanged;
                _subscribedLoc = true;
            }
            RefreshStaticLabels();

            Hide();
        }

        private void OnDestroy()
        {
            if (_subscribedLoc)
            {
                Loc.OnLanguageChanged -= HandleLanguageChanged;
                _subscribedLoc = false;
            }
        }

        private void HandleLanguageChanged()
        {
            RefreshStaticLabels();
            Refresh();
        }

        private void ResolveStaticLabels()
        {
            if (cardRect != null && _headerTitleLabel == null)
            {
                _headerTitleLabel = cardRect.Find("Title")?.GetComponent<Text>();
            }
            if (closeButton != null && _closeBtnLabel == null)
            {
                _closeBtnLabel = (closeButton.transform.Find("Label") ?? closeButton.transform.Find("Text"))?.GetComponent<Text>()
                    ?? closeButton.GetComponentInChildren<Text>(true);
            }
            if (prevRoomBtn != null && _prevRoomLabel == null)
            {
                _prevRoomLabel = (prevRoomBtn.transform.Find("Label") ?? prevRoomBtn.transform.Find("Text"))?.GetComponent<Text>()
                    ?? prevRoomBtn.GetComponentInChildren<Text>(true);
            }
            if (nextRoomBtn != null && _nextRoomLabel == null)
            {
                _nextRoomLabel = (nextRoomBtn.transform.Find("Label") ?? nextRoomBtn.transform.Find("Text"))?.GetComponent<Text>()
                    ?? nextRoomBtn.GetComponentInChildren<Text>(true);
            }
        }

        private void RefreshStaticLabels()
        {
            ResolveStaticLabels();
            if (_headerTitleLabel != null) _headerTitleLabel.text = Loc.Get("room.title");
            if (_closeBtnLabel != null) _closeBtnLabel.text = Loc.Get("room.close");
            if (_prevRoomLabel != null) _prevRoomLabel.text = Loc.Get("room.prev");
            if (_nextRoomLabel != null) _nextRoomLabel.text = Loc.Get("room.next");
        }

        private void EnsureFourRoomNavBar()
        {
            if (cardRect == null) return;

            // Hide legacy 2-room tabs when 4-room nav bar is active
            if (room1TabBtn != null) room1TabBtn.gameObject.SetActive(false);
            if (room2TabBtn != null) room2TabBtn.gameObject.SetActive(false);

            Transform navBar = cardRect.Find("RoomNavBar");
            if (navBar != null)
            {
                if (prevRoomBtn == null) prevRoomBtn = navBar.Find("PrevRoomBtn")?.GetComponent<Button>();
                if (nextRoomBtn == null) nextRoomBtn = navBar.Find("NextRoomBtn")?.GetComponent<Button>();
                if (roomIndicatorText == null) roomIndicatorText = navBar.Find("RoomIndicatorText")?.GetComponent<Text>();
                return;
            }

            Font font = UIFontProvider.DisplayFont;
            var barGo = new GameObject("RoomNavBar", typeof(RectTransform));
            barGo.transform.SetParent(cardRect, false);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.04f, 0.805f);
            barRt.anchorMax = new Vector2(0.96f, 0.868f);
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;

            prevRoomBtn = CreateNavBtn(barRt, "PrevRoomBtn", "< PREV", font, new Vector2(0.00f, 0.05f), new Vector2(0.22f, 0.95f));
            nextRoomBtn = CreateNavBtn(barRt, "NextRoomBtn", "NEXT >", font, new Vector2(0.78f, 0.05f), new Vector2(1.00f, 0.95f));

            var indGo = new GameObject("RoomIndicatorText", typeof(RectTransform), typeof(Text));
            indGo.transform.SetParent(barRt, false);
            var indRt = indGo.GetComponent<RectTransform>();
            indRt.anchorMin = new Vector2(0.23f, 0.00f);
            indRt.anchorMax = new Vector2(0.77f, 1.00f);
            indRt.offsetMin = Vector2.zero;
            indRt.offsetMax = Vector2.zero;
            roomIndicatorText = indGo.GetComponent<Text>();
            roomIndicatorText.font = font;
            roomIndicatorText.fontStyle = FontStyle.Bold;
            roomIndicatorText.fontSize = 18;
            roomIndicatorText.resizeTextForBestFit = true;
            roomIndicatorText.resizeTextMinSize = 11;
            roomIndicatorText.resizeTextMaxSize = 19;
            roomIndicatorText.alignment = TextAnchor.MiddleCenter;
            roomIndicatorText.color = Color.white;
            roomIndicatorText.raycastTarget = false;
        }

        private static Button CreateNavBtn(Transform parent, string name, string label, Font font, Vector2 minA, Vector2 maxA)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = new Color(0.22f, 0.42f, 0.78f, 0.96f);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(rt, false);
            var lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0.06f, 0.06f);
            lblRt.anchorMax = new Vector2(0.94f, 0.94f);
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;
            var txt = lblGo.GetComponent<Text>();
            txt.font = font;
            txt.fontStyle = FontStyle.Bold;
            txt.fontSize = 16;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 10;
            txt.resizeTextMaxSize = 17;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.text = label;
            txt.raycastTarget = false;
            return go.GetComponent<Button>();
        }

        public void PrevRoom()
        {
            int total = RoomCatalog.Rooms.Length;
            SelectRoom((_activeRoomIndex - 1 + total) % total);
        }

        public void NextRoom()
        {
            int total = RoomCatalog.Rooms.Length;
            SelectRoom((_activeRoomIndex + 1) % total);
        }

        public void Show(int roomIndex = 0)
        {
            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
            }
            SetFeedback(string.Empty);
            SelectRoom(roomIndex);
        }

        public void Hide()
        {
            ClearSparkles();
            if (rootPanel != null)
            {
                rootPanel.SetActive(false);
            }
        }

        public void SelectRoom(int roomIndex)
        {
            RoomDefinition[] rooms = RoomCatalog.Rooms;
            _activeRoomIndex = Mathf.Clamp(roomIndex, 0, rooms.Length - 1);
            _poppingLayerIndex = -1;
            Refresh();
        }

        public bool TryUnlockItemAtIndex(int idx)
        {
            if (_save == null) return false;

            RoomDefinition room = RoomCatalog.Rooms[_activeRoomIndex];
            if (idx < 0 || idx >= room.Items.Length) return false;

            RoomDecorItemDef item = room.Items[idx];
            if (_save.IsRoomItemUnlocked(item.ItemId))
            {
                return false;
            }

            if (!_save.TryUnlockRoomItem(item.ItemId, item.StarCost))
            {
                SetFeedback(Loc.Format("room.need_stars_fmt", item.StarCost));
                return false;
            }

            _audio?.PlayPurchaseOrDecorPop();

            // Trigger bouncy pop-in animation + sparkle burst on the revealed decor item
            _poppingLayerIndex = idx;
            _popElapsed = 0f;
            Refresh();

            if (idx < roomLayerImages.Length && roomLayerImages[idx] != null)
            {
                roomLayerImages[idx].rectTransform.localScale = Vector3.one * 0.12f;
                SpawnSparklesAtLayer(roomLayerImages[idx].rectTransform, 18);
            }

            // Check if all 6 items in this room are now unlocked!
            bool allUnlocked = true;
            for (int i = 0; i < room.Items.Length; i++)
            {
                if (!_save.IsRoomItemUnlocked(room.Items[i].ItemId))
                {
                    allUnlocked = false;
                    break;
                }
            }

            if (allUnlocked && _save.TryCompleteRoom(room.RoomId, room.CompletionGoldReward, room.BonusThemeId))
            {
                _audio?.PlayLevelWin();
                if (roomStageRect != null)
                {
                    SpawnSparklesAtLayer(roomStageRect, 28);
                }
                string bonusName = Loc.Get($"room.theme.{room.BonusThemeId}");
                SetFeedback(Loc.Format("room.complete_msg_fmt", room.CompletionGoldReward, bonusName.ToUpperInvariant()));
                _onRoomCompletedCallback?.Invoke(room.RoomId, room.CompletionGoldReward, room.BonusThemeId);
                Refresh();
            }
            else
            {
                string itemName = Loc.GetOrFallback($"room.item.{item.ItemId}", item.DisplayName);
                SetFeedback(Loc.Format("room.placed_msg_fmt", itemName.ToUpperInvariant()));
            }

            return true;
        }

        public void Refresh()
        {
            if (_save == null) return;

            RoomDefinition[] rooms = RoomCatalog.Rooms;
            RoomDefinition room = rooms[_activeRoomIndex];
            int availStars = _save.AvailableStars;

            if (starsBalanceText != null)
            {
                starsBalanceText.text = Loc.Format("room.stars_fmt", availStars);
            }

            string localizedRoomName = Loc.Get($"room.name.{room.RoomId}");
            string localizedThemeName = Loc.Get($"room.theme.{room.BonusThemeId}");

            if (roomIndicatorText != null)
            {
                roomIndicatorText.text = Loc.Format("room.page_fmt", _activeRoomIndex + 1, rooms.Length, localizedRoomName);
            }
            if (prevRoomBtn != null) prevRoomBtn.interactable = rooms.Length > 1;
            if (nextRoomBtn != null) nextRoomBtn.interactable = rooms.Length > 1;

            Color activeTab = new Color(0.24f, 0.72f, 0.98f, 1f);
            Color inactiveTab = new Color(0.18f, 0.21f, 0.38f, 0.95f);
            if (room1TabBg != null) room1TabBg.color = _activeRoomIndex == 0 ? activeTab : inactiveTab;
            if (room2TabBg != null) room2TabBg.color = _activeRoomIndex == 1 ? activeTab : inactiveTab;

            // Update Room Base sprite
            if (roomBaseImage != null && _spriteMap.TryGetValue(room.BaseSpriteName, out Sprite baseSp))
            {
                roomBaseImage.sprite = baseSp;
                roomBaseImage.color = Color.white;
            }

            int unlockedCount = 0;
            for (int i = 0; i < room.Items.Length && i < 6; i++)
            {
                RoomDecorItemDef item = room.Items[i];
                bool unlocked = _save.IsRoomItemUnlocked(item.ItemId);
                if (unlocked) unlockedCount++;

                // Update layered visual in Room Stage
                if (i < roomLayerImages.Length && roomLayerImages[i] != null)
                {
                    Image layerImg = roomLayerImages[i];
                    RectTransform lrt = layerImg.rectTransform;
                    lrt.anchorMin = item.AnchorMin;
                    lrt.anchorMax = item.AnchorMax;
                    lrt.offsetMin = Vector2.zero;
                    lrt.offsetMax = Vector2.zero;

                    if (_spriteMap.TryGetValue(item.SpriteResourceName, out Sprite itemSp))
                    {
                        layerImg.sprite = itemSp;
                    }

                    layerImg.gameObject.SetActive(unlocked);
                    if (unlocked && i != _poppingLayerIndex)
                    {
                        lrt.localScale = Vector3.one;
                    }
                }

                // Update Decor Item Card button
                bool canAfford = availStars >= item.StarCost;
                if (i < itemButtons.Length && itemButtons[i] != null)
                {
                    itemButtons[i].interactable = !unlocked;
                }
                if (i < itemTitleTexts.Length && itemTitleTexts[i] != null)
                {
                    itemTitleTexts[i].text = Loc.GetOrFallback($"room.item.{item.ItemId}", item.DisplayName);
                }
                if (i < itemButtonBgs.Length && itemButtonBgs[i] != null && i < itemCostTexts.Length && itemCostTexts[i] != null)
                {
                    if (unlocked)
                    {
                        itemButtonBgs[i].color = new Color(0.18f, 0.62f, 0.40f, 0.94f);
                        itemCostTexts[i].text = Loc.Get("room.placed");
                        itemCostTexts[i].color = new Color(0.86f, 1.0f, 0.92f, 1f);
                    }
                    else if (canAfford)
                    {
                        itemButtonBgs[i].color = new Color(0.98f, 0.74f, 0.16f, 1f);
                        itemCostTexts[i].text = Loc.Format("room.unlock_fmt", item.StarCost);
                        itemCostTexts[i].color = new Color(0.16f, 0.10f, 0.02f, 1f);
                    }
                    else
                    {
                        itemButtonBgs[i].color = new Color(0.20f, 0.23f, 0.40f, 0.88f);
                        itemCostTexts[i].text = Loc.Format("room.cost_fmt", item.StarCost);
                        itemCostTexts[i].color = new Color(0.70f, 0.76f, 0.92f, 0.85f);
                    }
                }
            }

            if (roomProgressText != null)
            {
                bool completed = _save.IsRoomCompleted(room.RoomId);
                roomProgressText.text = completed
                    ? Loc.Format("room.progress_done_fmt", localizedRoomName.ToUpperInvariant(), room.CompletionGoldReward, localizedThemeName.ToUpperInvariant())
                    : Loc.Format("room.progress_fmt", unlockedCount, room.CompletionGoldReward, localizedThemeName.ToUpperInvariant());
            }
        }

        private static float SafeClamp(float avail, float preferredMin, float max)
        {
            float safeAvail = Mathf.Max(120f, avail);
            return Mathf.Clamp(safeAvail, Mathf.Min(preferredMin, safeAvail), max);
        }

        public void ApplyResponsiveLayout(bool isLandscape, Vector2 safeRootSize)
        {
            if (cardRect == null || roomStageRect == null || itemsGridRect == null)
            {
                return;
            }

            float sw = safeRootSize.x;
            float sh = safeRootSize.y;

            if (!isLandscape)
            {
                float cw = SafeClamp(sw - 34f, 520f, 750f);
                float ch = SafeClamp(sh - 48f, 740f, 1080f);
                cardRect.sizeDelta = new Vector2(cw, ch);

                // Vertical stack: Room Stage (top half) -> 2x3 Items Grid (bottom half)
                roomStageRect.anchorMin = new Vector2(0.04f, 0.44f);
                roomStageRect.anchorMax = new Vector2(0.96f, 0.79f);
                roomStageRect.offsetMin = Vector2.zero;
                roomStageRect.offsetMax = Vector2.zero;

                itemsGridRect.anchorMin = new Vector2(0.04f, 0.12f);
                itemsGridRect.anchorMax = new Vector2(0.96f, 0.42f);
                itemsGridRect.offsetMin = Vector2.zero;
                itemsGridRect.offsetMax = Vector2.zero;

                UpdateGridCellSizes(cw * 0.92f, ch * 0.30f, columns: 2, rows: 3);
            }
            else
            {
                float cw = SafeClamp(sw - 48f, 920f, 1280f);
                float ch = SafeClamp(sh - 40f, 620f, 740f);
                cardRect.sizeDelta = new Vector2(cw, ch);

                // Side-by-side: Room Stage (Left 52%) + 2x3 Items Grid (Right 42%)
                roomStageRect.anchorMin = new Vector2(0.03f, 0.14f);
                roomStageRect.anchorMax = new Vector2(0.54f, 0.76f);
                roomStageRect.offsetMin = Vector2.zero;
                roomStageRect.offsetMax = Vector2.zero;

                itemsGridRect.anchorMin = new Vector2(0.56f, 0.14f);
                itemsGridRect.anchorMax = new Vector2(0.97f, 0.76f);
                itemsGridRect.offsetMin = Vector2.zero;
                itemsGridRect.offsetMax = Vector2.zero;

                UpdateGridCellSizes(cw * 0.41f, ch * 0.62f, columns: 2, rows: 3);
            }
        }

        private void UpdateGridCellSizes(float gridW, float gridH, int columns, int rows)
        {
            if (itemsGridLayout == null) return;
            float spacingX = 10f;
            float spacingY = 10f;
            itemsGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            itemsGridLayout.constraintCount = columns;
            itemsGridLayout.spacing = new Vector2(spacingX, spacingY);

            float cellW = Mathf.Max(80f, (gridW - spacingX * (columns - 1)) / columns);
            float cellH = Mathf.Max(54f, (gridH - spacingY * (rows - 1)) / rows);
            itemsGridLayout.cellSize = new Vector2(cellW, cellH);
        }

        private void SpawnSparklesAtLayer(RectTransform targetRect, int count)
        {
            if (!_isInitialized || sparkleLayer == null || targetRect == null) return;

            Vector2 localCenter = sparkleLayer.InverseTransformPoint(targetRect.position);
            for (int i = 0; i < count; i++)
            {
                BurstParticleView p = _sparklePool.Get(sparkleLayer);
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float speed = UnityEngine.Random.Range(90f, 300f);
                Vector2 vel = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 70f);
                float size = UnityEngine.Random.Range(12f, 24f);
                float life = UnityEngine.Random.Range(0.35f, 0.65f);
                Color col = i % 2 == 0 ? new Color(1.0f, 0.88f, 0.30f, 1f) : new Color(0.55f, 0.96f, 1.0f, 1f);
                p.Launch(sparkleSprite, col, localCenter, vel, size, life);
                _activeSparkles.Add(p);
            }
        }

        private void ClearSparkles()
        {
            for (int i = _activeSparkles.Count - 1; i >= 0; i--)
            {
                _sparklePool?.Release(_activeSparkles[i]);
            }
            _activeSparkles.Clear();
        }

        private void SetFeedback(string message)
        {
            if (feedbackText == null) return;
            feedbackText.text = message;
            feedbackText.gameObject.SetActive(!string.IsNullOrEmpty(message));
            _feedbackTimer = string.IsNullOrEmpty(message) ? 0f : 2.5f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_poppingLayerIndex >= 0 && _poppingLayerIndex < roomLayerImages.Length && roomLayerImages[_poppingLayerIndex] != null)
            {
                _popElapsed += dt;
                float t = Mathf.Clamp01(_popElapsed / 0.32f);
                float overshoot = 1f - Mathf.Exp(-6f * t) * Mathf.Cos(t * Mathf.PI * 2.2f);
                float s = Mathf.Max(0.1f, overshoot);
                roomLayerImages[_poppingLayerIndex].rectTransform.localScale = new Vector3(s, s, 1f);

                if (t >= 1f)
                {
                    roomLayerImages[_poppingLayerIndex].rectTransform.localScale = Vector3.one;
                    _poppingLayerIndex = -1;
                }
            }

            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= dt;
                if (_feedbackTimer <= 0f && feedbackText != null)
                {
                    feedbackText.gameObject.SetActive(false);
                }
            }

            for (int i = _activeSparkles.Count - 1; i >= 0; i--)
            {
                if (_activeSparkles[i].Tick(dt))
                {
                    _sparklePool.Release(_activeSparkles[i]);
                    _activeSparkles.RemoveAt(i);
                }
            }
        }
    }
}
