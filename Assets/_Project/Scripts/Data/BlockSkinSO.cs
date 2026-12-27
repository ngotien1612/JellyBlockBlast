using UnityEngine;

namespace JellyBlockBlast.Data
{
    [CreateAssetMenu(fileName = "NewBlockSkin", menuName = "JellyBlockBlast/Block Skin", order = 1)]
    public class BlockSkinSO : ScriptableObject
    {
        [Header("Identity & Shop")]
        public string skinId = "jelly_classic";
        public string displayName = "Jelly Classic";
        public string subtitle = "Glossy vibrant jelly cubes";
        public int price = 0;

        [Header("Jelly Palette")]
        public Color[] blockColors = new Color[]
        {
            new Color(0.99f, 0.29f, 0.43f, 1f),
            new Color(1.00f, 0.56f, 0.14f, 1f),
            new Color(0.99f, 0.81f, 0.16f, 1f),
            new Color(0.22f, 0.86f, 0.48f, 1f),
            new Color(0.16f, 0.78f, 0.98f, 1f),
            new Color(0.36f, 0.47f, 1.00f, 1f),
            new Color(0.75f, 0.34f, 0.99f, 1f)
        };

        [Header("Sprites")]
        public Sprite cellSprite;
        public Sprite ghostSprite;
        public Sprite bombIconSprite;
        public Sprite lightningIconSprite;

        [Header("Optional Per-Color Tile Sprites (e.g. Sushi Bento)")]
        public Sprite[] colorSpecificSprites;
        public bool tintColorSpecificSprites = false;

        [Header("Special Block Accents")]
        public Color bombBadgeColor = new Color(0.16f, 0.12f, 0.22f, 0.92f);
        public Color bombGlowColor = new Color(1.00f, 0.42f, 0.18f, 1f);
        public Color lightningBadgeColor = new Color(0.10f, 0.18f, 0.34f, 0.92f);
        public Color lightningGlowColor = new Color(0.45f, 0.92f, 1.00f, 1f);

        [Header("Jelly Bounce Animation")]
        [Range(1.0f, 1.4f)] public float placeSquashX = 1.18f;
        [Range(0.6f, 1.0f)] public float placeSquashY = 0.84f;
        [Range(0.08f, 0.45f)] public float placeBounceDuration = 0.22f;
        [Range(1.0f, 1.5f)] public float clearPopScale = 1.24f;
        [Range(0.08f, 0.40f)] public float clearDuration = 0.20f;

        public int ColorCount
        {
            get
            {
                if (colorSpecificSprites != null && colorSpecificSprites.Length > 0)
                {
                    return colorSpecificSprites.Length;
                }
                return blockColors != null && blockColors.Length > 0 ? blockColors.Length : 1;
            }
        }

        public Color GetColor(int index)
        {
            if (blockColors == null || blockColors.Length == 0)
            {
                return Color.white;
            }

            int safeIndex = ((index % blockColors.Length) + blockColors.Length) % blockColors.Length;
            return blockColors[safeIndex];
        }

        public Sprite GetCellSprite(int colorIndex)
        {
            if (colorSpecificSprites != null && colorSpecificSprites.Length > 0)
            {
                int safeIndex = ((colorIndex % colorSpecificSprites.Length) + colorSpecificSprites.Length) % colorSpecificSprites.Length;
                if (colorSpecificSprites[safeIndex] != null)
                {
                    return colorSpecificSprites[safeIndex];
                }
            }
            return cellSprite;
        }

        public Color GetTileTint(int colorIndex)
        {
            if (colorSpecificSprites != null && colorSpecificSprites.Length > 0 && !tintColorSpecificSprites)
            {
                return Color.white;
            }
            return GetColor(colorIndex);
        }
    }
}
