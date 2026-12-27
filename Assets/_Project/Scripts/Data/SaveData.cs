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

        // Phase 3: Room Decor Meta
        public int spentStars;
        public List<string> unlockedRoomItemIds = new List<string>();
        public List<string> completedRoomIds = new List<string>();

        // Phase 3: Persistent Audio & Feedback Settings
        public bool sfxEnabled = true;
        public bool musicEnabled = true;
        public bool screenShakeEnabled = true;
    }
}
