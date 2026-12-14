using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class QuadAASplitAudit
    {
        [MenuItem("MegaTanks/Diagnostics/Check Quad AA Fixed Base")]
        public static void Run()
        {
            var definition = AssetDatabase.LoadAssetAtPath<GunDefinition>(AAWeaponSetup.QuadPath);
            string stats = JsonUtility.ToJson(definition.stats);
            QuadAAArtSetup.Install();
            Require(stats == JsonUtility.ToJson(definition.stats), "Artwork changed weapon tuning");
            Directory.CreateDirectory("Checks/QuadAASplit");
            foreach(string path in new[]{TankArtImporter.PrefabPath,HeavyTankSetup.PrefabPath})
            {
                var scene = EditorSceneManager.NewPreviewScene();
                try
                {
                    var tankObject = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),scene);
                    var tank = tankObject.GetComponent<TankArtwork>();
                    tank.EquipMachineGunVisual(definition);
                    var gun = tank.MachineGun; gun.ResetVisual();
                    var support = gun.transform.Find("Quad AA fixed support");
                    var pivot = gun.transform.Find("Quad AA gun pivot");
                    Require(support != null && pivot != null, "Missing split base or gun assembly");
                    Vector3 position = support.position; Quaternion rotation = support.rotation;
                    float[] rows = {601,504,405,304};
                    foreach(float angle in new[]{-20f,0f,45f,80f})
                    {
                        var direction = (Vector2)(Quaternion.Euler(0,0,angle)*Vector3.right);
                        gun.Aim(direction);
                        Require(Vector3.Distance(support.position,position)<.0001f && Quaternion.Angle(support.rotation,rotation)<.001f,
                            "The pedestal moved while aiming");
                        Require(Vector2.Angle(gun.FireDirection,direction)<.02f,"Projectile direction does not match the barrel direction");
                        for(int i=0;i<4;i++)
                        {
                            gun.SelectBarrel(i);
                            Require(gun.Muzzle.IsChildOf(pivot),"Muzzle is outside the rotating assembly");
                            var expected = pivot.TransformPoint((new Vector2(1643,rows[i])-new Vector2(750,372))/700);
                            Require(Vector3.Distance(gun.Muzzle.position,expected)<.0001f,"A barrel muzzle moved away from its artwork");
                            var flame = gun.Muzzle.Find("Quad AA flame center "+(i+1));
                            Require(flame!=null && Vector3.Distance(flame.localPosition,Vector3.right*.352f)<.0001f,"Muzzle flash anchor changed");
                            gun.Fire();
                        }
                        Flak88ArtSetup.Capture(tankObject,scene,"Checks/QuadAASplit/"+tankObject.name+"-"+angle+".png");
                    }
                    gun.ResetVisual();
                    Require(Quaternion.Angle(pivot.localRotation,Quaternion.identity)<.001f,"Gun did not return to its resting position");
                    Require(Vector3.Distance(support.position,position)<.0001f,"Reset moved the pedestal");
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
            Debug.Log("QUAD_AA_SPLIT_OK: both tanks, fixed pedestal, four aim angles, all four independent muzzles/flashes, firing and reset; tuning preserved.");
        }
        static void Require(bool value,string message)
        { if(!value)throw new InvalidOperationException(message); }
    }
}
