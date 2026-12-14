using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class CrewStationPlacementAudit
    {
        // Reference positions of Milo, Pip, Ember, Mochi and Olive, relative to their seats.
        static readonly Vector3[] Feet = {
            new Vector3(.18f, -.04f, 0), new Vector3(0, -.46f, 0),
            new Vector3(.10f, -.10f, 0), Vector3.zero, new Vector3(-.40f, -.83f, 0)
        };

        [MenuItem("MegaTanks/Diagnostics/Check Crew Station Placement")]
        public static void Run()
        {
            var root = new GameObject("Crew placement audit");
            var unit = root.AddComponent<CommandoUnit>();
            var renderer = new GameObject("Crew sprite").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(root.transform, false);
            var hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(CommandoUnit).GetField("portrait", hidden).SetValue(unit, renderer);
            var apply = typeof(CommandoUnit).GetMethod("SetCrewSprite", hidden);
            var catalog = AssetDatabase.LoadAssetAtPath<CrewCatalog>(CrewSetup.CatalogPath);
            try
            {
                foreach (var member in catalog.members)
                {
                    Require(member.equippedSprite != null, member.name + " has no station sprite");
                    typeof(CommandoUnit).GetProperty("Role").SetValue(unit, member.role);
                    // Swap from the Rare reference to this member, then back again.
                    var reference = catalog.members.Single(m => m.role == member.role && m.rarity == UnitRarity.Rare);
                    foreach (var sprite in new[] { reference.equippedSprite, member.equippedSprite, reference.equippedSprite })
                    {
                        apply.Invoke(unit, new object[] { sprite, true });
                        var bounds = sprite.bounds;
                        var feet = renderer.transform.TransformPoint(new Vector3(bounds.center.x, bounds.min.y, 0));
                        Near(feet, Feet[(int)member.role], member.name + " changed the station foot anchor");
                        Require(renderer.sortingOrder == (member.role == CrewRole.Driver || member.role == CrewRole.Commando ? 43 : 35),
                            member.name + " changed the deck sorting order");
                        if (sprite == reference.equippedSprite)
                            Near(renderer.transform.localPosition, Feet[(int)member.role], "Rare reference position changed");
                    }
                    apply.Invoke(unit, new object[] { member.portrait, false });
                    Near(renderer.transform.localPosition, Vector3.zero, "Deployed portrait placement changed");
                }
                Debug.Log("CREW_STATION_PLACEMENT_OK: all crew swaps preserve the five Rare station foot anchors, deck layers and deployed portrait positions.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void Near(Vector3 actual, Vector3 expected, string message) =>
            Require(Vector3.Distance(actual, expected) < .0001f, message + ": " + actual + " vs " + expected);
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
