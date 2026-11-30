using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace CatTanks
{
    // Dấu hiệu vẽ đè lên lối vào: khóa (tính năng chưa mở) và chấm đỏ (có việc để làm).
    public sealed partial class CatTanksGame
    {
        enum LockLabel { None, Short, Long }

        // Ảnh trang trí không bắt chạm, để nút bên dưới vẫn nhận chạm và hiện toast.
        // Lệch 0.25 để định danh widget không trùng với ảnh khác đặt đúng toạ độ này.
        Image Decal(float x, float y, float w, float h, Sprite sprite, Color color)
        {
            var item = GetWidget("image", x + .25f, y + .25f, w, h, true);
            item.image.sprite = sprite; item.image.type = Image.Type.Simple; item.image.preserveAspect = sprite != null;
            item.image.color = color; item.image.raycastTarget = false; item.image.enabled = true;
            return item.image;
        }
        static readonly Color LockShade = new Color(.08f, .05f, .19f, .62f);
        static readonly Color LabelPlate = new Color(.08f, .05f, .19f, .94f);

        // Gọi ngay sau khi vẽ nút. Khóa thì phủ mờ + ổ khóa + nhãn mốc; mở thì vẽ chấm đỏ nếu cần.
        void FeatureBadge(float x, float y, float w, float h, string id, bool dot = false, LockLabel label = LockLabel.Short)
        {
            if (dispatchOnly || authoringUi) return;
            if (FeatureOpen(id)) {RedDot(x, y, w, dot || FeatureNew(id)); return;}
            Decal(x + 3, y + 3, w - 6, h - 6, null, LockShade);
            float s = Mathf.Clamp(h * .45f, 26, 56);
            Decal(x + w - s - 4, y - 8, s, s, ResourceArt("Interface/IconRefresh/Lock"), Color.white);
            if (label == LockLabel.None) return;
            string value = label == LockLabel.Long ? FeatureLockText(id) : "Ải " + FeatureStage(id);
            float pw = label == LockLabel.Long ? 156 : 78, px = x + (w - pw) / 2, py = y + h - 36;
            Decal(px, py, pw, 30, null, LabelPlate);
            Text(px + .25f, py + .25f, pw, "<color=#ffe461>" + value + "</color>", small, 30, true, true, TextAnchor.MiddleCenter, 19);
        }
        // Thẻ công trình ở Thành mèo: ổ khóa lớn giữa thẻ, mốc mở đã có ở dòng trạng thái phía trên.
        void TownCardBadge(Rect card, string id, bool dot)
        {
            if (dispatchOnly || authoringUi) return;
            float x = card.x * TownArtworkX, y = card.y * TownArtworkY, w = card.width * TownArtworkX, h = card.height * TownArtworkY;
            if (FeatureOpen(id)) {RedDot(x + 14, y + 22, w - 28, dot || FeatureNew(id)); return;}
            Decal(x + 14, y + 14, w - 28, h - 28, null, LockShade);
            Decal(x + w / 2 - 70, y + h / 2 - 90, 140, 140, ResourceArt("Interface/IconRefresh/Lock"), Color.white);
        }
        // Thanh điều hướng đáy: 0 Thành mèo, 1 Đấu trường, 2 Hành quân, 3 Doanh trại, 4 Nhiệm vụ.
        void NavBadge(int index, float x, float y, float w, float h)
        {
            if (dispatchOnly || authoringUi) return;
            profile.RefreshDay();
            switch (index)
            {
                case 0: FeatureBadge(x, y, w, h, "town", DotTown); break;
                case 1: FeatureBadge(x, y, w, h, "arena", DotArena); break;
                case 3: FeatureBadge(x, y, w, h, null, DotBarracks); break;
                case 4: FeatureBadge(x, y, w, h, "quests", DotQuests); break;
            }
        }
        // Chấm đỏ ở góc trên phải của một nút.
        void RedDot(float x, float y, float w, bool on)
        {
            if (!on || dispatchOnly || authoringUi) return;
            var sprite = ResourceArt("Interface/Cats/RedDot");
            Decal(x + w - 24, y - 6, 30, 30, sprite, sprite ? Color.white : new Color(1f, .23f, .31f));
        }

        // ---- Khi nào có chấm đỏ ----
        // Rương AFK: đợi đủ 30 phút, vì mốc 60 giây của nút NHẬN sẽ làm chấm gần như luôn sáng.
        bool DotAfk => FeatureOpen("afk") && Profile.Now - profile.lastIdle >= 1800;
        bool DotSummon => FeatureOpen("summon") && profile.Get("summonScroll") >= 1;
        // Đấu trường không giới hạn lượt, nên chấm nhắc trận đầu tiên trong ngày.
        bool DotArena => FeatureOpen("arena") && !(profile.daily.TryGetValue("pvp", out int fights) && fights > 0);
        bool CanLevelCat(OwnedCat cat) =>
            cat.level < (int)db.balance["ascension"]["levelCaps"][cat.tier] && !profile.nexus.Contains(cat.id) &&
            profile.Get("coins") >= Mathf.FloorToInt(80 * Mathf.Pow(cat.level, 1.45f)) && profile.Get("catXp") >= Mathf.FloorToInt(25 * Mathf.Pow(cat.level, 1.22f));
        bool DotCats => profile.cats.Any(CanLevelCat);
        bool DotSkills => FeatureOpen("skills") && profile.skillSlots.Any(string.IsNullOrEmpty) &&
            db.skills.Any(s => profile.SkillUnlocked(s) && !profile.skillSlots.Contains(s.id));
        static readonly int[] CollectionMarks = {5, 10, 15, 20};
        bool DotMonsters => FeatureOpen("monsters") && (profile.Get("beastCage") > 0 || profile.Get("moonCage") > 0 ||
            CollectionMarks.Any(n => profile.pets.Count >= n && !profile.collectionClaimed.Contains(n)));
        bool DotQuests => FeatureOpen("quests") && (DailyChestReady || QuestIds.Any(QuestReady));
        // Chấm ở nút cha trên thanh điều hướng gom từ các mục con.
        bool DotBarracks => DotCats || DotSkills || DotMonsters || AnyFeatureNew("skills", "fortress", "monsters", "nexus", "presets");
        bool DotTown => FeatureOpen("town") && (DotSummon || AnyFeatureNew("town", "shop", "summon"));

        // ---- Nhiệm vụ ngày (dùng chung cho bảng nhiệm vụ và chấm đỏ) ----
        static readonly string[] QuestIds = {"idle", "wins", "upgrade", "capture", "pvp"};
        static int QuestNeed(string id) => id == "wins" ? 3 : 1;
        static string QuestFeature(string id) => id switch {"idle" => "afk", "capture" => "monsters", "pvp" => "arena", _ => null};
        // Nhiệm vụ của tính năng còn khóa không tính vào rương ngày, nếu không người chơi mới không bao giờ mở được rương.
        bool QuestCounts(string id) => FeatureOpen(QuestFeature(id));
        bool QuestReady(string id) => QuestCounts(id) && !profile.claimed.Contains(id) && (profile.daily.TryGetValue(id, out int n) ? n : 0) >= QuestNeed(id);
        bool DailyChestReady => !profile.claimed.Contains("bonus") && QuestIds.Where(QuestCounts).All(profile.claimed.Contains);
    }
}
