using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public sealed class TechTreeScreen : MonoBehaviour
    {
        public Text account, totals, title, reward, requirements, cost, feedback, purchaseLabel;
        public Button purchase;
        public ScrollRect scroll;
        public RectTransform content;
        public TechNodeView nodeTemplate;
        public Image connectionTemplate, selectedIcon;
        public Sprite[] statIcons;
        readonly List<TechNodeView> nodes = new List<TechNodeView>();
        readonly List<Image> connections = new List<Image>();
        readonly List<Vector2Int> edges = new List<Vector2Int>();
        BattleGame game;
        int selected;
        string message = "";
        public int SelectedIndex => selected;
        public IReadOnlyList<TechNodeView> NodeViews => nodes;
        public static readonly Color Gold = new Color(1, .78f, .18f);
        public static Color BranchColor(TechStat stat) => stat == TechStat.Damage ? new Color(1, .48f, .12f)
            : stat == TechStat.HitPoints ? new Color(.12f, .8f, .7f)
            : stat == TechStat.Armor ? new Color(.25f, .65f, 1)
            : stat == TechStat.Accuracy ? Gold : new Color(.75f, .4f, 1);
        public void Bind(BattleGame battle, CrewBitmapText lettering)
        {
            game = battle;
            game.Wallet.Changed += Refresh;
            game.Tech.Changed += Refresh;
            purchase.onClick.RemoveAllListeners();
            purchase.onClick.AddListener(() =>
            {
                bool applied = game.Tech.TryUnlock(selected);
                message = applied ? "TECH RESEARCHED" : game.Tech.LockReason(selected);
                Refresh();
            });
            BuildNodes();
            if (lettering != null)
                foreach (var text in GetComponentsInChildren<Text>(true))
                {
                    (text.GetComponent<PopupBitmapLabel>() ?? text.gameObject.AddComponent<PopupBitmapLabel>()).Configure(text, lettering, false);
                    if (text == title || text == purchaseLabel || text == GetComponent<UIView>().Get<Text>("Popup Title") || text.name == "Firepower" || text.name == "Survivability")
                    {
                        var centered = text.GetComponentInChildren<CrewBitmapText>(true);
                        centered.centerInkBounds = true; centered.SetVerticesDirty();
                    }
                    // Dark lettering on the cream plaques remains clean; light titles get a painted drop shadow.
                    if (text.color.grayscale > .4f)
                    {
                        var glyphs = text.GetComponentInChildren<CrewBitmapText>(true);
                        var shadow = glyphs.GetComponent<Shadow>() ?? glyphs.gameObject.AddComponent<Shadow>();
                        shadow.effectColor = new Color(.015f,.012f,.01f,.9f); shadow.effectDistance = new Vector2(2,-2);
                    }
                }
            PopupVisualStyle.Frame(GetComponent<UIView>().Get<Image>("Popup Panel"));
            PopupVisualStyle.Frame(purchase.image, true, false);
            CanvasButtonFeedback.Register(purchase);
        }
        int Rank(int index)
        {
            var node = game.Tech.Nodes[index];
            return game.Tech.Nodes.Count(n => n.stat == node.stat && n.requiredLevel < node.requiredLevel);
        }
        public Vector2 Position(int index)
        {
            var node = game.Tech.Nodes[index];
            if (node.stat == TechStat.Damage || node.stat == TechStat.HitPoints)
                return new Vector2(230 + Rank(index) * 360, node.stat == TechStat.Damage ? -230 : -500);
            var parents = game.Tech.Prerequisites(index);
            float x = parents.Length == 0 ? 240 : parents.Max(p => Position(p).x) + 180;
            return new Vector2(x, node.stat == TechStat.Accuracy ? -100 : node.stat == TechStat.Armor ? -600 : -365);
        }
        void Segment(Vector2 a, Vector2 b, int parent, int child)
        {
            if ((a - b).sqrMagnitude < 1) return;
            var line = Instantiate(connectionTemplate, content, false);
            line.name = "Route " + parent + " to " + child; line.gameObject.SetActive(true);
            Vector2 d = b - a;
            line.rectTransform.anchoredPosition = (a + b) * .5f;
            line.rectTransform.sizeDelta = new Vector2(d.magnitude + 4, 8);
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            connections.Add(line); edges.Add(new Vector2Int(parent, child));
        }
        void BuildNodes()
        {
            float width = Enumerable.Range(0, game.Tech.Nodes.Count).Max(i => Position(i).x) + 350;
            content.sizeDelta = new Vector2(Mathf.Max(scroll.viewport.rect.width, width), 695);
            for (int i = 0; i < game.Tech.Nodes.Count; i++)
            {
                var parents = game.Tech.Prerequisites(i);
                Vector2 end = Position(i);
                if (parents.Length == 0)
                {
                    var start = new Vector2(70, -365); var elbow = new Vector2(125, end.y);
                    Segment(start, new Vector2(125, start.y), -1, i);
                    Segment(new Vector2(125, start.y), elbow, -1, i);
                    Segment(elbow, end, -1, i);
                }
                foreach (int p in parents)
                {
                    Vector2 start = Position(p);
                    if (Mathf.Abs(start.y - end.y) < 1) Segment(start, end, p, i);
                    else
                    {
                        float turn = end.x;
                        Segment(start, new Vector2(turn, start.y), p, i);
                        Segment(new Vector2(turn, start.y), end, p, i);
                    }
                }
            }
            content.Find("Account Start").SetAsLastSibling();
            // Lines are behind nodes and never intercept pointer input.
            for (int i = 0; i < game.Tech.Nodes.Count; i++)
            {
                int index = i;
                var node = Instantiate(nodeTemplate, content, false);
                node.name = game.Tech.Nodes[i].id; node.gameObject.SetActive(true);
                ((RectTransform)node.transform).anchoredPosition = Position(i);
                node.icon.sprite = statIcons[(int)game.Tech.Nodes[i].stat];
                node.button.onClick.RemoveAllListeners(); node.button.onClick.AddListener(() => Select(index));
                CanvasButtonFeedback.Register(node.button);
                nodes.Add(node);
            }
        }
        public void Open()
        {
            if (game == null) return;
            message = "";
            int next = Enumerable.Range(0, nodes.Count).FirstOrDefault(i => !game.Tech.IsUnlocked(i) && game.Tech.HasPrerequisites(i));
            Select(next);
            RevealSelected();
        }
        public void RevealSelected()
        {
            Canvas.ForceUpdateCanvases(); scroll.StopMovement();
            float width = Mathf.Max(0, content.rect.width - scroll.viewport.rect.width);
            scroll.horizontalNormalizedPosition = width > 0 ? Mathf.Clamp01((Position(selected).x - scroll.viewport.rect.width * .4f) / width) : 0;
        }
        public void Select(int index)
        {
            if (game == null || index < 0 || index >= nodes.Count) return;
            selected = index; message = ""; Refresh();
        }
        void CollectRoute(int index, HashSet<int> route)
        {
            if (!route.Add(index)) return;
            foreach (var p in game.Tech.Prerequisites(index)) CollectRoute(p, route);
        }
        public void Refresh()
        {
            if (game == null || !gameObject.activeInHierarchy) return;
            var tech = game.Tech;
            account.text = "ACCOUNT LV " + tech.AccountLevel + "     |     " + game.Wallet.Parts.ToString("N0") + " PARTS     |     " + tech.UnlockedCount + " / " + tech.Nodes.Count + " RESEARCHED";
            totals.text = "ACCOUNT BONUSES:  +" + tech.Total(TechStat.HitPoints).ToString("0.##") + " HP   |   +" + tech.Total(TechStat.Damage).ToString("0.##") + "% DAMAGE   |   +" + tech.Total(TechStat.Armor).ToString("0.##") + " ARMOR   |   +" + tech.Total(TechStat.Accuracy).ToString("0.##") + "% ACCURACY   |   +" + tech.Total(TechStat.Evasion).ToString("0.##") + "% EVASION";
            var route = new HashSet<int>(); CollectRoute(selected, route);
            for (int i = 0; i < nodes.Count; i++) nodes[i].Refresh(tech.Nodes[i], tech.IsUnlocked(i), tech.CanUnlock(i), i == selected, tech.AccountLevel < tech.Nodes[i].requiredLevel);
            for (int i = 0; i < connections.Count; i++)
            {
                var edge = edges[i];
                bool highlighted = route.Contains(edge.y) && (edge.x < 0 || route.Contains(edge.x));
                connections[i].color = highlighted ? Gold : tech.IsUnlocked(edge.y) ? BranchColor(tech.Nodes[edge.y].stat) : new Color(.27f, .29f, .32f);
            }
            var current = tech.Nodes[selected];
            title.text = current.StatName + " UPGRADE";
            reward.text = current.Reward;
            selectedIcon.sprite = statIcons[(int)current.stat];
            cost.text = current.Cost.ToString("N0");
            var unmet = new List<string>();
            if (!tech.IsUnlocked(selected))
            {
                if (!tech.HasPrerequisites(selected)) unmet.Add(tech.PrerequisiteReason(selected));
                if (tech.AccountLevel < current.requiredLevel) unmet.Add("REQUIRES ACCOUNT LEVEL " + current.requiredLevel);
                if (game.Wallet.Parts < current.Cost) unmet.Add("NEED " + (current.Cost - game.Wallet.Parts).ToString("N0") + " MORE PARTS");
            }
            requirements.text = unmet.Count > 0 ? string.Join("\n", unmet) : "ACCOUNT LEVEL " + current.requiredLevel;
            requirements.color = unmet.Count > 0 ? new Color(1, .6f, .48f) : new Color(.74f, .78f, .8f);
            purchase.interactable = tech.CanUnlock(selected);
            purchaseLabel.text = tech.IsUnlocked(selected) ? "RESEARCHED" : "RESEARCH";
            feedback.text = message != "" ? message : current.stat == TechStat.Evasion ? "REACHABLE THROUGH EITHER BRANCH" : "OTHER BRANCHES STAY AVAILABLE";
        }
        void OnDestroy()
        {
            if (game == null) return;
            game.Wallet.Changed -= Refresh; game.Tech.Changed -= Refresh;
        }
    }
}
