using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class AllUiPrefabSetup
{
    const string Folder="Assets/_GAME/Prefabs/UI";
    static TdGuiTheme theme;
    static readonly List<string> report=new List<string>();
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Requested;}
    static void Requested()
    {
        if(!File.Exists("Library/AllUiPrefabSetup.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Requested;return;}
        try{File.Delete("Library/AllUiPrefabSetup.request");}catch(IOException){EditorApplication.delayCall+=Requested;return;}
        try{Install();}catch(Exception e){report.Add("FAIL "+e);File.WriteAllLines("Library/AllUiPrefabSetup-result.txt",report);Debug.LogException(e);}
    }
    static void EnsureFolder(string path)
    {if(AssetDatabase.IsValidFolder(path))return;var parent=Path.GetDirectoryName(path).Replace('\\','/');EnsureFolder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));}
    static GameObject Save(string path,Func<GameObject> build)
    {
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
        var root=build();try{return PrefabUtility.SaveAsPrefabAsset(root,path);}finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    static GameObject Root(string name){var root=new GameObject(name,typeof(RectTransform));root.SetActive(false);var r=(RectTransform)root.transform;r.anchorMin=r.anchorMax=Vector2.one*.5f;r.sizeDelta=new Vector2(1920,1080);return root;}
    static Sprite Art(string key)=>theme.Get(key);
    static GameObject Overlay(TdGuiScreen.Kind kind)
    {
        var root=Root(kind+" Overlay");var screen=root.AddComponent<TdGuiScreen>();screen.theme=theme;screen.page=kind;screen.overlay=true;screen.Build();screen.CaptureAuthoredLayout();root.SetActive(true);return root;
    }
    static GameObject Result(bool won)
    {
        var root=Root(won?"Victory GUI":"Defeat GUI");var view=root.AddComponent<ResultOverlayView>();string group=won?"win":"failed";
        var shade=TdGuiScreen.Picture(root.transform,"Shade",Art("win/dark"),new Vector2(4000,3000),Vector2.zero);shade.raycastTarget=true;
        TdGuiScreen.Picture(root.transform,"Result Board",Art(group+"/table"),new Vector2(510,640),Vector2.zero);
        TdGuiScreen.Picture(root.transform,"Result Header",Art(group+"/header_"+(won?"win":"failed")),new Vector2(335,115),new Vector2(0,285));
        TdGuiScreen.Picture(root.transform,"Inner Window",Art(won?"win/window":"failed/wondow"),new Vector2(365,430),new Vector2(0,-5));
        view.starsImage=TdGuiScreen.Picture(root.transform,"Stars",Art("win/star_1"),new Vector2(285,160),new Vector2(0,100));
        view.starRatings=Enumerable.Range(1,4).Select(i=>Art("win/star_"+i)).ToArray();
        view.message=TdGuiScreen.Label(root.transform,"Message",won?"LEVEL COMPLETE\n{lives} LIVES REMAIN\n{ending}":"BASE LOST\nTry another tower placement\nor change difficulty.",new Vector2(365,200),new Vector2(0,-70),30);
        view.levelSelect=TdGuiScreen.Button(root.transform,"Level Select",Art(won?"win/button_menu":"failed/button_left"),new Vector2(105,105),new Vector2(-110,-265));
        view.continueButton=TdGuiScreen.Button(root.transform,won?"Next":"Retry",Art(won?"win/button_right":"failed/button_restart"),new Vector2(105,105),new Vector2(110,-265));
        if(won)view.finalMessage=TdGuiScreen.Label(root.transform,"More Levels","CAMPAIGN COMPLETE",new Vector2(400,40),new Vector2(0,-355),23);
        root.SetActive(true);return root;
    }
    static GameObject Links()
    {
        var root=Root("Gameplay GUI Links");var view=root.AddComponent<GameplayLinksView>();
        view.settings=TdGuiScreen.Button(root.transform,"Settings",Art("menu/button_settings"),new Vector2(70,70),new Vector2(-840,-470));
        view.help=TdGuiScreen.Button(root.transform,"Help",Art("levels/btton_empty"),new Vector2(70,70),new Vector2(-745,-470),"?");root.SetActive(true);return root;
    }
    static GameObject Loading()
    {
        var root=Root("Loading Canvas");var canvas=root.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;
        var scaler=root.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);root.AddComponent<GraphicRaycaster>();
        var shade=TdGuiScreen.Picture(root.transform,"Loading Shade",Art("load_bar/dark"),new Vector2(1920,1080),Vector2.zero);shade.color=new Color(0,0,0,.9f);shade.raycastTarget=true;
        TdGuiScreen.Picture(root.transform,"Loading Frame",Art("load_bar/load_bar_bg"),new Vector2(900,52),new Vector2(0,-20));
        var fill=TdGuiScreen.Picture(root.transform,"Loading Progress",Art("load_bar/load_bar_1"),new Vector2(880,36),new Vector2(0,-20));fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillAmount=0;
        TdGuiScreen.Label(root.transform,"Loading Label","LOADING...",new Vector2(800,60),new Vector2(0,50),34);root.AddComponent<LoadingOverlayView>().progress=fill;root.SetActive(true);return root;
    }
    static T Attach<T>(GameObject prefab,Transform parent,string name,bool active) where T:Component
    {
        var existing=parent.GetComponentsInChildren<T>(true).FirstOrDefault(x=>x.transform.parent==parent&&(x.name==name||PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(x.gameObject)==AssetDatabase.GetAssetPath(prefab)));
        if(existing!=null)return existing;
        var root=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent.gameObject.scene);root.name=name;root.transform.SetParent(parent,false);root.SetActive(active);return root.GetComponent<T>();
    }
    sealed class Reference{public Component owner;public string property;public UnityEngine.Object value;}
    static void Connect(GameObject root,string path)
    {
        if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root)==path)return;
        if(AssetDatabase.LoadAssetAtPath<GameObject>(path)!=null)throw new Exception("Existing prefab was not overwritten: "+path);
        var refs=new List<Reference>();
        foreach(var c in root.GetComponentsInChildren<Component>(true))
        {
            if(c==null)throw new Exception("Missing script in "+root.name);
            var p=new SerializedObject(c).GetIterator();while(p.Next(true))
                if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceValue!=null&&!new[]{"m_Script","m_GameObject","m_CorrespondingSourceObject","m_PrefabInstance","m_PrefabAsset"}.Contains(p.propertyPath))refs.Add(new Reference{owner=c,property=p.propertyPath,value=p.objectReferenceValue});
        }
        PrefabUtility.SaveAsPrefabAssetAndConnect(root,path,InteractionMode.AutomatedAction);
        int restored=0;
        foreach(var entry in refs)
        {
            if(entry.owner==null||entry.value==null)throw new Exception("Reference object lost while connecting "+path);
            var so=new SerializedObject(entry.owner);var p=so.FindProperty(entry.property);if(p==null)throw new Exception("Reference field lost "+entry.property);
            if(p.objectReferenceValue!=entry.value){p.objectReferenceValue=entry.value;so.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(entry.owner);restored++;}
        }
        report.Add("CONNECTED | "+path+"; object refs preserved="+refs.Count+"; explicit overrides restored="+restored);
    }
    [MenuItem("DATN/UI/Install All Editable UI Prefabs")]
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode first");StageUtility.GoToMainStage();report.Clear();theme=Resources.Load<TdGuiTheme>("TdGuiTheme");if(theme==null)throw new Exception("Missing theme");
        EnsureFolder(Folder+"/Screens");EnsureFolder(Folder+"/Overlays");
        var settings=Save(Folder+"/Overlays/SettingsOverlay.prefab",()=>Overlay(TdGuiScreen.Kind.Settings));
        var help=Save(Folder+"/Overlays/HelpOverlay.prefab",()=>Overlay(TdGuiScreen.Kind.Help));
        var victory=Save(Folder+"/Overlays/VictoryOverlay.prefab",()=>Result(true));var defeat=Save(Folder+"/Overlays/DefeatOverlay.prefab",()=>Result(false));
        var links=Save(Folder+"/GameplayLinks.prefab",Links);var loading=Save(Folder+"/LoadingOverlay.prefab",Loading);
        const string libraryPath="Assets/_GAME/Resources/UiPrefabLibrary.asset";
        var library=AssetDatabase.LoadAssetAtPath<UiPrefabLibrary>(libraryPath);if(library==null){library=ScriptableObject.CreateInstance<UiPrefabLibrary>();AssetDatabase.CreateAsset(library,libraryPath);}
        library.settingsOverlay=settings.GetComponent<TdGuiScreen>();library.helpOverlay=help.GetComponent<TdGuiScreen>();library.victoryOverlay=victory.GetComponent<ResultOverlayView>();library.defeatOverlay=defeat.GetComponent<ResultOverlayView>();library.gameplayLinks=links.GetComponent<GameplayLinksView>();library.loadingOverlay=loading.GetComponent<LoadingOverlayView>();EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
        var original=SceneManager.GetActiveScene();
        foreach(string name in new[]{"MainMenu","Levels","Registration","Settings","Help","Difficulty","Level01","Level02","Level03","Level04"})
        {
            string path="Assets/_GAME/Scenes/"+name+".unity";var scene=SceneManager.GetSceneByPath(path);bool opened=!scene.IsValid()||!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                var canvas=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Canvas>(true)).Single(x=>x.transform.parent==null);
                foreach(var screen in canvas.GetComponentsInChildren<TdGuiScreen>(true)){screen.Build();screen.CaptureAuthoredLayout();EditorUtility.SetDirty(screen);}
                var coordinator=canvas.GetComponent<GameGuiCoordinator>();
                if(coordinator!=null)
                {
                    Attach<TdGuiScreen>(settings,canvas.transform,"Settings Overlay",false);Attach<TdGuiScreen>(help,canvas.transform,"Help Overlay",false);
                    var vv=Attach<ResultOverlayView>(victory,canvas.transform,"Victory GUI",false);var dd=Attach<ResultOverlayView>(defeat,canvas.transform,"Defeat GUI",false);var ll=Attach<GameplayLinksView>(links,canvas.transform,"Gameplay GUI Links",true);
                    var so=new SerializedObject(coordinator);so.FindProperty("victoryOverlay").objectReferenceValue=vv;so.FindProperty("defeatOverlay").objectReferenceValue=dd;so.FindProperty("gameplayLinks").objectReferenceValue=ll;so.ApplyModifiedPropertiesWithoutUndo();
                }
                string file=name.StartsWith("Level0")?"HUD_"+name:name+"Screen";
                Connect(canvas.gameObject,Folder+"/Screens/"+file+".prefab");
                EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save "+path);report.Add("SCENE PASS | "+name);
            }
            finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
        }
        if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
        AssetDatabase.SaveAssets();LevelReferenceAudit.Audit();report.Add("PASS: 10 production scene canvases connected; overlays/loading authored; gameplay reference audit completed");
        File.WriteAllLines("Library/AllUiPrefabSetup-result.txt",report);Selection.activeObject=AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(Folder+"/Screens");
    }
}
