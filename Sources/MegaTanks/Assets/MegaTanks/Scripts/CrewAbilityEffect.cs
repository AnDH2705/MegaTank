using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    // World-space artwork only. Projectile trails stay with their pooled shells.
    public sealed class CrewAbilityEffect : MonoBehaviour
    {
        static readonly Color Gold = new Color(1, .68f, .08f);
        static readonly Color Mint = new Color(.19f, 1, .87f);
        readonly List<Vector3> points = new List<Vector3>(1000);
        readonly List<Color32> colors = new List<Color32>(1000);
        readonly List<int> indices = new List<int>(1500);
        readonly Vector2[] history = new Vector2[24];
        int count;
        float elapsed, duration;
        bool impact, ground;
        Mesh mesh;
        static Material ink;
        CrewDefinition source;
        Transform follow;
        Vector3 offset;
        SpriteRenderer crate;
        Color primary, secondary;
        bool support;
        bool tankRepair;
        bool tankUpgrade;
        Renderer highlightedCrew;
        bool mochi => source.UsesLegacySkills && source.role == CrewRole.WeaponSpecialist;
        bool rapid => source.role == CrewRole.SubGunner;

        internal static CrewAbilityEffect Create(Transform parent, string label)
        {
            var node = new GameObject(label);
            node.transform.SetParent(parent, false);
            var effect = node.AddComponent<CrewAbilityEffect>();
            effect.mesh = new Mesh { name = label };
            effect.mesh.MarkDynamic();
            node.AddComponent<MeshFilter>().sharedMesh = effect.mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            if (ink == null) ink = new Material(Shader.Find("Sprites/Default"));
            renderer.sharedMaterial = ink;
            renderer.sortingOrder = 87;
            return effect;
        }

        void Palette(CrewDefinition member)
        {
            source = member;
            (primary, secondary) = member.skillFamily switch
            {
                CrewSkillFamily.Flint => (Gold, new Color(1,.34f,.08f)),
                CrewSkillFamily.Sable => (new Color(.78f,.43f,1), Color.white),
                CrewSkillFamily.Bram => (new Color(.25f,.64f,1), Color.cyan),
                CrewSkillFamily.Kestrel => (Color.white, new Color(.3f,.93f,1)),
                CrewSkillFamily.Wrench => (new Color(.45f,1,.2f), Gold),
                CrewSkillFamily.Rivet => (new Color(1,.33f,.09f), Color.white),
                _ when rapid => (new Color(1,.19f,.04f), Gold),
                _ when mochi => (Gold,Mint),
                _ => (new Color(1,.22f,.16f),new Color(1,.94f,.55f))
            };
        }

        internal void Launch(Vector2 velocity, bool leading, CrewDefinition member)
        {
            tankUpgrade = false;
            tankRepair = false;
            Palette(member);
            gameObject.SetActive(true);
            elapsed = 0;
            count = 2;
            history[0] = transform.position;
            history[1] = history[0] - velocity.normalized * .12f;
            if (leading) Burst(history[0], source, false);
            Draw();
        }

        internal static void Burst(Vector2 point, CrewDefinition member, bool hit)
        {
            if (!BattleGame.Instance.Running) return;
            var effect = BattleGame.Instance.Vfx.CrewBurst(member.abilityName + (hit ? " impact" : " launch"));
            effect.Palette(member);
            effect.elapsed = 0;
            effect.support = false;
            effect.tankRepair = false;
            effect.tankUpgrade = false;
            effect.transform.position = point;
            effect.impact = hit;
            effect.ground = hit && point.y <= BattleGame.GroundHeight + .15f;
            effect.duration = effect.rapid ? .22f : hit ? .53f : .34f;
            effect.Draw();
        }

        internal void Release()
        {
            follow = null;
            highlightedCrew = null;
            if (crate != null) crate.enabled = false;
            BattleGame.Instance.Vfx.RecycleBurst(this);
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        void LateUpdate()
        {
            var game = BattleGame.Instance;
            if (game == null || game.Paused || (duration == 0 && !game.Running)) return;
            elapsed += Time.deltaTime;
            if (duration > 0 && elapsed >= duration) { Release(); return; }
            if (follow != null) transform.position = follow.position + offset;
            Draw();
        }

        void Draw()
        {
            points.Clear(); colors.Clear(); indices.Clear();
            if (highlightedCrew != null) DrawCastFlash(elapsed / duration);
            else if (tankUpgrade) DrawUpgrade(elapsed / duration);
            else if (tankRepair) DrawHealing(elapsed / duration, 12, 1.5f, 3.8f, .23f);
            else if (support) DrawSupport(elapsed / duration);
            else if (duration == 0) DrawTrail();
            else if (!mochi) DrawWeapon(elapsed / duration);
            else DrawBurst(elapsed / duration);
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int n = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            for (int i = 0; i < 4; i++) colors.Add(tint);
            indices.Add(n); indices.Add(n+1); indices.Add(n+2);
            indices.Add(n); indices.Add(n+2); indices.Add(n+3);
        }

        void DrawTrail()
        {
            Vector2 head = transform.position;
            if ((head - history[0]).sqrMagnitude > .0001f)
            {
                count = Mathf.Min(count + 1, history.Length);
                for (int i = count - 1; i > 0; i--) history[i] = history[i-1];
                history[0] = head;
            }
            // Measure by distance along the curve so the ribbons taper through missile turns.
            float length = 0;
            Vector2 left = default, right = default, normal = default;
            for (int i = 0; i < count; i++)
            {
                Vector2 tangent = history[Mathf.Max(0,i-1)] - history[Mathf.Min(count-1,i+1)];
                Vector2 side = Vector2.Perpendicular(tangent.normalized);
                if (i > 0) length += Vector2.Distance(history[i-1], history[i]);
                float fade = Mathf.Clamp01(1 - length / (rapid ? 1.4f : 2.35f));
                Vector2 center = history[i] - head;
                Vector2 offset = side * (mochi ? .06f + .085f * Mathf.Sin(length * 3 + elapsed * 12)
                    : rapid ? .025f : .07f * fade);
                Vector2 width = side * ((rapid ? .028f : .045f) * fade);
                if (i > 0)
                {
                    Quad(left-normal, left+normal, center+offset+width, center+offset-width, primary);
                    Quad(right-normal, right+normal, center-offset+width, center-offset-width, secondary);
                }
                left = center + offset; right = center - offset; normal = width;
                if (fade <= 0) break;
            }
            Ring((rapid ? .14f : .23f) + .025f * Mathf.Sin(elapsed * 24), .04f, secondary);
        }

        static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        void Ring(float radius, float thickness, Color tint)
        {
            Vector2 a = Vector2.right;
            for (int i = 1; i <= 48; i++)
            {
                var b = Direction(i * Mathf.PI / 24);
                if (ground) b.y *= .32f;
                Quad(a * radius, b * radius, b * (radius-thickness), a * (radius-thickness), tint);
                a = b;
            }
        }

        internal static void Support(CrewDefinition member, Vector2 point, Transform owner)
        {
            var fx = BattleGame.Instance.Vfx.CrewBurst(member.abilityName);
            fx.source = member;
            fx.support = true;
            fx.tankRepair = false;
            fx.tankUpgrade = false;
            fx.elapsed = 0;
            fx.ground = member.skillFamily == CrewSkillFamily.Moss;
            if (fx.ground) point.y = BattleGame.GroundHeight;
            fx.transform.position = point;
            fx.follow = fx.ground ? null : owner;
            if (owner != null) fx.offset = fx.transform.position - owner.position;
            fx.duration = member.skillFamily switch
            {
                CrewSkillFamily.Fern => .35f,
                CrewSkillFamily.Moss => .58f,
                CrewSkillFamily.Jun => 1.4f,
                CrewSkillFamily.Tess => 1.65f,
                _ => member.role == CrewRole.Driver ? 4f : 1.15f
            };
            if (member.skillFamily == CrewSkillFamily.Jun && member.supplyDropArt != null)
            {
                if (fx.crate == null)
                {
                    fx.crate = new GameObject("Supply crate").AddComponent<SpriteRenderer>();
                    fx.crate.transform.SetParent(fx.transform,false);
                    fx.crate.sortingOrder = 89;
                }
                fx.crate.enabled = true;
                fx.crate.sprite = member.supplyDropArt;
                fx.crate.transform.localScale = Vector3.one * (.95f / fx.crate.sprite.bounds.size.x);
            }
            fx.Draw();
        }

        internal static void TankRepair(BattleGame game)
        {
            var fx = game.Vfx.CrewBurst("Tank repair");
            fx.tankRepair = true;
            fx.tankUpgrade = false;
            fx.support = false;
            fx.elapsed = 0;
            fx.duration = 1.6f;
            fx.follow = game.Artwork.transform;
            fx.transform.position = game.TankAimPoint + Vector2.down * 1.5f;
            fx.offset = fx.transform.position - fx.follow.position;
            fx.Draw();
        }

        internal static void TankUpgrade(BattleGame game)
        {
            var fx = game.Vfx.CrewBurst("Tank level up");
            fx.tankUpgrade = true;
            fx.tankRepair = fx.support = false;
            fx.elapsed = 0;
            fx.duration = 1.8f;
            fx.follow = game.Artwork.transform;
            fx.transform.position = game.TankAimPoint + Vector2.down * 1.5f;
            fx.offset = fx.transform.position - fx.follow.position;
            fx.Draw();
        }

        void DrawUpgrade(float t)
        {
            float fade = Mathf.Clamp01((1-t)*4);
            // Gold chevrons rise over the hull; a low cyan sweep lights the tracks.
            for (int i=0;i<9;i++)
            {
                float u = Mathf.Repeat(t+i/9f,1);
                var p = new Vector2(Mathf.Sin(i*4)*1.35f,u*4-.3f);
                var tint = new Color(1,.78f,.15f,Mathf.Sin(u*Mathf.PI)*fade);
                float size = i%3==0 ? .33f : .22f;
                Stroke(p+new Vector2(-size,-size*.5f),p+Vector2.up*size*.5f,.1f,tint);
                Stroke(p+Vector2.up*size*.5f,p+new Vector2(size,-size*.5f),.1f,tint);
                Cross(p+new Vector2(.18f,.35f),.055f,new Color(1,1,.8f,tint.a));
            }
            float radius = 1.3f+.7f*t;
            for(int i=0;i<48;i++)
            {
                var a=Direction(i*Mathf.PI/24)*radius;
                var b=Direction((i+1)*Mathf.PI/24)*radius;
                a.y*=.18f;b.y*=.18f;
                Stroke(a,b,.045f,new Color(.35f,.95f,1,fade*.7f));
            }
        }

        void DrawHealing(float t, int count, float width, float height, float size)
        {
            float fade = Mathf.Clamp01((1-t)*5);
            for (int i=0;i<count;i++)
            {
                float u = Mathf.Repeat(t+i/(float)count,1);
                var green = new Color(.28f,1,.55f,Mathf.Sin(u*Mathf.PI)*fade);
                Cross(new Vector2(Mathf.Sin(i*4)*width,u*height-.35f),size,green);
            }
        }

        void Stroke(Vector2 a, Vector2 b, float width, Color color)
        {
            var n = Vector2.Perpendicular((b-a).normalized) * (.5f * width);
            Quad(a-n, a+n, b+n, b-n, color);
        }

        void Cross(Vector2 p, float r, Color tint)
        {
            Stroke(p-Vector2.right*r,p+Vector2.right*r,r*.65f,tint);
            Stroke(p-Vector2.up*r,p+Vector2.up*r,r*.65f,tint);
        }

        internal static void CastFlash(CrewDefinition member, Renderer crew)
        {
            if (crew == null || !crew.enabled || !crew.gameObject.activeInHierarchy) return;
            var fx = BattleGame.Instance.Vfx.CrewBurst(member.name + " cast flash");
            fx.source = member;
            fx.highlightedCrew = crew;
            fx.support = fx.tankRepair = fx.tankUpgrade = fx.ground = false;
            fx.follow = null;
            fx.elapsed = 0;
            fx.duration = .95f;
            fx.Draw();
        }

        void DrawCastFlash(float t)
        {
            if (!highlightedCrew.enabled || !highlightedCrew.gameObject.activeInHierarchy) return;
            var bounds = highlightedCrew.bounds;
            transform.position = bounds.center;
            var radius = new Vector2(Mathf.Max(.23f, bounds.extents.x), Mathf.Max(.32f, bounds.extents.y));
            radius += Vector2.one * (.07f + .16f * t);
            float fade = Mathf.Clamp01((1-t) / .3f);
            var gold = new Color(1, .84f, .25f, fade);
            var white = new Color(1, 1, .82f, fade);
            // A bright core and wider glow frame the character without covering their face.
            for (int i = 0; i < 48; i++)
            {
                var a = Vector2.Scale(Direction(i * Mathf.PI / 24), radius);
                var b = Vector2.Scale(Direction((i+1) * Mathf.PI / 24), radius);
                Stroke(a, b, .18f * fade, new Color(1, .72f, .12f, fade * .3f));
                Stroke(a, b, .08f * fade, gold);
                Stroke(a, b, .025f * fade, white);
            }
            for (int i = 0; i < 6; i++)
            {
                var d = Direction(i * Mathf.PI / 3 + .25f);
                var p = Vector2.Scale(d, radius + Vector2.one * .09f);
                float size = (.1f + .035f * (i % 2)) * fade;
                Stroke(p-Vector2.right*size, p+Vector2.right*size, .035f*fade, white);
                Stroke(p-Vector2.up*size*1.5f, p+Vector2.up*size*1.5f, .035f*fade, white);
            }
        }

        void DrawSupport(float t)
        {
            float fade = Mathf.Clamp01((1-t)*5);
            Color green = new Color(.28f,1,.55f,fade);
            Color sky = new Color(.42f,.95f,1,fade);
            switch (source.skillFamily)
            {
                case CrewSkillFamily.Fern:
                    // Crossed, tapered cuts appear on each struck enemy.
                    for (int i=0;i<2;i++)
                    {
                        var d = new Vector2(i==0 ? 1 : -1, .8f);
                        var n = Vector2.Perpendicular(d)*(.14f*(1-t));
                        var p = d*(t-.5f);
                        Quad(p-d*.8f,p+n,p+d*.8f,p-n,new Color(1,.19f,.21f,fade));
                        Stroke(p-d*.6f,p+d*.65f,.045f*fade,new Color(1,1,.8f,fade));
                    }
                    break;
                case CrewSkillFamily.Moss:
                    float radius = 3*(1-(1-t)*(1-t));
                    Ring(radius+.1f,.09f*fade,Gold);
                    for(int i=0;i<14;i++)
                    {
                        var p = Direction(i*Mathf.PI/7);
                        p.y *= .32f;
                        p *= radius;
                        var tip = p+Vector2.up*(.15f+.65f*Mathf.Sin(Mathf.PI*t));
                        Quad(p-Vector2.right*.1f,tip,p+Vector2.right*.1f,p, new Color(1,.73f,.2f,fade));
                    }
                    break;
                case CrewSkillFamily.Jun:
                    var drop = new Vector2(.25f*Mathf.Sin(t*7), Mathf.SmoothStep(4.5f,1.55f,t*1.3f));
                    if (crate != null)
                    {
                        crate.transform.localPosition = drop;
                        crate.color = new Color(1,1,1,fade);
                    }
                    for (int i=-1;i<=1;i++)
                    {
                        var p = drop+new Vector2(i*.64f,.7f);
                        Stroke(p+Vector2.up*.52f,p,.052f,sky);
                        Stroke(p,p+new Vector2(-.17f,.18f),.055f,sky);
                        Stroke(p,p+new Vector2(.17f,.18f),.055f,sky);
                    }
                    break;
                case CrewSkillFamily.Tess:
                    // Weld seams along both hull edges with rising repair marks.
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var p = new Vector2(sign*1.45f,Mathf.Lerp(-1.4f,1.5f,t));
                        Stroke(p-Vector2.up*.8f,p,.06f,green);
                        Cross(p,.21f,green);
                        for(int j=0;j<5;j++)
                        {
                            var d = Direction(j*1.26f+t*12);
                            Stroke(p+d*.25f,p+d*.43f,.045f,new Color(1,.85f,.33f,fade));
                        }
                    }
                    break;
                default:
                    if (source.role == CrewRole.Driver)
                    {
                        for(int i=0;i<7;i++)
                        {
                            float x = 1.95f - Mathf.Repeat(t*6+i*.39f,1)*4;
                            var p = new Vector2(x,(i-3)*.46f);
                            sky.a = fade*.75f;
                            Stroke(p,p+Vector2.left*(.38f+i%3*.19f),.045f,sky);
                            Stroke(p,p+new Vector2(-.15f,.12f),.045f,sky);
                            Stroke(p,p+new Vector2(-.15f,-.12f),.045f,sky);
                        }
                    }
                    else
                    {
                        DrawHealing(t,5,.45f,1.65f,.14f);
                    }
                    break;
            }
        }

        void DrawWeapon(float t)
        {
            float fade = 1-t;
            float r = (rapid ? .62f : impact ? 1.22f : .78f) * (1.1f-fade*fade);
            Color a=primary, b=secondary;
            a.a=b.a=Mathf.Clamp01(fade*2);
            switch(source.skillFamily)
            {
                case CrewSkillFamily.Flint:
                    for(int i=0;i<6;i++)
                    {
                        var d=Direction(i*Mathf.PI/3);
                        var bend=Vector2.Perpendicular(d)*r*.18f;
                        Stroke(d*r*.2f,d*r*.53f+bend,.08f*fade,a);
                        Stroke(d*r*.53f+bend,d*r,.055f*fade,b);
                    }
                    break;
                case CrewSkillFamily.Sable:
                    for(int i=0;i<4;i++)
                    {
                        var d=Direction(i*Mathf.PI*.5f);
                        var side=Vector2.Perpendicular(d);
                        Stroke(d*r,side*r,.055f*fade,a);
                        Stroke(d*r*.55f,d*r*1.23f,.04f,b);
                    }
                    break;
                case CrewSkillFamily.Bram:
                    for(int i=-1;i<=1;i++)
                    {
                        var p=new Vector2(i*r,-r*.55f);
                        Stroke(p,p+new Vector2(-.17f,.23f),.07f,a);
                        Stroke(p,p+new Vector2(.17f,.23f),.07f,b);
                    }
                    break;
                case CrewSkillFamily.Kestrel:
                    for(int sign=-1;sign<=1;sign+=2)
                        for(int i=0;i<3;i++)
                        {
                            var p=new Vector2(.08f*sign,-i*.095f);
                            Stroke(p,p+new Vector2(sign*r*(1.3f-i*.25f),r*.55f),.062f,i==0?a:b);
                        }
                    break;
                case CrewSkillFamily.Wrench:
                    Ring(r,.065f*fade,a);
                    for(int i=0;i<8;i++)
                    {
                        var d=Direction(i*Mathf.PI/4+t*2);
                        Stroke(d*r*.93f,d*r*1.19f,.115f*fade,b);
                    }
                    break;
                case CrewSkillFamily.Rivet:
                    for(int i=0;i<10;i++)
                    {
                        var d=Direction(i*.6283f+t);
                        var p=d*r;
                        var n=Vector2.Perpendicular(d)*.11f*fade;
                        Quad(p-d*.36f,p+n,p+d*.14f,p-n,i%2==0?a:b);
                    }
                    break;
                default:
                    if(rapid)
                    {
                        for(int i=-2;i<=2;i++)
                        {
                            var d=Direction(1.57f+i*.54f);
                            Stroke(d*r*.2f,d*r*(i%2==0?1.3f:.85f),.1f*fade,i%2==0?a:b);
                        }
                    }
                    else
                    {
                        Ring(r*.75f,.05f*fade,a);
                        for(int i=0;i<4;i++)
                        {
                            var d=Direction(i*Mathf.PI*.5f);
                            Stroke(d*r*.42f,d*r,.065f,b);
                        }
                    }
                    break;
            }
        }

        void DrawBurst(float t)
        {
            float size = impact ? 1.85f : .83f;
            for (int wave = 0; wave < 2; wave++)
            {
                float phase = (t - wave * .22f) / .78f;
                if (phase < 0 || phase >= 1) continue;
                float fade = 1 - phase;
                float radius = size * (1.08f - fade * fade);
                Color tint = wave == 0 ? Gold : Mint;
                tint.a = Mathf.Min(1, fade * 2);
                Ring(radius, .115f * fade, tint);
                Ring(radius, .036f * fade, new Color(1,1,.88f,tint.a));
            }
            for (int i = 0; i < 12; i++)
            {
                Vector2 axis = Direction(ground ? (i+.5f) * Mathf.PI / 12 : i * Mathf.PI / 6 + .13f);
                Vector2 side = Vector2.Perpendicular(axis) * (.085f * (1-t));
                Vector2 p = axis * (size * (.15f + (1-(1-t)*(1-t)) * (i%2 == 0 ? 1.05f : .7f)));
                Color tint = i%2 == 0 ? Gold : Mint;
                tint.a = 1-t;
                Quad(p - axis * (.42f * (1-t)), p + side, p + axis * (.18f * (1-t)), p - side, tint);
            }
        }
    }
}
