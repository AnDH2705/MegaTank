using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace MegaTanks
{
    // Stable member IDs keep assignments independent of asset filenames and list ordering.
    public sealed class PlayerCrew
    {
        public const string DefaultSaveKey = "MegaTanks.Crew.Loadout";

        [Serializable] sealed class SaveData
        {
            public string[] memberIds;
            public string[] rescuedIds;
        }
        readonly CrewCatalog catalog;
        readonly CrewDefinition[] slots;
        readonly string saveKey;
        readonly HashSet<string> rescuedIds = new HashSet<string>();
        public Func<CrewDefinition, bool> Availability { private get; set; }
        public int SlotCount=>slots.Length;
        public int AssignedCount=>slots.Count(CanUseStation);
        public PlayerCrew(CrewCatalog available,string preferenceKey=DefaultSaveKey, bool assignStarterGunner=false)
        {
            catalog=available;saveKey=preferenceKey;slots=new CrewDefinition[catalog!=null?5:0];
            string json = PlayerPrefs.GetString(saveKey, "");
            if (string.IsNullOrEmpty(json))
            {
                if (assignStarterGunner && slots.Length > 0)
                    slots[(int)CrewRole.Gunner] = catalog.members?.FirstOrDefault(member =>
                        IsAvailable(member) && member.UsesLegacySkills && member.role == CrewRole.Gunner);
                if (assignStarterGunner && slots.Length > 0)
                    slots[(int)CrewRole.Driver] = catalog.members?.FirstOrDefault(member => IsAvailable(member) && member.UsesLegacySkills && member.role == CrewRole.Driver);
                return;
            }
            SaveData saved;
            try { saved = JsonUtility.FromJson<SaveData>(json); }
            catch (ArgumentException) { return; }
            rescuedIds.UnionWith(saved?.rescuedIds ?? Array.Empty<string>());
            if(saved?.memberIds==null||catalog?.members==null)return;
            for(int i=0;i<Math.Min(slots.Length,saved.memberIds.Length);i++)
            {
                var member=catalog.members.FirstOrDefault(m=>m!=null&&m.id==saved.memberIds[i]);
                // Recover legacy assignments by role, including formerly unrestricted station placements.
                if(member!=null&&!IsEquipped(member)) { int target=(int)member.role;if(target>=0&&target<slots.Length&&slots[target]==null){slots[target]=member;rescuedIds.Add(member.id);} }
            }
        }
        public CrewDefinition Get(int station)=>station>=0&&station<slots.Length&&CanUseStation(slots[station])?slots[station]:null;
        public string StationName(int station)=>station>=0&&station<slots.Length?CrewDefinition.RoleLabel((CrewRole)station):"";
        public CrewDefinition Get(CrewRole role)=>Get((int)role);
        public event Action Changed;
        internal bool IsCatalogMember(CrewDefinition member) => member != null && !string.IsNullOrWhiteSpace(member.id)
            && (int)member.role >= 0 && (int)member.role < slots.Length && catalog?.members != null && catalog.members.Contains(member);
        public bool IsAvailable(CrewDefinition member) => IsCatalogMember(member)
            && (!member.requiresRescue || rescuedIds.Contains(member.id));
        bool CanUseStation(CrewDefinition member) => IsAvailable(member)
            && (Availability == null || Availability(member));
        internal void UnlockRescuedMember(CrewDefinition member)
        {
            if (rescuedIds.Add(member.id)) SavePending();
        }
        public bool CanEquip(CrewDefinition member,int station) => CanUseStation(member) && (int)member.role == station;
        public int FindSlot(CrewDefinition member)=>member==null?-1:Array.IndexOf(slots,member);
        public bool IsEquipped(CrewDefinition member)=>FindSlot(member)>=0;
        public bool Equip(CrewDefinition member,int station)
        {
            if(!CanEquip(member,station))return false;
            int previous=FindSlot(member);if(previous==station)return true;
            if(previous>=0)slots[previous]=null;
            slots[station]=member;Save();Changed?.Invoke();return true;
        }
        public bool Unequip(int station)
        {
            if(station<0||station>=slots.Length||slots[station]==null)return false;
            slots[station]=null;Save();Changed?.Invoke();return true;
        }
        internal void AssignPending(CrewDefinition member)
        {
            if (!IsCatalogMember(member)) return;
            slots[(int)member.role] = member;
            SavePending();
        }

        internal string PreferenceKey => saveKey;
        internal string SnapshotWithUnlocks(IEnumerable<CrewDefinition> members)
        {
            var acquired = new HashSet<string>(rescuedIds);
            foreach (var member in members)
            {
                if (!IsCatalogMember(member)) throw new ArgumentException("Unknown crew unit.");
                acquired.Add(member.id);
            }
            return JsonUtility.ToJson(new SaveData { memberIds = slots.Select(m => m != null ? m.id : "").ToArray(), rescuedIds = acquired.OrderBy(id => id).ToArray() });
        }
        internal void ReloadAfterGacha()
        {
            rescuedIds.Clear();
            rescuedIds.UnionWith(JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(saveKey)).rescuedIds);
        }
        internal void NotifyGachaChanged() => Changed?.Invoke();
        void SavePending() => PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(new SaveData
        {
            memberIds = slots.Select(member => member != null ? member.id : "").ToArray(),
            rescuedIds = rescuedIds.OrderBy(id => id).ToArray()
        }));

        void Save() { SavePending(); PlayerPrefs.Save(); }
    }
}
