# Nhật ký Claude ngày 01/12/2026 – Hướng dẫn tân thủ

Game chưa có hướng dẫn cho người chơi mới: vào game là thấy ngay màn chính, không ai chỉ phải bấm gì. Phiên này thêm hướng dẫn tân thủ. Làm trên nhánh `feat/huong-dan-tan-thu` (worktree `F:\tank\MegaTank-tutorial`), đã gộp vào `main` ngày 01/12/2026 (commit gộp `d5e77fb7`) theo yêu cầu của người dùng, **chưa chạy trong Unity**.

## Cách dẫn dắt

Theo cách quen thuộc của game idle (chỉ lấy cách dẫn dắt, art vẫn là của CatTanks): một mèo trợ lý nói trong khung thoại, màn hình tối đi và chỉ còn sáng nút cần bấm, có mũi tên nhún chỉ vào. Bước "bắt bấm" thì chỉ ô sáng bấm được; bước "nghe giải thích" thì chạm đâu cũng sang câu tiếp.

## Phiên đầu tiên

| # | Ở đâu | Mèo trợ lý nói / chỉ vào | Sang bước khi |
| --- | --- | --- | --- |
| 1 | Màn chính | Hai câu chào | Chạm |
| 2 | Màn chính | Chỉ nút XUẤT KÍCH | Popup Chuẩn bị mở |
| 3 | Chuẩn bị xuất kích | Chỉ nút XUẤT KÍCH | Vào trận |
| 4 | Trận, giây thứ 1 | Chỉ thanh HP pháo đài (trận đứng yên) | Chạm |
| 5 | Trận, từ giây thứ 4 | Chỉ một kỹ năng đang đủ năng lượng, ưu tiên Mưa tên lửa (trận đứng yên) | Kỹ năng được tung |
| 6 | Trận, 2,5 giây sau | Nói về chạm quái để khóa mục tiêu, phím A / D | Chạm |
| 7 | Kết quả | Chỉ nút VỀ MÀN CHÍNH (thắng và thua có câu riêng) | Về màn chính |
| 8 | Màn chính | Chỉ tab Doanh trại | Vào Doanh trại |
| 9 | Danh sách mèo | Chỉ thẻ mèo đầu tiên nâng cấp được | Mở chi tiết mèo |
| 10 | Chi tiết mèo | Chỉ nút NÂNG CẤP | Mèo lên cấp |
| 11 | Chi tiết mèo | Chỉ nút ‹ | Về danh sách |
| 12 | Danh sách mèo | Chỉ tab Hành quân | Về màn chính |
| 13 | Màn chính | Chỉ ô Rương AFK, giải thích | Chạm |
| 14 | Màn chính | Lời chúc | Chạm, hướng dẫn kết thúc |

- Thua hoặc rút lui ở trận đầu vẫn đi tiếp từ bước 8 (dạy nâng cấp rồi để người chơi tự thử lại), không ép đánh lại mãi.
- Không có mèo nào nâng cấp được thì bỏ qua các bước 8–12. Rương AFK còn khóa (chưa vượt ải 1) thì bỏ bước 13.
- Trong lúc hướng dẫn, popup "Tính năng mới" được hoãn; hướng dẫn xong popup mới hiện. Rương AFK đã giới thiệu ở bước 13 nên không báo lại bằng popup.
- Nút **BỎ QUA** luôn có ở góc khung thoại, phải chạm hai lần trong 3 giây để người mới không lỡ tay.
- Thoát game giữa chừng: bước lưu trong hồ sơ, vào lại sẽ tiếp tục từ bước hợp với màn hình đang đứng.

## Về sau: lần đầu vào tính năng vừa mở

Lần đầu người chơi tự vào một tính năng vừa mở khóa (Quái thú, Bách khoa, Kỹ năng, Nhiệm vụ, Thành mèo, Tiếp tế, Pháo đài, Gọi đồng đội, Đấu trường, Cộng hưởng, Đội lưu), mèo trợ lý nói một câu cách dùng, chạm để đóng. Câu chữ nằm ở bảng `FeatureGuides`.

## Ai không thấy hướng dẫn

- Hồ sơ cũ đã vượt ít nhất một ải: coi như đã xong, không bật lại.
- Công cụ editor và các lượt kiểm thử tự động (`UnlockAllFeatures`, lúc dựng prefab, hồ sơ thử `-catTanksTestProfile`).
- Trong Editor có thêm menu **CatTanks > Bỏ qua hướng dẫn tân thủ khi Play** (mặc định tắt). Vì tùy chọn "Chơi lại từ đầu mỗi lần Play" đang mặc định bật nên nếu không bật menu này thì mỗi lần Play sẽ gặp lại hướng dẫn.

## Code

- [Tutorial.cs](../Assets/CatTanks/Scripts/Tutorial.cs) (mới): các bước, điều kiện chuyển bước, lớp phủ (nền tối, viền vàng, mũi tên, khung thoại, nút BỎ QUA), câu hướng dẫn từng tính năng.
- Chuyển bước dựa vào **trạng thái game** (đang ở trang nào, popup nào, đã vào trận chưa, mèo đã lên cấp chưa), không dựa vào việc bấm trúng nút nào. Vì vậy thoát game giữa chừng hay đi đường khác vẫn không kẹt.
- Ô sáng lấy **khung thật của nút trên màn hình** (`GuideButton` / `GuideWidget` gọi ngay sau khi vẽ nút, rồi đổi `RectTransform` về toạ độ 1600×900), không chép toạ độ. Đổi bố cục màn nào thì ô sáng tự theo, miễn dòng đánh dấu còn nằm sau nút.
- Nguyên tắc an toàn: bước nào không tìm thấy nút mục tiêu, hoặc màn hình không đúng chỗ của bước (đang tạm dừng, đang mở popup khác), thì lớp hướng dẫn không khóa thao tác.
- Khi lớp hướng dẫn đang hiện: phím Esc, B, P, Space, Tab không có tác dụng; ở các bước trong trận thì trận đứng yên.
- Hồ sơ thêm `tutorialStep` và `tutorialDone`, không tăng `version`.
- Dòng đánh dấu đã thêm ở: `StudioScreens.cs` (XUẤT KÍCH, ô Rương AFK, thanh đáy, nút ‹), `BattleFlowUI.cs` (XUẤT KÍCH ở Chuẩn bị), `StudioBattleHUD.cs` (thanh HP, nút kỹ năng), `CatTanksGame.cs` (VỀ MÀN CHÍNH), `BarracksUI.cs` (thẻ mèo, NÂNG CẤP).
- Ảnh mới: [GuideArrow.png](../Assets/CatTanks/Resources/Art/Interface/Cats/GuideArrow.png) (mũi tên vàng viền tím, vẽ bằng SVG; nguồn ở `Captures/TutorialPreview/arrow.html`). Mèo trợ lý dùng ảnh có sẵn `IconRefresh/Ready.png`.

## Ảnh xem trước

Mười một ảnh `v14-*-huong-dan-*.png` trong `C:\Users\trieu\Desktop\xem trc\UI-moi`. Đây là ảnh dựng ngoài Unity: lớp hướng dẫn vẽ theo đúng toạ độ trong code, đặt lên các ảnh xem trước cũ của từng màn. Nền một số ảnh là bản cũ hoặc của nhánh khác (màn trận dùng HUD gọn của nhánh `ui/battle-hud`, màn chi tiết mèo là mockup v5), nên ở các ảnh đó ô sáng được canh theo hình nền; trong game ô sáng lấy theo nút thật. Trang dựng ảnh: `Captures/TutorialPreview/guide.html#<tên bước>`.

## Kiểm tra

- Kiểm tra cú pháp bằng Roslyn (C# 9): không lỗi.
- Biên dịch thử không có thư viện Unity và so với `main`: các lỗi mới chỉ là thiếu tên của Unity (`Mathf`, `Color`, `Image`…), không có tên nào của game bị sai.
- **Chưa chạy trong Unity.** Lỗi kiểu ở phần gọi API Unity và hành vi lúc chạy chưa được kiểm chứng.

## Việc còn lại

- Chạy trong Unity với hồ sơ mới, đi hết 14 bước. Cần xem kỹ: ô sáng có khớp nút không (nhất là nút kỹ năng và nút ‹), chạm vào ô sáng có tới được nút bên dưới không, phần tối có chặn được chạm không, mũi tên có nhún và có lật đúng chiều không, chữ trong khung thoại có vừa không.
- Thử thoát game giữa chừng ở vài bước rồi vào lại; thử thua trận đầu; thử BỎ QUA.
- (Đã xong, xem điểm dừng bên dưới.) Nhánh `ui/battle-hud` cũng sửa `StudioBattleHUD.cs`. Khi gộp cả hai, giữ lại hai dòng đánh dấu `GuideWidget("fort-hp")` (sau khung/thanh HP pháo đài) và `GuideButton("skill-"+skill.id)` (sau nút kỹ năng).
- Chưa có nút "Xem lại hướng dẫn" trong Cài đặt (popup Cài đặt đang kín chỗ).
- Đã gộp vào `main` (máy này), chưa push.

## Điểm dừng cuối ngày 01/12 – mai làm tiếp

Trạng thái:

- Hướng dẫn tân thủ đã nằm trên `main` của máy này (gộp ở `d5e77fb7`), **chưa push** (người dùng tự push), **chưa chạy trong Unity**.
- Sau đó `main` còn nhận thêm HUD trận gọn (`2a7d2b2e`), thông số đợt 1 và đồng bộ icon (tới `54bfc31e`). Đã kiểm lại: đủ 12 dòng đánh dấu `GuideButton` / `GuideWidget` ở các màn, kể cả hai dòng trong `StudioBattleHUD.cs`, không dòng nào bị mất khi gộp.
- Nhánh `feat/huong-dan-tan-thu` đã xoá theo yêu cầu của người dùng (code chỉ còn trên `main`), worktree `F:\tank\MegaTank-tutorial` đã gỡ. Ảnh xem trước `v14-*` vẫn ở `C:\Users\trieu\Desktop\xem trc\UI-moi`.
- Người dùng đã đồng ý gộp nhưng chưa nhận xét gì về 14 bước và lời thoại (do Claude tự chọn).

Việc mai, theo thứ tự:

1. Hỏi người dùng đã Play trong Unity chưa và kết quả ra sao. Nếu có lỗi biên dịch thì sửa trước hết (phần gọi API Unity chưa từng được biên dịch thật).
2. Sửa theo kết quả thử: ô sáng lệch nút, chạm không tới nút dưới ô sáng, phần tối không chặn chạm, mũi tên, chữ tràn khung thoại, bước nào bị kẹt.
3. Ảnh `v14` của màn trận và màn chính đã cũ so với `main` (HUD gọn và icon mới gộp sau). Nếu cần ảnh đúng thì dựng lại bằng `Captures/TutorialPreview/guide.html` trên nền ảnh mới.
4. Hỏi người dùng có muốn đổi bước hay câu chữ nào không, và có cần nút "Xem lại hướng dẫn" trong Cài đặt không.
5. ~~Xoá nhánh `feat/huong-dan-tan-thu`~~ – đã xoá ngày 01/12.
