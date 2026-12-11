using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MegaTanks.Editor
{
    public static class TeslaCannonArtSetup
    {
        const string Mantlet = "Fixed Tesla mantlet";
        const string Elevation = "Tesla elevation pivot";
        const string CollarBase = "Rounded green Tesla collar base";
        static readonly string[] Names = { "TeslaCannon", "TeslaCannonHeavy" };

        [MenuItem("MegaTanks/Art/Split Tesla Cannon Mantlet")]
        public static void Install()
        {
            foreach (var name in Names)
            {
                string path = "Assets/MegaTanks/Prefabs/Weapons/" + name + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (SeparateMantlet(root, name == Names[1]))
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
        }

        internal static bool SeparateMantlet(GameObject root, bool heavy)
        {
            var gun = root.GetComponent<GunArtwork>();
            var data = new SerializedObject(gun);
            var coil = (Transform)data.FindProperty("recoilPart").objectReferenceValue;
            var original = coil.GetComponent<SpriteRenderer>();
            var sprite = original.sprite;
            var texture = sprite.texture;
            var pivot = sprite.pivot;
            var joint = new Vector2(heavy ? 287 : 263, pivot.y);
            float ppu = sprite.pixelsPerUnit;
            string name = Names[heavy ? 1 : 0];
            if (root.transform.Find(Mantlet) != null)
            {
                if (coil.Find(CollarBase) != null) return false;
                FitCollarBase(coil, name, ppu, original.sortingOrder, original.sortingLayerID);
                return true;
            }

            var elevation = new GameObject(Elevation).transform;
            elevation.SetParent(root.transform, false);
            elevation.localPosition = (joint - pivot) / ppu;
            var muzzle = gun.Muzzle;
            Vector3 muzzlePosition = muzzle.position;
            coil.SetParent(elevation, false);
            coil.localPosition = Vector3.zero;
            muzzle.position = muzzlePosition;

            // Upper-left pixel coordinates along the paint-to-metal seam.
            float h = texture.height;
            Vector2[] seam = heavy
                ? new[] { new Vector2(503,0), new Vector2(502,338), new Vector2(458,349),
                    new Vector2(424,388), new Vector2(350,391), new Vector2(331,403), new Vector2(323,458),
                    new Vector2(323,552), new Vector2(331,613), new Vector2(349,632), new Vector2(421,635),
                    new Vector2(462,675), new Vector2(505,679), new Vector2(505,h) }
                : new[] { new Vector2(450,0), new Vector2(450,366), new Vector2(418,378),
                    new Vector2(391,411), new Vector2(326,412), new Vector2(312,447), new Vector2(302,496),
                    new Vector2(299,540), new Vector2(304,588), new Vector2(312,631), new Vector2(326,662),
                    new Vector2(391,665), new Vector2(422,695), new Vector2(450,706), new Vector2(450,h) };

            int order = original.sortingOrder, layer = original.sortingLayerID;
            TwinAutocannonArtSetup.Layer(root.transform, Mantlet, name + "MantletPlate", texture, seam, pivot, ppu, false, order + 1, layer);
            TwinAutocannonArtSetup.Layer(coil, "Rotating Tesla coil", name + "CoilAssembly", texture, seam, joint, ppu, true, order, layer);
            FitCollarBase(coil, name, ppu, order, layer);
            original.enabled = false;
            gun.ConfigureAimingPart(elevation);
            return true;
        }

        static void FitCollarBase(Transform coil, string name, float ppu, int order, int layer)
        {
            string path = MainWeaponSetup.ArtRoot + name + "GreenCollarBase.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                // A broad oval overlaps the collar and presents a continuous surface when it
                // swings out from behind the stationary plate.
                const int segments = 48;
                var center = new Vector3(25, 0);
                var vertices = new Vector3[segments * 2 + 1];
                var uv = new Vector2[vertices.Length];
                var colors = new Color[vertices.Length];
                var indices = new int[segments * 9];
                var olive = new Color(.35f, .37f, .19f);
                var shade = new Color(.23f, .25f, .12f);
                var highlight = new Color(.47f, .48f, .26f);
                vertices[0] = center / ppu;
                colors[0] = olive;
                for (int i = 0; i < segments; i++)
                {
                    float theta = i * Mathf.PI * 2 / segments;
                    float x = Mathf.Cos(theta), y = Mathf.Sin(theta);
                    int inner = 1 + i, outer = inner + segments;
                    int next = 1 + (i + 1) % segments, nextOuter = next + segments;
                    vertices[inner] = (center + new Vector3(100 * x, 177 * y)) / ppu;
                    vertices[outer] = (center + new Vector3(108 * x, 185 * y)) / ppu;
                    colors[inner] = Color.Lerp(shade, highlight, (1 + y) * .5f);
                    colors[outer] = new Color(.13f, .14f, .065f);
                    int triangle = i * 9;
                    indices[triangle] = 0;
                    indices[triangle + 1] = inner;
                    indices[triangle + 2] = next;
                    indices[triangle + 3] = inner;
                    indices[triangle + 4] = outer;
                    indices[triangle + 5] = nextOuter;
                    indices[triangle + 6] = inner;
                    indices[triangle + 7] = nextOuter;
                    indices[triangle + 8] = next;
                }
                mesh = new Mesh { name = name + "GreenCollarBase", vertices = vertices, uv = uv, colors = colors, triangles = indices };
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }
            const string label = "TeslaCollarBase";
            string materialPath = MainWeaponSetup.ArtRoot + label + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default")) { name = label, color = Color.white };
                material.SetColor("_RendererColor", Color.white);
                material.SetVector("_Flip", Vector4.one);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            var existing = coil.Find("Recessed Tesla bearing");
            var backing = existing != null ? existing.GetComponent<MeshRenderer>() : new GameObject(CollarBase).AddComponent<MeshRenderer>();
            backing.name = CollarBase;
            backing.transform.SetParent(coil, false);
            var filter = backing.GetComponent<MeshFilter>() ?? backing.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            backing.sharedMaterial = material;
            backing.sortingLayerID = layer;
            backing.sortingOrder = order - 1;
        }

        public static void Validate()
        {
            if (Application.productName != "MegaTanks-AAValidation")
                throw new InvalidOperationException("Run in the save-isolated validation project.");
            Install();
            const string output = "Checks/TeslaMantlet/";
            Directory.CreateDirectory(output);
            foreach (var name in Names)
            {
                var gun = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GunArtwork>(
                    "Assets/MegaTanks/Prefabs/Weapons/" + name + ".prefab"));
                try
                {
                    var mount = gun.transform.Find(Mantlet);
                    var pivot = gun.transform.Find(Elevation);
                    if (pivot.GetComponentInChildren<MeshRenderer>() == null || pivot.Find("Cannon assembly/" + CollarBase) == null)
                        throw new InvalidOperationException(name + " collar base is detached from the coil.");
                    var rest = mount.rotation;
                    var restPosition = mount.position;
                    if (!gun.Muzzle.IsChildOf(pivot)) throw new InvalidOperationException(name + " muzzle is detached from the coil.");
                    var socket = pivot.InverseTransformPoint(gun.Muzzle.position);
                    foreach (float angle in new[] { -75f, -35f, 0f, 35f, 75f })
                    {
                        Vector2 direction = Quaternion.Euler(0, 0, angle) * Vector3.right;
                        gun.Aim(direction);
                        if (Vector2.Angle(gun.FireDirection, direction) > .01f || Quaternion.Angle(mount.rotation, rest) > .01f
                            || (mount.position - restPosition).sqrMagnitude > .000001f
                            || (gun.Muzzle.position - pivot.TransformPoint(socket)).sqrMagnitude > .000001f)
                            throw new InvalidOperationException(name + " mantlet, aim or muzzle moved incorrectly.");
                        TwinAutocannonArtSetup.Preview(gun, output + name + "-" + angle + ".png");
                    }
                    gun.ResetVisual();
                    if (Quaternion.Angle(pivot.localRotation, Quaternion.identity) > .01f)
                        throw new InvalidOperationException(name + " did not reset elevation.");
                }
                finally { Object.DestroyImmediate(gun.gameObject); }
            }
            Debug.Log("TESLA_MANTLET_PASS: fixed mantlet and moving coil/muzzle on both tank variants.");
            MainWeaponAudit.Run();
        }
    }
}
