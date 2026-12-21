using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class BehaviorCardSetup
    {
        [MenuItem("MegaTanks/Cards/Install Legendary Behavior Cards")]
        public static void Install()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CardCatalog>(CardDataImporter.CatalogPath);
            var cards = catalog.cards.ToList();
            void Add(CardBehavior behavior, string title, string description, params string[] weapons)
            {
                string id = "behavior-" + behavior.ToString().ToLowerInvariant();
                if (cards.Any(c => c.id == id)) return;
                var allowed = weapons.Select(w => AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/MegaTanks/Data/Weapons/" + w + ".asset")).ToArray();
                if (allowed.Any(w => w == null)) throw new Exception("Missing weapon for " + title);
                cards.Add(new CardDefinition { id=id, title=title, description=description, effect=CardEffect.WeaponBehavior,
                    behavior=behavior, rarity=CardRarity.Legendary, price=1000, compatibleWeapons=allowed,
                    art=BehaviorCardIconSetup.Load(behavior) ?? allowed[0].icon });
            }
            Add(CardBehavior.Ricochet,"Ricochet Shells","Bounce to up to 2 enemies within 5 units. Each bounce retains 70% damage.","Cannon","TwinAutocannon");
            Add(CardBehavior.Overpenetration,"Overpenetration","Pass through up to 3 enemies. Each additional hit retains 70% damage.","Cannon","TwinAutocannon");
            Add(CardBehavior.Explosive,"Explosive Shells","Hits deal 35% damage to other enemies within 1.5 units.","Cannon","TwinAutocannon");
            Add(CardBehavior.Tracer,"Tracer Rounds","Hits mark enemies for 3 seconds, granting all tank weapons +20 accuracy against them.","MachineGun","GatlingGun","QuadAAGun");
            Add(CardBehavior.Heat,"Heat Up","Each shot adds 5% damage, up to 50%. Resets after 2 seconds without firing.","MachineGun","GatlingGun","QuadAAGun");
            Add(CardBehavior.Incendiary,"Incendiary Ammunition","Hits burn for 15% shot damage each second for 3 seconds.","MachineGun","GatlingGun","QuadAAGun");
            Add(CardBehavior.Cluster,"Cluster Mortar","Ground impacts trigger 3 smaller blasts after 0.4 seconds, each dealing 25% damage.","Mortar");
            Add(CardBehavior.Napalm,"Napalm Mortar","Ground impacts leave fire for 4 seconds, dealing 20% shell damage each second.","Mortar");
            Add(CardBehavior.Swarm,"Missile Swarm","Launch 3 missiles per shot, each dealing 50% damage, at the normal ammo cost.","MissilePackAT","MissilePackAA");
            Add(CardBehavior.SmartWarhead,"Smart Warhead","Missiles turn 75% faster, including after retargeting.","MissilePackAT","MissilePackAA");
            catalog.cards = cards.ToArray(); catalog.Validate(); EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            if(cards.Count(c=>c.effect==CardEffect.WeaponBehavior)!=10) throw new Exception("Expected ten behavior cards");
            foreach(var card in cards.Where(c=>c.effect==CardEffect.WeaponBehavior))
                if(card.rarity!=CardRarity.Legendary || card.compatibleWeapons.Length==0 || card.compatibleWeapons.Any(w=>w.name.Contains("Tesla")))
                    throw new Exception("Invalid compatibility: " + card.title);
            Debug.Log("BEHAVIOR_CARDS_OK: ten legendary cards with explicit weapon compatibility installed.");
        }
    }
}
