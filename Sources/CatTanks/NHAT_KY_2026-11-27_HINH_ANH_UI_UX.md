# Nhật ký Codex ngày 27/11/2026 về hình ảnh và giao diện CatTanks

Phiên này kiểm kê lại hình ảnh của bản Unity CatTanks, nâng cấp ba màn trong Doanh trại theo ảnh mẫu và thay các icon đã có mẫu tương ứng. Giữ nguyên giao diện v5 và v6 theo yêu cầu.

## Kiểm kê hình ảnh

Bảng HTML có ảnh xem trước, tên và key Unity. Mỗi ảnh mở được file nguồn khi bấm. Số liệu lấy từ catalog, mã tạo enemy và thư viện sprite của CatTanks. [Bảng kiểm kê](Documentation/KIEM_KE_HINH_ANH_CATTANKS.html) · [Catalog](Assets/CatTanks/Resources/Data/catalog.json)

| Nhóm | Kết quả |
| --- | --- |
| Nhân vật | 20 mèo |
| Vũ khí | 40 mẫu gồm 10 tháp pháo, 10 vũ khí cá nhân và 20 chim chiến |
| Quái đồng hành và enemy | 20 loài dùng chung ID. Bảng quái dùng sprite tĩnh. Bảng enemy dùng frame idle, liệt kê ải và đợt Classic. Có mục riêng cho 6 đối thủ mô phỏng Đấu trường. |
| Trang bị | 5 món thưởng vượt ải lần đầu, 4 cổ vật và 31 key sprite mũ, giáp, quân phục, giày |
| UI/UX | 305 mục trong 40 nhóm, gồm icon, ký hiệu dựng trong UI, ảnh thu nhỏ và biến thể theme |

Đã xác nhận mở được 394 file ảnh nguồn của bảng kiểm kê.

## Nâng cấp ba màn v7

Ảnh mẫu nằm trong `C:\Users\trieu\Desktop\xem trc\lam_moi`. Ba màn dùng cùng phong cách nền hangar và thanh tiêu đề mới dành riêng cho v7. Các nút tiếp tục đọc và cập nhật hồ sơ qua luồng hiện có. [Bố cục Doanh trại](Assets/CatTanks/Scripts/BarracksSectionsUI.cs) · [Chọn màn và thanh tiêu đề](Assets/CatTanks/Scripts/StudioScreens.cs)

| Màn | Thay đổi | Ảnh xem trước trong `Desktop\xem trc` |
| --- | --- | --- |
| v7-3 Kỹ năng | Dải 4 ô đang dùng, lưới 10 kỹ năng có màu riêng và dấu khóa, bảng chi tiết với thao tác dùng, gỡ và nâng cấp | `CatTanks-v7-3-Ky-nang.png` |
| v7-4 Pháo đài | Thanh gia cố phía trên, lưới 10 pháo, bệ xem pháo có 2 ô lắp chim, bảng nâng sao và nâng cấp | `CatTanks-v7-4-Phao-dai.png` |
| v7-6 Cộng hưởng | 5 vị trí mèo neo theo vòng cung, bệ cộng hưởng có cấp hiện tại và 8 ô ở đáy | `CatTanks-v7-6-Cong-huong.png` |

Ảnh xem trước dựng ở 1600 × 900 từ bố cục trong code và dữ liệu mẫu.

## Bộ icon mới

- Tách 58 sprite nền trong suốt từ 9 ảnh ghép trong `lam_moi\icon`. Icon thông thường xuất ở 256 × 256 px, hai linh vật ở 512 × 512 px. Đã dọn mép cắt và làm nét nhẹ sau khi resize.
- Nối 48 sprite vào các key giao diện hiện có và dấu chọn mục tiêu trong trận. Cơ chế tra ảnh giữ bộ icon đã duyệt trên các màn v5 và v6. [Sprite dùng trong game](Assets/CatTanks/Resources/Art/Interface/IconRefresh) · [Ánh xạ icon](Assets/CatTanks/Scripts/StudioCanvas.cs) · [Dấu chọn mục tiêu](Assets/CatTanks/Scripts/BattleView.cs)
- 10 mẫu còn lại được lưu ở kho nguồn. Bảng xem chung nằm tại `Desktop\xem trc\CatTanks-icon-cat.png`. [Kho mẫu icon](ArtSource/IconRefresh)

## Kiểm tra và việc còn mở

- Roslyn đọc 53 file C# trong `Scripts` và `Editor` với 0 lỗi cú pháp. Đã kiểm tra đường dẫn, GUID và kích thước PNG.
- Cần kiểm tra trong Unity 2022.3.62f2 khi có Editor. Ưu tiên mở ba màn bằng luồng Doanh trại, thử chọn và nâng cấp kỹ năng, lắp chim, chọn mèo cộng hưởng, kiểm tra điều hướng bằng chuột và bàn phím, rồi rà icon trên HUD. Các ảnh hiện có là bản dựng ngoài Unity.
- Bản kiểm kê, giao diện v7 và bộ icon đã có trong commit `0a70ad99` trên `main`.
