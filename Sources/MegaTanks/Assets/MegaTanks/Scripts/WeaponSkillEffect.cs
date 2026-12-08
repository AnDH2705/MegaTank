using UnityEngine;

namespace MegaTanks
{
    // Independent of the impact projectile, which is destroyed immediately.
    // Encounter cleanup cancels pending effects; pause freezes their battle-time delay.
    public sealed class WeaponSkillEffect : MonoBehaviour
    {
        float remaining, fullRadius, halfRadius;
        DamageAttack attack;
        EnemyEntity target;
        bool area, resolved;
        public static void Aftershock(Vector2 position, DamageAttack source, float full, float half)
        {
            var effect = BattleGame.Instance.CreateEncounterTransient<WeaponSkillEffect>("Mortar aftershock");
            effect.transform.position=position; effect.remaining=.4f; effect.attack=source.Scaled(.25f);
            effect.fullRadius=full; effect.halfRadius=half; effect.area=true;
        }
        public static void SecondaryDetonation(EnemyEntity target, DamageAttack source)
        {
            var effect = BattleGame.Instance.CreateEncounterTransient<WeaponSkillEffect>("Missile secondary detonation");
            effect.target=target; effect.remaining=.15f; effect.attack=source.Scaled(.3f);
        }
        void Update() => Tick(Time.deltaTime);
        void OnDestroy(){if(BattleGame.Instance!=null)BattleGame.Instance.ForgetEncounterTransient(gameObject);}
        internal void Tick(float delta)
        {
            if(resolved) return;
            var game=BattleGame.Instance;
            if(game==null || !game.Running) return;
            remaining-=delta;
            if(remaining>0) return;
            // Disable before resolving damage so this effect can never resolve twice.
            resolved=true; enabled=false;
            if(area) game.DetonateMortar(transform.position,attack,fullRadius,halfRadius);
            else if(target!=null && target.Alive && target.gameObject.activeInHierarchy)
            {
                target.ReceiveAttack(attack);
                game.Vfx.Impact(target.transform.position,true);
            }
            Destroy(gameObject);
        }
    }
}
