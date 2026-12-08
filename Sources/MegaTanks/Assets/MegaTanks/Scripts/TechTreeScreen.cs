using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    // Static screen layout and repeated node/connection templates live in the Tech prefab.
    public sealed class TechTreeScreen : MonoBehaviour
    {
        public Text account, totals, title, reward, requirements, cost, feedback, purchaseLabel;
        public Button purchase;
        public ScrollRect scroll;
        public RectTransform content;
        public TechNodeView nodeTemplate;
        public Image connectionTemplate;
        public int columns = 5;
        public Vector2 spacing = new Vector2(210, 150);
        readonly List<TechNodeView> nodes = new List<TechNodeView>();
        readonly List<Image> connections = new List<Image>();
        BattleGame game;
        int selected;
        string message = "";
        public int SelectedIndex => selected;
        public IReadOnlyList<TechNodeView> NodeViews => nodes;
        public void Bind(BattleGame battle, CrewBitmapText lettering)
        {
            game = battle;
            game.Wallet.Changed += Refresh;
            game.Tech.Changed += Refresh;
            purchase.onClick.RemoveAllListeners();
            purchase.onClick.AddListener(() =>
            {
                bool applied = game.Tech.TryUnlock(selected);
                message = applied ? "TECH UNLOCKED: " + game.Tech.Nodes[selected].Reward : game.Tech.LockReason(selected);
                Refresh();
            });
            BuildNodes();
            if (lettering != null)
                foreach (var text in GetComponentsInChildren<Text>(true))
                    (text.GetComponent<PopupBitmapLabel>() ?? text.gameObject.AddComponent<PopupBitmapLabel>()).Configure(text, lettering, false);
            PopupVisualStyle.Frame(GetComponent<UIView>().Get<Image>("Popup Panel"));
        }
        Vector2 Position(int index)
        {
            int row = index / columns, column = index % columns;
            if (row % 2 != 0) column = columns - 1 - column;
            return new Vector2(110 + column * spacing.x, -90 - row * spacing.y);
        }
        void BuildNodes()
        {
            int rows = (game.Tech.Nodes.Count + columns - 1) / columns;
            content.sizeDelta = new Vector2(content.sizeDelta.x, 180 + (rows - 1) * spacing.y);
            for (int i = 1; i < game.Tech.Nodes.Count; i++)
            {
                var line = Instantiate(connectionTemplate, content, false);
                line.name = "Connection " + i; line.gameObject.SetActive(true);
                Vector2 a = Position(i - 1), b = Position(i), d = b - a;
                line.rectTransform.anchoredPosition = (a + b) * .5f;
                line.rectTransform.sizeDelta = new Vector2(d.magnitude, 5);
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                connections.Add(line);
            }
            for (int i = 0; i < game.Tech.Nodes.Count; i++)
            {
                int index = i;
                var node = Instantiate(nodeTemplate, content, false);
                node.name = game.Tech.Nodes[i].id; node.gameObject.SetActive(true);
                var rect = (RectTransform)node.transform;
                rect.anchoredPosition = Position(i);
                if (game.Tech.Nodes[i].milestone) rect.sizeDelta += new Vector2(16, 18);
                node.button.onClick.RemoveAllListeners(); node.button.onClick.AddListener(() => Select(index));
                CanvasButtonFeedback.Register(node.button);
                nodes.Add(node);
            }
        }
        public void Open()
        {
            if (game == null) return;
            message = "";
            Select(Mathf.Min(game.Tech.UnlockedCount, game.Tech.Nodes.Count - 1));
            Canvas.ForceUpdateCanvases();
            float height = Mathf.Max(0, content.rect.height - scroll.viewport.rect.height);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = height > 0 ? 1 - Mathf.Clamp01((-Position(selected).y - scroll.viewport.rect.height * .5f) / height) : 1;
        }
        public void Select(int index)
        {
            if (game == null || index < 0 || index >= nodes.Count) return;
            selected = index; message = ""; Refresh();
        }
        public void Refresh()
        {
            if (game == null || !gameObject.activeInHierarchy) return;
            var tech = game.Tech;
            account.text = "ACCOUNT LV " + tech.AccountLevel + "     |     " + game.Wallet.Parts.ToString("N0") + " PARTS     |     " + tech.UnlockedCount + " / " + tech.Nodes.Count + " UNLOCKED";
            totals.text = "ACCOUNT TECH BONUSES\n\n+" + tech.Total(TechStat.HitPoints).ToString("0.##") + " HP\n+" + tech.Total(TechStat.Damage).ToString("0.##") + "% DAMAGE\n+" + tech.Total(TechStat.Armor).ToString("0.##") + " ARMOR\n+" + tech.Total(TechStat.Accuracy).ToString("0.##") + "% ACCURACY\n+" + tech.Total(TechStat.Evasion).ToString("0.##") + "% EVASION";
            for (int i = 0; i < nodes.Count; i++) nodes[i].Refresh(tech.Nodes[i], tech.IsUnlocked(i), tech.CanUnlock(i), i == selected);
            for (int i = 0; i < connections.Count; i++) connections[i].color = tech.IsUnlocked(i + 1) ? new Color(.3f, .87f, 1) : new Color(.25f, .31f, .38f);
            var current = tech.Nodes[selected];
            title.text = (current.milestone ? "MILESTONE TECH" : "TECH UPGRADE") + "  /  LV " + current.requiredLevel;
            reward.text = current.Reward;
            cost.text = current.Cost.ToString("N0") + " PARTS";
            var unmet = new List<string>();
            if (!tech.IsUnlocked(selected))
            {
                if (selected > 0 && !tech.IsUnlocked(selected - 1)) unmet.Add("UNLOCK PREVIOUS NODE");
                if (tech.AccountLevel < current.requiredLevel) unmet.Add("REQUIRES ACCOUNT LEVEL " + current.requiredLevel);
                if (game.Wallet.Parts < current.Cost) unmet.Add("NEED " + (current.Cost - game.Wallet.Parts).ToString("N0") + " MORE PARTS");
            }
            requirements.text = string.Join("\n", unmet);
            requirements.color = new Color(1, .3f, .3f);
            requirements.gameObject.SetActive(unmet.Count > 0);
            purchase.interactable = tech.CanUnlock(selected);
            purchaseLabel.text = tech.IsUnlocked(selected) ? "UNLOCKED" : "UNLOCK TECH";
            feedback.text = message != "" ? message : tech.IsUnlocked(selected) ? "PERMANENT ACCOUNT BONUS" : tech.LockReason(selected);
        }
        void OnDestroy()
        {
            if (game == null) return;
            game.Wallet.Changed -= Refresh; game.Tech.Changed -= Refresh;
        }
    }
}
