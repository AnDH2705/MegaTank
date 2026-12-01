# 01/12/2026 — Chụp lại màn chiến đấu, HUD vẽ bằng sprite thật

Phạm vi: chỉ `Sources/CatTanks/Captures/SimBattle`. Không sửa code game. Chưa commit.

## Việc đã làm

- Xoá worktree `MegaTank-feature-unlock` và `MegaTank-ui-idle` (đã gộp vào `main`). Giữ `MegaTank-art-clean` vì `Tools/ArtClean/out` trong đó có 163 file bị git bỏ qua, không có trên `main`; chờ người dùng quyết.
- Cập nhật bộ dựng ảnh ngày 26/11 (`dump.js`, `render.html`) theo code hiện tại và chụp 5 ải: 1, 12, 50, 150, 300.

## Cách chụp lại (người dùng đã xác nhận ảnh đúng, 01/12/2026)

Cần Node.js và Google Chrome, không cần Unity. Chạy trong `Captures/SimBattle`:

```
powershell -ExecutionPolicy Bypass -File capture.ps1                 # ải 1, 12, 50, 150, 300
powershell -ExecutionPolicy Bypass -File capture.ps1 75 120          # ải tự chọn
powershell -ExecutionPolicy Bypass -File capture.ps1 -Seed 3 75      # seed khác, khung hình khác
```

Script làm 3 bước cho mỗi ải, cả 5 ải mất khoảng 7 giây:

1. `node dump.js <ải> <seed>` chạy trận bằng `Tools/BalanceSim/battle.js` và in khung hình đẹp nhất ra JSON.
2. Ghi `state.js` gồm `window.STATE` (JSON trên) và `window.LAYOUT` (`Resources/Scenery/Layouts.json`).
3. Chrome không giao diện mở `render.html` ở 1600×900 và lưu `battle-stage-<ải>.png`.

Cùng ải và cùng seed cho ra đúng một ảnh. Khi code HUD hoặc `BattleView` đổi, phải sửa `render.html` cho khớp trước khi chụp.

## Thay đổi trong bộ dựng ảnh

- `dump.js`: nền lấy theo `stage.art`; cấp đội và số tầng tăng theo ải (`node dump.js <ải> <seed> [cấp] [số tầng]`); xuất thêm đợt hiện tại, tên quái.
- `render.html`, phần HUD viết lại theo đúng đường đi của `StudioCanvas.cs` khi `mockupKit = 1` và `useCodeGeometry = true`:
  - Panel: `Art/Interface/Cats/CombatPlate.png`, cắt 9 mảnh, viền nguồn 34px vẽ thành 18px.
  - Nút: `Blue` (tạm dừng, Bách khoa, Âm), `Violet` / `Cyan` (kỹ năng chưa dùng được / dùng được), `Tile` (lồng). Nút không bấm được nhân màu `disabledColor` (0,5 · 0,54 · 0,65 · alpha 0,75).
  - Thanh: `bar_track`, `bar_fill_green`, `bar_fill_gold` trong `CatTanksMockupKit/Textures/Generated/ui_controls.png`, viền 5px.
  - Icon: bộ `Interface/IconRefresh` (Pause, CoinShiny, Book, Music) theo bảng `RefreshedIcon`.
  - Chữ: Nunito-Bold, kiểu đậm dùng Nunito-Black; màu `#fff8f3`, viền `#140c30` 1px.
  - Nửa trên do code đặt (widget không có trong prefab). Thanh kỹ năng lấy cỡ chữ, căn giữa và vị trí con từ prefab `UI/Mockup/Screens/Screen_battle`.

## Chỗ còn khác game thật

- Vị trí chữ lệch vài pixel (trình duyệt và Unity dàn chữ khác nhau).
- Đạn vẽ đơn giản, không có VFX; quái là ảnh tĩnh.
- Số xu giả (số quái hạ × 37); số lồng viết cứng (4 và 0).
- Đội hình do script tự đặt, không phải save thật.

## Phát hiện

- Thanh "quái đang tiến đến" trong game ra màu vàng chứ không đỏ: `Bar()` chọn sprite theo kênh màu, `#ff6973` có r > b nên rơi vào `bar_fill_gold`, và ở chế độ mockupKit màu truyền vào bị bỏ qua.
- `CatTanksGame.cs:51` truyền `profile.selected` (tới 300) làm chỉ số nền trong khi chỉ có 20 bộ nền; các chỗ khác dùng `stage.Art`. Nghi nền sảnh rơi về mặc định khi ải đang chọn trên 20. Chưa kiểm chứng.
- Ải cao: quái cỡ lớn chồng lên nhau và bị HUD che; pháo đài 5 tầng chạm vùng panel máu.

## Còn mở

- Ảnh chụp thật vẫn cần máy có Unity 2022.3.62f2.

## Bổ sung cùng ngày: HUD màn chiến đấu bố cục gọn (nhánh `ui/battle-hud`)

Người dùng đưa ảnh mẫu `Desktop/xem trc/lam_moi/battle-stage-1_upgrade.png` và yêu cầu làm theo phần bố cục, với hai điều chỉnh: Bách khoa và Âm thanh vào Cài đặt; giữ Lồng trăng.

- `StudioBattleHUD.cs`: bỏ bốn khung lớn; tạm dừng và xu ở góc trái trên; dải tên ải một dòng (tên, thời gian, số quái đã xuất hiện); máu pháo đài và năng lượng xếp chồng bên trái; quái đang tiến đến bên phải; kỹ năng, Lồng thú, Lồng trăng thành một hàng canh giữa đáy (ô 120×112, cách 13, y 748).
- `CatTanksGame.cs`: Cài đặt có nút Bách khoa khi đang trong trận; vùng chạm khóa mục tiêu y 90–735.
- `StudioUIValidation.cs`, `MockupGameUIValidation.cs`: sửa phép kiểm theo nhãn và id nút mới.
- `Captures/SimBattle/render.html`: phần HUD vẽ theo toạ độ mới. Ảnh xem trước: `Desktop/xem trc/UI-moi/v13-*.png`.
- Toạ độ mới không trùng id widget trong prefab `Screen_battle`, nên toàn bộ HUD do code đặt và cấu hình; widget cũ trong prefab tự ẩn vì không còn được gọi. `MockupGameUIBuilder.cs` (dựng lại prefab) chưa sửa, vẫn tìm id cũ `button::<x>:742`.
- Đã kiểm cú pháp bằng Roslyn. Chưa chạy trong Unity, chưa gộp vào `main`.