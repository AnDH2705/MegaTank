# Nhật ký Claude ngày 01/12/2026 – Rà soát lỗi logic và dữ liệu

Phạm vi: toàn bộ logic trong `Assets/CatTanks/Scripts` (trận đấu, hồ sơ, kinh tế, mở khóa, các màn doanh trại / thành mèo) và `Resources/Data/catalog.json` (300 ải). Chỉ đọc và đối chiếu, **chưa sửa gì**. Máy này không có Unity nên chưa chạy Play Mode.

## Dữ liệu đã kiểm và sạch

Script đối chiếu chéo `catalog.json` không tìm thấy lỗi cấu trúc:

- Không trùng id (40 vũ khí, 20 quái, 20 mèo, 300 ải); `index` và `id` của ải liên tục 1–300.
- Mọi `types` của đợt quái, `gun` của mèo, `moduleReward`, `gearReward` đều trỏ tới id có thật; quái và `monsterBook` khớp 1–1.
- Mỗi đợt: tổng `bursts.count` bằng `count`, `after` tăng dần, ải trùm đúng nhịp 5 ải, `beast-8` chỉ nằm trong đợt trùm.
- Thưởng là số nguyên dương, thưởng lặp không vượt thưởng lần đầu, lực chiến đề nghị không giảm.
- Tỉ lệ gacha trong code (5000/3500/1200 trên 9700) khớp `balance.gacha.weights`; mọi độ hiếm đều có mèo.

## Lỗi logic

1. **Một chim chiến lắp được vào mọi ô cùng lúc.** `BarracksSectionsUI.cs:325` cho chọn từ toàn bộ `profile.modules` mà không gỡ khỏi ô cũ (mèo, quái, cổ vật, trang bị đều có bước gỡ). Có 1 con `pack-19` (ải 21) là lắp được 10 ô: 10 lần hồi máu và +150 năng lượng mỗi 7 giây, gần gấp đôi tốc độ hồi năng lượng gốc.
2. **Nhận rương AFK làm mất phần lẻ.** `Profile.Idle` làm tròn xuống từng loại, `ClaimIdle` (`StudioEconomyScreens.cs:14`) đặt lại `lastIdle = now`. Vé gọi mèo cần treo liền 12 giờ mới ra 1 vé (dưới ải 50); nhận ở 11 giờ 59 phút thì được 0 và đếm lại từ đầu. Đá rèn (0,4/giờ) và lồng thú cũng vậy. Nút NHẬN mở sau 60 giây nên người nhận thường xuyên gần như không bao giờ có ba loại này.
3. **Ô Cộng hưởng mở theo mốc cũ.** `Profile.NexusSlots` mở ô ở ải 4/6/8/10/13, nhưng Cộng hưởng mở ở ải 30, nên vào là đủ 8 ô. Dòng chú thích ở `BarracksSectionsUI.cs:501` cũng ghi mốc cũ.
4. **Đấu trường: thoát trận vẫn nhận 2 huy hiệu.** `Battle.Finish` tính rút lui là thua; 20 lần vào rồi thoát là đủ trần 40 huy hiệu mỗi ngày.
5. **Tiềm ẩn, chưa xảy ra:** lịch `bursts` so với `time` của cả trận (`Battle.cs:305`), sang đợt 2 chỉ đặt `burstTimeOffset = 0`. Hiện mọi ải có 1 đợt nên chưa lộ; thêm ải nhiều đợt thì các nhóm của đợt sau ra dồn một lúc.

## Lỗ hổng dữ liệu (nội dung không theo kịp 300 ải)

6. **Di vật không dùng được.** Lần đầu tốn 10 đá di vật; nguồn duy nhất trong cả game là 1 viên ở mốc sưu tập 20 loài.
7. **Trang bị và chim chiến chỉ rơi ở ải 6–21.** `gen300.js:156` chép lại bảng cũ. Cả game có 5 món trang bị (đều COMMON) cho 20 mèo, và 6/20 chim (`pack-0,1,2,4,6,19`); 14 chim còn lại không có cách nào lấy.
8. **Kỹ năng mở muộn nhưng chỉ số đứng yên.**
   - Nam châm (ải 150): quả cầu rơi vẫn là 1 xu mỗi quái, trùm 10 xu, trong khi thưởng ải 150 là 39.800 xu.
   - Mồi nhử (ải 100): 800 HP cố định; ở ải 100 một con kiến đánh 1.458, nên mồi chỉ đỡ đúng một đòn.
   - Bão băng 120 sát thương, quái hồi máu +180 HP, độc lên pháo đài 52/giây đều không nhân theo ải (HP quái ×27, ATK ×96 ở ải 300).
9. **Hồi chiêu ngắn hơn thời gian hiệu lực.** Lá chắn 7 giây hiệu lực / 8 giây hồi (cấp 8: hồi 6,25 giây, tức phủ kín, giảm 94% sát thương); Tiếp viện 10/7; Drone 14/8. Chỉ còn năng lượng là giới hạn. `journey.js` cũng bấm lá chắn liên tục nên độ khó hiện tại đã tính theo cách chơi này; ghi lại để biết, không hẳn là lỗi.

## Chữ và số lệch với dữ liệu

10. `BarracksUI.cs:209`: "Vượt ải 2–4 và 6–7 để nhận trang bị"; thực tế là ải 6, 9, 12, 18, 21.
11. `TownUI.cs:91` "MỞ KHÓA SAU ẢI 4" (thật: 5), `:137` "MỞ SAU ẢI 3" (thật: 8), `:154` "VƯỢT ẢI 5" (thật: 20). `GuardNavigation` chặn trước nên người chơi không thấy, nhưng nên đổi sang `FeatureLockText`.
12. Màn Kỹ năng mở ở ải 3 trong khi Sửa chữa, Mưa tên lửa dùng được từ ải 1 và Lá chắn mở ở ải 2.
13. `balance` trong `catalog.json` còn nhiều giá trị code không đọc và đã lệch với code: `idle.scrollStageDiv` 5 (code 50), `idle.beastCageStageDiv` 4 (code 20), `idle.forgePerStageHour` 0,05 (code 0,01), `pvp.winCoins/winDust`, `nexus.slotUnlocks`, `skills.bossCoreFirst/Repeat`, toàn bộ `campaign.*`, `daily.bonus`; ải còn trường `fortressHpMult` không dùng. Ai chỉnh các số này sẽ không thấy game đổi.

## Đề xuất thứ tự sửa

- Sửa ngay, ít rủi ro: 1, 2, 4, 10, 11.
- Cần quyết định thiết kế: 3 (mốc ô mới), 6, 7 (rải thưởng qua `gen300.js`), 8 (nhân chỉ số kỹ năng theo ải hay theo cấp kỹ năng).
- Dọn dẹp: 13.

---

# Vòng 2 (cùng ngày): sửa trên nhánh `fix/logic-du-lieu` và rà tiếp

Nhánh `fix/logic-du-lieu`, worktree `F:\tank\MegaTank-fix-logic`. Chưa gộp vào `main`, chưa chạy trong Unity. Đã kiểm cú pháp bằng Roslyn (0 lỗi) và chạy lại `journey.js` (vẫn xong 300 ải ở ngày 4, cả 3 lượt).

## Đã sửa

| Mục | Sửa gì | Tệp |
| --- | --- | --- |
| 1 | Lắp chim vào ô mới thì gỡ khỏi ô cũ (`EquipModule`); trong trận mỗi chim chỉ ra một lần, kể cả hồ sơ cũ còn lắp trùng | `BarracksSectionsUI.cs`, `Battle.cs` |
| 2 | Rương AFK giữ phần lẻ sang lần nhận sau (`Profile.idleCarry`, `Profile.ClaimIdle`) | `Profile.cs`, `StudioEconomyScreens.cs`, `journey.js` |
| 4 | Rút lui ở đấu trường: vẫn mất điểm, không có huy hiệu, không tính nhiệm vụ ngày | `Battle.cs` |
| 5 | Sang đợt mới thì mốc `after` tính từ đầu đợt | `Battle.cs`, `battle.js` |
| 10, 11 | Chữ mốc mở khóa và mốc nhận trang bị lấy từ dữ liệu | `BarracksUI.cs`, `TownUI.cs` |
| 14 | Nội tại `fortressDefPct` của quái đồng hành (xem dưới) | `Battle.cs` |
| 15 | Ba phép kiểm tra Editor giữ số cũ (xem dưới) | `ProjectSetup.cs`, `MockupGameUIValidation.cs` |

Chưa đụng tới: 3, 6, 7, 8, 9, 12, 13 (cần quyết định thiết kế).

## Lỗi tìm thêm

14. **Nội tại "giáp pháo đài" của quái đồng hành không có tác dụng.** `monsterBook` ghi `fortressDefPct` cho Bọ sừng đỏ (2%) và Tê giác bọc giáp (3%), nhưng `Battle.cs` chỉ đọc `maxHpPct` và `energyRegen`. Đã sửa: giảm sát thương lên pháo đài theo tổng, trần 8% (cùng mức trần của `maxHpPct`).
15. **Bài tự kiểm tra trong Editor giữ số cũ, chạy là báo lỗi dù game đúng.**
    - `ProjectSetup.cs` (menu CatTanks > Validate Port): năng lượng đầu trận đòi 200 (thật: 120 = 600 × `startFrac` 0,2); HP sói ải 1 đòi 234 (thật: 1.866).
    - `MockupGameUIValidation.cs`: thưởng nhiệm vụ đòi +40 xu, trong khi thưởng giờ tính theo ải cao nhất (31.800 xu ở ải 300).
    - Đã đổi cả ba sang tính từ dữ liệu. Các bài kiểm tra UI khác bấm theo toạ độ nên không kiểm được nếu thiếu Unity.
16. **Mô tả vũ khí không khớp cơ chế** (chưa sửa, vì chưa rõ bên nào đúng):
    - `turret-9` "Điều khiển hai drone" nhưng `count` là 3.
    - `turret-0` "bỏ qua một phần giáp" và `gun-5` "xuyên giáp": `Battle.Damage` chỉ giảm giáp cho sniper, drill, laser, poison, arrow; shell và plasma không có.
    - `gun-1` "ưu tiên quái bay", `gun-9` "khóa quái bay": không có ưu tiên mục tiêu bay, chỉ có hệ số sát thương lên quái bay.
17. **Hệ số độ khó có chỗ tụt** (ghi lại, có thể là chủ ý của `gen300.js`): HP/ATK quái giảm ở đầu vùng khi quái mới xuất hiện (ải 134→136 giảm 14%, 179→181 giảm 15%), hợp lý vì quái mới nặng hơn. Có vài chỗ tụt giữa vùng không kèm quái mới (38→39 giảm 8%, 143→144 và 148→149 giảm 7%).

## Đã kiểm thêm và sạch

- Mọi id trong dữ liệu đều có ảnh: 40 vũ khí, 20 mèo, 20 quái, 10 kỹ năng, 15 loại vật phẩm, mũ/áo, 20 cảnh nền và `Layouts.json` đủ 20 vùng.
- Quái nào cũng xuất hiện trong chiến dịch; quái mới vào đều 15 ải một loài.
- Thưởng lần đầu và thưởng lặp tăng đều qua 300 ải, không có chỗ tụt.

---

# Vòng 3 (cùng ngày): các quyết định thiết kế, người dùng giao Claude tự chọn và làm

Vẫn trên nhánh `fix/logic-du-lieu`. Kiểm cú pháp bằng Roslyn: 0 lỗi. `journey.js` ở 2 / 2,5 / 3 giờ mỗi ngày cho kết quả trùng từng con số với `main` (xong ải 300 ở ngày 4; riêng lượt thứ 3 của mức 2 giờ là ngày 5, y như trước khi sửa). Chưa chạy trong Unity.

| Mục | Hướng đã chọn | Lý do | Chỗ sửa |
| --- | --- | --- | --- |
| 3. Ô Cộng hưởng | 3 ô lúc mở (ải 30), thêm ô ở ải 45 / 60 / 90 / 120 / 150 | Rải qua nửa đầu chiến dịch, lúc người chơi đã có trên 10 mèo. Code giờ đọc `balance.nexus.slotUnlocks`, đổi mốc chỉ cần sửa dữ liệu | `Profile.cs`, `BarracksSectionsUI.cs`, `catalog.json` |
| 6. Đá di vật | 10 viên ở lần đầu vượt mỗi ải chia hết cho 10 (30 lần, tổng 300 viên) | Nâng đủ 10 bậc di vật cho một mèo tốn 460 viên, nên 300 viên buộc phải chọn mèo để đầu tư | `gen300.js` (`RELIC_EVERY`, `RELIC_STONES`) |
| 7a. Chim chiến | 14 chim còn lại rơi ở ải 33, 51, 69, 87, 104, 122, 141, 159, 177, 196, 214, 232, 251, 269 | Khoảng 18 ải một chim; hai chim mạnh nhất để cuối (vuốt thép ải 251, khiên ải 269) | `gen300.js` (`NEW_MODULES`) |
| 7b. Trang bị | Thêm 27 món: mỗi 10 ải một món (33, 43, … 293), xoay vòng mũ / áo / giày / súng; độ hiếm tăng mỗi 60 ải, từ COMMON tới MYTHIC | Hệ số độ hiếm trong `balance.gear.rarityMult` đã có sẵn nhưng chưa món nào dùng | `gen300.js` (`gearAt`, `GEAR_RARITY`), trường mới `Stage.gearRarity`, `Battle.Finish` |
| 8a. Xu rơi trong trận | Cả ải rơi khoảng 30% thưởng xu lặp lại của ải đó; trùm rơi gấp 10 | Trước đây 1 xu mỗi quái ở mọi ải | `Battle.OrbCoins`, `balance.loot` |
| 8b. Nam châm | Hút mọi quả cầu đang rơi và nhân đôi xu của chúng | Trước đây chỉ hút sớm thứ đằng nào cũng tự nhặt | `SkillDef.coinMult`, `Battle.UseSkill` |
| 8c. Mồi nhử | HP bằng 25% HP pháo đài, +10% mỗi cấp kỹ năng (trước: 800 cố định) | Ở ải 100 một đòn thường đã hơn 800 | `SkillDef.hpPct` |
| 8d. Không kích, Mèo cảm tử | Sát thương nhân theo HP quái kể từ ải mở kỹ năng (60 và 210) | Giữ nguyên sức mạnh lúc mới mở trong suốt phần còn lại | `SkillDef.scaleFrom`, `Battle.SkillScale` |
| 16. Mô tả vũ khí | Sửa chữ cho khớp cơ chế (5 vũ khí), không đổi cơ chế | Đổi cơ chế sẽ đổi cân bằng đã chỉnh | `catalog.json` |
| 13. Số lệch trong `balance.idle` | Ghi lại đúng số code đang dùng (50 / 20 / 0,01) | Tránh người sau chỉnh nhầm | `catalog.json` |

## Thử rồi bỏ

- **Bão băng tăng sát thương theo ải.** `journey.js` cho thấy người chơi 3 giờ/ngày vượt luôn bức tường ở ải 274 và xong ở ngày 3, lệch mục tiêu 4 ngày. Bão băng là một trong bốn kỹ năng dùng để chỉnh độ khó, nên giữ nguyên 120; giá trị chính của nó là làm chậm 6 giây.

## Còn lại, chưa làm

- Mục 9 (hồi chiêu ngắn hơn thời gian hiệu lực) và 12 (màn Kỹ năng mở sau khi đã có kỹ năng): giữ nguyên, vì độ khó hiện tại đã chỉnh theo cách chơi này.
- Màn kết quả chỉ hiện 6 phần thưởng đầu; ải trùm có tới 12 loại nên đá di vật, lồng, thức ăn không hiện ra (vẫn được cộng). Cần chỉnh bố cục, thuộc việc UI.
- `journey.js` chưa mô phỏng trang bị, chim, di vật, xu rơi. Các thứ này đều làm người chơi mạnh hoặc giàu hơn một chút so với mô phỏng (xu rơi thêm khoảng 4,5% thưởng xu lần đầu).
- Hồ sơ cũ đã xếp mèo vào ô Cộng hưởng 4–8 trước mốc mới vẫn giữ hiệu lực ở các ô đó.
