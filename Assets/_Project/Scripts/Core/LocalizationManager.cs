using System;
using System.Collections.Generic;

namespace JellyBlockBlast.Core
{
    /// <summary>
    /// Lightweight, zero-GC bilingual localization dictionary supporting English ("en") and Vietnamese ("vi").
    /// Uses standard Unicode glyphs supported cleanly by LegacyRuntime.ttf / Arial across Desktop, Mobile, and WebGL.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Loc
    {
        public const string LangEn = "en";
        public const string LangVi = "vi";

        private static string _currentLanguage = LangEn;
        public static string CurrentLanguage => _currentLanguage;
        public static bool IsVi => _currentLanguage == LangVi;

        public static event Action OnLanguageChanged;

        private static readonly Dictionary<string, string> EnTable = new Dictionary<string, string>(160)
        {
            // Main Menu & Level Select
            ["menu.subtitle"] = "8×8 PUZZLE  •  120 LEVELS  •  SPECIAL COMBOS",
            ["menu.gold"] = "GOLD",
            ["menu.stars"] = "STARS",
            ["menu.set"] = "SET",
            ["menu.level_mode_fmt"] = "LEVEL MODE  (LVL {0})",
            ["menu.levels"] = "LEVELS",
            ["menu.endless"] = "ENDLESS",
            ["menu.gravity"] = "GRAVITY MODE",
            ["menu.daily_fmt"] = "DAILY CHALLENGE  •  {0}",
            ["menu.daily_streak_fmt"] = "DAILY CHALLENGE  •  {0}  (STREAK {1})",
            ["menu.daily_done"] = "DONE!",
            ["menu.decor"] = "DECOR ROOM",
            ["menu.new_badge"] = "NEW!",
            ["menu.shop"] = "SHOP",
            ["lvlselect.title"] = "SELECT LEVEL",
            ["lvlselect.close"] = "CLOSE",
            ["lvlselect.prev"] = "< PREV",
            ["lvlselect.next"] = "NEXT >",
            ["lvlselect.page_fmt"] = "PAGE {0} / {1}  •  LVL {2}-{3}",
            ["lvlselect.lvl_fmt"] = "LVL {0}",
            ["lvlselect.locked"] = "LOCKED",
            ["lvlselect.boss"] = "BOSS",
            ["lvlselect.stars_fmt"] = "{0}/3 STARS",
            ["lvlselect.zero_stars"] = "0/3",

            // HUD & Stats
            ["hud.home"] = "HOME",
            ["hud.best"] = "BEST",
            ["hud.goal"] = "GOAL",
            ["hud.goal3star"] = "3-STAR",
            ["hud.score"] = "SCORE",
            ["hud.gold"] = "GOLD",
            ["hud.shop"] = "SHOP",
            ["hud.new"] = "NEW",
            ["hud.set"] = "SET",
            ["hud.hold"] = "HOLD",
            ["hud.drop_here"] = "DROP\nHERE",
            ["hud.fever"] = "FEVER",
            ["hud.fever_pct_fmt"] = "FEVER {0}%",
            ["hud.fever_active_fmt"] = "FEVER x3! ({0} LEFT)",
            ["hud.combo_idle"] = "COMBO x0",
            ["hud.combo_ready"] = "STREAK READY",
            ["hud.combo_fmt"] = "COMBO x{0}",
            ["hud.gravity_banner"] = "GRAVITY MODE  |  BLOCKS FALL & CASCADE!",
            ["hud.daily_banner_fmt"] = "DAILY {0}  |  SCORE {1} / {2}",

            // Level Objective HUD
            ["obj.lvl_fmt"] = "LVL {0}",
            ["obj.score_fmt"] = "SCORE {0}/{1}",
            ["obj.gems_fmt"] = "GEMS {0}/{1}",
            ["obj.ice_fmt"] = "ICE {0} LEFT",
            ["obj.boss_hp_fmt"] = "BOSS HP: {0}",
            ["obj.boss_ko"] = "BOSS KO!",

            // Boosters & Targeting UX
            ["booster.rotate"] = "ROTATE 90°",
            ["booster.refresh"] = "REFRESH",
            ["booster.laser"] = "LASER +",
            ["booster.free_fmt"] = "FREE x{0}",
            ["booster.cancel"] = "CANCEL",
            ["booster.target_rotate"] = "TAP A GLOWING PIECE TO ROTATE 90°",
            ["booster.target_rotate_tip"] = "TIP: TAP ANY GLOWING PIECE BELOW TO ROTATE 90°!",
            ["booster.target_laser"] = "TAP ANY BOARD CELL TO FIRE CROSS LASER (+)",
            ["booster.target_laser_tip"] = "TIP: TAP 1 CELL TO CLEAR ITS ENTIRE ROW + COLUMN (+)",
            ["booster.tip_refresh"] = "TIP: NEW SOLVABLE PIECES SPAWNED!",
            ["booster.need_gold_fmt"] = "NEED {0} GOLD!",
            ["booster.symmetric"] = "ALREADY SYMMETRIC!",
            ["booster.empty_cross"] = "ROW & COLUMN EMPTY!",
            ["booster.rotated_popup"] = "ROTATED 90°!",
            ["booster.refreshed_popup"] = "TRAY REFRESHED!",
            ["booster.laser_popup"] = "CROSS LASER +!",

            // Gameplay Feedback Popups
            ["fx.fever_splash"] = "FEVER SPLASH!",
            ["fx.fever_mode"] = "FEVER MODE x3!",
            ["fx.jelly_burst"] = "JELLY BURST!",
            ["fx.bomb_defused"] = "BOMB DEFUSED!",
            ["fx.boss_defeated"] = "BOSS DEFEATED!",
            ["fx.boss_bonk"] = "BONK! -1 HP",
            ["fx.frost"] = "FROST!",
            ["fx.bomb_exploded"] = "COUNTDOWN BOMB EXPLODED!",
            ["fx.no_moves"] = "NO MOVES LEFT",

            // Interactive 3-Step Tutorial
            ["tut.step_fmt"] = "STEP {0}/3",
            ["tut.skip"] = "SKIP",
            ["tut.next"] = "NEXT",
            ["tut.got_it"] = "GOT IT!",
            ["tut.hold_ptr"] = "HOLD",
            ["tut.step1"] = "DRAG A PIECE ONTO THE BOARD TO CLEAR LINES",
            ["tut.step2"] = "DROP A PIECE INTO HOLD TO SAVE OR SWAP IT",
            ["tut.step3"] = "USE BOOSTERS & CHAIN CLEARS FOR FEVER x3!",

            // Settings Modal
            ["settings.title"] = "SETTINGS",
            ["settings.close"] = "CLOSE",
            ["settings.sfx"] = "SOUND EFFECTS (SFX)",
            ["settings.music"] = "COZY LO-FI MUSIC",
            ["settings.shake"] = "SCREEN SHAKE / HAPTICS",
            ["settings.autohint"] = "AUTO-HINT (6S IDLE)",
            ["settings.language"] = "LANGUAGE",
            ["settings.lang_value"] = "ENGLISH",
            ["settings.on"] = "ON",
            ["settings.off"] = "OFF",
            ["settings.replay_tut"] = "REPLAY TUTORIAL",
            ["settings.reset"] = "RESET PROGRESS",
            ["settings.reset_confirm"] = "TAP AGAIN TO CONFIRM RESET",

            // Shop Modal
            ["shop.title"] = "GOLD SHOP",
            ["shop.gold_fmt"] = "{0} GOLD",
            ["shop.close"] = "CLOSE",
            ["shop.tab_skins"] = "BLOCK SKINS",
            ["shop.tab_themes"] = "BOARD THEMES",
            ["shop.equipped"] = "EQUIPPED",
            ["shop.equip"] = "EQUIP",
            ["shop.buy_fmt"] = "BUY {0} G",
            ["shop.room_bonus"] = "ROOM BONUS",
            ["shop.theme_room_req_fmt"] = "COMPLETE {0}",
            ["shop.equipped_msg_fmt"] = "EQUIPPED {0}!",

            // Phase 10.6: Bilingual Shop Catalog (4 Skins & 8 Themes)
            ["shop.skin.jelly_classic.name"] = "Jelly Classic",
            ["shop.skin.jelly_classic.sub"] = "Glossy vibrant jelly cubes",
            ["shop.skin.candy_gummy.name"] = "Candy Gummy",
            ["shop.skin.candy_gummy.sub"] = "Pastel sugar-coated & extra bouncy",
            ["shop.skin.sushi_bento.name"] = "Sushi Bento",
            ["shop.skin.sushi_bento.sub"] = "Salmon, Nori, Tamago, Avocado & Tuna",
            ["shop.skin.cozy_cats.name"] = "Cozy Cats",
            ["shop.skin.cozy_cats.sub"] = "Cute pastel kitty-face tiles",

            ["shop.theme.default_theme.name"] = "Twilight Jelly",
            ["shop.theme.default_theme.sub"] = "Deep indigo twilight glow",
            ["shop.theme.sunny_pastel.name"] = "Sunny Pastel",
            ["shop.theme.sunny_pastel.sub"] = "Warm sky & cream with coral frame",
            ["shop.theme.sakura_izakaya.name"] = "Sakura Izakaya",
            ["shop.theme.sakura_izakaya.sub"] = "Warm cedar wood & cherry blossoms",
            ["shop.theme.midnight_neon.name"] = "Midnight Neon",
            ["shop.theme.midnight_neon.sub"] = "OLED dark mode with electric accents",
            ["shop.theme.cozy_studio.name"] = "Cozy Studio",
            ["shop.theme.cozy_studio.sub"] = "Warm sage loft & amber lamp glow",
            ["shop.theme.cozy_studio.req"] = "COMPLETE ROOM 1",
            ["shop.theme.sakura_bar.name"] = "Sakura Bar",
            ["shop.theme.sakura_bar.sub"] = "Lantern-lit hinoki wood & gold",
            ["shop.theme.sakura_bar.req"] = "COMPLETE ROOM 2",
            ["shop.theme.ocean_breeze.name"] = "Ocean Breeze",
            ["shop.theme.ocean_breeze.sub"] = "Room 3 Bonus  •  Sunset coast",
            ["shop.theme.ocean_breeze.req"] = "COMPLETE ROOM 3",
            ["shop.theme.starlight_galaxy.name"] = "Starlight Galaxy",
            ["shop.theme.starlight_galaxy.sub"] = "Room 4 Bonus  •  Aurora cosmos",
            ["shop.theme.starlight_galaxy.req"] = "COMPLETE ROOM 4",

            // Room Decor Modal
            ["room.title"] = "DECOR ROOM",
            ["room.stars_fmt"] = "{0} STARS",
            ["room.close"] = "CLOSE",
            ["room.placed"] = "PLACED!",
            ["room.unlock_fmt"] = "UNLOCK ({0} STARS)",
            ["room.cost_fmt"] = "{0} STARS",
            ["room.need_stars_fmt"] = "NEED {0} STARS! PLAY LEVELS TO EARN MORE.",
            ["room.placed_msg_fmt"] = "PLACED {0}!",
            ["room.complete_msg_fmt"] = "ROOM COMPLETE! +{0} GOLD & {1} UNLOCKED!",
            ["room.progress_done_fmt"] = "{0} COMPLETE!  •  +{1}G & {2} UNLOCKED",
            ["room.progress_fmt"] = "PROGRESS {0}/6  •  COMPLETE FOR +{1}G + {2}",

            // Game Over & Level Result Modals
            ["gameover.title"] = "OUT OF MOVES",
            ["gameover.score"] = "FINAL SCORE",
            ["gameover.best"] = "BEST",
            ["gameover.gold"] = "GOLD EARNED",
            ["gameover.new_best"] = "NEW BEST!",
            ["gameover.play_again"] = "PLAY AGAIN",
            ["result.home"] = "HOME",
            ["result.win_fmt"] = "LEVEL {0} CLEAR!",
            ["result.new_stars_fmt"] = "+{0} NEW STAR(S)!",
            ["result.well_played"] = "WELL PLAYED!",
            ["result.gold_fmt"] = "+{0} GOLD",
            ["result.next_level"] = "NEXT LEVEL",
            ["result.replay_lvl_fmt"] = "REPLAY LVL {0}",
            ["result.fail_fmt"] = "LEVEL {0} FAILED",
            ["result.try_again"] = "TRY AGAIN",
            ["result.retry_level"] = "RETRY LEVEL",
            ["result.daily_win"] = "DAILY COMPLETE!",
            ["result.daily_streak_fmt"] = "{0}  •  STREAK: {1} DAY(S)",
            ["result.daily_replay_sub_fmt"] = "{0}  •  REPLAY HIGH SCORE!",
            ["result.daily_claimed"] = "DAILY REWARD CLAIMED",
            ["result.daily_title"] = "DAILY CHALLENGE",
            ["result.daily_goal_fmt"] = "{0}  •  GOAL: {1}",
            ["result.try_same_seed"] = "TRY SAME SEED",
            ["result.retry_daily"] = "RETRY DAILY",
            ["result.stars_fmt"] = "{0} / 3 STARS",
            ["result.bonus_stars_fmt"] = "+{0} BONUS STARS",

            // Phase 9B: Revive / Second Chance
            ["revive.title"] = "SECOND CHANCE?",
            ["revive.subtitle"] = "Clear the center 4x4 + fresh 3 pieces!",
            ["revive.subtitle_free_only"] = "You still have a FREE Booster ready to save this run!",
            ["revive.btn_fmt"] = "REVIVE ({0} G)",
            ["revive.need_gold_fmt"] = "NEED {0} G  (HAVE {1} G)",
            ["revive.use_free_booster"] = "USE FREE BOOSTER",
            ["revive.free_booster_popup"] = "USE A FREE BOOSTER TO CONTINUE!",
            ["revive.no_thanks"] = "NO THANKS",
            ["revive.popup"] = "SECOND CHANCE!",

            // Phase 9B: Daily Quests & Repeatable Star Chest
            ["menu.quests_chest"] = "QUESTS & CHEST",
            ["quests.title"] = "QUESTS & STAR CHEST",
            ["quests.close"] = "CLOSE",
            ["quests.chest_title"] = "STAR CHEST  •  +120 GOLD",
            ["quests.chest_progress_fmt"] = "{0} / {1} STARS  (TOTAL: {2})",
            ["quests.chest_next_fmt"] = "NEXT CHEST AT {0} STARS",
            ["quests.chest_claim_fmt"] = "OPEN CHEST (+{0} G)",
            ["quests.chest_locked"] = "EARN STARS IN LEVELS",
            ["quests.chest_claimed_msg_fmt"] = "STAR CHEST OPENED! +{0} GOLD!",
            ["quests.daily_header"] = "TODAY'S DAILY QUESTS",
            ["quests.q1_title"] = "Clear 10 Lines",
            ["quests.q2_title"] = "Hit Combo x2+ (3 Times)",
            ["quests.q3_title"] = "Win 1 Level or Play 15 Moves",
            ["quests.claim_fmt"] = "CLAIM +{0} G",
            ["quests.claimed"] = "CLAIMED!",
            ["quests.in_progress"] = "IN PROGRESS",
            ["quests.claimed_msg_fmt"] = "QUEST CLAIMED! +{0} GOLD!",

            // Phase 9B: 4-Room Decor Navigation & Names
            ["room.prev"] = "< PREV",
            ["room.next"] = "NEXT >",
            ["room.page_fmt"] = "ROOM {0} / {1}  •  {2}",
            ["room.name.cozy_jelly_studio"] = "Cozy Jelly Studio",
            ["room.name.sakura_sushi_bar"] = "Sakura Sushi Bar",
            ["room.name.ocean_cafe"] = "Ocean Rooftop Café",
            ["room.name.starlight_lab"] = "Starlight Observatory",
            ["room.theme.cozy_studio"] = "Cozy Studio Theme",
            ["room.theme.sakura_bar"] = "Sakura Bar Theme",
            ["room.theme.ocean_breeze"] = "Ocean Breeze Theme",
            ["room.theme.starlight_galaxy"] = "Starlight Galaxy Theme",

            // Phase 10.6: Bilingual Room Decor Items (24 Items across Rooms 1-4)
            ["room.item.studio_rug"] = "Pastel Rug",
            ["room.item.studio_sofa"] = "Plush Sofa",
            ["room.item.studio_desk"] = "Desk & Monitor",
            ["room.item.studio_plant"] = "Potted Monstera",
            ["room.item.studio_lamp"] = "Warm Floor Lamp",
            ["room.item.studio_cat"] = "Sleeping Cat",
            ["room.item.bar_tatami"] = "Tatami Mat",
            ["room.item.bar_window"] = "Blossom Window",
            ["room.item.bar_counter"] = "Hinoki Counter",
            ["room.item.bar_lanterns"] = "Paper Lanterns",
            ["room.item.bar_platter"] = "Sushi Platter",
            ["room.item.bar_maneki"] = "Lucky Maneki",
            ["room.item.cafe_deck"] = "Teak Deck Rug",
            ["room.item.cafe_umbrella"] = "Coastal Parasol",
            ["room.item.cafe_table"] = "Espresso Table",
            ["room.item.cafe_bar"] = "Tiki Gelato Bar",
            ["room.item.cafe_palms"] = "Potted Palm",
            ["room.item.cafe_lights"] = "Bistro Fairy Lights",
            ["room.item.star_rug"] = "Nebula Carpet",
            ["room.item.star_dome"] = "Aurora Dome Window",
            ["room.item.star_desk"] = "Astro Chart Desk",
            ["room.item.star_telescope"] = "Brass Telescope",
            ["room.item.star_orrery"] = "Glowing Orrery",
            ["room.item.star_cat"] = "Astro Kitty",

            // Phase 9B: Share / Copy Score Card
            ["share.btn"] = "SHARE SCORE",
            ["share.copied"] = "COPIED!",
            ["share.endless_fmt"] = "JellyBlockBlast [Endless] Score: {0} | Best: {1} | Can you beat me?",
            ["share.gravity_fmt"] = "JellyBlockBlast [Gravity Mode] Score: {0} | Best: {1} | Cascade master!",
            ["share.daily_fmt"] = "JellyBlockBlast [Daily {0}] Score: {1} | Streak: {2} day(s)!"
        };

        private static readonly Dictionary<string, string> ViTable = new Dictionary<string, string>(160)
        {
            // Main Menu & Level Select
            ["menu.subtitle"] = "GIẢI ĐỐ 8×8  •  120 MÀN  •  COMBO ĐẶC BIỆT",
            ["menu.gold"] = "VÀNG",
            ["menu.stars"] = "SAO",
            ["menu.set"] = "CÀI ĐẶT",
            ["menu.level_mode_fmt"] = "CHƠI MÀN  (MÀN {0})",
            ["menu.levels"] = "CHỌN MÀN",
            ["menu.endless"] = "VÔ TẬN",
            ["menu.gravity"] = "TRỌNG LỰC",
            ["menu.daily_fmt"] = "THỬ THÁCH NGÀY  •  {0}",
            ["menu.daily_streak_fmt"] = "THỬ THÁCH NGÀY  •  {0}  (CHUỖI {1})",
            ["menu.daily_done"] = "ĐÃ XONG!",
            ["menu.decor"] = "TRANG TRÍ",
            ["menu.new_badge"] = "MỚI!",
            ["menu.shop"] = "CỬA HÀNG",
            ["lvlselect.title"] = "CHỌN MÀN CHƠI",
            ["lvlselect.close"] = "ĐÓNG",
            ["lvlselect.prev"] = "< TRƯỚC",
            ["lvlselect.next"] = "SAU >",
            ["lvlselect.page_fmt"] = "TRANG {0} / {1}  •  MÀN {2}-{3}",
            ["lvlselect.lvl_fmt"] = "MÀN {0}",
            ["lvlselect.locked"] = "KHÓA",
            ["lvlselect.boss"] = "TRÙM",
            ["lvlselect.stars_fmt"] = "{0}/3 SAO",
            ["lvlselect.zero_stars"] = "0/3",

            // HUD & Stats
            ["hud.home"] = "MENU",
            ["hud.best"] = "KỶ LỤC",
            ["hud.goal"] = "MỤC TIÊU",
            ["hud.goal3star"] = "MỐC 3 SAO",
            ["hud.score"] = "ĐIỂM",
            ["hud.gold"] = "VÀNG",
            ["hud.shop"] = "SHOP",
            ["hud.new"] = "VÁN MỚI",
            ["hud.set"] = "CÀI ĐẶT",
            ["hud.hold"] = "CẤT KHỐI",
            ["hud.drop_here"] = "THẢ VÀO\nĐÂY",
            ["hud.fever"] = "SỐT KẸO",
            ["hud.fever_pct_fmt"] = "SỐT KẸO {0}%",
            ["hud.fever_active_fmt"] = "SỐT KẸO x3! (CÒN {0})",
            ["hud.combo_idle"] = "COMBO x0",
            ["hud.combo_ready"] = "SẴN SÀNG",
            ["hud.combo_fmt"] = "COMBO x{0}",
            ["hud.gravity_banner"] = "CHẾ ĐỘ TRỌNG LỰC  |  KHỐI RƠI LIÊN HOÀN!",
            ["hud.daily_banner_fmt"] = "HẰNG NGÀY {0}  |  ĐIỂM {1} / {2}",

            // Level Objective HUD
            ["obj.lvl_fmt"] = "MÀN {0}",
            ["obj.score_fmt"] = "ĐIỂM {0}/{1}",
            ["obj.gems_fmt"] = "NGỌC {0}/{1}",
            ["obj.ice_fmt"] = "CÒN {0} BĂNG",
            ["obj.boss_hp_fmt"] = "MÁU TRÙM: {0}",
            ["obj.boss_ko"] = "HẠ TRÙM!",

            // Boosters & Targeting UX
            ["booster.rotate"] = "XOAY 90°",
            ["booster.refresh"] = "ĐỔI KHỐI",
            ["booster.laser"] = "LASER +",
            ["booster.free_fmt"] = "MIỄN PHÍ x{0}",
            ["booster.cancel"] = "HỦY",
            ["booster.target_rotate"] = "CHẠM KHỐI ĐANG SÁNG ĐỂ XOAY 90°",
            ["booster.target_rotate_tip"] = "MẸO: CHẠM KHỐI ĐANG LẮC BÊN DƯỚI ĐỂ XOAY 90°!",
            ["booster.target_laser"] = "CHẠM Ô TRÊN BÀN ĐỂ BẮN TIA LASER CHỮ THẬP (+)",
            ["booster.target_laser_tip"] = "MẸO: CHẠM 1 Ô ĐỂ QUÉT CẢ HÀNG NGANG + CỘT DỌC (+)",
            ["booster.tip_refresh"] = "MẸO: ĐÃ ĐỔI 3 KHỐI MỚI DỄ ĐẶT HƠN!",
            ["booster.need_gold_fmt"] = "CẦN {0} VÀNG!",
            ["booster.symmetric"] = "KHỐI ĐỐI XỨNG RỒI!",
            ["booster.empty_cross"] = "HÀNG & CỘT ĐANG TRỐNG!",
            ["booster.rotated_popup"] = "ĐÃ XOAY 90°!",
            ["booster.refreshed_popup"] = "ĐÃ ĐỔI KHỐI!",
            ["booster.laser_popup"] = "TIA LASER +!",

            // Gameplay Feedback Popups
            ["fx.fever_splash"] = "NỔ SỐT KẸO!",
            ["fx.fever_mode"] = "SỐT KẸO x3!",
            ["fx.jelly_burst"] = "NỔ CỤM THẠCH!",
            ["fx.bomb_defused"] = "GỠ BOM!",
            ["fx.boss_defeated"] = "HẠ GỤC TRÙM!",
            ["fx.boss_bonk"] = "BỐP! -1 MÁU",
            ["fx.frost"] = "ĐÓNG BĂNG!",
            ["fx.bomb_exploded"] = "BOM HẸN GIỜ ĐÃ NỔ!",
            ["fx.no_moves"] = "HẾT NƯỚC ĐI",

            // Interactive 3-Step Tutorial
            ["tut.step_fmt"] = "BƯỚC {0}/3",
            ["tut.skip"] = "BỎ QUA",
            ["tut.next"] = "TIẾP",
            ["tut.got_it"] = "HIỂU RỒI!",
            ["tut.hold_ptr"] = "CẤT",
            ["tut.step1"] = "KÉO KHỐI VÀO BÀN CỜ ĐỂ XẾP ĐẦY HÀNG / CỘT",
            ["tut.step2"] = "THẢ KHỐI VÀO Ô CẤT ĐỂ GIỮ HOẶC ĐỔI KHỐI",
            ["tut.step3"] = "DÙNG TRỢ GIÚP & ĂN LIÊN TIẾP BẬT SỐT KẸO x3!",

            // Settings Modal
            ["settings.title"] = "CÀI ĐẶT",
            ["settings.close"] = "ĐÓNG",
            ["settings.sfx"] = "HIỆU ỨNG ÂM THANH",
            ["settings.music"] = "NHẠC NỀN LO-FI",
            ["settings.shake"] = "RUNG MÀN HÌNH",
            ["settings.autohint"] = "GỢI Ý TỰ ĐỘNG (6 GIÂY)",
            ["settings.language"] = "NGÔN NGỮ",
            ["settings.lang_value"] = "TIẾNG VIỆT",
            ["settings.on"] = "BẬT",
            ["settings.off"] = "TẮT",
            ["settings.replay_tut"] = "XEM LẠI HƯỚNG DẪN",
            ["settings.reset"] = "XÓA TIẾN TRÌNH",
            ["settings.reset_confirm"] = "CHẠM LẦN NỮA ĐỂ XÁC NHẬN XÓA",

            // Shop Modal
            ["shop.title"] = "CỬA HÀNG",
            ["shop.gold_fmt"] = "{0} VÀNG",
            ["shop.close"] = "ĐÓNG",
            ["shop.tab_skins"] = "SKIN KHỐI",
            ["shop.tab_themes"] = "NỀN BÀN CỜ",
            ["shop.equipped"] = "ĐANG DÙNG",
            ["shop.equip"] = "TRANG BỊ",
            ["shop.buy_fmt"] = "MUA {0} G",
            ["shop.room_bonus"] = "THƯỞNG PHÒNG",
            ["shop.theme_room_req_fmt"] = "XONG {0}",
            ["shop.equipped_msg_fmt"] = "ĐÃ CHỌN {0}!",

            // Phase 10.6: Bilingual Shop Catalog (4 Skins & 8 Themes)
            ["shop.skin.jelly_classic.name"] = "Thạch Cổ Điển",
            ["shop.skin.jelly_classic.sub"] = "Khối thạch trong bóng rực rỡ",
            ["shop.skin.candy_gummy.name"] = "Kẹo Dẻo Ngọt",
            ["shop.skin.candy_gummy.sub"] = "Kẹo phủ đường pastel nảy cực êm",
            ["shop.skin.sushi_bento.name"] = "Hộp Sushi Bento",
            ["shop.skin.sushi_bento.sub"] = "Cá hồi, rong biển, trứng cuộn & bơ",
            ["shop.skin.cozy_cats.name"] = "Mèo Mũm Mĩm",
            ["shop.skin.cozy_cats.sub"] = "Khối mặt mèo pastel siêu dễ thương",

            ["shop.theme.default_theme.name"] = "Thạch Hoàng Hôn",
            ["shop.theme.default_theme.sub"] = "Ánh chạng vạng tím dịu mắt",
            ["shop.theme.sunny_pastel.name"] = "Nắng Pastel",
            ["shop.theme.sunny_pastel.sub"] = "Trời ấm kem mịn & khung san hô",
            ["shop.theme.sakura_izakaya.name"] = "Quán Hoa Anh Đào",
            ["shop.theme.sakura_izakaya.sub"] = "Gỗ tuyết tùng ấm & cánh anh đào",
            ["shop.theme.midnight_neon.name"] = "Đêm Neon",
            ["shop.theme.midnight_neon.sub"] = "Nền tối OLED cùng đường sáng neon",
            ["shop.theme.cozy_studio.name"] = "Studio Ấm Cúng",
            ["shop.theme.cozy_studio.sub"] = "Gác xép xanh dịu & ánh đèn hổ phách",
            ["shop.theme.cozy_studio.req"] = "XONG PHÒNG 1",
            ["shop.theme.sakura_bar.name"] = "Quán Sushi Đèn Lồng",
            ["shop.theme.sakura_bar.sub"] = "Gỗ hinoki ánh đèn lồng & sắc vàng",
            ["shop.theme.sakura_bar.req"] = "XONG PHÒNG 2",
            ["shop.theme.ocean_breeze.name"] = "Gió Biển Hoàng Hôn",
            ["shop.theme.ocean_breeze.sub"] = "Thưởng Phòng 3  •  Bờ biển hoàng hôn",
            ["shop.theme.ocean_breeze.req"] = "XONG PHÒNG 3",
            ["shop.theme.starlight_galaxy.name"] = "Ngân Hà Ánh Sao",
            ["shop.theme.starlight_galaxy.sub"] = "Thưởng Phòng 4  •  Cực quang vũ trụ",
            ["shop.theme.starlight_galaxy.req"] = "XONG PHÒNG 4",

            // Room Decor Modal
            ["room.title"] = "TRANG TRÍ PHÒNG",
            ["room.stars_fmt"] = "{0} SAO",
            ["room.close"] = "ĐÓNG",
            ["room.placed"] = "ĐÃ ĐẶT!",
            ["room.unlock_fmt"] = "MỞ ({0} SAO)",
            ["room.cost_fmt"] = "{0} SAO",
            ["room.need_stars_fmt"] = "CẦN {0} SAO! HÃY CHƠI MÀN ĐỂ NHẬN THÊM.",
            ["room.placed_msg_fmt"] = "ĐÃ ĐẶT {0}!",
            ["room.complete_msg_fmt"] = "HOÀN THÀNH PHÒNG! +{0} VÀNG & MỞ KHÓA {1}!",
            ["room.progress_done_fmt"] = "HOÀN THÀNH {0}!  •  +{1}G & MỞ {2}",
            ["room.progress_fmt"] = "TIẾN ĐỘ {0}/6  •  ĐỦ BỘ NHẬN +{1}G + {2}",

            // Game Over & Level Result Modals
            ["gameover.title"] = "HẾT NƯỚC ĐI",
            ["gameover.score"] = "TỔNG ĐIỂM",
            ["gameover.best"] = "KỶ LỤC",
            ["gameover.gold"] = "VÀNG NHẬN",
            ["gameover.new_best"] = "KỶ LỤC MỚI!",
            ["gameover.play_again"] = "CHƠI LẠI",
            ["result.home"] = "MENU",
            ["result.win_fmt"] = "THẮNG MÀN {0}!",
            ["result.new_stars_fmt"] = "+{0} SAO MỚI!",
            ["result.well_played"] = "XUẤT SẮC!",
            ["result.gold_fmt"] = "+{0} VÀNG",
            ["result.next_level"] = "MÀN TIẾP",
            ["result.replay_lvl_fmt"] = "CHƠI LẠI MÀN {0}",
            ["result.fail_fmt"] = "THUA MÀN {0}",
            ["result.try_again"] = "THỬ LẠI NHÉ",
            ["result.retry_level"] = "CHƠI LẠI MÀN",
            ["result.daily_win"] = "HOÀN THÀNH NGÀY!",
            ["result.daily_streak_fmt"] = "{0}  •  CHUỖI: {1} NGÀY",
            ["result.daily_replay_sub_fmt"] = "{0}  •  PHÁ KỶ LỤC NGÀY!",
            ["result.daily_claimed"] = "ĐÃ NHẬN THƯỞNG HÔM NAY",
            ["result.daily_title"] = "THỬ THÁCH NGÀY",
            ["result.daily_goal_fmt"] = "{0}  •  MỤC TIÊU: {1}",
            ["result.try_same_seed"] = "THỬ LẠI CÙNG ĐỀ",
            ["result.retry_daily"] = "CHƠI LẠI",
            ["result.stars_fmt"] = "{0} / 3 SAO",
            ["result.bonus_stars_fmt"] = "+{0} SAO THƯỞNG",

            // Phase 9B: Revive / Second Chance
            ["revive.title"] = "CƠ HỘI THỨ 2?",
            ["revive.subtitle"] = "Dọn sạch 4x4 giữa bàn + 3 khối mới!",
            ["revive.subtitle_free_only"] = "Bạn vẫn còn Booster MIỄN PHÍ để cứu ván chơi này!",
            ["revive.btn_fmt"] = "CỨU BÀN ({0} G)",
            ["revive.need_gold_fmt"] = "CẦN {0} G  (ĐANG CÓ {1} G)",
            ["revive.use_free_booster"] = "DÙNG BOOSTER MIỄN PHÍ",
            ["revive.free_booster_popup"] = "DÙNG BOOSTER MIỄN PHÍ ĐỂ TIẾP TỤC!",
            ["revive.no_thanks"] = "KHÔNG, CẢM ƠN",
            ["revive.popup"] = "CỨU BÀN THÀNH CÔNG!",

            // Phase 9B: Daily Quests & Repeatable Star Chest
            ["menu.quests_chest"] = "NHIỆM VỤ & RƯƠNG",
            ["quests.title"] = "NHIỆM VỤ & RƯƠNG SAO",
            ["quests.close"] = "ĐÓNG",
            ["quests.chest_title"] = "RƯƠNG SAO  •  +120 VÀNG",
            ["quests.chest_progress_fmt"] = "{0} / {1} SAO  (TỔNG: {2})",
            ["quests.chest_next_fmt"] = "RƯƠNG KẾ TIẾP Ở MỐC {0} SAO",
            ["quests.chest_claim_fmt"] = "MỞ RƯƠNG (+{0} G)",
            ["quests.chest_locked"] = "KIẾM SAO Ở CHẾ ĐỘ MÀN",
            ["quests.chest_claimed_msg_fmt"] = "ĐÃ MỞ RƯƠNG SAO! +{0} VÀNG!",
            ["quests.daily_header"] = "NHIỆM VỤ HẰNG NGÀY",
            ["quests.q1_title"] = "Xóa 10 hàng / cột",
            ["quests.q2_title"] = "Đạt Combo x2+ (3 lần)",
            ["quests.q3_title"] = "Thắng 1 màn hoặc đặt 15 khối",
            ["quests.claim_fmt"] = "NHẬN +{0} G",
            ["quests.claimed"] = "ĐÃ NHẬN!",
            ["quests.in_progress"] = "ĐANG LÀM",
            ["quests.claimed_msg_fmt"] = "ĐÃ NHẬN THƯỞNG! +{0} VÀNG!",

            // Phase 9B: 4-Room Decor Navigation & Names
            ["room.prev"] = "< TRƯỚC",
            ["room.next"] = "SAU >",
            ["room.page_fmt"] = "PHÒNG {0} / {1}  •  {2}",
            ["room.name.cozy_jelly_studio"] = "Studio Thạch Ấm Cúng",
            ["room.name.sakura_sushi_bar"] = "Quán Sushi Hoa Anh Đào",
            ["room.name.ocean_cafe"] = "Café Sân Thượng Biển",
            ["room.name.starlight_lab"] = "Đài Thiên Văn Ánh Sao",
            ["room.theme.cozy_studio"] = "Nền Studio Ấm",
            ["room.theme.sakura_bar"] = "Nền Quán Sakura",
            ["room.theme.ocean_breeze"] = "Nền Gió Biển",
            ["room.theme.starlight_galaxy"] = "Nền Ngân Hà Sao",

            // Phase 10.6: Bilingual Room Decor Items (24 Items across Rooms 1-4)
            ["room.item.studio_rug"] = "Thảm Pastel",
            ["room.item.studio_sofa"] = "Ghế Sofa Êm",
            ["room.item.studio_desk"] = "Bàn & Màn Hình",
            ["room.item.studio_plant"] = "Chậu Trầu Bà",
            ["room.item.studio_lamp"] = "Đèn Đứng Ấm",
            ["room.item.studio_cat"] = "Mèo Ngủ Trưa",
            ["room.item.bar_tatami"] = "Chiếu Tatami",
            ["room.item.bar_window"] = "Cửa Sổ Anh Đào",
            ["room.item.bar_counter"] = "Quầy Gỗ Hinoki",
            ["room.item.bar_lanterns"] = "Đèn Lồng Giấy",
            ["room.item.bar_platter"] = "Đĩa Sushi Tươi",
            ["room.item.bar_maneki"] = "Mèo Thần Tài",
            ["room.item.cafe_deck"] = "Thảm Sàn Gỗ",
            ["room.item.cafe_umbrella"] = "Ô Che Biển",
            ["room.item.cafe_table"] = "Bàn Cà Phê",
            ["room.item.cafe_bar"] = "Quầy Kem Tiki",
            ["room.item.cafe_palms"] = "Chậu Cọ Biển",
            ["room.item.cafe_lights"] = "Đèn Dây Lấp Lánh",
            ["room.item.star_rug"] = "Thảm Tinh Vân",
            ["room.item.star_dome"] = "Vòm Cực Quang",
            ["room.item.star_desk"] = "Bàn Bản Đồ Sao",
            ["room.item.star_telescope"] = "Kính Thiên Văn",
            ["room.item.star_orrery"] = "Mô Hình Hành Tinh",
            ["room.item.star_cat"] = "Mèo Phi Hành Gia",

            // Phase 9B: Share / Copy Score Card
            ["share.btn"] = "CHIA SẺ ĐIỂM",
            ["share.copied"] = "ĐÃ SAO CHÉP!",
            ["share.endless_fmt"] = "JellyBlockBlast [Vô Tận] Điểm: {0} | Kỷ lục: {1} | Phá kỷ lục này nhé!",
            ["share.gravity_fmt"] = "JellyBlockBlast [Trọng Lực] Điểm: {0} | Kỷ lục: {1} | Chuỗi rơi cực đã!",
            ["share.daily_fmt"] = "JellyBlockBlast [Thử Thách {0}] Điểm: {1} | Chuỗi: {2} ngày!"
        };

        public static void SetLanguage(string languageCode, bool notify = true)
        {
            string normalized = (!string.IsNullOrEmpty(languageCode) &&
                                 languageCode.StartsWith(LangVi, StringComparison.OrdinalIgnoreCase))
                ? LangVi
                : LangEn;

            bool changed = _currentLanguage != normalized;
            _currentLanguage = normalized;
            if (changed && notify)
            {
                OnLanguageChanged?.Invoke();
            }
        }

        public static void ToggleLanguage()
        {
            SetLanguage(_currentLanguage == LangVi ? LangEn : LangVi, notify: true);
        }

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            Dictionary<string, string> active = _currentLanguage == LangVi ? ViTable : EnTable;
            if (active.TryGetValue(key, out string val)) return val;
            if (EnTable.TryGetValue(key, out string fallback)) return fallback;
            return key;
        }

        public static string GetOrFallback(string key, string fallbackValue)
        {
            if (!string.IsNullOrEmpty(key))
            {
                Dictionary<string, string> active = _currentLanguage == LangVi ? ViTable : EnTable;
                if (active.TryGetValue(key, out string val)) return val;
                if (EnTable.TryGetValue(key, out string enVal)) return enVal;
            }
            return fallbackValue ?? string.Empty;
        }

        public static string Format(string key, object arg0)
        {
            return string.Format(Get(key), arg0);
        }

        public static string Format(string key, object arg0, object arg1)
        {
            return string.Format(Get(key), arg0, arg1);
        }

        public static string Format(string key, object arg0, object arg1, object arg2)
        {
            return string.Format(Get(key), arg0, arg1, arg2);
        }

        public static string Format(string key, object arg0, object arg1, object arg2, object arg3)
        {
            return string.Format(Get(key), arg0, arg1, arg2, arg3);
        }
    }
}
