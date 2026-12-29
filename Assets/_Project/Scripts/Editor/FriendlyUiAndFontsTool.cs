using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using JellyBlockBlast.Data;
using JellyBlockBlast.Gameplay;
using JellyBlockBlast.UI;
using UIImage = UnityEngine.UI.Image;

namespace JellyBlockBlast.EditorTools
{
    public static class FriendlyUiAndFontsTool
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";

        private static readonly string[] FontAssetPaths =
        {
            "Assets/_Project/Resources/Fonts/Baloo2-ExtraBold.ttf",
            "Assets/_Project/Resources/Fonts/Baloo2-Bold.ttf",
            "Assets/_Project/Resources/Fonts/Nunito-Bold.ttf",
            "Assets/_Project/Resources/Fonts/Nunito-ExtraBold.ttf"
        };

        [MenuItem("Tools/JellyBlockBlast/Apply Friendly UI & Fonts")]
        public static void ApplyFriendlyUiAndFonts()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
            }

            // 1. Ensure Dynamic Font Importer Settings on Baloo 2 & Nunito
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string path in FontAssetPaths)
            {
                var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
                if (importer != null)
                {
                    bool dirty = false;
                    if (importer.fontTextureCase != FontTextureCase.Dynamic)
                    {
                        importer.fontTextureCase = FontTextureCase.Dynamic;
                        dirty = true;
                    }
                    if (!importer.includeFontData)
                    {
                        importer.includeFontData = true;
                        dirty = true;
                    }
                    if (dirty)
                    {
                        importer.SaveAndReimport();
                    }
                }
            }

            Font displayFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Resources/Fonts/Baloo2-ExtraBold.ttf");
            Font bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Resources/Fonts/Nunito-Bold.ttf");
            if (displayFont == null || bodyFont == null)
            {
                Debug.LogError("[FriendlyUiAndFontsTool] Missing Baloo2-ExtraBold.ttf or Nunito-Bold.ttf under Assets/_Project/Resources/Fonts/!");
                return;
            }

            // 2. Warm up DefaultTheme.asset into cozy berry-twilight tones
            var defaultTheme = AssetDatabase.LoadAssetAtPath<BoardThemeSO>("Assets/_Project/ScriptableObjects/Themes/DefaultTheme.asset");
            if (defaultTheme != null)
            {
                defaultTheme.backgroundBottomColor = new Color(0.14f, 0.10f, 0.28f, 1f);
                defaultTheme.boardFrameColor = new Color(0.28f, 0.21f, 0.48f, 1f);
                defaultTheme.boardInnerColor = new Color(0.16f, 0.12f, 0.31f, 1f);
                defaultTheme.emptyCellColor = new Color(0.24f, 0.19f, 0.42f, 1f);
                defaultTheme.emptyCellBorderColor = new Color(0.38f, 0.31f, 0.62f, 0.90f);
                defaultTheme.hudCardColor = new Color(0.28f, 0.22f, 0.49f, 0.97f);
                defaultTheme.trayPanelColor = new Color(0.23f, 0.18f, 0.41f, 0.95f);
                defaultTheme.holdSlotColor = new Color(0.28f, 0.22f, 0.49f, 0.97f);
                defaultTheme.holdSlotHighlightColor = new Color(0.26f, 0.82f, 1.00f, 1f);
                EditorUtility.SetDirty(defaultTheme);
            }

            var scene = EditorSceneManager.OpenScene(ScenePath);
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();

            // 3. Wire HammerBoardOverlay -> BoosterManager.hammerOverlay with alpha=0.01 & last-sibling priority
            var hammerTarget = UnityEngine.Object.FindAnyObjectByType<HammerBoardTarget>(FindObjectsInactive.Include);
            var boosterMgr = UnityEngine.Object.FindAnyObjectByType<BoosterManager>(FindObjectsInactive.Include);
            if (hammerTarget != null)
            {
                hammerTarget.EnsureSubtleRaycastSurface();
                hammerTarget.transform.SetAsLastSibling();
                hammerTarget.gameObject.SetActive(false);
                EditorUtility.SetDirty(hammerTarget.gameObject);
            }
            if (boosterMgr != null && hammerTarget != null)
            {
                boosterMgr.SetHammerOverlay(hammerTarget);
                EditorUtility.SetDirty(boosterMgr);
            }

            // 4. Apply Warm Berry-Plum Card Surfaces, Soft Borders & Candy-Tactile Buttons across All Screens
            if (canvas != null)
            {
                Transform safe = canvas.transform.Find("SafeAreaRoot");
                if (safe != null)
                {
                    Transform menuCard = safe.Find("MainMenuRoot/MenuCenterCard") ?? safe.Find("MainMenuRoot/MenuCard");
                    StyleWarmCard(menuCard, new Color(0.22f, 0.17f, 0.40f, 0.97f), keepSprite: true);
                    StyleWarmCard(safe.Find("MainMenuRoot/LevelSelectOverlay/LevelSelectCard"), new Color(0.22f, 0.17f, 0.40f, 0.99f), keepSprite: true);
                    StyleWarmCard(safe.Find("ShopOverlay/ShopCard"), new Color(0.22f, 0.17f, 0.40f, 0.99f), keepSprite: true);
                    StyleWarmCard(safe.Find("RoomDecorOverlay/RoomDecorCard"), new Color(0.22f, 0.17f, 0.40f, 0.99f), keepSprite: true);
                    StyleWarmCard(safe.Find("SettingsOverlay/SettingsCard"), new Color(0.22f, 0.17f, 0.40f, 0.99f), keepSprite: true);
                    StyleWarmCard(safe.Find("GameOverPanel/Card") ?? safe.Find("GameOverPanel/GameOverCard"), new Color(0.22f, 0.17f, 0.40f, 0.99f), keepSprite: true);
                    StyleWarmCard(safe.Find("LevelResultPanel/Card") ?? safe.Find("LevelResultPanel/LevelResultCard"), new Color(0.22f, 0.17f, 0.40f, 0.99f), keepSprite: true);

                    // Solid 100% opaque banners (sprite = null so zero bleed-through!)
                    StyleWarmCard(safe.Find("GameplayRoot/BoosterContainer/TargetingBanner"), new Color(0.22f, 0.16f, 0.40f, 1.00f), keepSprite: false);
                    StyleWarmCard(safe.Find("TutorialOverlay/TutorialBanner"), new Color(0.24f, 0.18f, 0.44f, 1.00f), keepSprite: false);

                    // Warm plum HUD & sub-panels
                    Color warmSubCard = new Color(0.29f, 0.23f, 0.50f, 0.96f);
                    TintImage(safe.Find("GameplayRoot/HudContainer/HudTopRow/BestCard"), warmSubCard);
                    TintImage(safe.Find("GameplayRoot/HudContainer/HudTopRow/ScoreCard"), warmSubCard);
                    TintImage(safe.Find("GameplayRoot/HudContainer/HudTopRow/GoldCard"), warmSubCard);
                    TintImage(safe.Find("GameplayRoot/HudContainer/ObjectiveBanner"), new Color(0.27f, 0.21f, 0.47f, 0.96f));
                    TintImage(safe.Find("GameplayRoot/HudContainer/FeverMeterBar"), new Color(0.18f, 0.14f, 0.34f, 0.96f));
                    TintImage(safe.Find("GameplayRoot/HudContainer/ComboBadge"), new Color(0.25f, 0.19f, 0.44f, 0.92f));

                    TintImage(safe.Find("SettingsOverlay/SettingsCard/SfxRow"), warmSubCard);
                    TintImage(safe.Find("SettingsOverlay/SettingsCard/MusicRow"), warmSubCard);
                    TintImage(safe.Find("SettingsOverlay/SettingsCard/ShakeRow"), warmSubCard);
                    TintImage(safe.Find("SettingsOverlay/SettingsCard/AutoHintRow"), warmSubCard);
                    TintImage(safe.Find("SettingsOverlay/SettingsCard/LanguageRow"), warmSubCard);

                    // Joyful Candy-Tactile Buttons
                    Color emerald = new Color(0.18f, 0.78f, 0.45f, 1f);
                    Color sunnyGold = new Color(0.98f, 0.66f, 0.15f, 1f);
                    Color mangoOrange = new Color(0.95f, 0.52f, 0.20f, 1f);
                    Color skyCyan = new Color(0.20f, 0.66f, 0.98f, 1f);
                    Color berryRose = new Color(0.88f, 0.35f, 0.64f, 1f);
                    Color cozyViolet = new Color(0.56f, 0.36f, 0.92f, 1f);
                    Color coralClose = new Color(0.94f, 0.34f, 0.44f, 1f);
                    Color plumNav = new Color(0.36f, 0.28f, 0.60f, 0.98f);

                    // Main Menu Buttons (MenuCenterCard hierarchy + QuestsChestBtn in MetaRow)
                    Transform metaRow = safe.Find("MainMenuRoot/MenuCenterCard/MenuButtons/MetaRow");
                    Transform decorBtnTr = metaRow != null ? metaRow.Find("DecorRoomBtn") : safe.Find("MainMenuRoot/MenuCard/DecorRoomBtn");
                    Transform questsBtnTr = metaRow != null ? metaRow.Find("QuestsChestBtn") : safe.Find("MainMenuRoot/MenuCard/QuestsChestBtn");
                    if (questsBtnTr == null && metaRow != null && decorBtnTr != null)
                    {
                        GameObject cloned = UnityEngine.Object.Instantiate(decorBtnTr.gameObject, metaRow, false);
                        cloned.name = "QuestsChestBtn";
                        cloned.transform.SetSiblingIndex(decorBtnTr.GetSiblingIndex() + 1);
                        Transform oldBadge = cloned.transform.Find("DecorBadge") ?? cloned.transform.Find("Badge");
                        if (oldBadge != null) oldBadge.name = "QuestsBadge";
                        questsBtnTr = cloned.transform;
                    }
                    var mainMenuUi = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>(FindObjectsInactive.Include);
                    if (mainMenuUi != null && questsBtnTr != null)
                    {
                        GameObject qBadge = (questsBtnTr.Find("QuestsBadge") ?? questsBtnTr.Find("DecorBadge") ?? questsBtnTr.Find("Badge"))?.gameObject;
                        mainMenuUi.SetPhase9BReferences(questsBtnTr.GetComponent<Button>(), qBadge);
                        EditorUtility.SetDirty(mainMenuUi);
                    }

                    TintImage(safe.Find("MainMenuRoot/MenuCenterCard/BalanceRow/GoldPill"), warmSubCard);
                    TintImage(safe.Find("MainMenuRoot/MenuCenterCard/BalanceRow/StarsPill"), warmSubCard);

                    StyleCandyButtonWhiteLabel(safe.Find("MainMenuRoot/MenuCenterCard/MenuButtons/LevelRow/LevelModeBtn") ?? safe.Find("MainMenuRoot/MenuCard/LevelModeBtn"), emerald);
                    StyleCandyButtonWhiteLabel(safe.Find("MainMenuRoot/MenuCenterCard/MenuButtons/LevelRow/SelectLevelBtn") ?? safe.Find("MainMenuRoot/MenuCard/SelectLevelBtn"), skyCyan);
                    StyleCandyButtonWhiteLabel(safe.Find("MainMenuRoot/MenuCenterCard/MenuButtons/ModeRow/EndlessModeBtn") ?? safe.Find("MainMenuRoot/MenuCard/EndlessModeBtn"), cozyViolet);
                    StyleCandyButtonWhiteLabel(safe.Find("MainMenuRoot/MenuCenterCard/MenuButtons/ModeRow/GravityModeBtn") ?? safe.Find("MainMenuRoot/MenuCard/GravityModeBtn"), new Color(0.14f, 0.72f, 0.86f, 1f));
                    StyleCandyButtonWhiteLabel(safe.Find("MainMenuRoot/MenuCenterCard/MenuButtons/DailyChallengeBtn") ?? safe.Find("MainMenuRoot/MenuCard/DailyChallengeBtn"), mangoOrange);
                    StyleCandyButtonWhiteLabel(decorBtnTr, berryRose);
                    StyleCandyButtonWhiteLabel(questsBtnTr, new Color(0.46f, 0.68f, 0.20f, 1f));
                    StyleCandyButtonWhiteLabel(safe.Find("MainMenuRoot/MenuCenterCard/MenuButtons/MetaRow/MenuShopBtn") ?? safe.Find("MainMenuRoot/MenuCard/ShopBtn"), sunnyGold);
                    StyleCandyButtonWhiteLabel(safe.Find("MainMenuRoot/MenuCenterCard/BalanceRow/MenuSettingsBtn") ?? safe.Find("MainMenuRoot/MenuCard/SettingsBtn"), plumNav);
                    StyleCandyButton(safe.Find("MainMenuRoot/LevelSelectOverlay/LevelSelectCard/CloseBtn")
                        ?? safe.Find("MainMenuRoot/LevelSelectOverlay/LevelSelectCard/CloseLevelSelectBtn"), coralClose);

                    // HUD Nav & Booster Cancel Buttons
                    StyleCandyButton(safe.Find("GameplayRoot/HudContainer/HudTopRow/HomeBtn"), plumNav);
                    StyleCandyButton(safe.Find("GameplayRoot/HudContainer/HudTopRow/ShopBtn"), sunnyGold);
                    StyleCandyButton(safe.Find("GameplayRoot/HudContainer/HudTopRow/RestartButton")
                        ?? safe.Find("GameplayRoot/HudContainer/HudTopRow/NewGameBtn"), skyCyan);
                    StyleCandyButton(safe.Find("GameplayRoot/HudContainer/HudTopRow/SettingsBtn"), plumNav);
                    StyleCandyButton(safe.Find("GameplayRoot/BoosterContainer/TargetingBanner/CancelTargetButton"), coralClose);

                    // Modal Close & Action Buttons
                    StyleCandyButton(safe.Find("ShopOverlay/ShopCard/ShopCloseBtn"), coralClose);
                    StyleCandyButton(safe.Find("RoomDecorOverlay/RoomDecorCard/CloseDecorBtn"), coralClose);
                    StyleCandyButton(safe.Find("SettingsOverlay/SettingsCard/CloseSettingsBtn"), coralClose);
                    StyleCandyButton(safe.Find("SettingsOverlay/SettingsCard/ReplayTutorialBtn"), skyCyan);

                    // Hold Slot High-Contrast Cream-White Labels
                    StyleHoldLabel(safe.Find("GameplayRoot/HoldContainer/HoldHeader")?.GetComponent<Text>(), displayFont, 0.94f);
                    StyleHoldLabel(safe.Find("GameplayRoot/HoldContainer/HoldHint")?.GetComponent<Text>(), bodyFont, 0.90f);
                }
            }

            // 5. Upgrade ALL Legacy Text components in Gameplay.unity to Baloo2-ExtraBold or Nunito-Bold
            Text[] allTexts = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include);
            int displayCount = 0;
            int bodyCount = 0;

            for (int i = 0; i < allTexts.Length; i++)
            {
                Text txt = allTexts[i];
                if (txt == null) continue;

                bool useBody = ShouldUseBodyFont(txt);
                txt.font = useBody ? bodyFont : displayFont;
                txt.verticalOverflow = VerticalWrapMode.Overflow;

                if (!string.IsNullOrEmpty(txt.text))
                {
                    string sanitized = txt.text
                        .Replace("\u2605", "*")
                        .Replace("\u2606", "-")
                        .Replace("\u2713", "OK")
                        .Replace("\u2665", "HP")
                        .Replace("\U0001F512", "LOCKED");
                    if (sanitized != txt.text)
                    {
                        txt.text = sanitized;
                    }
                }

                if (useBody) bodyCount++;
                else displayCount++;

                // Add subtle crisp outline ONLY on white/light button labels (remove from dark-on-gold cost/buy labels!)
                if (txt.transform.parent != null && txt.transform.parent.GetComponent<Button>() != null)
                {
                    bool isLightLabel = txt.color.r > 0.75f && txt.color.g > 0.75f && txt.color.b > 0.75f
                        && !txt.gameObject.name.ToLowerInvariant().Contains("cost");
                    Outline ol = txt.GetComponent<Outline>();
                    if (isLightLabel)
                    {
                        if (ol == null) ol = txt.gameObject.AddComponent<Outline>();
                        ol.enabled = true;
                        ol.effectColor = new Color(0.10f, 0.05f, 0.20f, 0.62f);
                        ol.effectDistance = new Vector2(1.2f, -1.2f);
                    }
                    else if (ol != null)
                    {
                        UnityEngine.Object.DestroyImmediate(ol);
                    }
                }

                EditorUtility.SetDirty(txt);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log($"[FriendlyUiAndFontsTool] Applied Baloo2-ExtraBold ({displayCount} texts) & Nunito-Bold ({bodyCount} texts), wired HammerBoardOverlay, and updated warm all-ages UI palette in Gameplay.unity.");
        }

        private static bool ShouldUseBodyFont(Text txt)
        {
            string n = txt.gameObject.name.ToLowerInvariant();
            string pn = txt.transform.parent != null ? txt.transform.parent.name.ToLowerInvariant() : string.Empty;

            if (n.Contains("subtitle") || n.Contains("instruction") || n.Contains("targettext") ||
                n.Contains("feedback") || n.Contains("progress") || n.Contains("holdhint") ||
                n.Contains("objective"))
            {
                return true;
            }

            if (n == "caption" && (pn.Contains("row") || pn.Contains("card")))
            {
                return true;
            }

            return false;
        }

        private static void StyleWarmCard(Transform cardTr, Color bgCol, bool keepSprite)
        {
            if (cardTr == null) return;
            UIImage img = cardTr.GetComponent<UIImage>();
            if (img != null)
            {
                if (!keepSprite)
                {
                    img.sprite = null;
                    img.type = UIImage.Type.Simple;
                }
                img.color = bgCol;
                EditorUtility.SetDirty(img);
            }

            Outline ol = cardTr.GetComponent<Outline>();
            if (ol == null) ol = cardTr.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(1.00f, 0.85f, 0.44f, 0.88f);
            ol.effectDistance = new Vector2(2f, -2f);

            Shadow sh = cardTr.GetComponent<Shadow>();
            if (sh == null) sh = cardTr.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.06f, 0.03f, 0.15f, 0.52f);
            sh.effectDistance = new Vector2(0f, -6f);
            EditorUtility.SetDirty(cardTr.gameObject);
        }

        private static void TintImage(Transform tr, Color col)
        {
            if (tr == null) return;
            UIImage img = tr.GetComponent<UIImage>();
            if (img != null)
            {
                img.color = col;
                EditorUtility.SetDirty(img);
            }
        }

        private static void StyleCandyButtonWhiteLabel(Transform btnTr, Color col)
        {
            if (btnTr == null) return;
            StyleCandyButton(btnTr, col);
            Transform lblTr = btnTr.Find("Label") ?? btnTr.Find("Text") ?? btnTr.Find("Title");
            Text lbl = lblTr != null ? lblTr.GetComponent<Text>() : btnTr.GetComponentInChildren<Text>(true);
            if (lbl != null)
            {
                lbl.color = Color.white;
                EditorUtility.SetDirty(lbl);
            }
        }

        private static void StyleCandyButton(Transform btnTr, Color col)
        {
            if (btnTr == null) return;
            UIImage img = btnTr.GetComponent<UIImage>();
            if (img != null)
            {
                img.color = col;
                EditorUtility.SetDirty(img);
            }
            Shadow sh = btnTr.GetComponent<Shadow>();
            if (sh == null) sh = btnTr.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.08f, 0.04f, 0.18f, 0.48f);
            sh.effectDistance = new Vector2(0f, -3.5f);
            EditorUtility.SetDirty(btnTr.gameObject);
        }

        private static void StyleHoldLabel(Text txt, Font font, float alpha)
        {
            if (txt == null) return;
            txt.font = font;
            txt.color = new Color(1.00f, 0.97f, 0.92f, alpha);
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            Outline ol = txt.GetComponent<Outline>();
            if (ol == null) ol = txt.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.09f, 0.05f, 0.16f, 0.78f);
            ol.effectDistance = new Vector2(1.4f, -1.4f);
            EditorUtility.SetDirty(txt);
        }
    }
}