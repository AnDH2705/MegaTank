# 01/12/2026 — Giao việc cho Codex: ảnh HUD màn chiến đấu

Người giao: Claude, theo yêu cầu của người dùng. Người làm: Codex. Nhánh `ui/battle-hud`, worktree `F:\tank\MegaTank-battle-hud`.

## Mục tiêu

Màn chiến đấu vừa đổi bố cục HUD (commit `e3a852de`, file `Sources/CatTanks/Assets/CatTanks/Scripts/StudioBattleHUD.cs`). Bố cục đã khớp ảnh concept, nhưng khung, nút và icon vẫn là ảnh cũ. Việc của bạn là tạo bộ ảnh HUD mới để màn chơi trông giống concept, và đặt vào đúng đường dẫn dưới đây. Claude sẽ nối ảnh vào code sau khi bạn giao.

Hai ảnh đính kèm:

1. **Concept** (đích cần đạt về hình ảnh): `C:\Users\trieu\Desktop\xem trc\lam_moi\battle-stage-1_upgrade.png`.
2. **Hiện trạng** (bố cục mới, ảnh cũ): `Sources/CatTanks/Captures/SimBattle/battle-stage-1.png`. Đây là ảnh dựng lại theo toạ độ trong code, không phải ảnh chụp trong Unity.

So hai ảnh để thấy phần cần làm: nút kỹ năng mỗi loại một màu, huy hiệu số, dải tên ải màu tím, nút tạm dừng vàng, và các icon nhỏ (đồng hồ, tia sét, đồng hồ cát, dấu chân, đầu mèo, đầu quái).

## Ảnh cần giao

Tất cả đặt trong thư mục mới `Sources/CatTanks/Assets/CatTanks/Resources/Art/Interface/Battle/`. Đúng tên file, vì code sẽ gọi theo tên.

### Khung cắt 9 mảnh (PNG 128×128, nền trong suốt)

Dựng giống hệt cách dựng `Art/Interface/Cats/Blue.png`: bo góc, viền đậm, bóng đổ ở cạnh dưới, phần giữa phẳng để kéo giãn được. Viền cắt 34px mỗi cạnh; không đặt chi tiết nào (ánh sáng, đốm, hoạ tiết) trong vùng giữa 60×60 vì vùng đó bị kéo giãn.

| File | Dùng cho | Màu theo concept |
| --- | --- | --- |
| `SkillGold.png` | Nút kỹ năng hỗ trợ (Sửa chữa, Hiệu triệu) | Vàng cam |
| `SkillRed.png` | Nút kỹ năng sát thương (Mưa tên lửa, Pháo quỹ đạo, Cảm tử) | Đỏ hồng |
| `SkillCyan.png` | Nút kỹ năng phòng thủ (Lá chắn, Mồi nhử) | Xanh ngọc |
| `SkillViolet.png` | Nút kỹ năng khống chế (Bão băng, Nam châm) | Tím |
| `SkillBlue.png` | Nút Drone, Lồng thú, Lồng trăng | Xanh dương |
| `TitleStrip.png` | Dải tên ải, kéo ngang tới 878×66 | Tím đậm, viền tím sáng, hai đầu bo tròn |
| `PauseGold.png` | Nút tạm dừng 70×64 | Vàng |

Nút kỹ năng hiển thị ở 120×112, nên ở cỡ đó phải rõ và không vỡ viền.

### Icon và chi tiết (PNG 256×256, nền trong suốt)

Cùng phong cách với bộ `Art/Interface/IconRefresh/` (nét viền đậm, bóng nhẹ, màu rực), hình nằm giữa, chừa lề khoảng 8%.

| File | Nội dung | Hiển thị ở cỡ |
| --- | --- | --- |
| `NumberBadge.png` | Ô vuông bo góc màu xanh dương, viền sáng, để trống giữa cho code vẽ số | 30×30 |
| `IconClock.png` | Đồng hồ bấm giờ, trắng | 38×38 |
| `IconPaw.png` | Dấu chân mèo, vàng | 38×38 |
| `IconEnergy.png` | Tia sét, vàng | 38×38 |
| `IconHourglass.png` | Đồng hồ cát, vàng | 22×22 |
| `IconFortressCat.png` | Đầu mèo tam thể như góc trái concept | 50×50 |
| `IconHorde.png` | Đầu quái có sừng, hồng đỏ, như góc phải concept | 48×48 |
| `IconPause.png` | Hai vạch tạm dừng, trắng, viền nâu | 42×42 |

Icon hiển thị rất nhỏ, nên hình phải đơn giản và đọc được ở cỡ ghi trong bảng. Kiểm bằng cách thu nhỏ về đúng cỡ đó.

## File .meta

Mỗi PNG cần một file `.meta` đi kèm, nếu không Unity sẽ nhập sai kiểu và mất viền cắt.

- Khung: sao `Art/Interface/Cats/Blue.png.meta`, đổi `guid` thành giá trị mới (32 ký tự hex, không trùng file nào trong repo), giữ `spriteBorder: {x: 34, y: 34, z: 34, w: 34}`.
- Icon: sao `Art/Interface/IconRefresh/Pause.png.meta`, đổi `guid` mới.
- Thư mục `Battle` cũng cần `Battle.meta`: sao `Art/Interface/IconRefresh.meta`, đổi `guid` mới.

## Giới hạn

- Chỉ làm trong `Sources/CatTanks`. Không đụng `Sources/MegaTanks`.
- Chỉ thêm file mới trong `Art/Interface/Battle/` và ảnh nguồn trong `ArtSource/BattleHud/`. Không sửa, không ghi đè ảnh nào đang có (kể cả `Interface/Cats`, `IconRefresh`, `Scenery`), không sửa file `.cs`, prefab, hay `catalog.json`. Các màn khác đang dùng chung ảnh cũ.
- Nền trận (thư mục `Scenery`) và ảnh nhân vật, quái không thuộc việc này.
- Không dùng tên, nhân vật hay hình ảnh của game khác.
- Không commit, không push. Để thay đổi trong working tree cho Claude xem.

## Khi xong

1. Ghép một bảng xem chung tất cả ảnh mới trên nền tối và nền sáng, lưu `C:\Users\trieu\Desktop\xem trc\UI-moi\v13-codex-bo-anh-hud.png`.
2. Ghi nhật ký vào `Sources/CatTanks/NHAT_KY_2026-12-01_HINH_ANH_UI_UX.md` (nhật ký của Codex, không ghi vào `NHAT_KY_CLAUDE`).
3. Trả lời bằng danh sách file đã tạo, kích thước từng file, và ảnh nào bạn thấy chưa đạt hoặc đã phải làm khác yêu cầu.

## Kết quả (cùng ngày)

- Codex giao đủ 15 sprite trong `Art/Interface/Battle/`, kèm 16 file `.meta` và 15 ảnh nguồn trong `ArtSource/BattleHud/` (13,9 MB). Không commit, không đụng file nào ngoài phạm vi.
- Claude kiểm: đúng kích thước (khung 128×128, icon 256×256), khung có `spriteBorder` 34, 16 guid khác nhau và không trùng file nào trong repo.
- Trả lại một ảnh: `IconClock.png` màu tím đậm, chìm vào dải tên ải; yêu cầu làm lại màu trắng. Codex đã làm lại (mặt trắng, vỏ bạc, viền đậm), giữ nguyên `.meta`; Claude kiểm trên ảnh xem trước, đọc rõ.
- Codex không ghi được vào Desktop (sandbox), nên bảng xem chung nằm ở `%TEMP%\CatTanks-Codex-HUD\`; Claude chép sang `Desktop\xem trc\UI-moi\v13-codex-bo-anh-hud.png`.

## Nối ảnh vào game (Claude)

- `StudioBattleHUD.cs`: thêm `BattleSprite`, `BattleIcon`, `BattleFrame`, `BattlePlate`, `SkillFrame`. HUD gọi ảnh mới theo tên; file nào thiếu thì dùng ảnh cũ, nên xoá thư mục `Battle` là quay về hình cũ.
- Màu khung theo nhóm kỹ năng: hỗ trợ (heal, rally) vàng; sát thương (barrage, orbital, kamikaze) đỏ; phòng thủ (shield, decoy) xanh ngọc; khống chế (freeze, magnet) tím; drone và hai lồng xanh dương.
- Nút kỹ năng có huy hiệu số ở góc trái trên; dòng giá có icon tia sét (đủ dùng) hoặc đồng hồ cát (đang hồi).
- `Captures/SimBattle`: `render.html` và `dump.js` dùng đường dẫn tương đối theo chính nó, để chạy đúng trong mọi worktree (trước đó viết cứng thư mục `main`).

## Còn mở

- Nút đang hồi bị nhân màu xám (`disabledColor`) nên khung đỏ thành đỏ sẫm; concept để nguyên màu khi đang hồi. Chờ người dùng quyết.
- Nền trận trong concept sáng và rực hơn; chưa giao vì là 20 bộ nền.
- Chưa chạy trong Unity.
## Bổ sung: hồi chiêu hiện màu dần, quỹ đạo ong (theo quyết định của người dùng)

Người dùng quyết ba điểm còn mở: nút đang hồi chiêu hiện màu dần theo thời gian hồi; không động vào nền trận; đổi quỹ đạo của quái bị hàng nút che (đẩy lên cao hoặc bay ngang).

- **Hồi chiêu** (`StudioBattleHUD.cs`, `SkillShade`): nút kỹ năng không còn xám cả khối. Một lớp tối (Image kiểu Filled, dọc, gốc trên) phủ kín nút lúc vừa dùng rồi rút dần lên trên, nên màu nút hiện lại từ đáy theo `cd / skill.cooldown`. Thiếu năng lượng thì phủ kín. Số thứ tự, tên và thời gian hồi nằm trên lớp tối nên vẫn đọc được.
- **Quỹ đạo ong** (`Battle.cs`, và bản port `Tools/BalanceSim/battle.js`): chỉ hành vi `bee` (Ong sát thủ) có đường bay xuống thấp hơn mặt đất (tâm 125–405, thân chạm tới y 31, tức sau hàng nút). Đổi thành lượn sóng phía trên mặt đất: tâm = 175 + 0,43 × cỡ + 150 ± 110, điểm thấp nhất của thân cao hơn mặt đất 40. Các quái bay khác (bướm, đại bàng sư tử) vốn đã bay cao; quái mặt đất đứng trên vạch 175, không bị nút che.
- **Nền trận**: không đổi gì.
- Kiểm nhịp bằng `journey.js` sau khi đổi quỹ đạo ong: xem kết quả ghi trong báo cáo phiên.