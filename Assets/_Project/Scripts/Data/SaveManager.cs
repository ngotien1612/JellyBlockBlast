using System;
using System.IO;
using UnityEngine;

namespace JellyBlockBlast.Data
{
    public class SaveManager : MonoBehaviour
    {
        private const string SaveFileName = "save.json";

        public SaveData Data { get; private set; } = new SaveData();

        public event Action<int> OnGoldChanged;
        public event Action<int> OnHighScoreChanged;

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
                            if (string.IsNullOrEmpty(Data.equippedSkinId))
                            {
                                Data.equippedSkinId = "jelly_classic";
                            }
                            if (string.IsNullOrEmpty(Data.equippedThemeId))
                            {
                                Data.equippedThemeId = "default_theme";
                            }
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

        public void SetEquippedSkin(string skinId)
        {
            if (string.IsNullOrEmpty(skinId) || Data.equippedSkinId == skinId)
            {
                return;
            }

            Data.equippedSkinId = skinId;
            Save();
        }

        public void SetEquippedTheme(string themeId)
        {
            if (string.IsNullOrEmpty(themeId) || Data.equippedThemeId == themeId)
            {
                return;
            }

            Data.equippedThemeId = themeId;
            Save();
        }
    }
}
