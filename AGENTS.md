# AGENTS.md — Technical Handoff & Engineering Rules for Developers and AI Agents

Tài liệu này giúp bất kỳ **Lập trình viên** hoặc **AI Agent** nào (Antigravity, Cursor, Claude Code, GitHub Copilot, Codex...) tiếp nhận dự án **`Bike_Run`** có thể nắm bắt ngay 100% kiến trúc hiện tại và tránh lặp lại các lỗi kỹ thuật trên Unity 6 URP / Android IL2CPP.

---

## 1. Thông Số Môi Trường Dự Án

- **Unity Version:** `6000.6.12f1` (Unity 6)
- **Render Pipeline:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.6.0`), Asset mobile đang kích hoạt khi build: `Assets/Settings/Mobile_RPAsset.asset` (`Mobile_Renderer.asset`).
- **3D Runtime / Importer Packages:** `com.unity.cloud.gltfast` (`6.16.1`), `com.unity.inputsystem` (`1.19.0`), `com.unity.ugui` (`2.0.0`).
- **Màn hình mục tiêu:** **Dọc cố định `Portrait 9:16` (`1080×1920`)** trên Android (`com.nguyengame.bikerrun`). Hook tiền xử lý `Assets/BMXGame/Editor/BMXAndroidBuildPreprocess.cs` tự khóa `android:screenOrientation="portrait"`.
- **Scene duy nhất dùng khi chạy & build APK:** `Assets/BikeRun/Scenes/BikeRun_Game.unity` *(Các scene cũ `Assets/Scenes/BMX_*` chỉ là tàn dư thử nghiệm đời đầu — TUYỆT ĐỐI không bật chúng vào `EditorBuildSettings.scenes` để tránh phình APK lên >1 GB)*.

---

## 2. 7 Quy Tắc Kỹ Thuật Sống Còn (KHÔNG ĐƯỢC VI PHẠM)

### Quy tắc 1: Tự động cập nhật Scene qua `SessionKey` trong `BikeRunSceneBuilder.cs`
- Scene `BikeRun_Game.unity` được dựng và nối dây tham chiếu (`SerializeField`) hoàn toàn tự động bởi `Assets/BikeRun/Editor/BikeRunSceneBuilder.cs`.
- Mỗi khi bạn thêm field mới vào `BikeRunGameManager` / `BikeRunTrackGenerator`, thay đổi Volume Post-Processing, hoặc thêm Prefab/Material mới trong `BikeRunSceneBuilder.cs`, **bắt buộc phải tăng hậu tố phiên bản của hằng số `SessionKey`** (ví dụ từ `_v36` lên `_v37`) để Unity Editor tự động build lại scene sạch sẽ khi reload script hoặc trước khi build APK (`BikeRunPrebuildSceneSync`).

### Quy tắc 2: TUYỆT ĐỐI không lưu Mesh/Material sinh tạm vào file `BikeRun_Game.unity`
- Trong `BikeRunSceneBuilder.BuildAndOpenSceneInternal()`, dòng `trackGen.ClearTrack()` trước khi `EditorSceneManager.SaveScene(...)` là **bắt buộc**.
- Nếu lưu các object đường đua sinh bằng `new Mesh()` / `new Material()` trong bộ nhớ vào `.unity`, bản build Android IL2CPP sẽ bị lỗi hỏng `level0` và crash ngay sau màn hình splash! Đường đua luôn được `BikeRunGameManager.Start()` -> `trackGen.BuildTrack(...)` sinh ở runtime chỉ mất ~15ms.

### Quy tắc 3: Chống lỗi mất Shader (`Shader Stripping`) của `glTFast` trên máy Android thật
- Khi build Android IL2CPP, Unity sẽ strip sạch `Shader Graphs/glTF-pbrMetallicRoughness` nếu vật liệu chỉ được tạo/import ngầm mà không có `.mat` chuẩn URP tham chiếu.
- Với mọi model trang bị nhân vật (`Assets/BikeRun/Models/RiderGear/*.obj`) và thân nhân vật (`Rider_Michelle.glb`, `Rider_Xbot.glb`), luôn dùng shader chuẩn **`Universal Render Pipeline/Lit`** (hoặc `BikeRun/PbrMetallic3D` đã được giữ qua `matPbrMetallicTemplate`) kèm texture PNG Albedo (`_BaseMap`), Normal (`_BumpMap`) và MetallicSmoothness (`_MetallicGlossMap`) như trong `WireReal3DPbrRiderGear()` và `UpgradeRiderBodyToUrpPbr()`.

### Quy tắc 4: Quy tắc `ParticleSystem` trong Unity 6
- Khi tạo `ParticleSystem` bằng code C#, Unity `AddComponent<ParticleSystem>()` sẽ tự động ở trạng thái `isPlaying = true`.
- Trước khi gán `main.duration` hoặc chỉnh cấu hình hệ hạt không lặp (`loop = false`), **bắt buộc gọi `ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear)`**, nếu không Console sẽ báo lỗi đỏ `Setting the duration while system is still playing is not supported`.
- Với shader hạt `Universal Render Pipeline/Particles/Unlit` cần trong suốt/additive, bắt buộc bật `_Surface = 1` và `mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT")`.

### Quy tắc 5: Không dùng `FindObjectsSortMode` đã bị Deprecated trên Unity 6
- Dùng `Object.FindObjectsByType<T>(FindObjectsInactive.Include)` hoặc `Object.FindObjectsByType<T>()` (không truyền `FindObjectsSortMode.None`) để giữ biên dịch sạch `0 Warning(s), 0 Error(s)`.

### Quy tắc 6: Định vị giải phẫu trang bị tay đua & Vật lý Lái xe
- **Vị trí Balo (`BikeRunRiderIK.UpdateEquippedGearTransforms`):** Xương `mixamorig:Spine2` của Mixamo nằm sát cổ; khi tay đua cúi người `52°`, trục cục bộ của `Spine2` chúc ngược lên đỉnh đầu. Vì vậy, mọi trang bị đeo lưng (`_backpackGo`) **phải** được tính tọa độ thế giới trực tiếp cuối mỗi frame tại trung điểm sống lưng `Lerp(_spine.position, _spine2.position, 0.38f)` đẩy ra theo pháp tuyến mặt lưng `Cross(spineUp, refRight)` và khóa trần dưới `_neck.position.y`. Không bao giờ gắn cứng Balo làm con tĩnh của `_spine2`!
- **2 Chế Độ Lái Xe (`BikeRunSettings.AutoDriveEnabled` & `BikeRunBikeController.cs`):**
  - **Mặc định `TOUCHDRIVE A9` (`AutoDriveEnabled == true`):** Chuẩn *Asphalt 9: Legends* — xe tự động ga, tự ôm cua, tự né cột/đạn ném và tự đón item; toàn bộ màn hình chia đôi cho 2 ngón cái: **chạm giữ Nửa Trái = Phanh / Drift** (chạm nhẹ ngắt & bảo toàn Nitro dư; **nhấp đúp Nửa Trái = Xoay 360° Spin Knockdown** húc văng địch xung quanh, gạt đạn & khai hỏa Vũ khí), **chạm Nửa Phải = Nitro** (**nhấp đúp Nửa Phải hoặc đầy bình `>=95%` = Shockwave Tím**). Giao diện HUD phẳng, kính mờ tối giản kiểu Asphalt 9 với thanh Nitro ngang ở đỉnh màn hình và số `KM/H` không viền, không có nút tròn rườm rà.
  - **Tùy chọn `LÁI THỦ CÔNG` (`AutoDriveEnabled == false` trong Cài đặt):** Xe chỉ được cấp lực kéo khi người chơi đang chạm giữ màn hình (`IsActivelyDriving == true`). Khi thả ngón tay ra, xe phải hãm phanh dừng về `0 km/h` và các đối thủ AI (`BikeRunRivalAI.cs`) lập tức vượt lên, không làm chậm AI chờ người chơi đứng yên.
- **Chế độ Đua Loại Trừ (`RaceStageMode.Elimination`):** Không sinh cổng đích (`Finish Gate`), đường đua dài `2,550m+`, trận đua chỉ kết thúc thắng khi toàn bộ 7 đối thủ đã bị loại (`ComputeActiveRacersCount() <= 1`) hoặc thua ngay khi người chơi bị loại ở vị trí cuối lúc đồng hồ đếm ngược chạm `0.0s`.

### Quy tắc 7: Kiểm tra biên dịch C# nhanh bằng CLI
- Có thể kiểm tra lỗi biên dịch ngay từ PowerShell mà không cần đợi Editor bằng lệnh:
  ```powershell
  dotnet build "Assembly-CSharp.csproj" -v minimal
  dotnet build "Assembly-CSharp-Editor.csproj" -v minimal
  ```

---

## 3. Ghi Chú Cho Các Tác Vụ Sắp Tới (UI & Ads Monetization)

1. **Khi chỉnh sửa UI (`Assets/BikeRun/Scripts/BikeRunUI.cs`):**
   - Toàn bộ UI hiện được dựng bằng code uGUI trong `BikeRunUI.cs` trên `CanvasScaler` chuẩn `1080×1920` (`MatchWidthOrHeight = 0.5f`), có hỗ trợ `Screen.safeArea` cho màn hình đục lỗ/tai thỏ Android và hỗ trợ đổi ngôn ngữ trực tiếp (`BikeRunLocalization.OnLanguageChanged`).
   - Tất cả Sprite khung/nút/icon nằm tại `Assets/BikeRun/Resources/GameUI/` (được `ConfigureGameUiSprites()` trong `BikeRunSceneBuilder.cs` tự động thiết lập `9-slice border` và `SpriteImportMode.Single`).
   - Khi thay đổi thiết kế UI, cần giữ nguyên các callback chức năng nối tới `BikeRunGameManager` và hỗ trợ đầy đủ 2 ngôn ngữ Việt/Anh qua `BikeRunLocalization.Tr(vi, en)`.
2. **Khi tích hợp Quảng cáo (Ads — LevelPlay / AdMob):**
   - Điểm móc **Rewarded Video X2 Xu** đã có sẵn tại `BikeRunGameManager.ClaimDoubleRewardAd()` (được gọi từ nút `btnAdDouble` trên màn kết quả trong `BikeRunUI.cs`). Chỉ cần hiển thị Rewarded Ad trước và gọi `ClaimDoubleRewardAd()` trong callback hoàn tất xem quảng cáo.
   - Các điểm mở rộng Rewarded Ads tự nhiên khác theo kịch bản:
     - **Hồi sinh / Thêm thời gian** khi vừa bị loại ở chế độ `Elimination` hoặc hết giờ ở `Turbo Blitz`.
     - **Nhận Xu / Bản Vẽ miễn phí** hoặc mở nhanh `Gear Chest` tại Sảnh chờ (`Home`).
     - **Dùng thử Siêu Xe 1 trận** trước khi mua trong `KHO XE`.
   - Điểm móc **Interstitial Ads**: Chèn tại `FinishRace()` hoặc khi bấm `TIẾP TỤC / VỀ SẢNH` sau màn Tổng kết (khuyên dùng từ Level 3 trở đi và cách nhau tối thiểu 90–120 giây giữa 2 lần hiện).
