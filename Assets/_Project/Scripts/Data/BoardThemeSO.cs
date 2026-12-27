using UnityEngine;

namespace JellyBlockBlast.Data
{
    [CreateAssetMenu(fileName = "NewBoardTheme", menuName = "JellyBlockBlast/Board Theme", order = 2)]
    public class BoardThemeSO : ScriptableObject
    {
        [Header("Identity & Shop")]
        public string themeId = "default_theme";
        public string displayName = "Twilight Jelly";
        public string subtitle = "Deep indigo twilight glow";
        public int price = 0;
        public bool isRoomBonusReward = false;
        public string unlockRequirementLabel = "";

        [Header("Background")]
        public Color backgroundTopColor = Color.white;
        public Color backgroundBottomColor = new Color(0.07f, 0.08f, 0.18f, 1f);
        public Sprite backgroundSprite;

        [Header("Board Colors")]
        public Color boardFrameColor = new Color(0.18f, 0.22f, 0.41f, 1f);
        public Color boardInnerColor = new Color(0.10f, 0.13f, 0.27f, 1f);
        public Color emptyCellColor = new Color(0.18f, 0.22f, 0.40f, 1f);
        public Color emptyCellBorderColor = new Color(0.28f, 0.33f, 0.56f, 0.90f);
        public Color lineClearHighlightColor = new Color(1.00f, 0.90f, 0.38f, 0.46f);

        [Header("UI Panel & Text Colors")]
        public Color hudCardColor = new Color(0.18f, 0.22f, 0.42f, 0.96f);
        public Color trayPanelColor = new Color(0.14f, 0.17f, 0.33f, 0.94f);
        public Color holdSlotColor = new Color(0.19f, 0.23f, 0.44f, 0.96f);
        public Color holdSlotHighlightColor = new Color(0.28f, 0.80f, 0.98f, 1f);
        public Color primaryTextColor = Color.white;
        public Color goldTextColor = new Color(1.00f, 0.84f, 0.24f, 1f);
        public Color accentTextColor = new Color(0.55f, 0.86f, 1.00f, 1f);

        [Header("Sprites")]
        public Sprite roundedPanelSprite;
        public Sprite emptyCellSprite;
        public Sprite circleParticleSprite;
        public Sprite iceOverlaySprite;
        public Sprite iceCrackedSprite;
        public Sprite gemIconSprite;
    }
}
