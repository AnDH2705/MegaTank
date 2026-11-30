# 30/11/2026 — Mô phỏng người chơi và chỉnh nhịp 300 ải

**Bối cảnh.** Nhánh `feat/mo-khoa-tinh-nang` đã gộp vào `main` (merge `7829a7b8`). Người dùng yêu cầu chạy kiểm tra gameplay. Máy không có Unity nên kiểm bằng mô phỏng.

## Công cụ mới: `Tools/BalanceSim/journey.js`

Mô phỏng một tài khoản thật thay vì "đội mẫu đúng cấp" như `gen300.js`:

- Bắt đầu như `Profile.New` (3 mèo, ví khởi đầu), chỉ nhận thứ game trả: thưởng vượt ải, cày lại, treo máy, nhiệm vụ và rương ngày, đấu trường, nguyên liệu từ trùm.
- Tự tiêu theo kiểu tham lam: triệu hồi hết vé, nâng đều mèo / pháo / giáp, thăng bậc, nâng sao pháo, nâng kỹ năng, dùng Cộng hưởng từ ải 30.
- Đánh từng ải trong `battle.js`; thua 2 lần liền thì cày lại ải cao nhất 3 lượt; thua 8 lần thì nghỉ tới hôm sau.
- Cách chạy: `node journey.js [giờ/ngày=2.5] [số lần nhận treo máy/ngày=2] [số lượt=3]`. Biến môi trường: `TRACE=1` (in cấp đội theo ải), `FREEZE=<ải>` (ngừng nâng cấp, để kiểm mô phỏng có thua), `NEXUS=0`, `CATALOG=<file>`.
- Không mô phỏng: thú, trang bị, di vật, mô-đun pháo, xu nhặt trong trận. Người chơi thật mạnh hơn một chút.

## Phát hiện trên dữ liệu vừa gộp (thưởng = 90% chi phí)

| Chơi mỗi ngày | Ải sau ngày 1 / 2 / 3 | Xong 300 ải | Trận thua |
| --- | --- | --- | --- |
| 2 giờ | 84 / 173 / 268 | ngày 4 | 0 |
| 2,5 giờ | 105 / 221 / 300 | ngày 3 | 0 |
| 3 giờ | 126 / 265 / 300 | ngày 3 | 0 |

- Không có lực cản: tốc độ chỉ phụ thuộc thời gian bấm (khoảng 6,7 giờ cho 300 ải).
- Cộng hưởng làm đội vượt cấp khoảng 35% (cấp 102 ở ải 300, ải cân cho cấp 76), vì `gen300.js` tính chi phí cho 10 mèo tự nuôi trong khi người chơi chỉ nuôi 5.
- Gacha: 18–19/20 mèo trong ngày 1. Kỹ năng cấp 8 và pháo 5 sao vào ngày 3.
- Kiểm chứng mô phỏng: `FREEZE=40` thì thua và kẹt ở ải 65.

## Đã sửa

- `gen300.js`: chi phí tính theo Cộng hưởng (sau ải 30 chỉ 5 mèo neo); `REWARD_SHARE` 0,9 → 0,6. Đội cần khoảng 2/3 chi phí để vượt ngưỡng thắng, nên thưởng vượt ải không còn đủ một mình, phần còn lại đến từ treo máy, nhiệm vụ, đấu trường.
- `gen300.js` thêm `--rewards` (giữ độ khó trong catalog, chỉ tính lại thưởng, chạy dưới 1 giây), `--quick`, biến `SHARE`, `IDLE`, `OUT`.
- `catalog.json`: chỉ đổi `firstClearRewards` / `repeatRewards` (xu, XP mèo, bụi) của 300 ải. Độ khó, mốc mở khóa, nguyên liệu trùm giữ nguyên.

Kết quả sau sửa (3 lượt mỗi mức):

| Chơi mỗi ngày | Ải sau ngày 1 / 2 / 3 | Xong 300 ải | Trận thua mỗi ngày |
| --- | --- | --- | --- |
| 2 giờ | ~80 / ~156 / ~230 | ngày 4 (1 trong 3 lượt còn 3 ải sang ngày 5) | 0–3 |
| 2,5 giờ | ~95 / ~185 / ~271 | ngày 4 | 0–5 |
| 3 giờ | ~110 / ~210 / ~274 | ngày 4 (1 trong 3 lượt xong cuối ngày 3) | 0–8 |

Đội giờ thấp hơn cấp thiết kế khoảng 12% và có điểm chặn (thường quanh trùm ải 275).

## Còn mở

- Tỷ lệ thua vẫn thấp (khoảng 3%); muốn gắt hơn thì hạ `SHARE` (0,55 làm người chơi 2 giờ/ngày trễ sang ngày 5).
- Thưởng trùm không tăng đều (trùm ải 200 thấp hơn trùm ải 150) do chi phí nhảy bậc khi mở tầng / ô đội hình.
- Gacha vẫn đầy trong 2 ngày; chưa giảm vé từ trùm.
- Bảng "nhịp" cuối `gen300.js` dùng mô hình đội mẫu cũ, nay báo quá bi quan; lấy `journey.js` làm chuẩn.
- Chưa chạy trong Unity.

## Bổ sung cùng ngày: thưởng tăng đều, giãn mốc mở kỹ năng

- **Thưởng không còn giảm.** `gen300.js` gộp các ải lân cận ở chỗ đường thưởng định đi xuống (hồi quy đơn điệu), tổng thưởng giữ nguyên. Trùm ải 50 / 100 / 150 / 200 / 250 / 300 giờ cho 6.750 / 23.800 / 39.800 / 57.900 / 82.800 / 106.000 xu (trước: trùm 200 thấp hơn trùm 150, trùm 300 thấp hơn trùm 250).
- **Mốc mở kỹ năng** nằm trong `SKILL_UNLOCKS` của `gen300.js`, tất cả tính theo số ải đã vượt: khiên 2, đóng băng 5 (giữ nguyên vì đội mẫu dùng để cân độ khó), hiệu triệu 15, drone 30, pháo quỹ đạo 60, mồi nhử 100, nam châm 150, cảm tử 210. Trước đây cả 10 kỹ năng mở xong quanh ải 100 và ba cái cuối tính theo cấp chỉ huy.
- Chỉ đổi dữ liệu (`catalog.json`); `BarracksSectionsUI` tự hiện "ải N". Save cũ đã gắn kỹ năng nay chưa tới mốc thì kỹ năng đó tạm không ra trận (`Battle.cs` bỏ qua kỹ năng chưa mở).
- `journey.js` sau thay đổi: 2 giờ/ngày xong ngày 4 (1 trong 3 lượt còn 7 ải sang ngày 5); 2,5 và 3 giờ/ngày xong ngày 4.
