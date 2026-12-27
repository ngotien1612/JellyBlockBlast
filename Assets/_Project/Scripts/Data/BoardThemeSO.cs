using UnityEngine;

namespace JellyBlockBlast.Data
{
    [CreateAssetMenu(fileName = "NewBoardTheme", menuName = "JellyBlockBlast/Board Theme", order = 2)]
    public class BoardThemeSO : ScriptableObject
    {
        [Header("Identity")]
        public string themeId = "default_theme";
        public string displayName = "Twilight Jelly";

        [Header("Background")]
        public Color backgroundTopColor = new Color(0.12f, 0.13f, 0.28f, 1f);
        public Color backgroundBottomColor = new Color(0.07f, 0.08f, 0.18f, 1f);

        [Header("Board Colors")]
        public Color boardFrameColor = new Color(0.16f, 0.19f, 0.36f, 1f);
        public Color boardInnerColor = new Color(0.10f, 0.12f, 0.25f, 1f);
        public Color emptyCellColor = new Color(0.16f, 0.19f, 0.35f, 1f);
        public Color emptyCellBorderColor = new Color(0.24f, 0.28f, 0.48f, 0.85f);
        public Color lineClearHighlightColor = new Color(1.00f, 0.90f, 0.42f, 0.42f);

        [Header("UI Panel Colors")]
        public Color hudCardColor = new Color(0.16f, 0.19f, 0.36f, 0.94f);
        public Color trayPanelColor = new Color(0.13f, 0.16f, 0.31f, 0.92f);
        public Color holdSlotColor = new Color(0.18f, 0.22f, 0.42f, 0.96f);
        public Color holdSlotHighlightColor = new Color(0.32f, 0.82f, 0.98f, 1f);
        public Color goldTextColor = new Color(1.00f, 0.83f, 0.25f, 1f);
        public Color accentTextColor = new Color(0.56f, 0.85f, 1.00f, 1f);

        [Header("Sprites")]
        public Sprite roundedPanelSprite;
        public Sprite emptyCellSprite;
        public Sprite circleParticleSprite;
    }
}
