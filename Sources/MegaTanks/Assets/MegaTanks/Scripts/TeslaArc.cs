using UnityEngine;

namespace MegaTanks
{
    // Damage resolves once in AutoTurret; this short effect uses battle time.
    public sealed class TeslaArc : MonoBehaviour
    {
        static Material arcMaterial;
        float remaining;

        public static void Show(Vector2 from, Vector2 to, bool overload = false)
            => Show(from, to, overload, false, .16f);

        internal static void ShowStorm(Vector2 from, Vector2 to, float duration)
            => Show(from, to, false, true, duration);

        static void Show(Vector2 from, Vector2 to, bool overload, bool storm, float duration)
        {
            if (arcMaterial == null) arcMaterial = new Material(Shader.Find("Sprites/Default"));
            var arc = BattleGame.Instance.CreateEncounterTransient<TeslaArc>(overload ? "Tesla overload" : "Tesla arc");
            arc.remaining = duration;

            var points = new Vector3[13];
            Vector2 normal = Vector2.Perpendicular(to - from).normalized;
            for (int i = 0; i < points.Length; i++)
            {
                float fraction = i / (float)(points.Length - 1);
                float zigzag = i == 0 || i == points.Length - 1 ? 0 : (i % 2 == 0 ? -.12f : .12f);
                points[i] = Vector2.Lerp(from, to, fraction) + normal * zigzag;
            }

            float width = storm ? .065f : overload ? .095f : .045f;
            DrawLine(arc.gameObject, points, 95, width, overload ? Color.white : new Color(.7f, 1, 1), new Color(.2f, .65f, 1));
            if (storm)
            {
                var outline = new GameObject("Lightning outline");
                outline.transform.SetParent(arc.transform, false);
                var outlineColor = new Color(.09f, .16f, .4f);
                DrawLine(outline, points, 94, .105f, outlineColor, outlineColor);
            }
        }

        static void DrawLine(GameObject owner, Vector3[] points, int sortingOrder, float width, Color start, Color end)
        {
            var line = owner.AddComponent<LineRenderer>();
            line.sharedMaterial = arcMaterial;
            line.useWorldSpace = true;
            line.sortingOrder = sortingOrder;
            line.widthMultiplier = width;
            line.startColor = start;
            line.endColor = end;
            line.positionCount = points.Length;
            line.SetPositions(points);
        }
        void OnDestroy(){if(BattleGame.Instance!=null)BattleGame.Instance.ForgetEncounterTransient(gameObject);}
        void Update()
        {
            var game = BattleGame.Instance;
            if (game == null) { Destroy(gameObject); return; }
            if (!game.Running) return;
            remaining -= Time.deltaTime;
            if (remaining <= 0) Destroy(gameObject);
        }
    }
}
