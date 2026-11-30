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

## Đợt 2–4 – hiển thị khóa, popup, chấm đỏ (commit )

Mockup khóa và popup đã được duyệt (bốn ảnh  trong ). Chấm đỏ thêm theo yêu cầu trong phiên; ảnh xem trước , .

- [FeatureBadges.cs](../Assets/CatTanks/Scripts/FeatureBadges.cs):  gọi ngay sau khi vẽ một nút. Tính năng còn khóa thì phủ mờ, vẽ ổ khóa và nhãn mốc; đã mở thì vẽ chấm đỏ nếu có việc. Các ảnh này không bắt chạm, nên nút bên dưới vẫn nhận chạm và chốt chặn hiện toast.
- Lối vào có khóa: thanh đáy (Thành mèo, Đấu trường, Nhiệm vụ), Bách khoa, Thử thách, rương AFK, cột mục Doanh trại, tab Đội lưu, ba thẻ nhà ở Thành mèo.  không còn mốc viết cứng.
- Popup "Tính năng mới" ( trong FeatureUnlocks.cs) tự bật khi về màn chính mà còn tính năng mở rồi nhưng chưa báo. ĐI NGAY đưa tới tính năng đó và coi như đã báo hết phần còn lại; XEM TIẾP / ĐỂ SAU báo lần lượt. Màn kết quả có dòng "MỞ KHÓA: …".
- Hồ sơ thêm  (đã báo) và  (đã vào), không tăng . Save cũ để null; lần đầu chạy tự điền mọi tính năng đang mở, nên người chơi cũ không bị dồn popup và chấm đỏ.
- Chấm đỏ:

| Vị trí | Hiện khi |
| --- | --- |
| Rương AFK | Treo đủ 30 phút (mốc 60 giây của nút NHẬN sẽ làm chấm gần như luôn sáng) |
| Nhiệm vụ | Có nhiệm vụ nhận được hoặc rương ngày mở được |
| Gọi đồng đội | Còn ít nhất 1 vé |
| Đấu trường | Hôm nay chưa đánh trận nào (đấu trường không giới hạn lượt) |
| Thẻ mèo | Mèo đó đủ xu và kinh nghiệm để lên cấp, chưa chạm trần, không nằm trong ô cộng hưởng |
| Kỹ năng | Còn ô trống và có kỹ năng đã mở chưa xếp |
| Quái thú | Có lồng chưa mở hoặc mốc sưu tầm nhận được |
| Tính năng vừa mở | Chưa vào lần nào |

  Thanh đáy gom chấm của các mục con (Doanh trại, Thành mèo). Ảnh chấm đỏ là [RedDot.png](../Assets/CatTanks/Resources/Art/Interface/Cats/RedDot.png), vẽ bằng code.
- Nhiệm vụ ngày: nhiệm vụ của tính năng còn khóa (ví dụ đấu trường trước ải 5) hiện nút "ẢI N" và không tính vào rương ngày, nếu không người chơi mới không mở được rương.

Kiểm tra: biên dịch thử bằng csc không có lỗi cú pháp và không có lỗi nào ở các tên mới; vì thiếu thư viện Unity nên lỗi kiểu trong phần gọi API Unity không bắt được. Chưa chạy trong Unity.

## Việc còn lại

- Chạy trong Unity 2022.3.62f2: hồ sơ mới chỉ vào được Hành quân và Doanh trại (Mèo, Đội hình); vượt ải 1 → 5 xem dòng mở khóa, popup, ĐI NGAY; hồ sơ cũ không bật popup; các lượt  / .
- Xem trong game lớp phủ khóa có khớp mép nút không, nhãn mốc có đè chữ nút ở thanh đáy không.
- Chỉnh mốc trong  sau khi chơi thử.
- Chưa gộp vào , chưa push.
