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

        // Phase 4B: Daily Seed Challenge & Gravity Cascade Mode
        public int bonusStars;
        public int dailyStreak;
        public string lastCompletedDailyDate = "";
        public int dailyHighScore;
        public int gravityHighScore;

        // Phase 8: Interactive 3-Step Onboarding Tutorial
        public bool tutorialCompleted;

        // Phase 9A: Bilingual Localization, Idle Auto-Hint & Just-in-Time Booster Tips
        public string languageCode = "en";
        public bool autoHintEnabled = true;
        public bool seenRotateTip;
        public bool seenRefreshTip;
        public bool seenLaserTip;

        // Phase 9B: 3 Daily Quests & Repeatable Star Chest (every 15 Total Stars)
        public string dailyQuestDate = "";
        public int questLinesCleared;
        public int questCombosHit;
        public int questGamesOrWins;
        public int questClaimedMask;
        public int starChestsClaimed;
    }
}
