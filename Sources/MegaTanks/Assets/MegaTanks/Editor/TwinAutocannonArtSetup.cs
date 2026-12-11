using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class TwinAutocannonArtSetup
    {
        const string ArtRoot = "Assets/MegaTanks/Art/Weapons/MainVariants/";
        const string PrefabRoot = "Assets/MegaTanks/Prefabs/Weapons/";

        [MenuItem("MegaTanks/Art/Fix Twin Autocannon Mantlet")]
        public static void Install()
        {
            foreach (bool heavy in new[] { false,true })
            {
                string path = PrefabRoot + (heavy ? "TwinAutocannonHeavy" : "TwinAutocannon") + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    SeparateMantlet(root,heavy);
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
        }

        internal static void SeparateMantlet(GameObject root, bool heavy)
        {
            var gun = root.GetComponent<GunArtwork>();
            var serialized = new SerializedObject(gun);
            if (root.transform.Find("Fixed twin autocannon mantlet")?.GetComponent<MeshFilter>()?.sharedMesh?.name.EndsWith("V3",StringComparison.Ordinal) == true
                && root.GetComponentsInChildren<MeshFilter>().Any(t => t.sharedMesh != null && t.sharedMesh.name.EndsWith("MergedRotatingRootsV4",StringComparison.Ordinal))) return;
            var barrel = (Transform)serialized.FindProperty("recoilPart").objectReferenceValue;
            var renderer = barrel.GetComponent<SpriteRenderer>();
            string prefix = heavy ? "TwinAutocannonHeavy" : "TwinAutocannon";
            var original = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + prefix + "Assembly.png");
            float ppu = original.pixelsPerUnit;
            var texture = original.texture;
            var pivot = original.pivot;
            // Elevate around the mantlet's center, not the exposed barrel roots.
            // This keeps the barrel assembly sweeping behind the fixed shield.
            float entrance = heavy ? 190 : 100;
            var aiming = (Transform)serialized.FindProperty("aimingPart").objectReferenceValue;
            Vector3 previousOffset = aiming != null ? aiming.localPosition : Vector3.zero;
            if (aiming == null)
            {
                aiming = new GameObject("Twin barrel elevation pivot").transform;
                aiming.SetParent(root.transform,false);
            }
            aiming.localPosition = new Vector3((entrance - pivot.x) / ppu,0,0);
            barrel.SetParent(aiming,false);
            barrel.localPosition = Vector3.zero;
            foreach (var name in new[] { "muzzle","secondMuzzle" })
            {
                var socket = (Transform)serialized.FindProperty(name).objectReferenceValue;
                if (socket != null) socket.localPosition += previousOffset - aiming.localPosition;
            }
            renderer.enabled = false;
            var oldMantlet = root.transform.Find("Fixed twin autocannon mantlet");
            if (oldMantlet != null) Object.DestroyImmediate(oldMantlet.gameObject);
            var oldRoots = barrel.Find("Rotating barrel roots");
            if (oldRoots != null) Object.DestroyImmediate(oldRoots.gameObject);
            foreach (Transform part in barrel.Cast<Transform>().Where(t => t.name.Contains("hidden barrel base")).ToArray())
                Object.DestroyImmediate(part.gameObject);
            foreach (Transform part in barrel.Cast<Transform>().Where(t => t.name.StartsWith("Shared barrel root",StringComparison.Ordinal)).ToArray())
                Object.DestroyImmediate(part.gameObject);
            // Follow the curved shield edge rather than freezing its protruding
            // green/blue barrel roots. The roots rotate behind the fixed shield.
            Vector2[] edge = heavy
                ? new[] { new Vector2(texture.width,0),new Vector2(texture.width,255),new Vector2(410,255),new Vector2(370,275),new Vector2(370,740),new Vector2(400,755),new Vector2(texture.width,755),new Vector2(texture.width,1024) }
                : new[] { new Vector2(texture.width,0),new Vector2(texture.width,315),new Vector2(375,315),new Vector2(400,400),new Vector2(407,500),new Vector2(405,600),new Vector2(391,700),new Vector2(370,760),new Vector2(360,780),new Vector2(texture.width,780),new Vector2(texture.width,1080) };
            Layer(root.transform,"Fixed twin autocannon mantlet",prefix + "ShieldOnlyV3",texture,edge,pivot,ppu,false,renderer.sortingOrder + 1,renderer.sortingLayerID);
            Layer(barrel,"Rotating barrel roots",prefix + "BarrelsWithRootsV3",texture,edge,new Vector2(entrance,pivot.y),ppu,true,renderer.sortingOrder,renderer.sortingLayerID);
            SharedRoot(barrel,prefix,texture,new Vector2(entrance,pivot.y),ppu,heavy,renderer.sortingOrder,renderer.sortingLayerID,edge);
            MergeRotatingRoots(barrel,prefix);
            gun.ConfigureAimingPart(aiming);
            EditorUtility.SetDirty(gun);
        }

        static void SharedRoot(Transform barrel, string prefix, Texture2D texture, Vector2 pivot, float ppu, bool heavy, int order, int sortingLayer, Vector2[] barrelEdge)
        {
            // Reuse the exact rear contour of the collars as the bearing's
            // front contour: the two outlines meet vertex for vertex.
            var contact = barrelEdge.Where(p => p.x < texture.width).ToArray();
            float centerX = contact.Min(p => p.x) - 40;
            float centerY = (contact[0].y + contact[contact.Length - 1].y) * .5f;
            // Grow only the rounded rear: the fitted contact vertices stay exact.
            float radiusX = 125, radiusY = (contact[contact.Length - 1].y - contact[0].y) * .5f + 55;
            float end = contact.Max(p => p.x), startX = centerX - radiusX;
            float top = centerY - radiusY, bottom = centerY + radiusY;
            var rear = Enumerable.Range(0,33).Select(i => new Vector2(centerX + radiusX * Mathf.Cos(Mathf.PI * .5f + i * Mathf.PI / 32),
                centerY + radiusY * Mathf.Sin(Mathf.PI * .5f + i * Mathf.PI / 32)));
            var outline = contact.Concat(rear).ToArray();
            var sample = heavy ? new Rect(420,texture.height - 430,30,45) : new Rect(420,texture.height - 465,30,45);
            for (int layer = 0; layer < 2; layer++)
            {
                string name = prefix + (layer == 0 ? "FittedRootOutlineV6" : "FittedRootPaintV6");
                string path = ArtRoot + name + ".asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    var midpoint = new Vector2(centerX,centerY);
                    var points = outline.Select(p => layer == 0 ? p : midpoint + Vector2.Scale(p - midpoint,new Vector2(.96f,.96f))).ToArray();
                    mesh = new Mesh { name = name };
                    mesh.vertices = points.Select(p => new Vector3(p.x - pivot.x,texture.height - p.y - pivot.y,0) / ppu).ToArray();
                    mesh.uv = points.Select(p => new Vector2((sample.x + Mathf.InverseLerp(startX,end,p.x) * sample.width) / texture.width,
                        (sample.y + Mathf.InverseLerp(bottom,top,p.y) * sample.height) / texture.height)).ToArray();
                    mesh.colors = Enumerable.Repeat(Color.white,points.Length).ToArray();
                    mesh.triangles = Enumerable.Range(1,points.Length - 2).SelectMany(i => new[] { 0,i,i + 1 }).ToArray();
                    mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh,path);
                }
                string materialPath = ArtRoot + name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture,color = layer == 0 ? new Color(.10f,.09f,.06f) : Color.white };
                    material.SetColor("_RendererColor",Color.white); material.SetVector("_Flip",new Vector4(1,1,1,1));
                    AssetDatabase.CreateAsset(material,materialPath);
                }
                var part = new GameObject(layer == 0 ? "Shared barrel root outline" : "Shared barrel root").AddComponent<MeshRenderer>();
                part.transform.SetParent(barrel,false); part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.sharedMaterial = material; part.sortingLayerID = sortingLayer; part.sortingOrder = order - 2 + layer;
            }
        }
        static void MergeRotatingRoots(Transform barrel, string prefix)
        {
            var rotating = barrel.Find("Rotating barrel roots").GetComponent<MeshFilter>();
            string path = ArtRoot + prefix + "MergedRotatingRootsV4.asset";
            var merged = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var backing = new[] { barrel.Find("Shared barrel root outline"),barrel.Find("Shared barrel root") };
            if (merged == null)
            {
                var sources = backing.Concat(new[] { rotating.transform }).ToArray();
                var instances = new CombineInstance[sources.Length];
                var temporary = new Mesh[sources.Length];
                try
                {
                    for (int i = 0; i < sources.Length; i++)
                    {
                        var source = sources[i];
                        temporary[i] = Object.Instantiate(source.GetComponent<MeshFilter>().sharedMesh);
                        var tint = source.GetComponent<MeshRenderer>().sharedMaterial.color;
                        temporary[i].colors = temporary[i].colors.Select(c => c * tint).ToArray();
                        instances[i] = new CombineInstance { mesh = temporary[i],transform = rotating.transform.worldToLocalMatrix * source.localToWorldMatrix };
                    }
                    merged = new Mesh { name = prefix + "MergedRotatingRootsV4" };
                    // Backing, rim, collars and barrels share one renderer/material.
                    merged.CombineMeshes(instances,true,true); merged.RecalculateBounds();
                    AssetDatabase.CreateAsset(merged,path);
                }
                finally { foreach (var mesh in temporary) if (mesh != null) Object.DestroyImmediate(mesh); }
            }
            rotating.sharedMesh = merged;
            foreach (var part in backing) Object.DestroyImmediate(part.gameObject);
        }
        internal static MeshRenderer Layer(Transform parent, string label, string name, Texture2D texture, Vector2[] edge, Vector2 pivot, float ppu, bool moving, int order, int sortingLayer)
        {
            string path = ArtRoot + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                var pixels = new System.Collections.Generic.List<Vector2>();
                var indices = new System.Collections.Generic.List<int>();
                for (int i = 0; i < edge.Length - 1; i++)
                {
                    int start = pixels.Count;
                    var a = edge[i]; var b = edge[i + 1];
                    pixels.Add(new Vector2(moving ? a.x : 0,a.y)); pixels.Add(new Vector2(moving ? texture.width : a.x,a.y));
                    pixels.Add(new Vector2(moving ? b.x : 0,b.y)); pixels.Add(new Vector2(moving ? texture.width : b.x,b.y));
                    indices.AddRange(new[] { start,start + 2,start + 1,start + 1,start + 2,start + 3 });
                }
                mesh = new Mesh { name = name };
                mesh.vertices = pixels.Select(p => new Vector3(p.x - pivot.x,texture.height - p.y - pivot.y,0) / ppu).ToArray();
                mesh.uv = pixels.Select(p => new Vector2(p.x / texture.width,1 - p.y / texture.height)).ToArray();
                mesh.colors = Enumerable.Repeat(Color.white,pixels.Count).ToArray();
                mesh.triangles = indices.ToArray(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh,path);
            }
            string materialPath = ArtRoot + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture, color = Color.white };
                material.SetColor("_RendererColor",Color.white); material.SetVector("_Flip",new Vector4(1,1,1,1));
                AssetDatabase.CreateAsset(material,materialPath);
            }
            var part = new GameObject(label).AddComponent<MeshRenderer>(); part.transform.SetParent(parent,false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; part.sharedMaterial = material;
            part.sortingOrder = order; part.sortingLayerID = sortingLayer;
            return part;
        }

        public static void Validate()
        {
            if (Application.productName != "MegaTanks-AAValidation")
                throw new InvalidOperationException("Run the combat audit in the save-isolated validation project.");
            Install();
            Directory.CreateDirectory("Checks/TwinMantlet");
            foreach (string name in new[] { "TwinAutocannon","TwinAutocannonHeavy" })
            {
                var gun = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GunArtwork>(PrefabRoot + name + ".prefab"));
                var parent = new GameObject("Rotated tank test");
                try
                {
                    gun.transform.SetParent(parent.transform,false);
                    parent.transform.rotation = Quaternion.Euler(0,0,13);
                    var mantlet = gun.transform.Find("Fixed twin autocannon mantlet");
                    var restPosition = mantlet.position; var restRotation = mantlet.rotation;
                    foreach (float angle in new[] { -80f,-65f,-30f,0f,35f,65f,80f })
                    {
                        var direction = (Vector2)(Quaternion.Euler(0,0,angle) * Vector3.right);
                        gun.Aim(direction);
                        if (Vector2.Angle(gun.FireDirection,direction) > .01f || Quaternion.Angle(mantlet.rotation,restRotation) > .01f
                            || Vector3.Distance(mantlet.position,restPosition) > .001f)
                            throw new Exception(name + " rotated its mantlet or aimed incorrectly.");
                        foreach (int shot in new[] { 0,1 })
                        {
                            gun.SelectBarrel(shot);
                            if (!gun.Muzzle.IsChildOf(gun.transform.Find("Twin barrel elevation pivot")))
                                throw new Exception(name + " muzzle is detached from the aiming barrels.");
                            gun.Fire(true);
                        }
                    }
                    gun.ResetVisual();
                    if (Quaternion.Angle(gun.transform.Find("Twin barrel elevation pivot").localRotation,Quaternion.identity) > .01f)
                        throw new Exception("Barrel aim did not reset.");
                    parent.transform.rotation = Quaternion.identity;
                    mantlet.GetComponent<Renderer>().enabled = false;
                    gun.Aim(Vector2.right);
                    Preview(gun,"Checks/TwinMantlet/" + name + "-joint.png");
                    mantlet.GetComponent<Renderer>().enabled = true;
                    gun.Aim(new Vector2(1,.55f));
                    Preview(gun,"Checks/TwinMantlet/" + name + ".png");
                    gun.Aim(new Vector2(1,-.55f));
                    Preview(gun,"Checks/TwinMantlet/" + name + "-down.png");
                    foreach (float angle in new[] { -80f,-65f,0f,65f,80f })
                    {
                        gun.Aim(Quaternion.Euler(0,0,angle) * Vector3.right);
                        Preview(gun,"Checks/TwinMantlet/" + name + "-root-" + angle + ".png");
                    }
                }
                finally { Object.DestroyImmediate(parent); }
            }
            Debug.Log("TWIN_MANTLET_PASS: both tank variants retain fixed mantlets, aim barrels and both muzzles correctly under rotated parents, and reset aim.");
            MainWeaponAudit.Run();
        }

        internal static void CaptureEquippedTank(TankArtwork artwork, string path)
        {
            var copy = Object.Instantiate(artwork);
            try
            {
                foreach (var behaviour in copy.GetComponentsInChildren<MonoBehaviour>()) behaviour.enabled = false;
                foreach (float angle in new[] { -80f,-65f,-35f,0f,35f,65f,80f })
                {
                    copy.MainGun.Aim(Quaternion.Euler(0,0,angle) * Vector3.right);
                    Preview(copy,path + "-" + angle + ".png");
                }
            }
            finally { Object.DestroyImmediate(copy.gameObject); }
        }

        [MenuItem("MegaTanks/Art/Inspect Equipped Twin Root")]
        public static void InspectEquippedRoot()
        {
            var game = BattleGame.Instance;
            Directory.CreateDirectory("Checks/TwinMantlet");
            var gun = game != null ? game.Artwork.MainGun : null;
            string state = "Playing=" + EditorApplication.isPlaying + "; MainGun=" + (gun != null ? gun.name : "none");
            if (gun != null)
            {
                state += "\n" + string.Join("\n",gun.GetComponentsInChildren<MeshFilter>(true).Select(m => m.name + ": " + (m.sharedMesh != null ? m.sharedMesh.name : "missing") + ", active=" + m.gameObject.activeInHierarchy));
                CaptureEquippedTank(game.Artwork,"Checks/TwinMantlet/LiveTank");
            }
            File.WriteAllText("Checks/TwinMantlet/LiveState.txt",state);
            Debug.Log("TWIN_ROOT_LIVE_STATE: " + state);
        }

        internal static void Preview(Component gun, string path)
        {
            var camera = new GameObject("Mantlet preview").AddComponent<Camera>();
            var target = new RenderTexture(1024,768,24); var previous = RenderTexture.active;
            try
            {
                foreach (Transform part in gun.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 30;
                var renderers = gun.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size.sqrMagnitude > 0).ToArray();
                var bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                camera.orthographic = true; camera.orthographicSize = Mathf.Max(bounds.extents.y,bounds.extents.x * .75f) * 1.15f;
                camera.transform.position = bounds.center + Vector3.back * 10; camera.cullingMask = 1 << 30;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear; camera.targetTexture = target;
                camera.Render(); RenderTexture.active = target;
                var pixels = new Texture2D(1024,768,TextureFormat.RGBA32,false);
                pixels.ReadPixels(new Rect(0,0,1024,768),0,0); pixels.Apply();
                File.WriteAllBytes(path,pixels.EncodeToPNG()); Object.DestroyImmediate(pixels);
            }
            finally { RenderTexture.active = previous; camera.targetTexture = null; target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(camera.gameObject); }
        }
    }
}


