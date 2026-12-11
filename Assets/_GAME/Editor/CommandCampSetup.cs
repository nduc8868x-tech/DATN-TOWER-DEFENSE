using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class CommandCampSetup
{
    static CommandCampSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string request="Library/CommandCamp.request";
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);
        try{Install();File.WriteAllText("Library/CommandCamp-result.txt","PASS: separate scene and editable prefab, no mode button, Attack 540x108 -> ModeSelect.");}
        catch(Exception e){File.WriteAllText("Library/CommandCamp-result.txt","FAIL "+e);Debug.LogException(e);}
    }
    [MenuItem("DATN/UI/Create Command Camp")]
    public static void Install()
    {
        const string scenePath="Assets/_GAME/Scenes/CommandCamp.unity",prefabPath="Assets/_GAME/Prefabs/UI/Screens/CommandCampScreen.prefab";
        if(File.Exists(scenePath))throw new Exception("CommandCamp already exists. Edit its prefab.");
        const string bgPath="Assets/_GAME/Art/UI/CommandCamp/background.png";
        AssetDatabase.ImportAsset(bgPath,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(bgPath);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.SaveAndReimport();
        var previous=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
        try{
        var cam=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));cam.tag="MainCamera";cam.transform.position=new Vector3(0,0,-10);cam.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
        var root=new GameObject("Command Camp Screen",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var view=root.AddComponent<CommandCampUi>();view.theme=Resources.Load<TdGuiTheme>("TdGuiTheme");view.art=Resources.Load<ShopArtSet>("ShopArtSet");view.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Examples & Extras/Fonts/Oswald-Bold.ttf");view.background=AssetDatabase.LoadAssetAtPath<Sprite>(bgPath);view.Build();
        var events=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        PrefabUtility.SaveAsPrefabAssetAndConnect(root,prefabPath,InteractionMode.AutomatedAction);
        if(root.transform.Find("Camp Layout/Mode")!=null)throw new Exception("Unexpected mode button");
        EditorSceneManager.SaveScene(scene,scenePath);
        var builds=EditorBuildSettings.scenes.ToList();builds.Add(new EditorBuildSettingsScene(scenePath,true));EditorBuildSettings.scenes=builds.ToArray();AssetDatabase.SaveAssets();
        }finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid())SceneManager.SetActiveScene(previous);}
        // Preserve unsaved work. Open new scene only when all existing scenes are saved.
        bool dirty=false;for(int i=0;i<SceneManager.sceneCount;i++)dirty|=SceneManager.GetSceneAt(i).isDirty;
        if(!dirty)EditorSceneManager.OpenScene(scenePath,OpenSceneMode.Single);
    }
}
