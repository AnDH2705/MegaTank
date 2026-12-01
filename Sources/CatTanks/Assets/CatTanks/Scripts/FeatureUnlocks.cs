using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace CatTanks
{
    // Mở dần tính năng theo số ải đã vượt. Mốc nằm ở balance.unlocks trong catalog.json;
    // tính năng không có mốc coi như mở từ đầu.
    public sealed partial class CatTanksGame
    {
        // Công cụ editor duyệt mọi màn bằng hồ sơ mới nên cần bỏ qua khóa.
        public static bool UnlockAllFeatures;
        const string UnlockModal = "unlock";

        sealed class Feature
        {
            public string id, label, icon, blurb, page, tab, modal;
        }
        // Thứ tự trong bảng cũng là thứ tự thông báo khi nhiều tính năng mở cùng một ải.
        static readonly Feature[] Features =
        {
            new Feature{id="afk",label="Rương AFK",icon="item-afkChest",blurb="Pháo đài tự gom chiến lợi phẩm khi bạn vắng mặt.",page="march",modal="afk"},
            new Feature{id="monsters",label="Quái thú",icon="Interface/Cats/Tab-monsters",blurb="Mở lồng, nuôi quái và cho chúng ra trận cùng đội.",page="barracks",tab="monsters"},
            new Feature{id="book",label="Bách khoa",icon="Book_1_Purple",blurb="Tra cứu pháo, vũ khí, chim chiến, quái và mèo.",page="march",modal="book"},
            new Feature{id="skills",label="Kỹ năng",icon="Interface/Cats/Tab-skills",blurb="Xếp bộ 4 kỹ năng và nâng cấp chúng.",page="barracks",tab="skills"},
            new Feature{id="quests",label="Nhiệm vụ",icon="Calendar_Check",blurb="Nhiệm vụ mỗi ngày và rương thưởng.",page="quests"},
            new Feature{id="town",label="Thành mèo",icon="Interface/Cats/Tab-fortress",blurb="Khu phố với cửa tiệm, quán gọi đồng đội và đấu trường.",page="town",tab="hub"},
            new Feature{id="shop",label="Tiếp tế",icon="item-coins",blurb="Cửa hàng làm mới mỗi ngày.",page="town",tab="shop"},
            new Feature{id="fortress",label="Pháo đài",icon="Interface/Cats/Tab-fortress",blurb="Gia cố pháo đài, nâng pháo và lắp chim chiến.",page="barracks",tab="fortress"},
            new Feature{id="summon",label=SummonTabLabel,icon="item-summonScroll",blurb="Dùng vé để gọi thêm mèo về đội.",page="town",tab="summon"},
            new Feature{id="arena",label="Đấu trường",icon="item-arenaToken",blurb="Thách đấu đội khác để leo hạng.",page="town",tab="arena"},
            new Feature{id="nexus",label="Cộng hưởng",icon="Interface/Cats/Tab-nexus",blurb="Năm mèo neo kéo cấp cho cả đội.",page="barracks",tab="nexus"},
            new Feature{id="presets",label="Đội lưu",icon="Interface/Cats/Tab-squad",blurb="Lưu sẵn 3 đội hình để đổi nhanh.",page="barracks",tab="presets"},
            new Feature{id="classic",label="Thử thách trăng",icon="Badge_Crown",blurb="Trụ qua 6 đợt quái với bộ kỹ năng riêng. Vào từ nút Thử thách ở màn chính.",page="march"},
        };

        static Feature FeatureInfo(string id) => Features.FirstOrDefault(f => f.id == id);

        // Số ải phải vượt để mở; 0 nghĩa là mở từ đầu.
        int FeatureStage(string id)
        {
            var token = (db.balance["unlocks"] as JObject)?[id];
            return token == null ? 0 : token.Value<int>();
        }
        // Lúc dựng prefab (authoringUi) cũng tắt khóa để không nướng trạng thái khóa vào prefab.
        bool LocksOff => UnlockAllFeatures || authoringUi;
        bool FeatureOpen(string id) => LocksOff || string.IsNullOrEmpty(id) || profile.highestCleared >= FeatureStage(id);
        string FeatureLockText(string id) => "Mở sau ải " + FeatureStage(id);
        string FeatureLockToast(string id) => (FeatureInfo(id)?.label ?? "Tính năng") + " mở sau ải " + FeatureStage(id);

        // Dùng ở các nút chạy hành động ngay (không đổi page/tab/modal) nên chốt chặn chung không bắt được.
        bool FeatureGate(string id)
        {
            if (!FeatureOpen(id)) {Notify(FeatureLockToast(id)); return false;}
            VisitFeature(id);
            return true;
        }

        static string ModalFeature(string modal) => modal == "book" ? "book" : modal == ChestModal ? "afk" : null;
        static string PageFeature(string page, string tab)
        {
            if (page == "quests") return "quests";
            if (page == "town") return tab is "summon" or "shop" or "arena" ? tab : "town";
            if (page == "barracks") return tab is "skills" or "fortress" or "monsters" or "nexus" or "presets" ? tab : null;
            return null;
        }

        // ---- Đã báo / đã vào ----
        // featuresSeen: đã hiện popup "Tính năng mới". featuresVisited: người chơi đã tự vào ít nhất một lần.
        // Hồ sơ chưa có hai danh sách này (save cũ) thì coi mọi tính năng đang mở là đã báo và đã vào,
        // để người chơi cũ không bị dồn popup và chấm đỏ.
        List<string> OpenFeatureIds() => Features.Where(f => FeatureOpen(f.id)).Select(f => f.id).ToList();
        List<string> SeenFeatures => profile.featuresSeen ??= OpenFeatureIds();
        List<string> VisitedFeatures => profile.featuresVisited ??= OpenFeatureIds();
        IEnumerable<Feature> UnseenFeatures() => LocksOff ? Enumerable.Empty<Feature>() : Features.Where(f => FeatureOpen(f.id) && !SeenFeatures.Contains(f.id));
        bool FeatureNew(string id) => !LocksOff && !string.IsNullOrEmpty(id) && FeatureOpen(id) && !VisitedFeatures.Contains(id);
        bool AnyFeatureNew(params string[] ids) => ids.Any(FeatureNew);
        void VisitFeature(string id)
        {
            if (LocksOff || string.IsNullOrEmpty(id) || !FeatureOpen(id) || VisitedFeatures.Contains(id)) return;
            VisitedFeatures.Add(id);
            // Lần đầu vào: mèo trợ lý nói một câu cách dùng (Tutorial.cs).
            if (!TutorialActive && FeatureGuides.ContainsKey(id)) featureGuideQueue.Enqueue(id);
        }

        // Mọi lối điều hướng đều gán thẳng page/tab/modal, nên chặn một lần ở đầu mỗi lượt vẽ.
        void GuardNavigation()
        {
            if (LocksOff) return;
            // Chốt hai danh sách trước khi trận đầu tiên kịp đổi highestCleared.
            _ = SeenFeatures; _ = VisitedFeatures;
            if (inBattle || titleScreen) return;
            string locked = ModalFeature(modal);
            if (locked != null && !FeatureOpen(locked)) {modal = ""; Notify(FeatureLockToast(locked));}
            locked = PageFeature(page, tab);
            if (locked != null && !FeatureOpen(locked))
            {
                if (page == "town" && tab != "hub" && FeatureOpen("town")) tab = "hub";
                else if (page == "barracks") tab = tab == "presets" ? "squad" : "cats";
                else {page = "march"; tab = "cats";}
                scroll = Vector2.zero;
                Notify(FeatureLockToast(locked));
            }
            VisitFeature(ModalFeature(modal));
            VisitFeature(PageFeature(page, tab));
            if (page == "town") VisitFeature("town");
            // Đang hướng dẫn tân thủ thì hoãn popup "Tính năng mới" tới khi hướng dẫn xong.
            if (modal == "" && !TutorialActive && UnseenFeatures().Any()) modal = UnlockModal;
        }

        // ---- Popup "Tính năng mới": hiện khi về màn chính sau trận vừa mở khóa ----
        void UnlockPopup()
        {
            var waiting = UnseenFeatures().ToList();
            if (waiting.Count == 0) {modal = ""; return;}
            var f = waiting[0];
            PopupFrame(470, 170, 660, 520, "Tính năng mới", false);
            Text(500, 232, 600, "Vượt ải " + FeatureStage(f.id) + "  ·  Bạn vừa mở khóa", small, 30, align: TextAnchor.UpperCenter);
            Surface(690, 276, 220, 190, Color.white, catsFrame: "Tile");
            Art(725, 296, 150, 150, f.icon);
            Text(500, 474, 600, f.label, title, 64, align: TextAnchor.MiddleCenter, size: 40);
            Text(520, 540, 560, f.blurb, label, 56, align: TextAnchor.UpperCenter, size: 22);
            if (Button(506, 604, 270, 70, waiting.Count > 1 ? "XEM TIẾP" : "ĐỂ SAU", normalSpriteKey: "blue"))
            {
                SeenFeatures.Add(f.id); profile.Save(); modal = "";
            }
            Enlarge(24);
            if (Button(800, 598, 294, 80, "ĐI NGAY", true, true))
            {
                // Các tính năng còn chờ vẫn có chấm đỏ ở lối vào, nên không bật thêm popup đè lên màn vừa tới.
                foreach (var other in waiting) SeenFeatures.Add(other.id);
                profile.Save();
                page = f.page ?? "march"; tab = f.tab ?? "cats"; modal = f.modal ?? ""; scroll = Vector2.zero;
            }
            Enlarge(28);
            if (waiting.Count > 1)
                Text(470, 700, 660, "Còn " + (waiting.Count - 1) + " tính năng mới nữa  ·  tiếp theo: " + waiting[1].label, small, 30, align: TextAnchor.UpperCenter);
        }
        // Dòng báo ở màn kết quả, ngay sau trận vừa mở khóa.
        string UnlockedSummary()
        {
            var names = UnseenFeatures().Select(f => f.label).ToList();
            return names.Count == 0 ? null : "<color=#ffe461>MỞ KHÓA:</color> " + string.Join(", ", names);
        }
    }
}
