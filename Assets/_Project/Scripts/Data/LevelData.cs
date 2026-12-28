using System;

namespace JellyBlockBlast.Data
{
    public enum GameMode
    {
        Endless = 0,
        Level = 1,
        DailyChallenge = 2,
        Gravity = 3
    }

    [Serializable]
    public class LevelCellPreset
    {
        public int col;
        public int row;
        public int colorIndex;
        public bool hasGem;
        public int iceHits;
        public int countdownMoves;
        public int bossHp;
    }

    [Serializable]
    public class LevelDefinition
    {
        public int levelNumber;
        public string levelName;
        public int targetScore;
        public int targetGems;
        public bool clearAllIce;
        public bool defeatBoss;
        public int star2Score;
        public int star3Score;
        public int goldReward;
        public LevelCellPreset[] presets;
    }

    [Serializable]
    public class LevelCollectionData
    {
        public LevelDefinition[] levels;
    }
}
