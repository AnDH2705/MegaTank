# 01/12/2026 — Tổng kết phiên, việc để làm tiếp

## Đã xong trong ngày (đều đã gộp vào `main` trên máy, chưa push)

| Việc | Commit gộp | Nhật ký |
| --- | --- | --- |
| Chụp lại màn chiến đấu từ code (không có Unity) | `2a7d2b2e` | [2026-12-01_CHUP_MAN_CHOI.md](2026-12-01_CHUP_MAN_CHOI.md) |
| HUD trận gọn, bộ ảnh HUD của Codex, hồi chiêu hiện màu dần, ong bay phía trên mặt đất | `2a7d2b2e` | [2026-12-01_GIAO_VIEC_CODEX_HUD.md](2026-12-01_GIAO_VIEC_CODEX_HUD.md) |
| Thông số và chênh lệch ở các bảng chọn (đợt 1) | `2ffda9dc` | [2026-12-01_THONG_SO.md](2026-12-01_THONG_SO.md) |
| Đồng bộ icon về bộ IconRefresh | `54bfc31e` | [2026-12-01_DONG_BO_ICON.md](2026-12-01_DONG_BO_ICON.md) |

`main` đang ở `54bfc31e`, đi trước `origin/main` 15 commit; người dùng tự push. Mọi worktree phụ đã xoá, các nhánh vẫn còn.

Tất cả thay đổi C# trong ngày chỉ được kiểm cú pháp (Roslyn), chưa biên dịch hay chạy trong Unity.

## Việc làm tiếp

1. **Thông số đợt 2**: hiện "trước → sau" khi nâng cấp mèo, tháp pháo, kỹ năng, quái đồng hành. Làm mockup trước, nhánh mới từ `main`. Dùng lại `PickInfo`, `StatCard`, `CatPower`, `WeaponDps`, `TurretMult` trong `StudioPicker.cs`.
2. **Thông số đợt 3**: Bách khoa và màn chuẩn bị xuất kích.
3. **Icon còn lệch**: xu, ngọc, vé và nút Cài đặt/Quay lại vẽ sẵn trong ảnh nền tiêu đề (Thành mèo, chi tiết mèo) cần làm lại ảnh, có thể giao Codex. Icon gắn sẵn trong prefab phải sửa trong Unity. Thiếu icon riêng cho tốc độ bắn, tầm, nổ lan, xuyên.

## Cần xem trong Unity

- HUD trận: vị trí, ảnh mới, lớp phủ hồi chiêu; mũi tên hướng dẫn "thanh HP pháo đài" giờ trỏ vào dòng chữ PHÁO ĐÀI ngay trên thanh máu.
- Thẻ thông số ở các bảng chọn: chữ có tràn không, nhãn trang bị không còn ghi độ hiếm.
- Icon mới trên các màn v5, v6 (danh sách mèo, chi tiết mèo, Thành mèo, quán gọi mèo, cửa hàng, Đấu trường, Nhiệm vụ) có lệch cỡ không.

## Lỗi và câu hỏi còn mở (chưa sửa, chờ người dùng quyết)

- Mèo vận hành chỉ được cộng thưởng sở trường vào HP, không vào ATK (`Battle.cs` khoảng dòng 109–113).
- Nội tại quái đồng hành `fortressDefPct` không được đọc ở đâu.
- Thanh máu quái hiện màu vàng vì `Bar()` chọn ảnh theo kênh màu.
- `CatTanksGame.cs:51` truyền `profile.selected` làm chỉ số nền trận (nghi dùng nền dự phòng khi ải > 20).
- `MockupGameUIBuilder.cs` còn tìm nút kỹ năng theo id cũ (`button::<x>:742`).
- Trang bị cùng loại, cùng sao cho chỉ số giống hệt nhau; người dùng nói tạm giữ cách tính hiện tại.
