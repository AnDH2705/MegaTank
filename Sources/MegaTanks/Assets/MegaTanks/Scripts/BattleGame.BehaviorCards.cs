using System.Collections.Generic;
using UnityEngine;

namespace MegaTanks
{
    public sealed partial class BattleGame
    {
        readonly Dictionary<WeaponDefinition, HashSet<CardBehavior>> behaviorCards = new Dictionary<WeaponDefinition, HashSet<CardBehavior>>();
        readonly HashSet<string> chosenBehaviorCards = new HashSet<string>();
        IEnumerable<WeaponDefinition> ActiveCardWeapons()
        {
            if (MainGun != null && IsWeaponSlotOpen(CrewRole.Gunner)) yield return MainGun.Definition;
            if (MachineGun != null && IsWeaponSlotOpen(CrewRole.SubGunner)) yield return MachineGun.Definition;
            if (Mortar != null && IsWeaponSlotOpen(CrewRole.WeaponSpecialist))
                yield return Mortar.IsMissile ? (WeaponDefinition)Mortar.MissileDefinition : Mortar.Definition;
        }
        public bool CanOfferBehavior(CardDefinition card)
        {
            if (chosenBehaviorCards.Contains(card.id) || card.compatibleWeapons == null) return false;
            foreach (var equipped in ActiveCardWeapons())
                foreach (var allowed in card.compatibleWeapons)
                    if (allowed != null && allowed == equipped) return true;
            return false;
        }
        void ApplyBehaviorCard(CardDefinition card)
        {
            if (!CanOfferBehavior(card)) return;
            chosenBehaviorCards.Add(card.id);
            foreach (var equipped in ActiveCardWeapons())
                foreach (var allowed in card.compatibleWeapons)
                    if (allowed != null && equipped == allowed)
                    {
                        if (!behaviorCards.TryGetValue(equipped, out var effects)) behaviorCards[equipped] = effects = new HashSet<CardBehavior>();
                        effects.Add(card.behavior);
                    }
        }
        public bool HasBehavior(WeaponDefinition weapon, CardBehavior behavior) => weapon != null && behaviorCards.TryGetValue(weapon, out var effects) && effects.Contains(behavior);
        internal void ResetBehaviorCards() { behaviorCards.Clear(); chosenBehaviorCards.Clear(); }
    }
}
