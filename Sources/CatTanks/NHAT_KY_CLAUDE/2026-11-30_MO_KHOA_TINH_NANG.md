# Nhật ký Claude ngày 30/11/2026 – Mở dần tính năng theo tiến trình

Người chơi mới trước đây thấy gần hết tính năng ngay từ đầu. Phiên này thêm cơ chế mở dần theo số ải đã vượt. Làm trên nhánh `feat/mo-khoa-tinh-nang` (worktree `F:\tank\MegaTank-feature-unlock`), chưa gộp vào `main`.

## Mốc mở

Mốc nằm ở `balance.unlocks` trong [catalog.json](../Assets/CatTanks/Resources/Data/catalog.json), chỉnh được mà không sửa code. Tính năng không có mốc coi như mở từ đầu.

| Vượt ải | Mở |
| --- | --- |
| Bắt đầu | Hành quân, Bản đồ, Doanh trại (Mèo, chi tiết mèo, Đội hình), Cài đặt |
| 1 | Rương AFK, Quái thú, Bách khoa |
| 2 | Kỹ năng, Nhiệm vụ |
| 3 | Thành mèo, Tiếp tế, Pháo đài |
| 4 | Gọi đồng đội |
| 5 | Đấu trường |
| 6 | Cộng hưởng |
| 7 | Đội lưu |
| 10 | Thử thách trăng |

Bảng `balance.unlocks` có sẵn từ bản web gốc (monsters, skills, town, shop, summon, arena) nhưng trước đây không script nào đọc; mốc 3/4/5 của Thành mèo viết cứng trong `TownUI.cs`.

## Đợt 1 – lõi khóa (commit `f5f1b376`)

- [FeatureUnlocks.cs](../Assets/CatTanks/Scripts/FeatureUnlocks.cs): bảng tính năng, `FeatureOpen`, `FeatureGate`, `GuardNavigation`.
- `GuardNavigation()` chạy ở đầu `RenderPass()` trong `StudioCanvas.cs`. Điều hướng trong game gán thẳng `page`/`tab`/`modal` ở khoảng 30 chỗ, nên chặn một lần tại đây bắt được mọi lối vào, kể cả phím B và nút "ĐI" của nhiệm vụ. Đích còn khóa thì trả về màn hợp lệ gần nhất và hiện toast "<Tên> mở sau ải N".
- Thử thách trăng chạy thẳng vào trận nên chặn riêng ở nút trên màn chính và trong Cài đặt.
- Trong trận không chặn gì (Bách khoa trên HUD vẫn mở được).
- Công cụ editor: `StudioUIValidation` bật `CatTanksGame.UnlockAllFeatures` để vẫn duyệt được mọi màn bằng hồ sơ mới, và có thêm ba kiểm tra cho hồ sơ mới (Thành mèo, Kỹ năng, Bách khoa phải bị trả về). Lúc dựng prefab (`authoringUi`) khóa cũng tắt.
- Người chơi cũ không bị ảnh hưởng: trạng thái khóa suy ra từ `highestCleared`, không lưu thêm gì.

Kiểm tra: `catalog.json` hợp lệ; biên dịch thử bằng csc của .NET SDK không có lỗi cú pháp và không có lỗi nào ở các tên mới (không có thư viện Unity nên không biên dịch trọn được). Chưa chạy trong Unity.

## Đề xuất hiển thị (chờ duyệt)

Bốn ảnh mockup trong `C:\Users\trieu\Desktop\xem trc\UI-moi`, tên bắt đầu bằng `v12-de-xuat-`: màn chính, Doanh trại, Thành mèo khi còn khóa, và popup "Tính năng mới". Ảnh dựng ngoài Unity trên nền các ảnh xem trước cũ.

## Việc còn lại

- Đợt 2: vẽ khóa ở mọi lối vào theo mockup; bỏ mốc viết cứng trong `TownUI.cs`.
- Đợt 3: `featuresSeen` trong hồ sơ, dòng mở khóa ở màn kết quả, popup "Tính năng mới".
- Đợt 4: dấu "MỚI", ẩn nút "ĐI" của nhiệm vụ trỏ tới tính năng còn khóa, chỉnh mốc sau khi chơi thử.
- Cần chạy trong Unity 2022.3.62f2: hồ sơ mới chỉ vào được Hành quân và Doanh trại (Mèo, Đội hình); các lượt `StudioUIValidation` / `MockupGameUIValidation`.
