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
                    }),

                new RoomDefinition(
                    roomId: "ocean_cafe",
                    displayName: "Ocean Rooftop Café",
                    subtitle: "Breezy sunset terrace overlooking the sea",
                    baseSpriteName: "Room3_Base",
                    completionGoldReward: 300,
                    bonusThemeId: "ocean_breeze",
                    bonusThemeDisplayName: "Ocean Breeze Theme",
                    items: new[]
                    {
                        new RoomDecorItemDef("cafe_deck",      "Teak Deck Rug",       4, "Room3_Deck",     new Vector2(0.10f, 0.03f), new Vector2(0.90f, 0.27f)),
                        new RoomDecorItemDef("cafe_umbrella",  "Coastal Parasol",     5, "Room3_Umbrella", new Vector2(0.04f, 0.40f), new Vector2(0.46f, 0.92f)),
                        new RoomDecorItemDef("cafe_table",     "Espresso Table",      4, "Room3_Table",    new Vector2(0.16f, 0.16f), new Vector2(0.56f, 0.50f)),
                        new RoomDecorItemDef("cafe_bar",       "Tiki Gelato Bar",     6, "Room3_Bar",      new Vector2(0.54f, 0.20f), new Vector2(0.95f, 0.62f)),
                        new RoomDecorItemDef("cafe_palms",     "Potted Palm",         5, "Room3_Palm",     new Vector2(0.76f, 0.44f), new Vector2(0.97f, 0.90f)),
                        new RoomDecorItemDef("cafe_lights",    "Bistro Fairy Lights", 7, "Room3_Lights",   new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.98f))
                    }),

                new RoomDefinition(
                    roomId: "starlight_lab",
                    displayName: "Starlight Observatory",
                    subtitle: "Cozy cosmic dome beneath aurora skies",
                    baseSpriteName: "Room4_Base",
                    completionGoldReward: 350,
                    bonusThemeId: "starlight_galaxy",
                    bonusThemeDisplayName: "Starlight Galaxy Theme",
                    items: new[]
                    {
                        new RoomDecorItemDef("star_rug",       "Nebula Carpet",       5, "Room4_Rug",       new Vector2(0.14f, 0.03f), new Vector2(0.86f, 0.28f)),
                        new RoomDecorItemDef("star_dome",      "Aurora Dome Window",  8, "Room4_Dome",      new Vector2(0.24f, 0.56f), new Vector2(0.76f, 0.96f)),
                        new RoomDecorItemDef("star_desk",      "Astro Chart Desk",    5, "Room4_Desk",      new Vector2(0.06f, 0.20f), new Vector2(0.46f, 0.56f)),
                        new RoomDecorItemDef("star_telescope", "Brass Telescope",     6, "Room4_Telescope", new Vector2(0.52f, 0.22f), new Vector2(0.92f, 0.76f)),
                        new RoomDecorItemDef("star_orrery",    "Glowing Orrery",      7, "Room4_Orrery",    new Vector2(0.14f, 0.46f), new Vector2(0.40f, 0.74f)),
                        new RoomDecorItemDef("star_cat",       "Astro Kitty",         6, "Room4_Cat",       new Vector2(0.40f, 0.14f), new Vector2(0.60f, 0.38f))
                    })
            };
        }
    }
}
