# 01/12/2026 — Tổng kết phiên, việc để làm tiếp

## Đã xong trong ngày (đều đã gộp vào `main` trên máy, chưa push)

| Việc | Commit gộp | Nhật ký |
| --- | --- | --- |
| Rà soát lỗi logic và dữ liệu: sửa lỗi, rải trang bị / chim / đá di vật qua 300 ải, mốc ô Cộng hưởng mới, kỹ năng mở muộn tăng theo ải | `5fdad72b` | [2026-12-01_RA_SOAT_LOGIC_DU_LIEU.md](2026-12-01_RA_SOAT_LOGIC_DU_LIEU.md) |
| Hướng dẫn tân thủ | `d5e77fb7` | [2026-12-01_HUONG_DAN_TAN_THU.md](2026-12-01_HUONG_DAN_TAN_THU.md) |
| Chụp lại màn chiến đấu từ code (không có Unity) | `2a7d2b2e` | [2026-12-01_CHUP_MAN_CHOI.md](2026-12-01_CHUP_MAN_CHOI.md) |
| HUD trận gọn, bộ ảnh HUD của Codex, hồi chiêu hiện màu dần, ong bay phía trên mặt đất | `2a7d2b2e` | [2026-12-01_GIAO_VIEC_CODEX_HUD.md](2026-12-01_GIAO_VIEC_CODEX_HUD.md) |
| Thông số và chênh lệch ở các bảng chọn (đợt 1) | `2ffda9dc` | [2026-12-01_THONG_SO.md](2026-12-01_THONG_SO.md) |
| Đồng bộ icon về bộ IconRefresh | `54bfc31e` | [2026-12-01_DONG_BO_ICON.md](2026-12-01_DONG_BO_ICON.md) |

Cuối ngày: `origin/main` đã có tới `2ffda9dc`; `main` trên máy đi trước 2 commit (đồng bộ icon `54bfc31e`) cộng commit nhật ký này; người dùng tự push. Mọi worktree phụ đã xoá, các nhánh vẫn còn.

Tất cả thay đổi C# trong ngày chỉ được kiểm cú pháp (Roslyn), chưa biên dịch hay chạy trong Unity.

## Việc làm tiếp

1. **Thông số đợt 2**: hiện "trước → sau" khi nâng cấp mèo, tháp pháo, kỹ năng, quái đồng hành. Làm mockup trước, nhánh mới từ `main`. Dùng lại `PickInfo`, `StatCard`, `CatPower`, `WeaponDps`, `TurretMult` trong `StudioPicker.cs`.
2. **Thông số đợt 3**: Bách khoa và màn chuẩn bị xuất kích.
3. **Icon còn lệch**: xu, ngọc, vé và nút Cài đặt/Quay lại vẽ sẵn trong ảnh nền tiêu đề (Thành mèo, chi tiết mèo) cần làm lại ảnh, có thể giao Codex. Icon gắn sẵn trong prefab phải sửa trong Unity. Thiếu icon riêng cho tốc độ bắn, tầm, nổ lan, xuyên.

## Cần xem trong Unity

- Chạy Validate Port trước (các số kiểm tra trong `ProjectSetup.cs` giờ tính từ dữ liệu).
- Sau đợt rà soát logic: lắp cùng một chim vào hai ô (phải tự gỡ ô cũ); nhận rương AFK nhiều lần liên tiếp (phần lẻ được cộng dồn); rút lui ở Đấu trường (không được xu đấu trường, không tính nhiệm vụ); vượt ải 10 lần đầu (được 10 đá di vật); ải 33 (chim mới và trang bị); ô Cộng hưởng mở thêm ở ải 45 / 60 / 90 / 120 / 150; Nam châm, Mồi nhử, Không kích ở ải cao.
- Nhịp 300 ải trong 4 ngày cần xác nhận khi chơi thật, vì `journey.js` chưa mô phỏng trang bị, chim, di vật, xu rơi.
- HUD trận: vị trí, ảnh mới, lớp phủ hồi chiêu; mũi tên hướng dẫn "thanh HP pháo đài" giờ trỏ vào dòng chữ PHÁO ĐÀI ngay trên thanh máu.
- Thẻ thông số ở các bảng chọn: chữ có tràn không, nhãn trang bị không còn ghi độ hiếm.
- Icon mới trên các màn v5, v6 (danh sách mèo, chi tiết mèo, Thành mèo, quán gọi mèo, cửa hàng, Đấu trường, Nhiệm vụ) có lệch cỡ không.

## Lỗi và câu hỏi còn mở (chưa sửa, chờ người dùng quyết)

- Mèo vận hành chỉ được cộng thưởng sở trường vào HP, không vào ATK (`Battle.cs` khoảng dòng 109–113).
- Thanh máu quái hiện màu vàng vì `Bar()` chọn ảnh theo kênh màu.
- `CatTanksGame.cs:51` truyền `profile.selected` làm chỉ số nền trận (nghi dùng nền dự phòng khi ải > 20).
- `MockupGameUIBuilder.cs` còn tìm nút kỹ năng theo id cũ (`button::<x>:742`).
- Trang bị cùng loại, cùng sao cho chỉ số giống hệt nhau; người dùng nói tạm giữ cách tính hiện tại. Lưu ý: từ `5fdad72b` trang bị rơi ở ải 33 trở đi có độ hiếm (`Stage.gearRarity`, nhân chỉ số qua `balance.gear.rarityMult`), nhưng nhãn ở bảng chọn không còn ghi độ hiếm; cần xem thẻ thông số có đủ để phân biệt hai món cùng loại khác độ hiếm không.
- Màn kết quả chỉ hiện 6 phần thưởng đầu; ải trùm có tới 12 loại nên đá di vật, lồng, thức ăn không hiện (vẫn được cộng).
- Hồi chiêu Lá chắn / Tiếp viện / Drone ngắn hơn thời gian hiệu lực: đang giữ nguyên vì độ khó đã chỉnh theo cách chơi này.
