using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class PauseOverlaySetup
{
    public const string PrefabPath="Assets/_GAME/Prefabs/UI/PauseOverlay.prefab";
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Requested;}
    static void Requested()
    {
        if(!File.Exists("Library/PauseOverlaySetup.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Requested;return;}
        try{File.Delete("Library/PauseOverlaySetup.request");}catch(IOException){EditorApplication.delayCall+=Requested;return;}
        try{Install();File.WriteAllText("Library/PauseOverlaySetup-result.txt","PASS: authored PauseOverlay prefab installed in Level01-04");}
        catch(Exception e){File.WriteAllText("Library/PauseOverlaySetup-result.txt",e.ToString());Debug.LogException(e);}
    }
    [MenuItem("DATN/UI/Install Editable Pause Overlay")]
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode first");
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if(prefab==null)
        {
            var root=new GameObject("Pause Overlay",typeof(RectTransform));root.SetActive(false);
            try
            {
                var rect=(RectTransform)root.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.sizeDelta=new Vector2(1920,1080);
                var builder=root.AddComponent<TdGuiScreen>();builder.theme=Resources.Load<TdGuiTheme>("TdGuiTheme");builder.page=TdGuiScreen.Kind.Pause;builder.overlay=true;builder.Build();
                UnityEngine.Object.DestroyImmediate(builder);
                var view=root.AddComponent<PauseOverlayView>();var so=new SerializedObject(view);
                string[] fields={"closeButton","resumeButton","settingsButton","restartButton","levelsButton"};string[] names={"Close","Resume","Settings","Restart","Levels"};
                for(int i=0;i<fields.Length;i++)so.FindProperty(fields[i]).objectReferenceValue=root.transform.Find("GUI Page/"+names[i]).GetComponent<Button>();
                so.ApplyModifiedPropertiesWithoutUndo();root.SetActive(true);prefab=PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        var original=SceneManager.GetActiveScene();
        for(int n=1;n<=4;n++)
        {
            string path="Assets/_GAME/Scenes/Level0"+n+".unity";var scene=SceneManager.GetSceneByPath(path);bool opened=!scene.IsValid()||!scene.isLoaded;
            if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                var coordinator=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<GameGuiCoordinator>(true)).Single();
                var so=new SerializedObject(coordinator);var property=so.FindProperty("pauseOverlay");var view=property.objectReferenceValue as PauseOverlayView;
                if(view==null)
                {
                    view=coordinator.GetComponentsInChildren<PauseOverlayView>(true).FirstOrDefault();
                    if(view==null){var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);instance.name="Pause Overlay";instance.transform.SetParent(coordinator.transform,false);view=instance.GetComponent<PauseOverlayView>();}
                    property.objectReferenceValue=view;so.ApplyModifiedPropertiesWithoutUndo();
                }
                view.gameObject.SetActive(false);EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Cannot save "+path);
            }
            finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
        }
        if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
        AssetDatabase.SaveAssets();Selection.activeObject=prefab;EditorGUIUtility.PingObject(prefab);
    }
    [MenuItem("DATN/UI/Open Pause Overlay Prefab")]
    public static void Open(){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);if(prefab!=null)AssetDatabase.OpenAsset(prefab);}
}
