using System;
using System.Collections.Generic;
using UnityEngine.UI;

namespace BikeRun
{
    public enum BikeRunLanguage
    {
        Vietnamese = 0,
        English = 1
    }

    /// <summary>
    /// Instant Zero-Latency Bilingual Manager (Tiếng Việt <-> English):
    /// - Translates dynamic strings via Tr(vi, en).
    /// - Auto-binds static uGUI Text labels created in BikeRunUI so toggling language inside Settings
    ///   instantly updates every panel, drawer, HUD badge, tutorial, handbook, and catalog item in 0ms!
    /// </summary>
    public static class BikeRunLocalization
    {
        private struct BoundStaticLabel
        {
            public Text Label;
            public string Vi;
            public string En;
        }

        private static readonly List<BoundStaticLabel> BoundLabels = new List<BoundStaticLabel>(160);

        // Complete Bidirectional Static UI Table (exact Vietnamese static label -> crisp Motorsport English)
        private static readonly Dictionary<string, string> StaticViToEn = new Dictionary<string, string>
        {
            // Lobby Top Bar Micro-Captions, Side Dock & Right Cards
            { "LỰC CHIẾN", "POWER" },
            { "SAO ĐẠT", "STARS" },
            { "BẢN VẼ", "BLUEPRINTS" },
            { "TIỀN XU", "COINS" },
            { "KHO XE", "BIKES" },
            { "ĐỘ XE", "TUNING" },
            { "TAY ĐUA", "RIDER" },
            { "CẨM NANG", "GUIDE ?" },
            { "CHIẾN XA ĐANG LÁI", "CURRENT RIDE" },
            { "ĐUA NGAY!", "RACE!" },
            { "ĐUA NGAY >>", "RACE NOW >>" },

            // Drawer Headers & Sub-Tabs
            { "XƯỞNG ĐỘ XE", "TUNING GARAGE" },
            { "KHO CHIẾN XA", "BIKE SHOWROOM" },
            { "TRANG PHỤC ĐUA", "RIDER STYLE" },
            { "6 PHỤ TÙNG", "6 PARTS" },
            { "12 CHIP", "12 CHIPS" },
            { "6 VŨ KHÍ", "6 WEAPONS" },

            // 6 Mechanical Parts (Titles & Subtitles)
            { "KHUNG XE", "AERO FRAME" },
            { "TỐC ĐỘ TỐI ĐA", "MAX TOP SPEED" },
            { "LỐP ĐUA", "PRO TIRES" },
            { "ĐỘ BÁM ĐƯỜNG", "CORNERING GRIP" },
            { "HỘP SỐ", "DRIVETRAIN" },
            { "GIA TỐC ĐỀ-PA", "LAUNCH ACCEL" },
            { "BÌNH NITRO", "NITRO TANK" },
            { "TỐC ĐỘ PHẢN LỰC", "OVERDRIVE POWER" },
            { "PHUỘC NHÚN", "SUSPENSION" },
            { "LỰC BẬT DỐC PHÓNG", "RAMP JUMP BOOST" },
            { "PHANH ĐĨA", "DISC BRAKES" },
            { "LINH HOẠT ÔM CUA", "APEX CARVING" },

            // 6 Arsenal Weapon Titles (also refreshed dynamically in RefreshArsenalLab)
            { "NAM CHÂM HÚT XU", "COIN MAGNET" },
            { "KHIÊN NĂNG LƯỢNG", "ENERGY SHIELD" },
            { "BÚA CHIẾN NÉM", "CRASH HAMMER" },
            { "BOM BĂNG CHẬM", "CRYO SLOW BOMB" },
            { "VÒM SÉT EMP", "EMP SHOCKWAVE" },
            { "HÓA VÀNG 24K", "24K OVERCLOCK" },

            // Bike Showroom Stat Bars
            { "TỐC ĐỘ", "SPEED" },
            { "GIA TỐC", "ACCEL" },
            { "BÁM CUA", "GRIP" },
            { "NITRO", "NITRO" },

            // Rider Wardrobe
            { "NHÂN VẬT", "CHARACTER" },
            { "ĐỔI NGƯỜI", "SWAP RIDER" },
            { "MŨ ĐUA", "HELMET" },
            { "KÍNH ĐUA", "VISOR" },
            { "BALO", "BACKPACK" },
            { "ÁO ĐẤU", "JERSEY" },

            // Racing HUD Static Badges & Hints
            { "NƯỚC RÚT 150M CUỐI!", "FINAL 150M SPRINT!" },
            { "NÚP GIÓ!", "SLIPSTREAM!" },
            { "GIỮ ĐỂ TĂNG TỐC • TRƯỢT NGANG ĐỂ LÁI & NÉ ĐÒN!", "HOLD TO ACCELERATE • SLIDE LEFT/RIGHT TO STEER!" },

            // Championship Podium Stat Tiles & Headers
            { "THỜI GIAN", "RACE TIME" },
            { "HẠ GỤC", "TAKEDOWNS" },
            { "HẠ ĐỐI THỦ", "TAKEDOWNS" },
            { "COMBO ĐỈNH", "MAX COMBO" },
            { "LỰC CHIẾN XE", "BIKE POWER" },
            { "ĐIỂM KỸ NĂNG", "STUNT SCORE" },
            { "THƯỞNG CHẶNG ĐUA", "RACE REWARDS" },
            { "GIẢI ĐẤU & RƯƠNG CHƯƠNG", "LEAGUE & GEAR CHEST" },

            // Tutorial Coach & Handbook Modal Buttons
            { "HƯỚNG DẪN TÂN THỦ", "ROOKIE COACH" },
            { "BỎ QUA HD", "SKIP GUIDE" },
            { "BẬT LẠI HD TƯƠNG TÁC", "REPLAY TUTORIAL" },
            { "ĐÃ HIỂU! VÀO ĐUA NGAY >>", "GOT IT! LET'S RACE >>" },

            // Dedicated Settings & Pause Screen
            { "CÀI ĐẶT HỆ THỐNG", "SYSTEM SETTINGS" },
            { "TẠM DỪNG & CÀI ĐẶT", "PAUSED & SETTINGS" },
            { "NGÔN NGỮ HIỂN THỊ", "LANGUAGE / NGÔN NGỮ" },
            { "ÂM LƯỢNG HIỆU ỨNG", "SFX VOLUME" },
            { "ĐỘNG CƠ & TIẾNG GIÓ", "ENGINE & WIND" },
            { "ĐỘ NHẠY TAY LÁI", "STEER SENSITIVITY" },
            { "ĐỒ HỌA & KHUNG HÌNH", "GRAPHICS & FPS" },
            { "RUNG CHẤN VA CHẠM", "CAMERA SHAKE" },
            { "CHẾ ĐỘ LÁI XE", "DRIVING CONTROLS" },
            { "THANH DẪN HƯỚNG LÁI", "STEER GUIDE BAR" },
            { "BIKER RUN 3D PRO • BẢN SONG NGỮ ANH-VIỆT • TỰ ĐỘNG LƯU", "BIKER RUN 3D PRO • EN/VI BILINGUAL • AUTO-SAVE ENABLED" },
            { "BẬT LẠI HƯỚNG DẪN", "REPLAY TUTORIAL" },
            { "ĐẶT LẠI TIẾN TRÌNH", "RESET PROGRESS" },
            { "LƯU & ĐÓNG CÀI ĐẶT", "SAVE & CLOSE" },
            { "VỀ SẢNH CHÍNH", "QUIT TO LOBBY" },
            { "ĐUA LẠI MÀN NÀY", "RESTART STAGE" },
            { "TIẾP TỤC CUỘC ĐUA >>", "RESUME RACE >>" }
        };

        public static event Action OnLanguageChanged;

        public static BikeRunLanguage CurrentLanguage => BikeRunSettings.Language;
        public static bool IsVietnamese => CurrentLanguage == BikeRunLanguage.Vietnamese;
        public static bool IsEnglish => CurrentLanguage == BikeRunLanguage.English;

        public static string Tr(string vi, string en)
        {
            return IsVietnamese ? vi : en;
        }

        /// <summary>
        /// Called automatically by BikeRunUI.CreateGameText so static labels translate immediately
        /// on startup and re-translate live whenever the user switches Vietnamese <-> English!
        /// </summary>
        public static string BindStaticIfKnown(Text label, string initialContent)
        {
            if (label == null || string.IsNullOrEmpty(initialContent))
                return initialContent;

            if (StaticViToEn.TryGetValue(initialContent, out string enText))
            {
                BoundLabels.Add(new BoundStaticLabel
                {
                    Label = label,
                    Vi = initialContent,
                    En = enText
                });
                return IsVietnamese ? initialContent : enText;
            }
            return initialContent;
        }

        public static void RefreshAllBoundStaticLabels()
        {
            bool vi = IsVietnamese;
            for (int i = BoundLabels.Count - 1; i >= 0; i--)
            {
                var entry = BoundLabels[i];
                if (entry.Label == null)
                {
                    BoundLabels.RemoveAt(i);
                    continue;
                }
                entry.Label.text = vi ? entry.Vi : entry.En;
            }
        }

        public static void NotifyLanguageChanged()
        {
            BikeRunGameCatalog.Active.EnsureLocalized();
            RefreshAllBoundStaticLabels();
            OnLanguageChanged?.Invoke();
        }
    }
}
