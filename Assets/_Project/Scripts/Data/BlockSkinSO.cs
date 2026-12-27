using UnityEngine;

namespace JellyBlockBlast.Data
{
    [CreateAssetMenu(fileName = "NewBlockSkin", menuName = "JellyBlockBlast/Block Skin", order = 1)]
    public class BlockSkinSO : ScriptableObject
    {
        [Header("Identity")]
        public string skinId = "jelly_classic";
        public string displayName = "Jelly Classic";

        [Header("Jelly Palette")]
        public Color[] blockColors = new Color[]
        {
            new Color(0.98f, 0.30f, 0.42f, 1f), // Coral Red
            new Color(1.00f, 0.56f, 0.16f, 1f), // Tangerine Orange
            new Color(0.99f, 0.80f, 0.18f, 1f), // Sunny Lemon
            new Color(0.24f, 0.84f, 0.48f, 1f), // Mint Lime
            new Color(0.18f, 0.78f, 0.96f, 1f), // Sky Cyan
            new Color(0.35f, 0.46f, 0.99f, 1f), // Berry Blue
            new Color(0.73f, 0.34f, 0.98f, 1f)  // Grape Purple
        };

        [Header("Sprites")]
        public Sprite cellSprite;
        public Sprite ghostSprite;
        public Sprite bombIconSprite;
        public Sprite lightningIconSprite;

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

        public int ColorCount => blockColors != null && blockColors.Length > 0 ? blockColors.Length : 1;

        public Color GetColor(int index)
        {
            if (blockColors == null || blockColors.Length == 0)
            {
                return Color.white;
            }

            int safeIndex = ((index % blockColors.Length) + blockColors.Length) % blockColors.Length;
            return blockColors[safeIndex];
        }
    }
}
