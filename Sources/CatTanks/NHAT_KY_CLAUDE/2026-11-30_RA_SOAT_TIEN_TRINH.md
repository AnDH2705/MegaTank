# Nhật ký Claude ngày 30/11/2026 – Rà soát gameplay và tiến trình

Lần rà 25/11 tập trung vào chiến đấu. Lần này đo thêm phần còn thiếu: **người chơi thật có đủ tài nguyên để đạt mức mà các ải đòi hỏi không**. Kết luận chính: không. Kinh tế hiện tại không theo kịp độ khó từ ải 10, và tới ải 13 thì gần như đứng hẳn.

## Cách đo

Công cụ mới [progress.js](../Tools/BalanceSim/progress.js) (`node Tools/BalanceSim/progress.js`), dùng lại bản mô phỏng trận `battle.js` với `catalog.json` hiện tại và các luật v1.

- Thu nhập: ví ban đầu, thưởng vượt ải lần đầu, treo máy, tùy chọn cày lại.
- Chi tiêu: nâng đều cấp cho mọi mèo đang ra trận, pháo đang dùng và giáp pháo đài.
- Số tầng và ô bộ binh lấy theo cấp tài khoản thật ở từng ải.
- Mỗi ô kết quả là 10 trận.

Giới hạn cần biết khi đọc số:
- Đây là bản port JS của `Battle.cs`, chưa đối chiếu lại trong Unity.
- Đội mẫu không có trang bị, chim chiến, quái đồng hành, di vật, sao pháo, thăng bậc. Người chơi thật sẽ mạnh hơn một chút so với cùng cấp.
- Chi tiêu "nâng đều" không phải tối ưu. Dồn tài nguyên vào ít mèo sẽ đi xa hơn vài ải.

Các yếu tố này làm lệch vài chục phần trăm, không bù được khoảng cách hàng chục đến hàng trăm lần ở dưới.

## A. Lỗ hổng tiến trình và kinh tế

### A1. Chi phí nâng cấp vượt xa thu nhập (nghiêm trọng nhất)

Cấp thấp nhất để thắng 8/10 trận, và thời gian treo máy cộng dồn để mua được cấp đó (thưởng vượt ải + treo máy, không cày lại):

| Ải | Cấp cần | Xu cần (cả đội) | Giờ treo máy cộng dồn |
| --- | --- | --- | --- |
| 1–9 | L1 | 0 | 0 |
| 10 (boss) | L5 | 11.244 | 10 |
| 12 | L9 | 53.072 | 62 |
| 13 | L17 | 271.181 | 321 |
| 15 (boss) | L20 | 486.191 | 555 |
| 17 | L28 | 1.119.196 | 1.148 |
| 20 (boss) | L35 | 1.955.945 | 1.816 |

1.816 giờ là khoảng 76 ngày treo máy liên tục không sót giờ nào. Nguyên nhân:

- Thưởng vượt ải lần đầu quá nhỏ so với giá nâng cấp. Ải 10 thưởng 400 xu và 70 catXp; một lần lên cấp của **một** mèo ở L15 tốn 4.059 xu và 680 catXp.
- Treo máy ở tiến độ ải 10 cho 740 xu mỗi giờ; cùng lần lên cấp đó cần 5,5 giờ treo.
- Giá tăng theo lũy thừa (xu `80·L^1.45`), thu nhập treo máy chỉ tăng 6,5% mỗi ải.

Thử bốn kiểu người chơi:

| Kiểu chơi | Bắt đầu thua (dưới 50%) |
| --- | --- |
| Chơi liền một mạch, không chờ | Ải 10 |
| Chơi liền, cày lại mỗi ải 5 lần | Ải 13 |
| Mỗi ải cách nhau 2 giờ treo máy | Ải 12 |
| Mỗi ải cách nhau 12 giờ treo máy (228 giờ tổng) | Ải 13 |

Chờ 12 giờ mỗi ải vẫn kẹt ở ải 13, tức là chờ lâu hơn gần như không giúp gì.

### A2. Độ khó phẳng 9 ải rồi dựng đứng

Ải 1–9 thắng 10/10 bằng đội cấp 1, pháo đài còn 75–100% HP. Người chơi không cần nâng cấp gì trong gần nửa game. Sau đó: ải 10 cần L5, ải 12 cần L9, ải 13 nhảy lên L17. Bước nhảy 12 → 13 một mình nó tốn hơn 250 giờ treo máy.

Boss không phải đỉnh khó: boss ải 5 thắng bằng cấp 1; boss ải 15 cần đúng bằng ải 14.

### A3. Trận đánh kiểu được ăn cả, ngã về không

Khi thử chỉnh từng ải (mục phương án), đội đúng cấp thắng với 70% HP, nhưng đội thiếu 3 cấp thua 0/10 ở ải 6, 8, 15, 18. Ở ải 12 thì thiếu 3 cấp vẫn thắng 10/10. Độ nhạy theo cấp không đều, và hầu như không có trận "suýt thắng". Người chơi không cảm nhận được mình đang tiến gần, chỉ thấy thắng dễ hoặc thua trắng.

### A4. Nguồn xu lệch: treo máy yếu nhất, đấu trường là lỗ hổng

Xu mỗi giờ ở tiến độ ải 10:

| Nguồn | Xu mỗi giờ |
| --- | --- |
| Treo máy | 740 |
| Cày lại ải 10 | 6.400 |
| Đấu trường, thắng liên tục | 12.000 (kèm 4.800 bụi, 1.500 XP tài khoản) |
| Nhiệm vụ ngày + rương ngày | 1.000 mỗi **ngày** |

- Đấu trường cho 200 xu mỗi trận thắng, **không giới hạn lượt**; chỉ huy hiệu bị chặn 40 mỗi ngày. Đối thủ yếu nhất ở cấp 4, nên đánh lặp đối thủ này là cách kiếm xu và XP tài khoản tốt nhất game.
- Treo máy, lẽ ra là trụ cột của game idle, kém đấu trường 16 lần.
- Nhiệm vụ ngày thưởng 40 xu và 10 catXp mỗi nhiệm vụ, không đáng công.
- Xu rơi trong trận là 1 xu mỗi quái (khoảng 30 xu mỗi trận), không có ý nghĩa.

### A5. Hết nội dung ở ải 20, trong khi các trần đặt rất xa

- Tổng XP tài khoản từ 20 lần vượt ải đầu là 6.850, tương đương cấp 55. Tầng pháo đài thứ 4 và 5 mở ở cấp 60 và 80, tức là sau khi đã hết ải.
- Trần cấp mèo 240, tài khoản 300, 12 bậc thăng tới TRANSCENDENT, nhưng không có ải nào sau ải 20 để dùng.

## B. Lỗ hổng ở vòng chơi và mở khóa

| # | Vấn đề | Bằng chứng |
| --- | --- | --- |
| B1 | Ô bộ binh thứ 3 mở sau ải 2 nhưng người chơi chỉ có 3 mèo (1 vận hành pháo, 2 bộ binh). Gọi đồng đội mở ở ải 4; 5 vé ban đầu nằm im tới lúc đó. | `SquadCount` cấp 8; `balance.unlocks.summon` 4 |
| B2 | Thử thách trăng mở ở ải 10 nhưng thắng không được gì. | `classicCleared` được ghi ở `Battle.cs`, không chỗ nào đọc |
| B3 | Cả 10 pháo có sẵn từ đầu. Màn Pháo đài mở ở ải 3 không có gì để sưu tầm; tầng 2 phải tới cấp tài khoản 20 (khoảng ải 7). | `Profile.New` |
| B4 | Di vật là tính năng chết: lần nâng đầu tốn 10 đá, nguồn đá duy nhất là 1 viên ở mốc sưu tầm đủ 20 loài. | `catalog.json` chỉ có một chỗ cho `relicStone` |
| B5 | Gọi đồng đội dùng tỉ lệ viết cứng, bỏ qua `balance.gacha.weights`. 20 mèo chỉ có COMMON 7, RARE 7, ELITE 6, nên bảo hiểm 40 lượt (`pityHigh`) không bảo hiểm được gì. | `Profile.Summon` |
| B6 | "Lực chiến đề nghị" đánh lừa: hồ sơ mới đã có khoảng 1.050 so với 500 đề nghị ở ải 1, vì cộng mọi mèo đang sở hữu và nhân đôi tốc độ. | `Profile.Power` |
| B7 | Đấu trường có 6 đối thủ cố định (cấp 4–40). Điểm rating không đổi ra được gì, không có mùa. | `Opponent.All` |
| B8 | Passive `fortressDefPct` của quái đồng hành có trong dữ liệu nhưng `Battle.cs` không đọc. | 0 chỗ dùng trong `Battle.cs` |

## C. Chiến đấu: tồn đọng từ lần rà 25/11

Chưa xử lý, kiểm tra lại trong dữ liệu hôm nay:
- Mỗi ải chỉ có 1 đợt với cùng lịch sinh quái 0/25/55 giây; chỉ khác số lượng (24 → 36 con).
- Mỗi ải thêm đúng 1 loài quái mới; ải 18–20 không có gì mới.
- Di chuyển pháo đài, khóa mục tiêu chưa thành quyết định chiến thuật.

Theo lần đo 25/11, chưa đo lại: kỹ năng Drone và Mồi nhử thắng 0/10 ở ải 12; súng mạnh nhất hơn súng yếu nhất khoảng 3 lần.

## Phương án khắc phục

### Đợt 1 – Kinh tế và đường độ khó (chủ yếu sửa dữ liệu)

Đây là phần chặn người chơi lại, nên làm trước.

1. **Đặt nhịp mục tiêu rồi cân theo nó.** Đề xuất: ải 1–5 trong phiên đầu (khoảng 30 phút), ải 10 vào ngày thứ 2, ải 20 sau khoảng 2 tuần chơi 2 phiên mỗi ngày.
2. **Chỉnh riêng từng ải theo đường cấp mục tiêu** `L = 1 + 1,25 × (ải − 1)`, để ải nào cũng cần nâng một chút. Lượt chỉnh thử bằng mô phỏng cho hệ số nhân vào `enemyHpMult` và `enemyAtkMult` hiện tại:

   | Ải | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
   | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
   | Hệ số | 1,19 | 1,12 | 1,41 | 1,70 | 1,82 | 1,70 | 1,46 | 2,26 | 1,77 | 1,35 |

   | Ải | 11 | 12 | 13 | 14 | 15 | 16 | 17 | 18 | 19 | 20 |
   | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
   | Hệ số | 1,50 | 1,15 | 0,97 | 0,81 | 1,03 | 0,90 | 0,78 | 0,79 | 0,77 | 0,72 |

   Tức là nửa đầu khó lên, nửa sau dễ đi. Bảng này là điểm xuất phát, chưa dùng thẳng được: vì A3, vài ải vẫn thắng 6–7/10 dù HP còn nhiều.
3. **Thu hẹp khoảng cách giá và thu nhập.** Với đường cấp ở trên, để thưởng lần đầu trả 55–100% chi phí lên ải kế tiếp thì cần khoảng 3.000–6.000 xu ở ải 2–5 và 17.000–84.000 xu ở ải 10–20, so với 160–700 hiện tại. Bơm thưởng lên 50 lần là quá tay; nên làm đồng thời ba việc:
   - hạ số mũ chi phí (`levelUp.goldExp` 1,45 và `xpExp` 1,22, tương tự cho pháo và giáp);
   - tăng thưởng vượt ải lần đầu;
   - tăng treo máy lên vài lần và cho tăng nhanh hơn theo ải.

   Con số cuối cần một lượt cân bằng riêng bằng `progress.js`; tôi chưa chốt được trong lượt rà này.
4. **Bịt lỗ đấu trường:** xu, bụi và XP tài khoản chỉ cho 5 trận thắng đầu mỗi ngày.
5. **Nhiệm vụ ngày và xu rơi trong trận** tăng theo ải đã vượt, để phần chơi chủ động có giá trị ngang vài giờ treo máy.

### Đợt 2 – Vá vòng chơi (sửa nhỏ, độc lập nhau)

- B1: tặng 1 mèo khi vượt ải 2, hoặc dời Gọi đồng đội xuống ải 2 (đổi một số trong `balance.unlocks`).
- B2: Thử thách trăng có thưởng lần đầu và thưởng tuần.
- B3: chỉ phát 3–4 pháo ban đầu, số còn lại làm thưởng vượt ải; tầng 2 mở sớm hơn (khoảng ải 4).
- B4: bán đá di vật ở Tiếp tế và cho rơi từ boss.
- B5: đọc tỉ lệ từ `balance.gacha.weights`; bỏ bảo hiểm 40 lượt hoặc thêm mèo bậc cao hơn.
- B6: Lực chiến chỉ tính đội đang ra trận, giảm trọng số tốc độ; tính lại `recommendedPower` theo đường cấp mục tiêu.
- B8: đọc `fortressDefPct` trong `Battle.cs`.

### Đợt 3 – Chiến đấu bớt kiểu được ăn cả (cần sửa code)

- Tìm nguyên nhân A3 trước khi chỉnh số tiếp: nghi vấn là quái tầm xa dồn sát thương khi đội không kịp hạ, khiến thua nhanh dần. Cần đo theo từng ải trong `lab.js`.
- Nhiều đợt mỗi ải với chủ đề riêng (bầy, giáp, bay, pháo binh), boss có pha. Chi tiết đã có trong nhật ký 25/11.

### Đợt 4 – Nội dung sau ải 20

- Thêm chương, hoặc vòng lặp độ khó (ải 21+ dùng lại bản đồ với hệ số tăng), để các trần cấp 240/300 và tầng 4–5 có chỗ dùng.
- Đấu trường có mùa và thưởng theo rating.

## Thứ tự đề xuất

Đợt 1 trước, vì nó quyết định người chơi có đi tiếp được không. B1 nên làm cùng lúc vì chỉ đổi một số và ảnh hưởng ngay 10 phút đầu. Đợt 3 và 4 là việc lớn, cần quyết định thiết kế trước khi làm.

## Đã làm: chiến dịch 300 ải cho nhịp "300 ải trong 4 ngày"

Mục tiêu do người dùng đặt: người chơi đi khoảng 300 ải trong 4 ngày, mỗi ngày chơi chủ động 2–3 giờ. Làm bằng công cụ [gen300.js](../Tools/BalanceSim/gen300.js), chạy `node Tools/BalanceSim/gen300.js` để xem báo cáo, thêm `--write` để ghi vào `catalog.json`.

**Cấu trúc**
- 300 ải = 20 vùng × 15 ải. Mỗi vùng dùng tên, cảnh nền, ảnh thu nhỏ và bộ quái của một ải cũ (trường `art` mới của ải). Ải trùm mỗi 5 ải, tổng 60 trùm.
- Lịch sinh quái nén lại (0/14/30 giây, trùm 0/18/40) để trận ngắn: trung bình 63 giây, tổng 5,2 giờ trận cho cả 300 ải. Cộng thời gian nâng cấp thì vừa khoảng 10 giờ, tức 4 ngày × 2,5 giờ.

**Độ khó**
- Cấp mục tiêu của đội ở ải s là `1 + 0,25 × (s − 1)`: L1 ở ải 1, L76 ở ải 300.
- Vì trận đánh gần như được ăn cả quanh một ngưỡng cấp, mỗi ải được chỉnh theo ngưỡng đó: đội ở 85% cấp mục tiêu (trùm: 90%) thắng khoảng một nửa. Kết quả mô phỏng: đội đúng cấp thắng 98% số trận, đội thiếu 15% cấp thắng 50%.
- Bốn ải đội đúng cấp còn thắng dưới 7/10: 19, 20, 37, 38.
- Ải sau dựa nhiều hơn vào sát thương của quái thay vì máu, để trận không kéo dài.

**Kinh tế**
- Thưởng vượt ải lần đầu trả 90% chi phí đưa cả đội lên cấp mục tiêu kế tiếp (trùm thưởng gấp đôi ải thường). Giá nâng cấp giữ nguyên.
- Treo máy: mỗi giờ bằng một lần thưởng vượt ải (trung bình 5 ải cao nhất đã qua), tối đa 12 giờ. Bỏ công thức lũy thừa cũ vì với 300 ải nó nổ số.
- Cày lại ải: 15% thưởng lần đầu.
- Đấu trường: xu, bụi, XP tài khoản chỉ cho 5 trận thắng đầu mỗi ngày, tính theo ải cao nhất đã qua.
- Nhiệm vụ ngày và rương ngày tính theo thưởng của ải cao nhất đã qua.
- Trùm thưởng thêm 15 tinh chất và 5 đá rèn, vì mèo phải thăng bậc để vượt trần cấp 20/40/60 và pháo phải nâng sao để vượt cấp 40.
- XP tài khoản mỗi ải `20 + 1,3 × s`: tầng 2 mở quanh ải 27, tầng 5 quanh ải 135; ô bộ binh 3/4/5 quanh ải 9/19/38.

**Mốc mở tính năng mới** (`balance.unlocks`): Rương AFK và Bách khoa 1 · Quái thú 2 · Kỹ năng 3 · Nhiệm vụ, Thành mèo, Gọi đồng đội 5 · Tiếp tế 8 · Pháo đài 10 · Đấu trường 20 · Đội lưu 25 · Cộng hưởng 30 · Thử thách trăng 50. Gọi đồng đội mở trước khi ô bộ binh thứ 3 mở, nên không còn ô trống vì thiếu mèo.

**Mã game sửa theo**
- `Catalog.cs`: ải có `art`; `Battle.cs`, `CatTanksGame.cs`: bỏ các số 20 viết cứng.
- `BattleFlowUI.cs`: bản đồ hiện 4 tab chương mỗi lần, có ‹ › để lật (60 chương).
- `Profile.cs`: treo máy theo thưởng ải; Lực chiến chỉ tính đội đang ra trận, `recommendedPower` tính lại theo đó.
- `Battle.cs`: huy hiệu trùm tăng chậm hơn (60 trùm thay vì 4).
- Công cụ editor: `ProjectSetup` kiểm 300 ải; `MockupGameUIValidation` dùng hồ sơ đã qua hết ải.

**Giới hạn**
- Tất cả là kết quả mô phỏng JS; chưa chạy trong Unity.
- Đội mẫu không có trang bị, chim chiến, quái đồng hành, nên game thật dễ hơn mô phỏng một chút.
- Trận đánh vẫn kiểu được ăn cả (mục A3); lượt này chỉ đặt ngưỡng đúng chỗ, chưa sửa nguyên nhân.
- Di vật, gacha, Thử thách trăng không thưởng (B2, B4, B5) chưa sửa. Trang bị vẫn chỉ có 5 món từ thưởng ải.
- `progress.js` và `lab.js stages` viết cho 20 ải cũ, số liệu của chúng không còn áp dụng cho dữ liệu mới.
