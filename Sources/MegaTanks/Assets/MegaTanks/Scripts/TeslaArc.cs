using UnityEngine;

namespace MegaTanks
{
    // Damage resolves once in AutoTurret; this short effect uses battle time.
    public sealed class TeslaArc : MonoBehaviour
    {
        static Material arcMaterial;
        float remaining = .16f;
        public static void Show(Vector2 from, Vector2 to, bool overload = false)
        {
            if (arcMaterial == null) arcMaterial = new Material(Shader.Find("Sprites/Default"));
            var arc = BattleGame.Instance.CreateEncounterTransient<TeslaArc>(overload ? "Tesla overload" : "Tesla arc");
            var line = arc.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = arcMaterial;
            line.useWorldSpace = true;
            line.sortingOrder = 95;
            line.positionCount = 13;
            line.widthMultiplier = overload ? .095f : .045f;
            line.startColor = overload ? Color.white : new Color(.7f, 1, 1);
            line.endColor = new Color(.2f, .65f, 1);
            Vector2 normal = Vector2.Perpendicular(to - from).normalized;
            for (int i = 0; i < line.positionCount; i++)
            {
                float fraction = i / (float)(line.positionCount - 1);
                float zigzag = i == 0 || i == line.positionCount - 1 ? 0 : (i % 2 == 0 ? -.12f : .12f);
                line.SetPosition(i, Vector2.Lerp(from, to, fraction) + normal * zigzag);
            }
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
