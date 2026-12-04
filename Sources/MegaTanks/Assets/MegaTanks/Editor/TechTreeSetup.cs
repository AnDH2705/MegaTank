using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class TechTreeSetup
    {
        public const string DefinitionPath = "Assets/MegaTanks/Resources/TechTree.asset";
        const string PrefabPath = "Assets/MegaTanks/Prefabs/UI/Tech.prefab";
        static readonly Color Ink = new Color(.035f, .055f, .08f), Gold = new Color(1, .77f, .24f);
        static Font font;
        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); Place(r, x, y, w, h); return r;
        }
        static void Place(RectTransform r, float x, float y, float w, float h)
        { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); }
        static Image Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = false; return image;
        }
        static Text Label(Transform parent, string name, string value, float x, float y, float w, float h, int size, Color color, bool center = false)
        {
            var text = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font; text.fontSize = size; text.fontStyle = FontStyle.Bold;
            text.text = value; text.color = color; text.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }
        static Button Action(Transform parent, string name, string value, float x, float y, float w, float h)
        {
            var image = Panel(parent, name, x, y, w, h, Gold); image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.disabledColor = new Color(.4f, .42f, .44f); button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Label(button.transform, "Caption", value, 10, 4, w - 20, h - 8, 25, Ink, true); return button;
        }
        [MenuItem("MegaTanks/Configure Tech Tree")]
        public static void Install()
        {
            var definition = AssetDatabase.LoadAssetAtPath<TechTreeDefinition>(DefinitionPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<TechTreeDefinition>(); definition.SetTestDefaults();
                AssetDatabase.CreateAsset(definition, DefinitionPath);
            }
            definition.Validate();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                // Repeat installation preserves all designer edits and node tuning.
                if (root.GetComponent<TechTreeScreen>() != null) return;
                var view = root.GetComponent<UIView>();
                font = view.Get<Text>("Popup Title").font;
                Place(view.Get<RectTransform>("Popup Panel"), 100, 70, 1720, 940);
                Place(view.Get<RectTransform>("Popup Header"), 130, 90, 1660, 80);
                Place(view.Get<RectTransform>("Popup Title"), 160, 92, 1300, 70);
                view.Get<Text>("Popup Title").text = "ACCOUNT TECHNOLOGY";
                view.Get<Text>("Popup Title").fontSize = 40;
                Place(view.Get<RectTransform>("Close Popup"), 1710, 100, 64, 60);
                view.Get<RectTransform>("Placeholder").gameObject.SetActive(false);
                var screen = root.AddComponent<TechTreeScreen>();
                screen.account = Label(root.transform, "Tech Account", "ACCOUNT TECHNOLOGY", 160, 174, 1540, 42, 25, new Color(.4f, .9f, 1));
                Panel(root.transform, "Tech Tree Well", 145, 235, 1090, 705, Ink);
                var viewport = Rect(root.transform, "Tech Viewport", 150, 240, 1080, 695);
                var backdrop = viewport.gameObject.AddComponent<Image>(); backdrop.color = new Color(0, 0, 0, .01f);
                viewport.gameObject.AddComponent<RectMask2D>();
                screen.scroll = viewport.gameObject.AddComponent<ScrollRect>();
                screen.scroll.viewport = viewport; screen.scroll.horizontal = false;
                screen.scroll.movementType = ScrollRect.MovementType.Clamped; screen.scroll.scrollSensitivity = 55;
                screen.content = Rect(viewport, "Tech Nodes", 0, 0, 1080, 3030);
                screen.scroll.content = screen.content;
                var scrollTrack = Panel(root.transform, "Tech Scroll Track", 1238, 245, 8, 680, new Color(.1f, .17f, .22f));
                var scrollbar = scrollTrack.gameObject.AddComponent<Scrollbar>();
                scrollbar.direction = Scrollbar.Direction.BottomToTop;
                var handle = Panel(scrollTrack.transform, "Handle", 0, 0, 8, 70, Gold);
                handle.raycastTarget = true; scrollbar.handleRect = handle.rectTransform; scrollbar.targetGraphic = handle;
                screen.scroll.verticalScrollbar = scrollbar;
                screen.nodeTemplate = BuildNode(root.transform);
                screen.nodeTemplate.gameObject.SetActive(false);
                screen.connectionTemplate = Panel(root.transform, "Tech Connection Template", 0, 0, 210, 5, Color.gray);
                screen.connectionTemplate.rectTransform.pivot = Vector2.one * .5f;
                screen.connectionTemplate.gameObject.SetActive(false);
                Panel(root.transform, "Tech Details Well", 1270, 235, 500, 705, new Color(.045f, .07f, .1f));
                screen.title = Label(root.transform, "Tech Selected Title", "TECH UPGRADE", 1300, 250, 440, 40, 25, Gold);
                screen.reward = Label(root.transform, "Tech Selected Reward", "+10 HP", 1300, 298, 440, 62, 42, Color.white);
                screen.requirements = Label(root.transform, "Tech Requirements", "", 1300, 375, 440, 105, 23, Color.white);
                screen.cost = Label(root.transform, "Tech Cost", "100 PARTS", 1300, 490, 440, 35, 25, Gold);
                screen.purchase = Action(root.transform, "Unlock Tech", "UNLOCK TECH", 1300, 540, 440, 64);
                screen.purchaseLabel = screen.purchase.GetComponentInChildren<Text>();
                screen.feedback = Label(root.transform, "Tech Feedback", "SELECT A NODE", 1300, 613, 440, 55, 20, new Color(.5f, .9f, 1));
                Panel(root.transform, "Tech Divider", 1300, 681, 440, 2, new Color(.25f, .31f, .38f));
                screen.totals = Label(root.transform, "Tech Totals", "ACCOUNT TECH BONUSES", 1300, 695, 440, 222, 22, Color.white);
                Label(root.transform, "Tech Hint", "SCROLL TO EXPLORE  |  GOLD NODES ARE MILESTONES  |  BONUSES APPLY TO ALL TANKS AND WEAPONS", 160, 950, 1580, 32, 20, new Color(.65f, .72f, .78f), true);
                // Keep the original close control above the new static controls.
                view.Get<RectTransform>("Close Popup").SetAsLastSibling();
                view.CaptureBindings();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); AssetDatabase.SaveAssets(); }
            Debug.Log("TECH_TREE_SETUP_PASS");
        }
        static TechNodeView BuildNode(Transform parent)
        {
            var border = Panel(parent, "Tech Node Template", 0, 0, 174, 108, Color.gray);
            border.rectTransform.pivot = Vector2.one * .5f; border.raycastTarget = true;
            var node = border.gameObject.AddComponent<TechNodeView>(); node.border = border;
            node.glow = border.gameObject.AddComponent<Outline>(); node.glow.effectDistance = new Vector2(4, -4); node.glow.enabled = false;
            node.button = border.gameObject.AddComponent<Button>(); node.button.targetGraphic = border;
            node.button.navigation = new Navigation { mode = Navigation.Mode.None };
            node.face = Panel(border.transform, "Face", 3, 3, 168, 102, Ink);
            node.face.rectTransform.anchorMin = Vector2.zero; node.face.rectTransform.anchorMax = Vector2.one;
            node.face.rectTransform.offsetMin = new Vector2(3, 3); node.face.rectTransform.offsetMax = new Vector2(-3, -3);
            node.level = Label(border.transform, "Node Level", "LV 1", 8, 3, 158, 23, 17, new Color(.75f, .8f, .85f), true);
            node.reward = Label(border.transform, "Node Reward", "+10 HP", 6, 32, 162, 34, 24, Color.white, true);
            node.state = Label(border.transform, "Node State", "LOCKED", 6, 76, 162, 24, 16, Color.gray, true);
            node.milestone = Label(border.transform, "Milestone Badge", "MILESTONE", 8, -16, 158, 23, 16, Gold, true);
            return node;
        }
        public static void InstallBatch() { Install(); }
    }
}
