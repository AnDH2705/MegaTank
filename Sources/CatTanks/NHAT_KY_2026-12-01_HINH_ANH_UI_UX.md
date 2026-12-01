# 01/12/2026 — Codex tạo bộ ảnh HUD chiến đấu

Đã bàn giao 15 sprite PNG RGBA trong `Assets/CatTanks/Resources/Art/Interface/Battle/`. Mỗi sprite có một tệp `.png.meta`, kèm `Battle.meta` cho thư mục. Lưu 15 ảnh gốc từ ImageGen trong `ArtSource/BattleHud/` với cùng tên.

| Tệp | PNG giao (px) | Hiển thị HUD (px) | PNG nguồn (px) |
| --- | ---: | ---: | ---: |
| `SkillGold.png` | 128×128 | 120×112 | 1261×1247 |
| `SkillRed.png` | 128×128 | 120×112 | 1263×1246 |
| `SkillCyan.png` | 128×128 | 120×112 | 1263×1246 |
| `SkillViolet.png` | 128×128 | 120×112 | 1254×1254 |
| `SkillBlue.png` | 128×128 | 120×112 | 1254×1254 |
| `TitleStrip.png` | 128×128 | 878×66 | 1261×1247 |
| `PauseGold.png` | 128×128 | 70×64 | 1263×1246 |
| `NumberBadge.png` | 256×256 | 30×30 | 1312×1199 |
| `IconClock.png` | 256×256 | 38×38 | 1536×1024 |
| `IconPaw.png` | 256×256 | 38×38 | 1312×1199 |
| `IconEnergy.png` | 256×256 | 38×38 | 1312×1199 |
| `IconHourglass.png` | 256×256 | 22×22 | 1536×1024 |
| `IconFortressCat.png` | 256×256 | 50×50 | 1536×1024 |
| `IconHorde.png` | 256×256 | 48×48 | 1536×1024 |
| `IconPause.png` | 256×256 | 42×42 | 1312×1199 |

## Tạo ảnh và hậu kỳ

Dùng ImageGen tích hợp, một lượt riêng cho mỗi sprite. Prompt chung yêu cầu một sprite HUD CatTanks tách nền alpha thật, chính diện, viền đậm gần đen, màu bão hòa, bóng và phản sáng hoạt họa 2D, dễ đọc khi thu nhỏ. Ảnh concept làm chuẩn màu và nét, ảnh hiện trạng làm tham chiếu bố cục. Prompt yêu cầu bỏ chữ và vật thể thừa.

- Năm nút kỹ năng dùng cùng chỉ dẫn về bo góc, viền nổi, bóng ngắn ở đáy, điểm sáng ở góc và mặt giữa phẳng. Màu lần lượt là vàng cam, đỏ san hô hồng, xanh ngọc, tím ánh hồng và xanh dương đậm.
- `TitleStrip` dùng lòng tím đậm và vành tím sáng, dạng gần vuông ở ảnh nguồn để xử lý kéo ngang. `PauseGold` dùng mặt vàng và viền vàng cam. `NumberBadge` là ô xanh bo góc có vành xanh băng, chừa chỗ cho số.
- Các prompt icon yêu cầu đồng hồ bấm giờ trắng có kim và núm, dấu chân vàng bốn ngón, tia sét vàng nghiêng phải, đồng hồ cát vàng với phần kính sáng, mặt mèo trắng có hai mảng tai tam thể, mặt quái hồng đỏ có hai sừng cong, và hai vạch tạm dừng trắng kem viền nâu có khe trong suốt.
- Cắt theo alpha, loại đốm rời, thu ảnh, cân giữa icon và giữ lề khoảng 20 px theo trục dài. Dùng lại biên từ ảnh sinh để dựng dải kéo giãn và làm phẳng đúng 60×60 px ở giữa mỗi khung.
- Tô lại mặt `SkillGold` và `PauseGold` để loại vệt bán trong suốt từ bản sinh. Làm đều mặt `SkillCyan` và chỉnh sừng `IconHorde` từ vàng sang hồng nhạt. Mặt `TitleStrip` phẳng và tối hơn concept để giữ màu đồng đều khi kéo ngang. Biểu cảm của hai icon đầu là bản vẽ mới theo concept.

## Kiểm tra và bàn giao

Đã kiểm kích thước và alpha của 15 PNG, xác nhận bảy khung có vùng giữa đồng màu và viền cắt 34 px ở bốn cạnh. Cả 16 tệp `.meta` khớp mẫu Unity tương ứng trừ GUID. Đã đối chiếu 16 GUID mới với các GUID trong repo.

Đã xem cả bộ trên nền sáng và nền tối ở đúng kích thước HUD, gồm thanh 878×66, nút 120×112 và đồng hồ cát 22×22. Các sprite đều đọc được ở các kích thước này. Kiểm tra hiển thị dùng mô phỏng cắt 9 mảnh bên ngoài Unity. Claude phụ trách kiểm thử trong Unity khi nối art vào HUD.

Bảng xem `v13-codex-bo-anh-hud.png` (958×668 px) nằm tại `C:\Users\trieu\AppData\Local\Temp\CatTanks-Codex-HUD\v13-codex-bo-anh-hud.png`. Sandbox không cho ghi vào thư mục Desktop được chỉ định trong brief.

Bộ thay đổi của Codex chỉ thêm art, metadata và nhật ký trong CatTanks. Chưa commit hoặc push.
- 01/12/2026: Sửa `IconClock.png` theo góp ý của Claude, đổi mặt và thân đồng hồ sang trắng bạc viền tối, lưu cả hai bản PNG trong suốt 256×256 và kiểm tra ở cỡ 38×38 trên nền `TitleStrip.png`.
