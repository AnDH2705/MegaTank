using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MegaTank.CrewCase
{
    public sealed class CrewCasePlayer : MonoBehaviour
    {
        [Serializable]
        public struct Reward
        {
            public Sprite portrait;
            public Sprite roleIcon;
            public int quantity;
            public bool compactPortrait;
        }

        [SerializeField] Texture2D[] openingSheets;
        [SerializeField] Texture2D rewardBackdrop;
        [SerializeField] Sprite frame, backing, sheen;
        [SerializeField] Reward[] rewards;
        [SerializeField] bool playOnEnable = true, showReplay = true;
        [SerializeField] int sortingOrder = 200;
        public UnityEvent onFinished = new UnityEvent();

        const float Duration = 3.12f;
        static readonly float[] Launch = { 1.65f, 1.97f, 2.34f };
        readonly Tile[] tiles = new Tile[3];
        sealed class Tile
        {
            public RectTransform root;
            public Image art, role, shine;
            public Text count;
        }

        Canvas overlay;
        RawImage background;
        RectTransform stage;
        Text heading;
        Button replay;
        Font font;
        float elapsed;
        bool playing;

        void OnEnable() { if (playOnEnable) Play(); }
        void OnDisable() { Close(); }

        public void Play()
        {
            if (!isActiveAndEnabled) return;
            if (rewards == null || rewards.Length < 1 || rewards.Length > 3)
                throw new InvalidOperationException("Supply Crate expects one to three rewards.");
            if (!overlay) Build();
            overlay.gameObject.SetActive(true);
            replay.gameObject.SetActive(false);
            for (int i = 0; i < rewards.Length; i++)
            {
                var tile = tiles[i];
                var reward = rewards[i];
                tile.art.sprite = reward.portrait;
                tile.art.rectTransform.sizeDelta = Vector2.one * (reward.compactPortrait ? 139 : 194);
                tile.art.rectTransform.anchoredPosition = reward.compactPortrait ? new Vector2(1.5f, 1.5f) : new Vector2(0, -6);
                tile.role.sprite = reward.roleIcon;
                tile.role.enabled = reward.roleIcon != null;
                tile.count.text = reward.quantity.ToString();
            }
            elapsed = 0;
            playing = true;
            Render(0);
        }

        public void Play(Reward[] drops)
        {
            if (drops == null || drops.Length < 1 || drops.Length > 3)
                throw new ArgumentException("Pass one to three rewards.", nameof(drops));
            rewards = (Reward[])drops.Clone();
            Play();
        }

        public void Close()
        {
            playing = false;
            if (overlay) overlay.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!playing) return;
            elapsed = Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime);
            Render(elapsed);
            if (elapsed < Duration) return;
            playing = false;
            replay.gameObject.SetActive(showReplay);
            onFinished.Invoke();
        }

        static RectTransform Rect(Transform parent, string id, float x, float y, float w, float h)
        {
            var r = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        static Image Pic(Transform parent, string id, Sprite sprite, float x, float y, float w, float h)
        {
            var pic = Rect(parent, id, x, y, w, h).gameObject.AddComponent<Image>();
            pic.sprite = sprite;
            pic.raycastTarget = false;
            return pic;
        }

        Text Caption(Transform parent, string value, float x, float y, float w, float h, int size)
        {
            var text = Rect(parent, value, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Supply Crate Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            overlay = root.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = sortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var matte = Pic(root.transform, "Letterbox", null, 0, 0, 0, 0);
            matte.color = new Color32(7,29,54,255);
            matte.raycastTarget = true;
            matte.rectTransform.anchorMin = Vector2.zero;
            matte.rectTransform.anchorMax = Vector2.one;
            stage = Rect(root.transform, "Stage", 0, 0, 1280, 720);
            background = Rect(stage, "Opening FX", 0, 0, 1280, 720).gameObject.AddComponent<RawImage>();
            background.raycastTarget = false;
            for (int i = 0; i < tiles.Length; i++) tiles[i] = BuildTile(i);
            heading = Caption(stage, "REWARDS", 0, 193, 600, 62, 42);
            heading.fontStyle = FontStyle.BoldAndItalic;
            var plate = Pic(stage, "Open Again", null, 0, -287, 210, 50);
            plate.color = new Color32(255,199,79,255);
            plate.raycastTarget = true;
            replay = plate.gameObject.AddComponent<Button>();
            replay.targetGraphic = plate;
            replay.onClick.AddListener(Play);
            var action = Caption(plate.transform, "OPEN AGAIN", 0, 0, 210, 50, 22);
            action.color = new Color32(19,37,56,255);
            action.fontStyle = FontStyle.BoldAndItalic;
            if (showReplay && !EventSystem.current)
            {
                var input = new GameObject("Supply Crate Input", typeof(EventSystem));
                input.transform.SetParent(root.transform, false);
#if ENABLE_INPUT_SYSTEM
                var module = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (module != null) input.AddComponent(module);
#else
                input.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        Tile BuildTile(int index)
        {
            var tile = new Tile { root = Rect(stage, "Shard " + (index+1), 0, 0, 192, 192) };
            var window = Rect(tile.root, "Portrait Window", 0, 0, 172, 172);
            window.gameObject.AddComponent<RectMask2D>();
            Pic(window, "Backing", backing, 0, 0, 172, 172);
            tile.art = Pic(window, "Portrait", null, 0, 0, 194, 194);
            tile.art.preserveAspect = true;
            Pic(tile.root, "Shard Frame", frame, 0, 0, 192, 192);
            tile.role = Pic(tile.root, "Role", null, 72, -73, 32, 32);
            var glossWindow = Rect(tile.root, "Sheen Window", 0, 0, 186,186);
            glossWindow.gameObject.AddComponent<RectMask2D>();
            tile.shine = Pic(glossWindow, "Sheen", sheen, 0, 0, 125,186);
            tile.count = Caption(tile.root, "Quantity", 0, -101, 200, 55, 32);
            var outline = tile.count.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(23,34,57,255);
            outline.effectDistance = new Vector2(2,-2);
            return tile;
        }

        static float Ease(float x) { return 1 - Mathf.Pow(1 - Mathf.Clamp01(x), 3); }

        void Render(float t)
        {
            int sample = Mathf.FloorToInt(t * 30);
            if (sample < 60)
            {
                int cell = sample % 15;
                background.texture = openingSheets[sample / 15];
                // Half-texel inset prevents the adjacent frame bleeding at reduced resolutions.
                background.uvRect = new Rect((cell%3*640 + .5f)/1920,
                    ((4-cell/3)*360 + .5f)/1800, 639f/1920, 359f/1800);
            }
            else
            {
                background.texture = rewardBackdrop;
                background.uvRect = new Rect(0,0,1,1);
            }
            heading.color = new Color(1,.98f,.92f,Ease((t-2.01f)/.33f));
            for (int i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                float age = t - Launch[i];
                bool visible = age > 0 && i < rewards.Length;
                if (tile.root.gameObject.activeSelf != visible) tile.root.gameObject.SetActive(visible);
                if (!visible) continue;
                float p = Mathf.Clamp01(age/.6f), u = Ease(p);
                float arc = Mathf.Sin(Mathf.PI*p);
                float x = (i-(rewards.Length-1)*.5f)*258*u;
                tile.root.anchoredPosition = new Vector2(x, Mathf.Lerp(11,-5,u)+(92+i*13)*arc);
                float scale = .08f+.92f*u+.13f*arc;
                tile.root.localScale = new Vector3(scale*(.18f+.82f*u),scale,1);
                tile.root.localRotation = Quaternion.Euler(0,0,-(i-1.3f)*.64f*(1-u)*Mathf.Rad2Deg);
                float shine = Mathf.Clamp01((age-.48f)/.24f);
                tile.shine.enabled = shine>0 && shine<1;
                tile.shine.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-148,167,shine),0);
            }
        }
    }
}
