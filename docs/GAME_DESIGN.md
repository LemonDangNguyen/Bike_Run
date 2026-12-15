# Kịch Bản Game Toàn Diện & Kiến Trúc Kinh Tế — BIKER RUN 3D: WORLD TOUR

> [!IMPORTANT]
> **Triết lý thiết kế tổng thể:** Toàn bộ trò chơi được tổ chức thành vòng lặp khép kín giữa **Kỹ năng & Vũ khí Chiến thuật trên đường đua (Micro-Combat Loop)** ↔ **Thu thập Bản vẽ & Phụ tùng (Loot Drop)** ↔ **Độ xe riêng biệt, Tiến hóa Sao `1★ → 5★` & Lắp Chip Chiến Thuật (Deep Garage Meta)**. Mọi vật phẩm trong game — từ Item nhặt trên đường, Chip gắn xe cho đến Mũ/Kính/Balo/Áo đấu của tay đua — đều mang lại giá trị chiến thuật thực tế.

---

## 1. Vòng Lặp Cốt Lõi & Liên Thông Hệ Sinh Thái (Core & Meta Loop)

```mermaid
flowchart TD
    A["Sảnh 3D: Kiểm tra LC (PR) Xe vs Mục Tiêu + Chọn Chip Chiến Thuật"] --> B["Vào Chặng Đua (4 Chế độ: Đua Tốc Độ / Loại Trừ Sinh Tồn / Tính Giờ / Đấu Trùm)"]
    B --> C["Hồi 1-2: Đề-pa Rocket Start + Lạng Aero Whip + Nhặt Vũ Khí 3D Phát Sáng"]
    C --> D["Khai Hỏa Vũ Khí Chủ Động trên HUD (Búa Chiến / Bom Băng / Vòm Sét EMP / Hóa Vàng 24K)"]
    D --> E["Hồi 3-4: Biến Cố Giữa Chặng (Tiếp Tế Vàng / Bão Điện Từ) + Hạ Boss & Kẻ Thù Truy Nã"]
    E --> F["Tổng Kết Podium: Nhận Xu + Bản Vẽ (BV) + Cúp Hạng + Điểm Rương Đồ + X2 Quảng Cáo"]
    F --> G["Xưởng Độ Garage: Nâng 6 Phụ Tùng Riêng Từng Xe + Tiến Hóa 1★ -> 5★ + Cường Hóa Chip, Vũ Khí & Đồ Đua"]
    G --> A
```

---

## 2. 4 Chế Độ Đua Xoay Vòng Trong Mỗi Chương

Mỗi Chương (12 Chương = 48 Màn) gồm 4 Màn với 4 thể thức khác nhau để giữ nhịp chơi luôn mới mẻ:

1. **Màn `X-1` — Đua Tốc Độ (`Pack Rush`):**
   - Đua 8 tay đua tới cổng đích; về **Top 3** để qua màn. Đạt chuỗi Combo kích hoạt `Hyper Fever` để lấy đủ 3 Sao.
2. **Màn `X-2` — Đua Loại Trừ Sinh Tồn (`Elimination / Knockout` — KHÔNG VẠCH ĐÍCH):**
   - Đường đua dài bất tận (`2,550m+`), **không có vạch đích**.
   - Cứ mỗi chu kỳ đếm ngược (`9s → 7.5s`), tay đua đứng cuối cùng bị nổ tung và văng khỏi cuộc đua.
   - Khi còn 2 người cuối cùng sẽ kích hoạt **Chung Kết Sinh Tử 1 Đấu 1 (`Final 1v1 Showdown`)**. Người chơi **chỉ chiến thắng khi là người duy nhất còn trụ lại (`1/8`)**!
3. **Màn `X-3` — Đua Tính Giờ (`Turbo Blitz`):**
   - Chạy đua với đồng hồ đếm ngược; xuyên qua các **Cổng Turbo** dưới đất và **Vòng Vàng Trên Không** để cộng thêm giây (`+3.5s .. +4.0s`) và bơm Nitro về đích Hạng 1.
4. **Màn `X-4` — Đấu Trùm (`Boss Duel`):**
   - Trùm cuối chương sở hữu xe đặc chủng có **3 Vạch Giáp (`3 Boss HP`)**, biết thả cặp **Mìn Điện** chặn đường và ném vũ khí. Húc Takedown hoặc ném Búa Chiến phá vỡ giáp Trùm và về **Hạng 1** để mở khóa Chương mới + rơi nhiều Bản Vẽ (`BV`).

---

## 3. Hệ Sinh Thái Item & Vũ Khí 3 Tầng

### Tầng A — 7 Item Đường Đua & Đối Kháng Vũ Khí Ném 2 Chiều (Người Chơi ↔ AI)

| Nhóm | Tên Item | Nhận diện 3D & Hào quang HDR | Cơ chế tác động & Đối kháng 2 chiều |
| :--- | :--- | :--- | :--- |
| **Hỗ Trợ Tức Thì** | **1. Nam Châm (`Magnet`)** | Nam châm chữ U đỏ-chrome + Hào quang Xanh Lam | Tự động hút toàn bộ Xu trong bán kính `14m → 20m` suốt `7.5s → 11.5s`. |
| **Hỗ Trợ Tức Thì** | **2. Khiên Năng Lượng (`Shield`)** | Khiên thép PBR + Hào quang Lục Bảo | Bọc khiên `7.5s → 11.5s`: **Chặn đứng Búa & Bom Băng do đối thủ ném tới (+Nitro)**, ủi vỡ rào chắn mà không ngã xe! |
| **Hỗ Trợ Tức Thì** | **3. Bình Tăng Áp (`Turbo Orb`)** | Bình xăng thép PBR + Hào quang Hồng Đỏ | Bơm nóng `+55% Nitro` + vọt tốc độ **(phá băng ngay lập tức nếu đang dính Bom Băng)**. |
| **Vũ Khí Ném 3D** | **4. Búa Chiến (`Crash Hammer`)** | Búa Tạ Thép & Gỗ PBR + Hào quang Cam Lửa | **Ném Hạ Ngã:** Quăng búa xoay 3D đập văng tay đua đối thủ bay khỏi yên xe, trừ Giáp Trùm & cướp Xu nóng! |
| **Vũ Khí Ném 3D** | **5. Bom Băng (`Cryo Slow Bomb`)** | Thủy Lôi Gai Băng 3D + Hào quang Băng Lam | **Ném Đóng Băng Diện Rộng:** Quăng bom nổ thành bãi băng làm chậm cả cụm đối thủ trong bán kính `4.8m → 7.4m`. |
| **Vũ Khí Chủ Động** | **6. Vòm Sét (`EMP Shockwave`)** | Hòm Đạn Quân Sự PBR + Vòng Tesla Tím/Lam | Phóng **Vòm Sét Điện Từ `26m → 42m`**: đánh choáng mọi địch xung quanh và **bắn nổ mọi Búa / Bom Băng đang bay tới**! |
| **Vũ Khí Tối Thượng** | **7. Hóa Vàng (`24K Overclock`)** | Huy Chương Hoàng Kim 24K + Cột Sáng Vàng | Bất tử `5.0s → 7.8s`, húc gãy mọi chướng ngại và bật **Fever x2 Xu**! |

- **Phòng Lab Vũ Khí (`6 ARSENAL`, `Lv.1 → Lv.5`):** Nâng cấp trực tiếp thời lượng, bán kính nổ và tiền thưởng hạ gục của 6 loại vũ khí/item trên.

### Tầng B — 12 Chip Chiến Thuật (`12 Tactical Mod Chips`, `Lv.1 → Lv.5`)
Mỗi xe có **3 Khe Chip** (mở ở `1★`, `2★` và `4★`), cho phép phối hợp tự do 12 loại Chip:
`Đề-pa Tên Lửa`, `Nam Châm Xoáy`, `Giữ Lửa Combo`, `Cản Thép Titan` (giảm thời gian ngã xe & giữ tốc khi va chạm), `Radar Lách Sát`, `Tua-bin Núp Gió`, `Săn Thùng Đồ` (tăng tỷ lệ rớt Bản Vẽ), `Con Quay Gió`, `Sạc Cổng Turbo`, `Lò Hoàng Kim`, `Đạn Phá Trùm` (x2 sát thương giáp Boss), `Phản Lực Về Đích`.

### Tầng C — 6 Dòng Xe × 6 Phụ Tùng Cơ Khí (`Lv.1 → Lv.10`) × Tiến Hóa `1★ → 5★` & 19 Trang Bị Tay Đua PBR
- **6 Dòng Xe:** `Xe BMX Phố` (Miễn phí) → `Xe Địa Hình` (`$1,850`) → `Xe Khí Động` (`$4,600`) → `Xe Băng Tuyết` (`$9,200`) → `Mô-tô Chiến` (`$16,500`) → `Siêu Xe Cyber` (`$28,000`).
- **6 Phụ Tùng Riêng Từng Xe:** `Khung Sườn`, `Lốp Đua`, `Hộp Số`, `Bình NOS`, `Phuộc Nhún`, `Phanh Khí Động`.
- **Trang Bị Tay Đua 3D PBR (`★1 → ★3`):**
  - **4 Mũ Đua / Vương Miện:** Cộng Lực Chiến (`+5 → +24 LC` gốc, cường hóa tới `★3`).
  - **3 Kính Đua Thể Thao:** Tăng thời lượng hiệu lực Item (`+7% → +22%` gốc).
  - **3 Balo PBR / Bình Phản Lực Đôi / Đôi Cánh:** Tăng thời gian đốt Nitro (`+6% → +22%` gốc).
  - **5 Bộ Áo Đấu Vải Dệt & Carbon:** Tăng tổng Xu nhận được cuối trận (`+5% → +25%` gốc).

---

## 4. Cân Bằng Kinh Tế (`Economy v3`) & Các Điểm Chạm Quảng Cáo (`Monetization Touchpoints`)

- **Chống lạm phát tiến độ (`Economy v3`):**
  - Khởi đầu với `80 Xu` & `0 BV`.
  - Thắng Màn `1-1` đạt 3 Sao lần đầu thu về `~260–310 Xu` → đủ nâng `2–3` cấp phụ tùng đầu tiên (`140 Xu/món`).
  - Thưởng 3 Sao & Bản Vẽ qua màn thường chỉ cấp lần đầu; cày lại màn cũ nhận `65%` thưởng về đích để khuyến khích người chơi tiến lên Chương cao hơn hoặc xem **Rewarded Ads X2 Xu**.
- **Các Vị Trí Kiếm Tiền Quảng Cáo Đã Thiết Kế Trong Nhịp Game:**
  1. **Rewarded Video — Nhân Đôi Thưởng Cuối Trận (`X2 Xu`):** Nút nổi bật nhất tại màn Tổng kết (`ClaimDoubleRewardAd`), giá trị cực cao ở các màn Boss và lần đầu đạt 3 Sao.
  2. **Rewarded Video — Cứu Mạng / Tiếp Tục Đua (`Revive`):** Cho phép tiếp tục thêm 1 mạng khi vừa bị loại ở chế độ `Đua Loại Trừ` hoặc cộng thêm `+6 giây` khi hết giờ ở `Đua Tính Giờ`.
  3. **Rewarded Video — Tiếp Tế Xưởng Độ & Dùng Thử Siêu Xe:** Nhận gói `Xu + 1 Bản Vẽ (BV)` miễn phí khi thiếu nguyên liệu nâng cấp trong Xưởng Độ, mở nhanh `Rương Đồ 5/5`, hoặc lái thử `Mô-tô Chiến / Siêu Xe Cyber` trong 1 chặng đua.
  4. **Interstitial Ads — Quảng Cáo Xen Kẽ Giữa Các Chặng:** Hiển thị sau khi hoàn thành chặng đua (bắt đầu từ Màn `1-3` trở đi để bảo vệ tỷ lệ giữ chân D1 của tân thủ, kèm cooldown tối thiểu `90–120s` và không hiện ngay sau khi người chơi vừa chủ động xem xong 1 Rewarded Video).
