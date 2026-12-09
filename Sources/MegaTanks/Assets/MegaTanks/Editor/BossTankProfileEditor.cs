using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MegaTanks.Editor
{
    [CustomEditor(typeof(BossTankProfile))]
    public sealed class BossTankProfileEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "crew", "secondArmor", "secondAccessory");
            var profile = (BossTankProfile)target;
            if(profile.tank!=null&&profile.tank.ArmorSlots>1)EditorGUILayout.PropertyField(serializedObject.FindProperty("secondArmor"));
            if(profile.tank!=null&&profile.tank.AccessorySlots>1)EditorGUILayout.PropertyField(serializedObject.FindProperty("secondAccessory"));
            EditorGUILayout.LabelField("Crew slots",EditorStyles.boldLabel);
            var catalog = AssetDatabase.LoadAssetAtPath<CrewCatalog>(BossTankSetup.CrewCatalogPath);
            if (catalog == null) EditorGUILayout.HelpBox("The boss crew catalog is missing.", MessageType.Error);
            var crew=serializedObject.FindProperty("crew");crew.arraySize=5;
            for(int i=0;i<5;i++)
            {
                var slot=crew.GetArrayElementAtIndex(i);string station=CrewDefinition.RoleLabel((CrewRole)i);
                slot.FindPropertyRelative("station").stringValue=station;
                var member=slot.FindPropertyRelative("member");
                DrawCrewSlot(station, (CrewRole)i, member, catalog);
            }
            serializedObject.ApplyModifiedProperties();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Edit base stats and gains on the selected crew asset. Set crew levels and stars on each Stage Definition's Boss encounter.", MessageType.Info);
            if (profile.tank == null || profile.equipment == null || profile.equipment.machineGun == null || profile.equipment.cannon == null || profile.equipment.mortar == null) return;
            EditorGUILayout.HelpBox($"Hull slots: {profile.tank.ArmorSlots} armor, {profile.tank.AccessorySlots} accessories. Accessory bonuses use level.", MessageType.Info);
            if (GUILayout.Button("Select Boss Hull")) Selection.activeObject = profile.tank;
        }

        static void DrawCrewSlot(string station, CrewRole role, SerializedProperty member, CrewCatalog catalog)
        {
            var current = member.objectReferenceValue as CrewDefinition;
            var options = (catalog?.members ?? Array.Empty<CrewDefinition>())
                .Where(candidate => candidate != null && candidate.role == role).Distinct().ToArray();
            int selected = Array.IndexOf(options, current) + 1;
            var labels = new[] { "None" }.Concat(options.Select(candidate => candidate.displayName)).ToList();
            if (current != null && selected == 0)
            {
                selected = labels.Count;
                labels.Add(current.displayName + " (outside boss catalog)");
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                int next = EditorGUILayout.Popup(station, selected, labels.ToArray());
                if (EditorGUI.EndChangeCheck() && next <= options.Length)
                    member.objectReferenceValue = next == 0 ? null : options[next - 1];
                if (member.objectReferenceValue != null && GUILayout.Button("Select", GUILayout.Width(55)))
                    Selection.activeObject = member.objectReferenceValue;
            }
            if (current != null && selected > options.Length)
                EditorGUILayout.HelpBox("Choose a matching crew member from the boss catalog for this station.", MessageType.Warning);
        }
    }
}
