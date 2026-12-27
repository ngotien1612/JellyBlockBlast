using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace JellyBlockBlast.Data
{
    [Serializable]
    public sealed class RoomDecorItemDef
    {
        public string ItemId { get; }
        public string DisplayName { get; }
        public int StarCost { get; }
        public string SpriteResourceName { get; }
        public Vector2 AnchorMin { get; }
        public Vector2 AnchorMax { get; }

        public RoomDecorItemDef(
            string itemId,
            string displayName,
            int starCost,
            string spriteResourceName,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            ItemId = itemId;
            DisplayName = displayName;
            StarCost = starCost;
            SpriteResourceName = spriteResourceName;
            AnchorMin = anchorMin;
            AnchorMax = anchorMax;
        }
    }

    [Serializable]
    public sealed class RoomDefinition
    {
        public string RoomId { get; }
        public string DisplayName { get; }
        public string Subtitle { get; }
        public string BaseSpriteName { get; }
        public int CompletionGoldReward { get; }
        public string BonusThemeId { get; }
        public string BonusThemeDisplayName { get; }
        public RoomDecorItemDef[] Items { get; }

        public RoomDefinition(
            string roomId,
            string displayName,
            string subtitle,
            string baseSpriteName,
            int completionGoldReward,
            string bonusThemeId,
            string bonusThemeDisplayName,
            RoomDecorItemDef[] items)
        {
            RoomId = roomId;
            DisplayName = displayName;
            Subtitle = subtitle;
            BaseSpriteName = baseSpriteName;
            CompletionGoldReward = completionGoldReward;
            BonusThemeId = bonusThemeId;
            BonusThemeDisplayName = bonusThemeDisplayName;
            Items = items;
        }
    }

    [NoAutoStaticsCleanup]
    public static class RoomCatalog
    {
        private static RoomDefinition[] _rooms;

        public static RoomDefinition[] Rooms
        {
            get
            {
                if (_rooms == null)
                {
                    BuildCatalog();
                }
                return _rooms;
            }
        }

        public static bool HasAnyAffordableItem(SaveManager save)
        {
            if (save == null) return false;
            int stars = save.AvailableStars;
            RoomDefinition[] all = Rooms;
            for (int r = 0; r < all.Length; r++)
            {
                RoomDecorItemDef[] items = all[r].Items;
                for (int i = 0; i < items.Length; i++)
                {
                    if (!save.IsRoomItemUnlocked(items[i].ItemId) && stars >= items[i].StarCost)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static void BuildCatalog()
        {
            _rooms = new RoomDefinition[]
            {
                new RoomDefinition(
                    roomId: "cozy_jelly_studio",
                    displayName: "Cozy Jelly Studio",
                    subtitle: "Warm creative loft with soft pastels",
                    baseSpriteName: "Room1_Base",
                    completionGoldReward: 250,
                    bonusThemeId: "cozy_studio",
                    bonusThemeDisplayName: "Cozy Studio Theme",
                    items: new[]
                    {
                        new RoomDecorItemDef("studio_rug",     "Pastel Rug",      2, "Room1_Rug",      new Vector2(0.16f, 0.04f), new Vector2(0.84f, 0.28f)),
                        new RoomDecorItemDef("studio_sofa",    "Plush Sofa",      2, "Room1_Sofa",     new Vector2(0.08f, 0.24f), new Vector2(0.50f, 0.58f)),
                        new RoomDecorItemDef("studio_desk",    "Desk & Monitor",  2, "Room1_Desk",     new Vector2(0.54f, 0.24f), new Vector2(0.94f, 0.66f)),
                        new RoomDecorItemDef("studio_plant",   "Potted Monstera", 3, "Room1_Monstera", new Vector2(0.02f, 0.34f), new Vector2(0.22f, 0.78f)),
                        new RoomDecorItemDef("studio_lamp",    "Warm Floor Lamp", 3, "Room1_Lamp",     new Vector2(0.42f, 0.36f), new Vector2(0.60f, 0.88f)),
                        new RoomDecorItemDef("studio_cat",     "Sleeping Cat",    3, "Room1_Cat",      new Vector2(0.22f, 0.34f), new Vector2(0.42f, 0.52f))
                    }),

                new RoomDefinition(
                    roomId: "sakura_sushi_bar",
                    displayName: "Sakura Sushi Bar",
                    subtitle: "Peaceful wooden izakaya under blossoms",
                    baseSpriteName: "Room2_Base",
                    completionGoldReward: 250,
                    bonusThemeId: "sakura_bar",
                    bonusThemeDisplayName: "Sakura Bar Theme",
                    items: new[]
                    {
                        new RoomDecorItemDef("bar_tatami",     "Tatami Mat",       3, "Room2_Tatami",   new Vector2(0.10f, 0.03f), new Vector2(0.90f, 0.28f)),
                        new RoomDecorItemDef("bar_window",     "Blossom Window",   4, "Room2_Window",   new Vector2(0.56f, 0.52f), new Vector2(0.90f, 0.90f)),
                        new RoomDecorItemDef("bar_counter",    "Hinoki Counter",   3, "Room2_Counter",  new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.54f)),
                        new RoomDecorItemDef("bar_lanterns",   "Paper Lanterns",   3, "Room2_Lanterns", new Vector2(0.08f, 0.72f), new Vector2(0.54f, 0.98f)),
                        new RoomDecorItemDef("bar_platter",    "Sushi Platter",    3, "Room2_Platter",  new Vector2(0.20f, 0.42f), new Vector2(0.58f, 0.62f)),
                        new RoomDecorItemDef("bar_maneki",     "Lucky Maneki",     4, "Room2_Maneki",   new Vector2(0.66f, 0.44f), new Vector2(0.86f, 0.72f))
                    })
            };
        }
    }
}
