using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MegaTanks.Editor
{
    [InitializeOnLoad]
    public static class GameViewFramingDiagnostic
    {
        static GameViewFramingDiagnostic()
        {
            EditorApplication.delayCall+=FitGameViews;
            EditorApplication.playModeStateChanged+=state=>{
                if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=FitGameViews;
            };
        }
        [MenuItem("MegaTanks/Fit Game View")]
        public static void FitGameViews()
        {
            Capture();
            foreach(var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                if(window.GetType().Name=="GameView")Fit(window);
        }
        static void Fit(EditorWindow window)
        {
            var serialized=new SerializedObject(window);
            var size=serialized.FindProperty("m_TargetSize");
            var area=serialized.FindProperty("m_ZoomArea.m_DrawArea");
            var scale=serialized.FindProperty("m_ZoomArea.m_Scale");
            var translation=serialized.FindProperty("m_ZoomArea.m_Translation");
            if(size==null||area==null||scale==null||translation==null)return;
            Vector2 target=size.vector2Value;Rect viewport=area.rectValue;
            if(target.x<=0||target.y<=0||viewport.width<=0||viewport.height<=0)return;
            float fit=Mathf.Min(viewport.width/target.x,viewport.height/target.y);
            scale.vector2Value=Vector2.one*fit;
            translation.vector2Value=viewport.size*.5f;
            var defaultScale=serialized.FindProperty("m_defaultScale");
            if(defaultScale!=null)defaultScale.floatValue=fit;
            serialized.ApplyModifiedPropertiesWithoutUndo();window.Repaint();
        }
        public static void VerifyFit()
        {
            var type=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            var window=EditorWindow.GetWindow(type);window.position=new Rect(20,20,1000,650);window.Show();
            MegaTanksSetup.SetLandscapeGameView(window);
            var serialized=new SerializedObject(window);
            var area=serialized.FindProperty("m_ZoomArea.m_DrawArea");area.rectValue=new Rect(0,21,1000,629);
            serialized.FindProperty("m_TargetSize").vector2Value=new Vector2(1920,1080);
            serialized.FindProperty("m_ZoomArea.m_Scale").vector2Value=Vector2.one*2;
            serialized.FindProperty("m_ZoomArea.m_Translation").vector2Value=new Vector2(100,100);
            serialized.ApplyModifiedPropertiesWithoutUndo();Fit(window);serialized.Update();
            float fit=Mathf.Min(1000f/1920,629f/1080);
            if(Vector2.Distance(serialized.FindProperty("m_ZoomArea.m_Scale").vector2Value,Vector2.one*fit)>.0001f
                ||Vector2.Distance(serialized.FindProperty("m_ZoomArea.m_Translation").vector2Value,new Vector2(500,314.5f))>.01f)
                throw new System.InvalidOperationException("Game view must fit and center the full render instead of cropping it.");
            Debug.Log("GAME_VIEW_FIT_OK: overscaled and panned 1920x1080 preview reset to centered fit-to-window scale.");
        }
        [MenuItem("MegaTanks/Diagnostics/Capture Game View Framing")]
        public static void Capture()
        {
            var text=new StringBuilder();text.AppendLine("Playing="+EditorApplication.isPlaying+" Screen="+Screen.width+"x"+Screen.height+" Safe="+Screen.safeArea);
            foreach(var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            {
                if(window.GetType().Name!="GameView")continue;
                var serialized=new SerializedObject(window);
                text.AppendLine("GameView="+window.position);
                foreach(string path in new[]{"m_TargetSize","m_defaultScale","m_ZoomArea.m_Scale","m_ZoomArea.m_Translation","m_ZoomArea.m_DrawArea"})
                {
                    var property=serialized.FindProperty(path);
                    if(property==null)continue;
                    text.AppendLine(path+"="+(property.propertyType==SerializedPropertyType.Vector2?property.vector2Value.ToString():property.propertyType==SerializedPropertyType.Rect?property.rectValue.ToString():property.propertyType==SerializedPropertyType.Float?property.floatValue.ToString():property.propertyType.ToString()));
                }
            }
            var game=BattleGame.Instance;
            if(game!=null&&game.TankCamera!=null)
            {
                var camera=game.TankCamera;
                text.AppendLine("Camera="+camera.transform.position+" size="+camera.orthographicSize+" aspect="+camera.aspect+" rect="+camera.rect+" pixels="+camera.pixelRect);
                text.AppendLine("Tank="+game.Artwork.transform.position+" scale="+game.Artwork.transform.lossyScale+" viewport="+camera.WorldToViewportPoint(game.Artwork.transform.position));
                text.AppendLine("Pan="+game.CameraPan.X+" start="+game.CameraPan.StartX+" Upgrade="+game.UpgradeStep);
            }
            Directory.CreateDirectory("Temp");File.WriteAllText("Temp/GameViewFraming.txt",text.ToString());
        }
    }
}
