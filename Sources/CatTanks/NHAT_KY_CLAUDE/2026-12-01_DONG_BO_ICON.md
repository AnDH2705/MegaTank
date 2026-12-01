# 01/12/2026 — Đồng bộ icon về bộ IconRefresh

Người dùng yêu cầu kiểm icon có đồng bộ không, rồi quyết: đổi hết sang bộ mới. Nhánh `ui/icon-dong-bo`.

## Nguyên nhân lệch

`RefreshedIcon` (StudioCanvas.cs) đổi icon cũ sang `Art/Interface/IconRefresh/*`, nhưng bỏ qua các màn v5, v6 (danh sách mèo, chi tiết mèo, Thành mèo, quán gọi mèo, cửa hàng, Đấu trường, Nhiệm vụ). Vì vậy thanh điều hướng đáy, ví, kiếm/tim/khiên... đổi hình khi chuyển màn.

## Đã đổi

- Bỏ danh sách màn ngoại lệ: mọi màn dùng bộ IconRefresh.
- Mỗi loại tiền một hình: xu → `CoinShiny`, ngọc → `GemShiny`, vé gọi mèo (kể cả `item-summonScroll`, `Ticket_Gold`) → `TicketShiny`. Đây là hình đang dùng ở ví. `Coin`, `Gem`, `Ticket`, `SummonScroll` không còn được gọi (file vẫn giữ).
- Tách icon dùng chung nhiều nghĩa:
  - XP chỉ huy: mèo chỉ huy (`Commander`) thay vương miện. Vương miện chỉ còn là Thử thách trăng.
  - Tính năng Pháo đài (popup mở khoá): bánh răng (`Gear`), không trùng Thành mèo nữa.
  - Tiêu đề trang Kỹ năng và thẻ Đội lưu: dùng icon của chính tab đó thay quyển sách. Quyển sách chỉ còn là Bách khoa.
  - Bảng nhiệm vụ: nhiệm vụ AFK dùng rương AFK, nhiệm vụ đấu trường dùng huy hiệu đấu trường.
  - Cài đặt, dòng "Toàn màn hình": icon cài đặt thay icon thông tin.

## Chưa làm được

- Xu, ngọc, vé và nút Cài đặt/Quay lại vẽ sẵn trong ảnh nền tiêu đề (Thành mèo, chi tiết mèo) và icon gắn sẵn trong prefab: phải làm lại ảnh hoặc sửa prefab trong Unity.
- Icon mới là ảnh vuông 256, các màn v5, v6 trước đây canh theo icon cũ: cần xem trong Unity có chỗ nào lệch cỡ không.
- Chỉ kiểm cú pháp (Roslyn), chưa biên dịch hay chạy trong Unity. Không có ảnh xem trước cho thay đổi này.
