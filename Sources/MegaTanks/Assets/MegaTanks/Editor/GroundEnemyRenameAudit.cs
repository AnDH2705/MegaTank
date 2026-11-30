using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class GroundEnemyRenameAudit
    {
        public static void Run()
        {
            AssetDatabase.Refresh();
            var names=new[]{"GroundEnemyMGCar","GroundEnemyTankette","GroundEnemyTrojanCat"};
            var guids=new[]{"3b507aaf765a67b48ae65ee7a1d7b791","79fcb1717d159fc41b072b4591b5eb4c","b2fa2674db874fd0bf482d9d558cae49"};
            var database=AssetDatabase.LoadAssetAtPath<EnemyDataManager>(EnemyDataSetup.AssetPath);
            for(int i=0;i<names.Length;i++)
            {
                string path="Assets/MegaTanks/Prefabs/Enemies/"+names[i]+".prefab";
                Require(AssetDatabase.GUIDToAssetPath(guids[i])==path,"Prefab GUID changed: "+names[i]);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var profile=prefab.GetComponent<EnemyStatsProfile>();
                Require(prefab.name==names[i]&&profile.stats.id==names[i],"Root name/ID mismatch: "+path);
                Require(database.enemyPrefabs.Count(p=>p==profile)==1,"Registry reference broken: "+path);
                Require(database.Get(names[i]).artworkPrefab==profile.stats.artworkPrefab,"Artwork lookup broken: "+path);
                foreach(var child in prefab.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject)==0,"Missing component: "+child.name);
                foreach(string dependency in AssetDatabase.GetDependencies(path,true))
                    Require(AssetDatabase.LoadMainAssetAtPath(dependency)!=null,"Missing dependency: "+dependency);
            }
            foreach(string guid in AssetDatabase.FindAssets("t:StageDefinition",new[]{"Assets/MegaTanks"}))
            {
                var stage=AssetDatabase.LoadAssetAtPath<StageDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Require(stage.spawnableEnemies.All(p=>p!=null&&p.stats.artworkPrefab!=null),"Broken stage roster: "+stage.name);
            }
            Require(database.Get(EnemyKind.Ground).id==names[0],"Default ground lookup changed");
            var carrier=database.Get(names[2]).artworkPrefab.GetComponent<TrojanScrapCat>();
            Require(carrier!=null&&TrojanScrapCat.EnemyId==names[2],"Carrier behavior binding changed");
            Debug.Log("GROUND_RENAME_OK: preserved all three GUIDs, root names/IDs, registry/default lookup, stage rosters, scripts and recursive dependencies.");
        }
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    }
}
