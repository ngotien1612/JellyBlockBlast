using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;
using JellyBlockBlast.Gameplay;
using JellyBlockBlast.UI;

namespace JellyBlockBlast.EditorTools
{
    public static class Phase4ASetupAndVerify
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";

        [MenuItem("JellyBlockBlast/Wire Phase 4A Fever UI")]
        public static void WireFeverUiInScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var theme = AssetDatabase.LoadAssetAtPath<BoardThemeSO>("Assets/_Project/ScriptableObjects/Themes/DefaultTheme.asset");
            Sprite panelSprite = theme != null ? theme.roundedPanelSprite : null;

            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            var hudUI = UnityEngine.Object.FindAnyObjectByType<HudUI>();
            var gameplayRoot = canvas.transform.Find("SafeAreaRoot/GameplayRoot");
            var hudContainer = gameplayRoot.Find("HudContainer") as RectTransform;
            var boardContainer = gameplayRoot.Find("BoardContainer") as RectTransform;

            var hudTopRow = hudContainer.Find("HudTopRow") as RectTransform;
            if (hudTopRow != null)
            {
                hudTopRow.anchorMin = new Vector2(0f, 0.50f);
                hudTopRow.anchorMax = new Vector2(1f, 1.00f);
                hudTopRow.offsetMin = Vector2.zero;
                hudTopRow.offsetMax = Vector2.zero;
            }

            var objBanner = hudContainer.Find("ObjectiveBanner") as RectTransform;
            if (objBanner != null)
            {
                objBanner.anchorMin = new Vector2(0.01f, 0.00f);
                objBanner.anchorMax = new Vector2(0.99f, 0.21f);
                objBanner.offsetMin = Vector2.zero;
                objBanner.offsetMax = Vector2.zero;
            }

            var comboBadge = hudContainer.Find("ComboBadge") as RectTransform;
            if (comboBadge != null)
            {
                comboBadge.anchorMin = new Vector2(0.64f, 0.25f);
                comboBadge.anchorMax = new Vector2(0.99f, 0.46f);
                comboBadge.offsetMin = Vector2.zero;
                comboBadge.offsetMax = Vector2.zero;
            }

            DestroyChild(hudContainer, "FeverMeterBar");
            DestroyChild(boardContainer, "FeverBoardGlow");

            // Fever Meter Bar (Middle Band Left: X 0.01..0.62, Y 0.25..0.46)
            var feverTrackGo = new GameObject("FeverMeterBar", typeof(RectTransform), typeof(Image));
            feverTrackGo.transform.SetParent(hudContainer, false);
            var feverTrackRt = feverTrackGo.GetComponent<RectTransform>();
            feverTrackRt.anchorMin = new Vector2(0.01f, 0.25f);
            feverTrackRt.anchorMax = new Vector2(0.62f, 0.46f);
            feverTrackRt.offsetMin = Vector2.zero;
            feverTrackRt.offsetMax = Vector2.zero;
            var trackBg = feverTrackGo.GetComponent<Image>();
            trackBg.sprite = panelSprite;
            trackBg.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            trackBg.color = new Color(0.10f, 0.13f, 0.28f, 0.94f);
            trackBg.raycastTarget = false;

            var fillContainerGo = new GameObject("FillArea", typeof(RectTransform));
            fillContainerGo.transform.SetParent(feverTrackRt, false);
            var fillContainerRt = fillContainerGo.GetComponent<RectTransform>();
            fillContainerRt.anchorMin = Vector2.zero;
            fillContainerRt.anchorMax = Vector2.one;
            fillContainerRt.offsetMin = new Vector2(3f, 3f);
            fillContainerRt.offsetMax = new Vector2(-3f, -3f);

            var fillGo = new GameObject("FeverFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillContainerRt, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.sprite = panelSprite;
            fillImg.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            fillImg.color = new Color(0.22f, 0.80f, 0.98f, 1f);
            fillImg.raycastTarget = false;

            var feverTxtGo = new GameObject("FeverLabel", typeof(RectTransform), typeof(Text), typeof(Outline));
            feverTxtGo.transform.SetParent(feverTrackRt, false);
            var feverTxtRt = feverTxtGo.GetComponent<RectTransform>();
            feverTxtRt.anchorMin = Vector2.zero;
            feverTxtRt.anchorMax = Vector2.one;
            feverTxtRt.offsetMin = Vector2.zero;
            feverTxtRt.offsetMax = Vector2.zero;
            var feverTxt = feverTxtGo.GetComponent<Text>();
            feverTxt.font = font;
            feverTxt.fontStyle = FontStyle.Bold;
            feverTxt.fontSize = 18;
            feverTxt.resizeTextForBestFit = true;
            feverTxt.resizeTextMinSize = 12;
            feverTxt.resizeTextMaxSize = 19;
            feverTxt.alignment = TextAnchor.MiddleCenter;
            feverTxt.color = new Color(0.92f, 0.96f, 1f, 0.95f);
            feverTxt.text = "FEVER";
            feverTxt.raycastTarget = false;
            var outline = feverTxtGo.GetComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.06f, 0.14f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            // Glowing Fever Board Border directly behind BoardFrame
            var glowGo = new GameObject("FeverBoardGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(boardContainer, false);
            glowGo.transform.SetAsFirstSibling();
            var glowRt = glowGo.GetComponent<RectTransform>();
            glowRt.anchorMin = Vector2.zero;
            glowRt.anchorMax = Vector2.one;
            glowRt.offsetMin = new Vector2(-7f, -7f);
            glowRt.offsetMax = new Vector2(7f, 7f);
            var glowImg = glowGo.GetComponent<Image>();
            glowImg.sprite = panelSprite;
            glowImg.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            glowImg.color = new Color(1.0f, 0.34f, 0.76f, 0.85f);
            glowImg.raycastTarget = false;
            glowGo.SetActive(false);

            hudUI.SetFeverReferences(fillRt, fillImg, feverTxt, glowImg);
            EditorUtility.SetDirty(hudUI);

            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Phase4A] Wired Fever Meter Bar & Glowing Fever Board Border into Gameplay.unity.");
        }

        public static void RunBatchSetupAndVerify()
        {
            try
            {
                WireFeverUiInScene();
                RunVerificationSuite();
                Debug.Log("[Phase4A] ALL VERIFICATIONS PASSED WITH ZERO ERRORS.");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Phase4A] VERIFICATION FAILED: {ex}");
                EditorApplication.Exit(1);
            }
        }

        public static void RunVerificationSuite()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var save = UnityEngine.Object.FindAnyObjectByType<SaveManager>();
            var grid = UnityEngine.Object.FindAnyObjectByType<GridManager>();
            var spawner = UnityEngine.Object.FindAnyObjectByType<BlockSpawner>();
            var hold = UnityEngine.Object.FindAnyObjectByType<HoldSlotManager>();
            var combo = UnityEngine.Object.FindAnyObjectByType<ComboSystem>();
            var resolver = UnityEngine.Object.FindAnyObjectByType<SpecialBlockResolver>();
            var levelCtrl = UnityEngine.Object.FindAnyObjectByType<LevelController>();
            var boosters = UnityEngine.Object.FindAnyObjectByType<BoosterManager>();
            var audio = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
            var hud = UnityEngine.Object.FindAnyObjectByType<HudUI>();
            var layout = UnityEngine.Object.FindAnyObjectByType<ResponsiveLayoutController>();
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            var cam = Camera.main;

            var skin = AssetDatabase.LoadAssetAtPath<BlockSkinSO>("Assets/_Project/ScriptableObjects/Skins/DefaultJellySkin.asset");
            var theme = AssetDatabase.LoadAssetAtPath<BoardThemeSO>("Assets/_Project/ScriptableObjects/Themes/DefaultTheme.asset");

            save.Initialize();
            string origSaveJson = JsonUtility.ToJson(save.Data, true);

            try
            {
                // Initialize systems
                levelCtrl.Initialize();
                audio.Initialize(true, true);
                layout.Initialize();
                grid.Initialize(skin, theme);
                spawner.Initialize(skin, grid);
                hold.Initialize(skin, theme, grid);
                boosters.Initialize(save, spawner, hold, grid, cam);
                hud.Initialize(theme, grid.BoardFrameRect, null);

                // 1. Symmetric Rotate Protection + Cost-Before-Mutation Check
                var shapes = BlockShapeLibrary.AllShapes;
                BlockShapeData shape2x2 = Array.Find(shapes, s => s.Id == "2x2");
                BlockShapeData shape1x3 = Array.Find(shapes, s => s.Id == "1x3");
                Assert(shape2x2.IsRotationallySymmetric(), "2x2 must be rotationally symmetric");
                Assert(BlockShapeLibrary.SingleDotShape.IsRotationallySymmetric(), "1x1 must be rotationally symmetric");
                Assert(!shape1x3.IsRotationallySymmetric(), "1x3 must NOT be rotationally symmetric");

                string lastFeedback = "";
                boosters.OnBoosterFeedback += msg => lastFeedback = msg;
                spawner.SetPiece(0, new BlockPieceInstance(shape2x2, 0));
                spawner.SetPiece(1, new BlockPieceInstance(shape1x3, 1));

                boosters.OnRotateButtonClicked();
                int freeBefore = boosters.FreeRotatesLeft;
                boosters.HandleSlotTapForRotate(DragSourceType.TraySlot, 0);
                Assert(boosters.FreeRotatesLeft == freeBefore, "Symmetric piece must NOT consume Rotate charge!");
                Assert(lastFeedback == "ALREADY SYMMETRIC!", $"Expected ALREADY SYMMETRIC!, got '{lastFeedback}'");

                boosters.HandleSlotTapForRotate(DragSourceType.TraySlot, 1);
                Assert(boosters.FreeRotatesLeft == freeBefore - 1, "Asymmetric 1x3 rotation should consume 1 free charge");
                Assert(spawner.GetPiece(1).Shape.Width == 1 && spawner.GetPiece(1).Shape.Height == 3, "1x3 should rotate to 3x1");
                Debug.Log("[Phase4A Check 1/6] Symmetric Rotate protection & cost-before-mutation PASSED.");

                // 2. 4-Channel SFX Pool + Fever BGM Pitch
                Assert(audio.IsInitialized && audio.SfxChannelCount == 4, $"Expected 4 SFX channels, got {audio.SfxChannelCount}");
                audio.PlayLineClear(2);
                audio.PlayIceCrack(true);
                audio.PlayBombBoom();
                audio.PlayJellyBurst();
                audio.SetBgmPitch(1.08f);
                Assert(Mathf.Approximately(audio.CurrentBgmPitch, 1.08f), "Fever BGM pitch should be 1.08x");
                audio.SetBgmPitch(1.0f);
                Debug.Log("[Phase4A Check 2/6] 4-channel SFX pool & BGM pitch scaling PASSED.");

                // 3. Safe Atomic Dirty-Tracked SaveManager
                save.FlushIfDirty();
                save.AddGold(50, flushImmediately: false);
                Assert(save.IsDirty, "AddGold without immediate flush should mark SaveManager dirty");
                save.FlushIfDirty();
                Assert(!save.IsDirty, "FlushIfDirty should clear dirty flag after atomic write");
                string tmpFile = Path.Combine(Application.persistentDataPath, "save.json.tmp");
                Assert(!File.Exists(tmpFile), "Atomic tmp file should not remain after flush");
                Debug.Log("[Phase4A Check 3/6] Dirty-tracked atomic SaveManager PASSED.");

                // 4. Jelly Merge Connectors + Jelly Burst (>= 5 cluster)
                grid.ResetBoard();
                var dot = BlockShapeLibrary.SingleDotShape;
                var buf = new List<Vector2Int>();
                // Complete row 0: cells (0..4, 0) are color 4 (Cyan), (5..7, 0) are color 0 (Coral)
                // Plus vertical extension (2, 1) and (2, 2) of color 4 -> 7-cell connected cyan jelly cluster!
                for (int c = 0; c < 5; c++) grid.PlacePiece(new BlockPieceInstance(dot, 4), c, 0, buf);
                for (int c = 5; c < 8; c++) grid.PlacePiece(new BlockPieceInstance(dot, 0), c, 0, buf);
                grid.PlacePiece(new BlockPieceInstance(dot, 4), 2, 1, buf);
                grid.PlacePiece(new BlockPieceInstance(dot, 4), 2, 2, buf);

                int connectors = grid.ActiveJellyConnectorCount();
                Assert(connectors >= 6, $"Expected >= 6 active Jelly Merge connectors, got {connectors}");

                var rowsBuf = new List<int>();
                var colsBuf = new List<int>();
                grid.FindCompletedLines(rowsBuf, colsBuf);
                var jbRes = resolver.ResolveClears(grid, rowsBuf, colsBuf, new List<Vector2Int> { new Vector2Int(2, 0) }, 4, 1);
                Assert(jbRes.JellyBurstClusters == 1 && jbRes.JellyBurstExtraCells == 2,
                    $"Expected 1 Jelly Burst cluster with 2 extra cells, got clusters={jbRes.JellyBurstClusters}, extra={jbRes.JellyBurstExtraCells}");
                Assert(!grid.IsOccupied(2, 1) && !grid.IsOccupied(2, 2), "Cells (2,1) & (2,2) outside row 0 must burst with the cluster!");
                Debug.Log($"[Phase4A Check 4/6] Jelly Merge ({connectors} connectors) & Jelly Burst (clusters={jbRes.JellyBurstClusters}, extra={jbRes.JellyBurstExtraCells}) PASSED.");

                // 5. Fever Mode 3-Move Cycle + 3x Multiplier + Mini-Splash
                combo.ResetCombo();
                combo.AdvanceFeverAfterMove(false, linesCleared: 2, comboLevel: 2, jellyBurstTriggered: true, out bool act1, out _); // +40+20+10 = 70%
                Assert(!act1 && !combo.IsFeverActive && Mathf.Approximately(combo.FeverMeter, 70f), $"Expected 70% fever, got {combo.FeverMeter}");
                combo.AdvanceFeverAfterMove(false, linesCleared: 2, comboLevel: 3, jellyBurstTriggered: false, out bool act2, out _); // 70+40+30 -> 100% FEVER!
                Assert(act2 && combo.IsFeverActive && combo.FeverMovesRemaining == 3 && combo.ActiveRewardMultiplier == 3, "Fever Mode x3 must activate for 3 moves!");

                // Tick 3 Fever moves: 3 -> 2 -> 1 -> 0 (ends smoothly)
                combo.AdvanceFeverAfterMove(true, 1, 1, false, out _, out bool end1);
                Assert(!end1 && combo.IsFeverActive && combo.FeverMovesRemaining == 2, "Move 1 of Fever should leave 2 moves");
                combo.AdvanceFeverAfterMove(true, 0, 0, false, out _, out bool end2);
                Assert(!end2 && combo.IsFeverActive && combo.FeverMovesRemaining == 1, "Move 2 of Fever should leave 1 move");
                combo.AdvanceFeverAfterMove(true, 0, 0, false, out _, out bool end3);
                Assert(end3 && !combo.IsFeverActive && combo.FeverMovesRemaining == 0 && combo.FeverMeter == 0f, "Move 3 of Fever should end Fever cleanly and reset meter to 0%");

                // Test Fever Mini-Splash clears 2 occupied cells
                grid.ResetBoard();
                grid.PlacePiece(new BlockPieceInstance(dot, 1), 3, 3, buf);
                grid.PlacePiece(new BlockPieceInstance(dot, 2), 4, 3, buf);
                grid.PlacePiece(new BlockPieceInstance(dot, 3), 5, 3, buf);
                int splashed = grid.TriggerFeverMiniSplash(new List<Vector2Int> { new Vector2Int(3, 2) }, 2, out CellClearSummary splashSum);
                Assert(splashed == 2 && splashSum.BlocksDestroyed == 2, $"Expected 2 Fever mini-splash clears, got {splashed}");
                Debug.Log("[Phase4A Check 5/6] Fever Mode 3-move cycle, 3x multiplier & 2-cell mini-splash PASSED.");

                // 6. Level 3 (targetScore == 0, Clear All Ice) 3-Star Efficiency Balance
                levelCtrl.SetupLevel(3, grid);
                Assert(grid.CountRemainingIce() == 4, "Level 3 should start with 4 Ice blocks");
                for (int m = 0; m < 6; m++) levelCtrl.RecordMove();
                int effBonus = levelCtrl.CalculateEfficiencyBonus(); // (20-6)*45 = 630
                int simulatedScore = 400 + effBonus; // 1030 >= star3Score (900)
                int stars = levelCtrl.CalculateStars(simulatedScore);
                Assert(effBonus == 630 && stars == 3, $"Expected Level 3 efficiency bonus=630 & 3 stars, got bonus={effBonus}, stars={stars}");
                Debug.Log($"[Phase4A Check 6/6] Level 3 3-star efficiency balance PASSED (moves=6, bonus=+{effBonus}, score={simulatedScore} -> {stars} Stars).");

                // --- Visual Capture Showcase: Connected Jelly Clusters + Active FEVER x3 HUD ---
                var mainMenuGo = canvas.transform.Find("SafeAreaRoot/MainMenuRoot").gameObject;
                var gameplayRootGo = canvas.transform.Find("SafeAreaRoot/GameplayRoot").gameObject;
                mainMenuGo.SetActive(false);
                gameplayRootGo.SetActive(true);

                grid.ResetBoard();
                // Create rich connected same-color jelly blobs (Coral 5-blob, Cyan 6-blob, Mint 4-blob, Lemon 4-blob)
                int[,] blobShowcase = new int[,]
                {
                    { 0, 0, 0, -1, 4, 4, 4, -1 },
                    { 0, 0, -1, -1, 4, 4, 4, -1 },
                    { -1, -1, 3, 3, -1, -1, -1, -1 },
                    { -1, -1, 3, 3, 3, -1, 2, 2 },
                    { 6, 6, -1, -1, -1, -1, 2, 2 },
                    { 6, 6, 6, -1, 1, 1, -1, -1 },
                    { -1, -1, -1, -1, 1, 1, 1, -1 },
                    { -1, -1, -1, -1, -1, -1, -1, -1 }
                };
                for (int r = 0; r < 8; r++)
                    for (int c = 0; c < 8; c++)
                        if (blobShowcase[r, c] >= 0)
                            grid.PlacePiece(new BlockPieceInstance(dot, blobShowcase[r, c]), c, r, buf);

                grid.FlushActiveAnimations();
                spawner.SpawnWave(1200, 2);
                hud.SetScore(2450, instant: true);
                hud.SetBestScore(4465);
                hud.SetGold(580, animate: false);
                hud.SetLevelObjectiveText(string.Empty);
                hud.SetComboState(3, 2);
                hud.SetFeverState(1.0f, isActive: true, movesRemaining: 3);

                string outDir = @"C:\Users\PC\.gemini\antigravity\brain\0a58f53e-0045-4d1d-84a3-432a50615d5e\scratch";
                Directory.CreateDirectory(outDir);
                CaptureViewport(cam, canvas, layout, 1080, 1920, Path.Combine(outDir, "p4a_fever_jelly_portrait.png"));
                CaptureViewport(cam, canvas, layout, 1920, 1080, Path.Combine(outDir, "p4a_fever_jelly_landscape.png"));
                Debug.Log("[Phase4A] Captured Portrait & Landscape Connected Jelly + Fever Mode screenshots.");
            }
            finally
            {
                // Restore original save.json cleanly
                File.WriteAllText(Path.Combine(Application.persistentDataPath, "save.json"), origSaveJson);
                save.Load();
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void DestroyChild(Transform parent, string name)
        {
            if (parent == null) return;
            var c = parent.Find(name);
            if (c != null) UnityEngine.Object.DestroyImmediate(c.gameObject);
        }

        private static void CaptureViewport(Camera cam, Canvas canvas, ResponsiveLayoutController layout, int width, int height, string path)
        {
            var canvasRt = canvas.GetComponent<RectTransform>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            float logW = Mathf.Log(width / 1080f, 2f);
            float logH = Mathf.Log(height / 1080f, 2f);
            float scaleFactor = Mathf.Pow(2f, Mathf.Lerp(logW, logH, 0.5f));
            float logicalW = width / scaleFactor;
            float logicalH = height / scaleFactor;

            var prevRenderMode = canvas.renderMode;
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.aspect = (float)width / height;

            scaler.enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            canvasRt.sizeDelta = new Vector2(logicalW, logicalH);
            canvasRt.localScale = Vector3.one * ((2f * cam.orthographicSize) / logicalH);
            canvasRt.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);

            Canvas.ForceUpdateCanvases();
            layout.ForceRebuildLayout();
            Canvas.ForceUpdateCanvases();

            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());

            canvas.renderMode = prevRenderMode;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            scaler.enabled = true;
            cam.targetTexture = prevTarget;
            cam.ResetAspect();
            RenderTexture.active = prevActive;

            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
