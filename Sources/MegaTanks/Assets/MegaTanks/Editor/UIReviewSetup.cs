using UnityEditor;
using UnityEngine;
namespace MegaTanks.Editor
{
    public static class UIReviewSetup
    {
        [MenuItem("MegaTanks/UI/Apply Loadout Stat Artwork")]
        public static void Apply()
        {
            const string path="Assets/MegaTanks/Prefabs/UI/Equipment.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var screen=root.GetComponent<EquipmentHtmlScreen>();var data=new SerializedObject(screen);
                string[] fields={"hpStatIcon","armorStatIcon","speedStatIcon","ammoStatIcon","rangeStatIcon","reloadTimeStatIcon"};
                string[] icons={"hp","defense","move_speed","ammo","range","reload_time"};
                for(int i=0;i<fields.Length;i++)
                {
                    var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MegaTanks/Art/UI/Stat_Icons/"+icons[i]+".png");
                    if(sprite==null)throw new System.InvalidOperationException("Missing existing stat artwork: "+icons[i]);
                    data.FindProperty(fields[i]).objectReferenceValue=sprite;
                }
                data.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            Debug.Log("UI_REVIEW_ART_PASS: equipment stat icons match HP, armor, speed, ammunition, range and reload time.");
        }
        public static void ApplyAndCheck(){Apply();UIReviewAudit.Run();}
    }
}
