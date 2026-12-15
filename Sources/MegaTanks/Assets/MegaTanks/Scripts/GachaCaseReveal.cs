using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    // Plays the supplied Crew_Case FX; rewards have already been committed by the gacha service.
    public sealed class GachaCaseReveal : MonoBehaviour
    {
        public GameObject overlay;
        public RawImage backdrop;
        public Texture2D[] openingSheets;
        public Texture2D rewardBackdrop;
        public RectTransform[] cards;
        public Image[] sheens;
        public Button skip, continueButton;
        public Text heading;
        internal GameObject rewardFrame;
        public float duration = 3.12f;
        Vector2[] destinations;
        int count;
        float elapsed;
        bool playing;
        public bool IsOpen => overlay != null && overlay.activeSelf;
        public bool Playing => playing;
        void Awake()
        {
            destinations = new Vector2[cards.Length];
            for (int i = 0; i < cards.Length; i++) destinations[i] = cards[i].anchoredPosition;
            skip.onClick.AddListener(Skip);
            continueButton.onClick.AddListener(Close);
            Close();
        }
        public void Begin(int rewardCount)
        {
            count = Mathf.Clamp(rewardCount, 1, cards.Length);
            elapsed = 0; playing = true; overlay.SetActive(true); overlay.transform.SetAsLastSibling();
            skip.gameObject.SetActive(true); continueButton.gameObject.SetActive(false); Render();
        }
        public void Skip()
        {
            elapsed = duration; playing = false; Render();
            skip.gameObject.SetActive(false); continueButton.gameObject.SetActive(true);
        }
        public void Close() { playing = false; if (overlay != null) overlay.SetActive(false); }
        void OnDisable() => Close();
        void Update()
        {
            if (!playing) return;
            elapsed = Mathf.Min(duration, elapsed + Time.unscaledDeltaTime); Render();
            if (elapsed >= duration) { playing = false; skip.gameObject.SetActive(false); continueButton.gameObject.SetActive(true); }
        }
        static float Ease(float p) => 1 - Mathf.Pow(1 - Mathf.Clamp01(p), 3);
        void Render()
        {
            int sample = Mathf.FloorToInt(elapsed * 30);
            if(rewardFrame!=null)rewardFrame.SetActive(sample>=60);
            if (sample < 60)
            {
                backdrop.color=Color.white;
                int cell = sample % 15;
                backdrop.texture = openingSheets[sample / 15];
                backdrop.uvRect = new Rect((cell % 3 * 640 + .5f) / 1920, ((4 - cell / 3) * 360 + .5f) / 1800, 639f / 1920, 359f / 1800);
            }
            else { backdrop.texture = rewardFrame!=null?null:rewardBackdrop;backdrop.color=rewardFrame!=null?new Color(.025f,.03f,.04f):Color.white;backdrop.uvRect = new Rect(0, 0, 1, 1); }
            heading.color = new Color(1, .98f, .92f, Ease((elapsed - 2.01f) / .33f));
            for (int i = 0; i < cards.Length; i++)
            {
                float launch = 1.65f + (count <= 1 ? 0 : .69f * i / (count - 1));
                float age = elapsed - launch;
                bool visible = i < count && age > 0;
                cards[i].gameObject.SetActive(visible); if (!visible) continue;
                float p = Mathf.Clamp01(age / .6f), u = Ease(p), arc = Mathf.Sin(Mathf.PI * p);
                Vector2 destination = count == 1 ? new Vector2(0, 10) : destinations[i];
                cards[i].anchoredPosition = Vector2.Lerp(new Vector2(0, 16), destination, u) + Vector2.up * (130 + i * 5) * arc;
                float size = .08f + .92f * u + .13f * arc;
                cards[i].localScale = new Vector3(size * (.18f + .82f * u), size, 1);
                cards[i].localRotation = Quaternion.Euler(0, 0, -(i - (count - 1) * .5f) * 12 * (1 - u));
                float shine = Mathf.Clamp01((age - .48f) / .24f);
                sheens[i].enabled = shine > 0 && shine < 1;
                sheens[i].rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-160, 175, shine), 0);
            }
        }
    }
}
