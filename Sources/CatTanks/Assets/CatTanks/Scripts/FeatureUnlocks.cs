using System.Linq;
using Newtonsoft.Json.Linq;

namespace CatTanks
{
    // Mở dần tính năng theo số ải đã vượt. Mốc nằm ở balance.unlocks trong catalog.json;
    // tính năng không có mốc coi như mở từ đầu.
    public sealed partial class CatTanksGame
    {
        // Công cụ editor duyệt mọi màn bằng hồ sơ mới nên cần bỏ qua khóa.
        public static bool UnlockAllFeatures;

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
            new Feature{id="classic",label="Thử thách trăng",icon="Badge_Crown",blurb="Trụ qua 6 đợt quái với bộ kỹ năng riêng.",page="march"},
        };

        static Feature FeatureInfo(string id) => Features.FirstOrDefault(f => f.id == id);

        // Số ải phải vượt để mở; 0 nghĩa là mở từ đầu.
        int FeatureStage(string id)
        {
            var token = (db.balance["unlocks"] as JObject)?[id];
            return token == null ? 0 : token.Value<int>();
        }
        bool LocksOff => UnlockAllFeatures || authoringUi;
        bool FeatureOpen(string id) => LocksOff || string.IsNullOrEmpty(id) || profile.highestCleared >= FeatureStage(id);
        string FeatureLockText(string id) => "Mở sau ải " + FeatureStage(id);
        string FeatureLockToast(string id) => (FeatureInfo(id)?.label ?? "Tính năng") + " mở sau ải " + FeatureStage(id);

        // Dùng ở các nút chạy hành động ngay (không đổi page/tab/modal) nên chốt chặn chung không bắt được.
        bool FeatureGate(string id)
        {
            if (FeatureOpen(id)) return true;
            Notify(FeatureLockToast(id));
            return false;
        }

        static string ModalFeature(string modal) => modal == "book" ? "book" : modal == ChestModal ? "afk" : null;
        static string PageFeature(string page, string tab)
        {
            if (page == "quests") return "quests";
            if (page == "town") return tab is "summon" or "shop" or "arena" ? tab : "town";
            if (page == "barracks") return tab is "skills" or "fortress" or "monsters" or "nexus" or "presets" ? tab : null;
            return null;
        }

        // Mọi lối điều hướng đều gán thẳng page/tab/modal, nên chặn một lần ở đầu mỗi lượt vẽ.
        void GuardNavigation()
        {
            if (LocksOff || inBattle || titleScreen) return;
            string locked = ModalFeature(modal);
            if (locked != null && !FeatureOpen(locked)) {modal = ""; Notify(FeatureLockToast(locked));}
            locked = PageFeature(page, tab);
            if (locked == null || FeatureOpen(locked)) return;
            if (page == "town" && tab != "hub" && FeatureOpen("town")) tab = "hub";
            else if (page == "barracks") tab = tab == "presets" ? "squad" : "cats";
            else {page = "march"; tab = "cats";}
            scroll = UnityEngine.Vector2.zero;
            Notify(FeatureLockToast(locked));
        }
    }
}
