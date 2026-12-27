using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace JellyBlockBlast.Data
{
    public class SaveManager : MonoBehaviour
    {
        private const string SaveFileName = "save.json";
        public const int TotalLevelCount = 20;

        public SaveData Data { get; private set; } = new SaveData();

        public event Action<int> OnGoldChanged;
        public event Action<int> OnHighScoreChanged;
        public event Action<int> OnStarsChanged;
        public event Action OnInventoryChanged;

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

            if (Data.highestUnlockedLevel < 1)
            {
                Data.highestUnlockedLevel = 1;
            }
            if (Data.highestUnlockedLevel > TotalLevelCount)
            {
                Data.highestUnlockedLevel = TotalLevelCount;
            }

            if (Data.levelStars == null)
            {
                Data.levelStars = new List<int>(TotalLevelCount);
            }
            while (Data.levelStars.Count < TotalLevelCount)
            {
                Data.levelStars.Add(0);
            }

            if (Data.unlockedSkinIds == null)
            {
                Data.unlockedSkinIds = new List<string>();
            }
            if (!Data.unlockedSkinIds.Contains("jelly_classic"))
            {
                Data.unlockedSkinIds.Add("jelly_classic");
            }

            if (Data.unlockedThemeIds == null)
            {
                Data.unlockedThemeIds = new List<string>();
            }
            if (!Data.unlockedThemeIds.Contains("default_theme"))
            {
                Data.unlockedThemeIds.Add("default_theme");
            }

            RecalculateTotalStars();
        }

        private void RecalculateTotalStars()
        {
            int sum = 0;
            for (int i = 0; i < Data.levelStars.Count; i++)
            {
                sum += Mathf.Clamp(Data.levelStars[i], 0, 3);
            }
            Data.totalStars = sum;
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
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to write save file: {ex.Message}");
            }
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Data.gold += amount;
            Save();
            OnGoldChanged?.Invoke(Data.gold);
        }

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (Data.gold < amount)
            {
                return false;
            }

            Data.gold -= amount;
            Save();
            OnGoldChanged?.Invoke(Data.gold);
            return true;
        }

        public bool TryUpdateHighScore(int score)
        {
            if (score <= Data.highScore)
            {
                return false;
            }

            Data.highScore = score;
            Save();
            OnHighScoreChanged?.Invoke(Data.highScore);
            return true;
        }

        public int GetLevelStars(int levelNumber)
        {
            int idx = levelNumber - 1;
            if (idx < 0 || idx >= Data.levelStars.Count)
            {
                return 0;
            }
            return Data.levelStars[idx];
        }

        public int RecordLevelVictory(int levelNumber, int starsEarned, int goldReward, int totalLevels = TotalLevelCount)
        {
            int clampedStars = Mathf.Clamp(starsEarned, 1, 3);
            int idx = levelNumber - 1;
            int prevStars = 0;

            if (idx >= 0)
            {
                while (Data.levelStars.Count <= idx)
                {
                    Data.levelStars.Add(0);
                }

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
            OnStarsChanged?.Invoke(Data.totalStars);
            return newlyEarnedStars;
        }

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
            if (string.IsNullOrEmpty(skinId))
            {
                return false;
            }

            if (IsSkinUnlocked(skinId))
            {
                SetEquippedSkin(skinId);
                return true;
            }

            if (!TrySpendGold(price))
            {
                return false;
            }

            Data.unlockedSkinIds.Add(skinId);
            Data.equippedSkinId = skinId;
            Save();
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool TryPurchaseTheme(string themeId, int price)
        {
            if (string.IsNullOrEmpty(themeId))
            {
                return false;
            }

            if (IsThemeUnlocked(themeId))
            {
                SetEquippedTheme(themeId);
                return true;
            }

            if (!TrySpendGold(price))
            {
                return false;
            }

            Data.unlockedThemeIds.Add(themeId);
            Data.equippedThemeId = themeId;
            Save();
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void SetEquippedSkin(string skinId)
        {
            if (string.IsNullOrEmpty(skinId) || !IsSkinUnlocked(skinId))
            {
                return;
            }

            Data.equippedSkinId = skinId;
            Save();
            OnInventoryChanged?.Invoke();
        }

        public void SetEquippedTheme(string themeId)
        {
            if (string.IsNullOrEmpty(themeId) || !IsThemeUnlocked(themeId))
            {
                return;
            }

            Data.equippedThemeId = themeId;
            Save();
            OnInventoryChanged?.Invoke();
        }
    }
}
