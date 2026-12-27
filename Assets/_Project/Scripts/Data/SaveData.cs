using System;
using System.Collections.Generic;

namespace JellyBlockBlast.Data
{
    [Serializable]
    public class SaveData
    {
        public int gold;
        public int highScore;
        public string equippedSkinId = "jelly_classic";
        public string equippedThemeId = "default_theme";

        // Phase 2: Level Progression
        public int highestUnlockedLevel = 1;
        public int totalStars;
        public List<int> levelStars = new List<int>();

        // Phase 2: 2-Tab Shop Unlocks
        public List<string> unlockedSkinIds = new List<string>();
        public List<string> unlockedThemeIds = new List<string>();
    }
}
