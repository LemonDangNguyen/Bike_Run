# BIKER RUN 3D — Arcade Portrait Racing (Unity 6 URP)

**Biker Run 3D** là tựa game đua xe đạp / mô-tô hành động màn hình dọc (`Portrait 9:16`) trên Android & PC được xây dựng bằng **Unity `6000.6.12f1` (Universal Render Pipeline `17.6.0`)**.

---

## 1. Tính Năng Cốt Lõi Đã Hoàn Thiện (`v36`)

- **Chiến dịch 48 Màn chơi × 12 Thế giới 3D PBR (`Assets/BikeRun/Scripts/BikeRunLevelConfig.cs`):**
  1. Đô Thị Skate (`SunnySkateCity`)
  2. Rừng Thông Đổ Đèo (`MountainPineForest`)
  3. Hẻm Núi Sa Mạc (`DesertCanyonRally`)
  4. Đỉnh Tuyết Bắc Cực (`SnowyAlpinePeak`)
  5. Vách Biển Nhiệt Đới (`TropicalCoastalCliff`)
  6. Đầm Hải Tặc (`PirateIslandLagoon`)
  7. Vương Quốc Lâu Đài (`MedievalCastleKingdom`)
  8. Xưởng Đúc Thép (`IndustrialFoundryDock`)
  9. Công Viên Tàu Lượn (`CarnivalCoasterPark`)
  10. Thung Lũng Ma Ám (`HauntedGraveyardHollow`)
  11. Trạm Vũ Trụ Mặt Trăng (`LunarSpaceStation`)
  12. Đấu Trường Mái Vàng (`GoldenRooftopSkypark`)
- **4 Chế Độ Chơi Xoay Vòng Trong Mỗi Chương:**
  - `Pack Rush` (Đua tốc độ 8 tay đua, Top 3 qua màn)
  - `Elimination / Knockout` (**Đua Loại Trừ sinh tồn KHÔNG VẠCH ĐÍCH** trên đường đua dài `2,550m+`, cứ hết đếm ngược loại người cuối cùng cho đến khi còn **1 người sống sót cuối cùng**)
  - `Turbo Blitz` (Đua tính giờ xuyên Cổng Turbo & Vòng Bay cộng giây)
  - `Boss Duel` (Đấu Trùm cuối chương có 3 Giáp HP, rải Mìn điện & ném vũ khí)
- **Cơ Chế Lái `Asphalt TouchDrive Remix` (Mặc Định) + Tùy Chọn `Lái Thủ Công` & Vật Lý Ragdoll:**
  - **Chuẩn `Asphalt 9 TouchDrive` (Mặc định BẬT — Chỉ bấm Trái & Phải):** Xe tự động ga, tự bám cua, tự lách né cột/đạn ném và đón vật phẩm; **chạm giữ Nửa Màn Trái = Phanh / Drift** (**nhấp đúp Trái = Xoay 360° Spin Knockdown** húc văng đối thủ & khai hỏa Vũ khí), **chạm Nửa Màn Phải = Nitro** (**nhấp đúp Phải / đầy bình = Shockwave Tím**). Giao diện HUD đua phẳng, kính mờ tối giản chuẩn *Asphalt 9* (thanh Nitro ngang ở đỉnh + số `KM/H` không khung, bỏ sạch các nút tròn to che màn hình).
  - **Chế độ Lái Thủ Công (bật/tắt trong `Cài Đặt`):** Chạm giữ màn hình để ga (thả tay xe tự phanh dừng hẳn `< 0.85s`) và trượt ngang để tự bẻ lái.
  - **Vật lý ngã xe văng người (`TriggerCrashEjection`):** Khi đâm rào chắn, cột trụ hoặc trúng Búa chiến/Mìn (mà không có Khiên/Nitro), xe đổ rạp `76°` trượt ma sát trên mặt đường, còn nhân vật bị hất bay qua ghi-đông, lộn nhào ragdoll đập nảy trên mặt nhựa đường rồi mới leo lại lên xe (áp dụng cho cả Người chơi lẫn 7 AI Rivals).
- **Chiến Đấu Vũ Khí 3D 2 Chiều & Hào Quang HDR Bloom:**
  - 7 Item phát sáng HDR & cột Hologram phân màu trên đường đua: `Magnet`, `Shield`, `Turbo Jerrycan`, `Crash Hammer` (ném búa hạ ngã), `Cryo Slow Bomb` (ném bom đóng băng diện rộng), `EMP Shockwave` (phá đạn & choáng), `24K Golden Overclock`.
  - AI đối thủ cạnh tranh cũng biết giành nhặt Búa/Bom trên đường và ném trả kèm hồng tâm cảnh báo trước `~0.9s`.
- **6 Dòng Xe × Tiến Hóa `1★ → 5★` × 6 Phụ Tùng × 12 Chip × Trang Bị Tay Đua 3D PBR Thật:**
  - 10 Model trang bị `.obj` PBR thật (`Assets/BikeRun/Models/RiderGear/`: 4 Mũ đua/Vương miện, 3 Kính đua, Balo da/vải PBR Berk Gedik, Bình phản lực đôi NOS Poly Haven, Cánh Cybertrax) gắn theo hệ trục giải phẫu sống lưng/đầu thời gian thực (`UpdateEquippedGearTransforms`).
  - 5 Bộ Áo đấu vải dệt tổ ong & sợi carbon nướng khớp trực tiếp trên UV thật của nhân vật (`Assets/BikeRun/Resources/RiderGear/Michelle_Jersey_1..5.png`, `CarbonSuit_Weave_*.png`).
- **Đa Ngôn Ngữ (`Tiếng Việt` / `English`) & Hướng Dẫn Tân Thủ Ngón Tay Chỉ (`BikeRunTutorialDirector.cs`).**

---

## 2. Cấu Trúc Mã Nguồn Chính (`Assets/BikeRun/`)

| File | Vai trò chính |
| :--- | :--- |
| `Editor/BikeRunSceneBuilder.cs` | **Trình dựng Scene tự động (`BikeRun_Game.unity`)**: Gắn toàn bộ Prefab 3D Map, Xe, Nhân vật, Trang bị PBR `.obj`, URP Volume (`Bloom 0.85`), HDRI Skybox và cấu hình Android Build. |
| `Scripts/BikeRunGameManager.cs` | Quản lý vòng đời trận đua (`Home` → `Countdown` → `Racing` → `Finished`), 7 AI Rivals, chế độ Loại Trừ không đích, Vũ khí ném 2 chiều & tính thưởng Kinh tế v3. |
| `Scripts/BikeRunBikeController.cs` | Điều khiển 1 ngón, vật lý bám đường Spline, phanh khi nhả tay, Rocket Start, Nitro/Fever và kích hoạt tai nạn đổ xe văng người. |
| `Scripts/BikeRunRiderIK.cs` | Procedural 2-Bone IK cho tay nắm ghi-đông / chân đạp pê-đan, định vị giải phẫu Mũ/Kính/Balo giữa lưng, thay texture Áo đấu URP/Lit và mô phỏng **văng người Ragdoll 3D**. |
| `Scripts/BikeRunRivalAI.cs` | AI 7 đối thủ theo 4 tính cách (`ApexAce`, `Bruiser`, `Sprinter`, `Trickster`, `Boss`), núp gió, chặn làn, nhặt vũ khí tấn công và ngã văng người khi bị Takedown. |
| `Scripts/BikeRunTrackGenerator.cs` | Sinh đường đua cong 3D PBR theo Spline, rải cảnh quan 12 Biome, dốc phóng, cổng Turbo, dải Xu vàng 24K và đế Hologram Item phát sáng HDR. |
| `Scripts/BikeRunUI.cs` | Toàn bộ hệ thống giao diện uGUI màn dọc `1080×1920` (Sảnh chờ, Kho xe, Xưởng độ 3 nhánh, Tủ đồ tay đua, Cài đặt, HUD đua, Tổng kết). |
| `Scripts/BikeRunGameCatalog.cs` & `BikeRunProgression.cs` | Dữ liệu ScriptableObject (`Resources/GameData/BikeRunGameCatalog.asset`), công thức giá/chỉ số Kinh tế v3 và lưu trữ `PlayerPrefs`. |
| `Scripts/BikeRunLocalization.cs` & `BikeRunSettings.cs` | Chuyển đổi ngôn ngữ Việt/Anh tức thì, cài đặt Âm thanh / Đồ họa / Rung / Độ nhạy lái. |

---

## 3. Hướng Dẫn Mở Dự Án & Build Android APK

1. Cài đặt **Unity `6000.6.12f1`** (kèm module **Android Build Support**: SDK, NDK, OpenJDK).
2. Clone repo và mở thư mục dự án trong Unity Hub.
3. Trên thanh menu Unity Editor, chọn:
   - **`BikeRun Game -> 1. Build & Open BikeRun_Game Scene (12 Maps)`** để tái tạo & mở scene chuẩn mới nhất (`Assets/BikeRun/Scenes/BikeRun_Game.unity`).
   - **`BikeRun Game -> 2. Play BikeRun_Game in Editor`** để chơi thử ngay (nhớ chọn khung màn hình Game View là **`Portrait 1080x1920` / `9:16`**).
   - **`BikeRun Game -> 3. Build & Run BikeRun_Game on Android`** (hoặc `File -> Build Profiles -> Android -> Build And Run`) khi cắm cáp điện thoại Android đã bật *USB Debugging*.

---

## 4. Hạng Mục Đang Lên Kế Hoạch Tiếp Theo (Roadmap / TODO)

1. **Tích hợp Hệ thống Quảng Cáo Kiếm Tiền (Ads Mediation — LevelPlay / AdMob):**
   - Gắn SDK thật vào các điểm chờ sẵn trong game:
     - **Rewarded Ads:** Nút **`X2 THƯỞNG (ClaimDoubleRewardAd)`** ở màn Tổng kết chặng đua, hồi sinh/thử xe VIP hoặc mở nhanh Rương Phụ Tùng.
     - **Interstitial Ads:** Xen kẽ hợp lý sau kết thúc chặng đua (từ màn 3 trở đi, có tần suất cooldown để không gây ức chế).
   - *(Lưu ý: Nút `X2` hiện tại trong `BikeRunGameManager.ClaimDoubleRewardAd()` đang cộng thưởng giả lập trực tiếp, sẵn sàng bọc callback `OnUserEarnedReward` của SDK quảng cáo).*
2. **Nâng cấp / Thiết kế lại thẩm mỹ Giao diện UI (`BikeRunUI.cs` & `Assets/BikeRun/Resources/GameUI/`):**
   - Chủ dự án dự kiến tinh chỉnh tiếp bố cục, khung panel và phong cách mỹ thuật UI để đồng bộ và bắt mắt hơn nữa.

> Đọc thêm:
> - Quy tắc kỹ thuật bắt buộc dành cho Dev & AI Agent: [`AGENTS.md`](AGENTS.md)
> - Đặc tả Kịch bản Game & Cân bằng Kinh tế 48 Màn: [`docs/GAME_DESIGN.md`](docs/GAME_DESIGN.md)
