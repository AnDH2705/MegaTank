using System.IO;
using UnityEditor;
using UnityEngine;

namespace MegaTanks.Editor
{
    public static class TrackFitAudit
    {
        public static void Run()
        {
            var tank = Object.Instantiate(AssetDatabase.LoadAssetAtPath<TankArtwork>(TankArtImporter.PrefabPath));
            tank.Tracks.ResetVisual();
            var cameraObject = new GameObject("Track fit camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = .8f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.4f, .36f, .32f);
            camera.transform.position = new Vector3(0, 0, -10);
            var target = new RenderTexture(1200, 400, 24);
            camera.targetTexture = target;
            Directory.CreateDirectory("Checks/TrackFit");
            try
            {
                for (int i = 0; i < 16; i++)
                {
                    var animation = tank.Tracks.Animation;
                    animation.AnimationState.GetCurrent(0).TrackTime = tank.Tracks.Data.sourceDuration * i / 16;
                    animation.Update(0); animation.LateUpdate();
                    camera.Render();
                    RenderTexture.active = target;
                    var image = new Texture2D(1200, 400, TextureFormat.RGB24, false);
                    try
                    {
                        image.ReadPixels(new Rect(0, 0, 1200, 400), 0, 0); image.Apply();
                        File.WriteAllBytes($"Checks/TrackFit/Phase{i}.png", image.EncodeToPNG());
                        // Across the ends of the wheel housing, the rim must form a solid
                        // silhouette with the backing, never exposing the road between them.
                        var pixels = image.GetPixels32();
                        var background = pixels[0];
                        for (int y = 175; y <= 225; y += 5)
                        {
                            int left = 0, right = image.width - 1;
                            while (left < right && pixels[y * image.width + left].Equals(background)) left++;
                            while (right > left && pixels[y * image.width + right].Equals(background)) right--;
                            if (right - left < 900) throw new System.Exception("Track render is missing.");
                            for (int x = left + 5; x < right - 5; x++)
                                if (pixels[y * image.width + x].Equals(background))
                                    throw new System.Exception($"Gap between track and wheel housing at phase {i}, pixel {x},{y}.");
                        }
                    }
                    finally { Object.DestroyImmediate(image); }
                }
                Debug.Log("TRACK_FIT_OK: wheel housing and rolling rim stay joined at all 16 sampled animation phases.");
            }
            finally
            {
                RenderTexture.active = null; camera.targetTexture = null;
                Object.DestroyImmediate(target); Object.DestroyImmediate(cameraObject); Object.DestroyImmediate(tank.gameObject);
            }
        }
    }
}
