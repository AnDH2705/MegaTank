# Nhật ký Claude – CatTanks

Thư mục này chỉ chứa nhật ký công việc của **Claude (Claude Code)**. Nhật ký của Codex là các file `NHAT_KY_*.md` ở thư mục cha `Sources/CatTanks`, không đặt ở đây.

Mỗi phiên làm việc có một file, đặt tên theo mẫu `YYYY-MM-DD_<mảng việc>.md`.

| Ngày | File | Nội dung |
|---|---|---|
| 23/11/2026 | [2026-11-23_UI_UX.md](2026-11-23_UI_UX.md) | Đổi UI từ bố cục kiểu web sang bố cục game: màn chính, popup, trang con |
| 25/11/2026 | [2026-11-25_GAMEPLAY_RA_SOAT.md](2026-11-25_GAMEPLAY_RA_SOAT.md) | Rà soát gameplay và cân bằng, mô phỏng độ khó 20 ải, danh sách điểm cần cải thiện |
| 25/11/2026 | [2026-11-25_GAMEPLAY_CHIEN_DAU.md](2026-11-25_GAMEPLAY_CHIEN_DAU.md) | Thử từng súng, mèo, quái, kỹ năng; phương án cân bằng v1 đã chạy mô phỏng; đề xuất làm game hấp dẫn hơn |
| 25/11/2026 | [2026-11-25_ASSET_NHAN_VAT_MOI.md](2026-11-25_ASSET_NHAN_VAT_MOI.md) | Đưa bộ ảnh mèo, chim, súng, mũ áo, giày, tháp pháo mới vào game; thêm 10 mèo; module thành chim chiến |
| 25/11/2026 | [2026-11-25_UI_UX.md](2026-11-25_UI_UX.md) | Doanh trại, Thành mèo, Đấu trường, Nhiệm vụ theo bố cục game idle (chỉ cách sắp xếp) |
| 25/11/2026 | [2026-11-25_CHUAN_HOA_ANH.md](2026-11-25_CHUAN_HOA_ANH.md) | Quét và làm sạch ảnh nhân vật/đồ/vũ khí/quái: công cụ Tools/ArtClean, cắt lại 20 quái từ ảnh gốc (đã duyệt, đã áp) |
| 25/11/2026 | [2026-11-25_TONG_KET_PHIEN.md](2026-11-25_TONG_KET_PHIEN.md) | Tổng kết phiên gameplay + bộ ảnh mới: cân bằng v1 (a52b0fb2), ảnh nhân vật mới/20 mèo/chim chiến (dc81cf37), trạng thái push, việc còn mở |
| 26/11/2026 | [2026-11-26_MO_PHONG_MAN_CHOI.md](2026-11-26_MO_PHONG_MAN_CHOI.md) | Mô phỏng màn chiến đấu bằng code (không có Unity), chụp ảnh ải 1/3/4 vào Captures/SimBattle, quan sát quái dồn cụm |
| 30/11/2026 | [2026-11-30_MO_KHOA_TINH_NANG.md](2026-11-30_MO_KHOA_TINH_NANG.md) | Mở dần tính năng theo số ải đã vượt: mốc mở, khóa ở mọi lối vào, popup tính năng mới, chấm đỏ (nhánh feat/mo-khoa-tinh-nang, chưa gộp) |
| 30/11/2026 | [2026-11-30_RA_SOAT_TIEN_TRINH.md](2026-11-30_RA_SOAT_TIEN_TRINH.md) | Rà soát gameplay và tiến trình: kinh tế không theo kịp độ khó từ ải 10–13, lỗ hổng vòng chơi, phương án 4 đợt; công cụ Tools/BalanceSim/progress.js |
| 30/11/2026 | [2026-11-30_MO_PHONG_NGUOI_CHOI.md](2026-11-30_MO_PHONG_NGUOI_CHOI.md) | Mô phỏng người chơi thật (Tools/BalanceSim/journey.js): bản 300 ải không có trận thua, xong trong 3 ngày; hạ thưởng vượt ải còn 60% chi phí để xong đúng ngày 4 |
| 01/12/2026 | [2026-12-01_HUONG_DAN_TAN_THU.md](2026-12-01_HUONG_DAN_TAN_THU.md) | Hướng dẫn tân thủ: mèo trợ lý dẫn 14 bước phiên đầu (xuất kích, trận đầu, nâng cấp mèo, rương AFK), câu hướng dẫn khi lần đầu vào tính năng mới (đã gộp vào main 01/12) |
| 01/12/2026 | [2026-12-01_CHUP_MAN_CHOI.md](2026-12-01_CHUP_MAN_CHOI.md) | Chụp lại màn chiến đấu ải 1/12/50/150/300 (không có Unity); HUD vẽ bằng khung, thanh, icon và font thật của game |
| 01/12/2026 | [2026-12-01_GIAO_VIEC_CODEX_HUD.md](2026-12-01_GIAO_VIEC_CODEX_HUD.md) | Bản giao việc cho Codex làm bộ ảnh HUD màn chiến đấu (7 khung, 8 icon), kết quả kiểm và cách nối ảnh vào code |
| 01/12/2026 | [2026-12-01_THONG_SO.md](2026-12-01_THONG_SO.md) | Hiện thông số và chênh lệch ở các bảng chọn (trang bị, di vật, chim chiến, quái đồng hành, mèo cộng hưởng, dải Đội hình) — đợt 1; đã gộp vào main 01/12 cùng HUD trận gọn |
| 01/12/2026 | [2026-12-01_DONG_BO_ICON.md](2026-12-01_DONG_BO_ICON.md) | Đồng bộ icon: mọi màn dùng bộ IconRefresh, mỗi loại tiền một hình, tách các icon dùng chung nhiều nghĩa |
| 01/12/2026 | [2026-12-01_TONG_KET_PHIEN.md](2026-12-01_TONG_KET_PHIEN.md) | Tổng kết phiên 01/12: việc đã gộp, việc làm tiếp (thông số đợt 2–3, icon còn lệch), danh sách cần xem trong Unity, lỗi còn mở |
