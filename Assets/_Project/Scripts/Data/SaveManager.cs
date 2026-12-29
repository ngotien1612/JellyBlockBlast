using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using JellyBlockBlast.Core;

namespace JellyBlockBlast.Data
{
    public class SaveManager : MonoBehaviour
    {
        private const string SaveFileName = "save.json";
        public const int TotalLevelCount = 120;

        public const int StarChestInterval = 15;
        public const int StarChestGoldReward = 120;

        public const int QuestLinesTarget = 10;
        public const int QuestLinesReward = 40;
        public const int QuestCombosTarget = 3;
        public const int QuestCombosReward = 50;
        public const int QuestMovesTarget = 15;
        public const int QuestMovesReward = 60;

        public SaveData Data { get; private set; } = new SaveData();

        public int AvailableStars => Mathf.Max(0, Data.totalStars - Data.spentStars);
        public int NextStarChestThreshold => (Mathf.Max(0, Data.starChestsClaimed) + 1) * StarChestInterval;
        public bool CanClaimStarChest => Data != null && Data.totalStars >= NextStarChestThreshold;
        public int StarChestProgressInCycle
        {
            get
            {
                if (Data == null) return 0;
                if (Data.totalStars >= NextStarChestThreshold) return StarChestInterval;
                return Mathf.Clamp(Data.totalStars - Mathf.Max(0, Data.starChestsClaimed) * StarChestInterval, 0, StarChestInterval);
            }
        }
        public bool IsDirty => _isDirty;

        private bool _isDirty;

        public event Action<int> OnGoldChanged;
        public event Action<int> OnHighScoreChanged;
        public event Action<int> OnStarsChanged;
        public event Action OnInventoryChanged;
        public event Action OnSettingsChanged;
        public event Action OnQuestsOrChestChanged;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public void Initialize()
        {
            Load();
        }

        public void Load()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        SaveData loaded = JsonUtility.FromJson<SaveData>(json);
                        if (loaded != null)
                        {
                            Data = loaded;
                            NormalizeData();
                            return;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to load save file: {ex.Message}");
            }

            Data = new SaveData();
            NormalizeData();
        }

        private void NormalizeData()
        {
            if (string.IsNullOrEmpty(Data.equippedSkinId))
            {
                Data.equippedSkinId = "jelly_classic";
            }
            if (string.IsNullOrEmpty(Data.equippedThemeId))
            {
                Data.equippedThemeId = "default_theme";
            }

            if (Data.highestUnlockedLevel < 1) Data.highestUnlockedLevel = 1;
            if (Data.highestUnlockedLevel > TotalLevelCount) Data.highestUnlockedLevel = TotalLevelCount;

            if (Data.levelStars == null) Data.levelStars = new List<int>(TotalLevelCount);
            while (Data.levelStars.Count < TotalLevelCount) Data.levelStars.Add(0);

            if (Data.unlockedSkinIds == null) Data.unlockedSkinIds = new List<string>();
            if (!Data.unlockedSkinIds.Contains("jelly_classic")) Data.unlockedSkinIds.Add("jelly_classic");

            if (Data.unlockedThemeIds == null) Data.unlockedThemeIds = new List<string>();
            if (!Data.unlockedThemeIds.Contains("default_theme")) Data.unlockedThemeIds.Add("default_theme");

            if (Data.unlockedRoomItemIds == null) Data.unlockedRoomItemIds = new List<string>();
            if (Data.completedRoomIds == null) Data.completedRoomIds = new List<string>();
            if (Data.spentStars < 0) Data.spentStars = 0;
            if (Data.bonusStars < 0) Data.bonusStars = 0;
            if (Data.dailyStreak < 0) Data.dailyStreak = 0;
            if (Data.lastCompletedDailyDate == null) Data.lastCompletedDailyDate = string.Empty;
            if (string.IsNullOrEmpty(Data.languageCode)) Data.languageCode = Loc.LangEn;
            Data.languageCode = Data.languageCode.StartsWith(Loc.LangVi, StringComparison.OrdinalIgnoreCase) ? Loc.LangVi : Loc.LangEn;
            Loc.SetLanguage(Data.languageCode, notify: false);

            if (Data.starChestsClaimed < 0) Data.starChestsClaimed = 0;
            if (Data.dailyQuestDate == null) Data.dailyQuestDate = string.Empty;
            EnsureDailyQuestsFresh(saveIfReset: false);

            RecalculateTotalStars();
        }

        private void RecalculateTotalStars()
        {
            int sum = 0;
            for (int i = 0; i < Data.levelStars.Count; i++)
            {
                sum += Mathf.Clamp(Data.levelStars[i], 0, 3);
            }
            Data.totalStars = sum + Mathf.Max(0, Data.bonusStars);
        }

        public void MarkDirty()
        {
            _isDirty = true;
        }

        public void FlushIfDirty()
        {
            if (_isDirty)
            {
                Save();
            }
        }

        public void Save()
        {
            try
            {
                string directory = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonUtility.ToJson(Data, true);
                string tmpPath = SaveFilePath + ".tmp";
                File.WriteAllText(tmpPath, json);

                // Atomic swap: replace target cleanly so OS app-kills mid-write never corrupt save.json
                if (File.Exists(SaveFilePath))
                {
                    try
                    {
                        File.Replace(tmpPath, SaveFilePath, null);
                    }
                    catch
                    {
                        File.Copy(tmpPath, SaveFilePath, overwrite: true);
                        File.Delete(tmpPath);
                    }
                }
                else
                {
                    File.Move(tmpPath, SaveFilePath);
                }

                _isDirty = false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to write save file atomically: {ex.Message}");
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                FlushIfDirty();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                FlushIfDirty();
            }
        }

        private void OnApplicationQuit()
        {
            FlushIfDirty();
        }

        public void AddGold(int amount, bool flushImmediately = false)
        {
            if (amount <= 0) return;
            Data.gold += amount;
            _isDirty = true;
            if (flushImmediately)
            {
                Save();
            }
            OnGoldChanged?.Invoke(Data.gold);
        }

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0) return true;
            if (Data.gold < amount) return false;
            Data.gold -= amount;
            Save();
            OnGoldChanged?.Invoke(Data.gold);
            return true;
        }

        public bool TryUpdateHighScore(int score)
        {
            if (score <= Data.highScore) return false;
            Data.highScore = score;
            _isDirty = true;
            OnHighScoreChanged?.Invoke(Data.highScore);
            return true;
        }

        public bool TryUpdateGravityHighScore(int score)
        {
            if (score <= Data.gravityHighScore) return false;
            Data.gravityHighScore = score;
            _isDirty = true;
            OnHighScoreChanged?.Invoke(Data.gravityHighScore);
            return true;
        }

        public static string GetTodayDateKey()
        {
            return DateTime.Now.ToString("yyyy-MM-dd");
        }

        public static int GetTodaySeed()
        {
            return int.Parse(DateTime.Now.ToString("yyyyMMdd"));
        }

        public bool IsDailyCompletedToday()
        {
            return Data != null && Data.lastCompletedDailyDate == GetTodayDateKey();
        }

        /// <summary>
        /// Records Daily Challenge victory. Grants Gold + Bonus Stars & increments dailyStreak once per calendar day.
        /// </summary>
        public bool RecordDailyVictory(int finalScore, int goldReward, int bonusStarsReward, out bool firstCompletionToday)
        {
            string today = GetTodayDateKey();
            firstCompletionToday = Data.lastCompletedDailyDate != today;

            if (finalScore > Data.dailyHighScore)
            {
                Data.dailyHighScore = finalScore;
            }

            if (firstCompletionToday)
            {
                string yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
                Data.dailyStreak = Data.lastCompletedDailyDate == yesterday ? Data.dailyStreak + 1 : 1;
                Data.lastCompletedDailyDate = today;

                if (goldReward > 0) Data.gold += goldReward;
                if (bonusStarsReward > 0) Data.bonusStars += bonusStarsReward;
                RecalculateTotalStars();
            }

            Save();
            if (firstCompletionToday)
            {
                OnGoldChanged?.Invoke(Data.gold);
                OnStarsChanged?.Invoke(AvailableStars);
                OnQuestsOrChestChanged?.Invoke();
            }
            return firstCompletionToday;
        }

        public int GetLevelStars(int levelNumber)
        {
            int idx = levelNumber - 1;
            if (idx < 0 || idx >= Data.levelStars.Count) return 0;
            return Data.levelStars[idx];
        }

        public int RecordLevelVictory(int levelNumber, int starsEarned, int goldReward, int totalLevels = TotalLevelCount)
        {
            int clampedStars = Mathf.Clamp(starsEarned, 1, 3);
            int idx = levelNumber - 1;
            int prevStars = 0;

            if (idx >= 0)
            {
                while (Data.levelStars.Count <= idx) Data.levelStars.Add(0);
                prevStars = Data.levelStars[idx];
                if (clampedStars > prevStars)
                {
                    Data.levelStars[idx] = clampedStars;
                }
            }

            int newlyEarnedStars = Mathf.Max(0, clampedStars - prevStars);
            RecalculateTotalStars();

            if (levelNumber >= Data.highestUnlockedLevel && levelNumber < totalLevels)
            {
                Data.highestUnlockedLevel = levelNumber + 1;
            }

            if (goldReward > 0)
            {
                Data.gold += goldReward;
            }

            Save();
            OnGoldChanged?.Invoke(Data.gold);
            OnStarsChanged?.Invoke(AvailableStars);
            OnQuestsOrChestChanged?.Invoke();
            return newlyEarnedStars;
        }

        // --- Phase 9B: 3 Daily Quests & Repeatable Star Chest ---

        public static string GetTodayCompactDateKey()
        {
            return DateTime.Now.ToString("yyyyMMdd");
        }

        public void EnsureDailyQuestsFresh(bool saveIfReset = true)
        {
            if (Data == null) return;
            string todayCompact = GetTodayCompactDateKey();
            if (Data.dailyQuestDate != todayCompact)
            {
                Data.dailyQuestDate = todayCompact;
                Data.questLinesCleared = 0;
                Data.questCombosHit = 0;
                Data.questGamesOrWins = 0;
                Data.questClaimedMask = 0;
                if (saveIfReset)
                {
                    _isDirty = true;
                    OnQuestsOrChestChanged?.Invoke();
                }
            }
        }

        public void RecordQuestLinesCleared(int lines)
        {
            if (lines <= 0 || Data == null) return;
            EnsureDailyQuestsFresh(saveIfReset: false);
            Data.questLinesCleared += lines;
            _isDirty = true;
            OnQuestsOrChestChanged?.Invoke();
        }

        public void RecordQuestComboHit()
        {
            if (Data == null) return;
            EnsureDailyQuestsFresh(saveIfReset: false);
            Data.questCombosHit++;
            _isDirty = true;
            OnQuestsOrChestChanged?.Invoke();
        }

        public void RecordQuestMovePlayed()
        {
            if (Data == null) return;
            EnsureDailyQuestsFresh(saveIfReset: false);
            Data.questGamesOrWins++;
            _isDirty = true;
            OnQuestsOrChestChanged?.Invoke();
        }

        public void RecordQuestLevelWon()
        {
            if (Data == null) return;
            EnsureDailyQuestsFresh(saveIfReset: false);
            if (Data.questGamesOrWins < QuestMovesTarget)
            {
                Data.questGamesOrWins = QuestMovesTarget;
            }
            _isDirty = true;
            OnQuestsOrChestChanged?.Invoke();
        }

        public int GetQuestProgress(int questIndex)
        {
            EnsureDailyQuestsFresh(saveIfReset: false);
            switch (questIndex)
            {
                case 0: return Mathf.Max(0, Data.questLinesCleared);
                case 1: return Mathf.Max(0, Data.questCombosHit);
                case 2: return Mathf.Max(0, Data.questGamesOrWins);
                default: return 0;
            }
        }

        public static int GetQuestTarget(int questIndex)
        {
            switch (questIndex)
            {
                case 0: return QuestLinesTarget;
                case 1: return QuestCombosTarget;
                case 2: return QuestMovesTarget;
                default: return 1;
            }
        }

        public static int GetQuestGoldReward(int questIndex)
        {
            switch (questIndex)
            {
                case 0: return QuestLinesReward;
                case 1: return QuestCombosReward;
                case 2: return QuestMovesReward;
                default: return 40;
            }
        }

        public bool IsQuestClaimed(int questIndex)
        {
            EnsureDailyQuestsFresh(saveIfReset: false);
            if (questIndex < 0 || questIndex > 2) return false;
            return (Data.questClaimedMask & (1 << questIndex)) != 0;
        }

        public bool IsQuestClaimable(int questIndex)
        {
            if (questIndex < 0 || questIndex > 2) return false;
            return !IsQuestClaimed(questIndex) && GetQuestProgress(questIndex) >= GetQuestTarget(questIndex);
        }

        public bool TryClaimDailyQuest(int questIndex, out int goldAwarded)
        {
            goldAwarded = 0;
            if (!IsQuestClaimable(questIndex)) return false;

            goldAwarded = GetQuestGoldReward(questIndex);
            Data.questClaimedMask |= (1 << questIndex);
            Data.gold += goldAwarded;
            Save();
            OnGoldChanged?.Invoke(Data.gold);
            OnQuestsOrChestChanged?.Invoke();
            return true;
        }

        public bool TryClaimStarChest(out int goldAwarded)
        {
            goldAwarded = 0;
            if (!CanClaimStarChest) return false;

            Data.starChestsClaimed++;
            goldAwarded = StarChestGoldReward;
            Data.gold += goldAwarded;
            Save();
            OnGoldChanged?.Invoke(Data.gold);
            OnQuestsOrChestChanged?.Invoke();
            return true;
        }

        public bool HasAnyClaimableQuestOrChest()
        {
            EnsureDailyQuestsFresh(saveIfReset: false);
            return CanClaimStarChest || IsQuestClaimable(0) || IsQuestClaimable(1) || IsQuestClaimable(2);
        }

        // --- Room Decor Persistence ---

        public bool IsRoomItemUnlocked(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && Data.unlockedRoomItemIds.Contains(itemId);
        }

        public bool IsRoomCompleted(string roomId)
        {
            return !string.IsNullOrEmpty(roomId) && Data.completedRoomIds.Contains(roomId);
        }

        public bool TryUnlockRoomItem(string itemId, int starCost)
        {
            if (string.IsNullOrEmpty(itemId) || IsRoomItemUnlocked(itemId))
            {
                return false;
            }

            if (AvailableStars < starCost)
            {
                return false;
            }

            Data.spentStars += Mathf.Max(0, starCost);
            Data.unlockedRoomItemIds.Add(itemId);
            Save();
            OnStarsChanged?.Invoke(AvailableStars);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool TryCompleteRoom(string roomId, int goldReward, string bonusThemeId)
        {
            if (string.IsNullOrEmpty(roomId) || IsRoomCompleted(roomId))
            {
                return false;
            }

            Data.completedRoomIds.Add(roomId);
            if (goldReward > 0)
            {
                Data.gold += goldReward;
            }

            if (!string.IsNullOrEmpty(bonusThemeId) && !Data.unlockedThemeIds.Contains(bonusThemeId))
            {
                Data.unlockedThemeIds.Add(bonusThemeId);
            }

            Save();
            OnGoldChanged?.Invoke(Data.gold);
            OnInventoryChanged?.Invoke();
            return true;
        }

        // --- Shop Persistence ---

        public bool IsSkinUnlocked(string skinId)
        {
            return !string.IsNullOrEmpty(skinId) && Data.unlockedSkinIds.Contains(skinId);
        }

        public bool IsThemeUnlocked(string themeId)
        {
            return !string.IsNullOrEmpty(themeId) && Data.unlockedThemeIds.Contains(themeId);
        }

        public bool TryPurchaseSkin(string skinId, int price)
        {
            if (string.IsNullOrEmpty(skinId)) return false;
            if (IsSkinUnlocked(skinId))
            {
                SetEquippedSkin(skinId);
                return true;
            }

            if (!TrySpendGold(price)) return false;
            Data.unlockedSkinIds.Add(skinId);
            Data.equippedSkinId = skinId;
            Save();
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool TryPurchaseTheme(string themeId, int price)
        {
            if (string.IsNullOrEmpty(themeId)) return false;
            if (IsThemeUnlocked(themeId))
            {
                SetEquippedTheme(themeId);
                return true;
            }

            if (price < 0) return false; // Room-bonus exclusive theme
            if (!TrySpendGold(price)) return false;
            Data.unlockedThemeIds.Add(themeId);
            Data.equippedThemeId = themeId;
            Save();
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void SetEquippedSkin(string skinId)
        {
            if (string.IsNullOrEmpty(skinId) || !IsSkinUnlocked(skinId)) return;
            Data.equippedSkinId = skinId;
            Save();
            OnInventoryChanged?.Invoke();
        }

        public void SetEquippedTheme(string themeId)
        {
            if (string.IsNullOrEmpty(themeId) || !IsThemeUnlocked(themeId)) return;
            Data.equippedThemeId = themeId;
            Save();
            OnInventoryChanged?.Invoke();
        }

        // --- Settings Persistence ---

        public void SetSfxEnabled(bool enabled)
        {
            Data.sfxEnabled = enabled;
            Save();
            OnSettingsChanged?.Invoke();
        }

        public void SetMusicEnabled(bool enabled)
        {
            Data.musicEnabled = enabled;
            Save();
            OnSettingsChanged?.Invoke();
        }

        public void SetScreenShakeEnabled(bool enabled)
        {
            Data.screenShakeEnabled = enabled;
            Save();
            OnSettingsChanged?.Invoke();
        }

        public void MarkTutorialCompleted()
        {
            if (Data.tutorialCompleted) return;
            Data.tutorialCompleted = true;
            Save();
        }

        public void ResetTutorial()
        {
            Data.tutorialCompleted = false;
            Save();
        }

        public void SetLanguageCode(string code)
        {
            string normalized = (!string.IsNullOrEmpty(code) && code.StartsWith(Loc.LangVi, StringComparison.OrdinalIgnoreCase))
                ? Loc.LangVi
                : Loc.LangEn;
            Data.languageCode = normalized;
            Save();
            Loc.SetLanguage(normalized, notify: true);
            OnSettingsChanged?.Invoke();
        }

        public void SetAutoHintEnabled(bool enabled)
        {
            Data.autoHintEnabled = enabled;
            Save();
            OnSettingsChanged?.Invoke();
        }

        public bool ConsumeFirstTimeRotateTip()
        {
            if (Data.seenRotateTip) return false;
            Data.seenRotateTip = true;
            _isDirty = true;
            return true;
        }

        public bool ConsumeFirstTimeRefreshTip()
        {
            if (Data.seenRefreshTip) return false;
            Data.seenRefreshTip = true;
            _isDirty = true;
            return true;
        }

        public bool ConsumeFirstTimeLaserTip()
        {
            if (Data.seenLaserTip) return false;
            Data.seenLaserTip = true;
            _isDirty = true;
            return true;
        }

        public void ResetAllProgress()
        {
            bool keepSfx = Data.sfxEnabled;
            bool keepMusic = Data.musicEnabled;
            bool keepShake = Data.screenShakeEnabled;
            string keepLang = Data.languageCode;
            bool keepHint = Data.autoHintEnabled;

            Data = new SaveData
            {
                sfxEnabled = keepSfx,
                musicEnabled = keepMusic,
                screenShakeEnabled = keepShake,
                languageCode = keepLang,
                autoHintEnabled = keepHint
            };
            NormalizeData();
            Save();

            OnGoldChanged?.Invoke(Data.gold);
            OnHighScoreChanged?.Invoke(Data.highScore);
            OnStarsChanged?.Invoke(AvailableStars);
            OnInventoryChanged?.Invoke();
            OnSettingsChanged?.Invoke();
            OnQuestsOrChestChanged?.Invoke();
        }
    }
}
