using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class CommandCampCornerLayout
{
    static bool batch;
    static CommandCampCornerLayout(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string request="Library/CommandCampCornerLayout.request";
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/_GAME/Scenes/CommandCamp.unity")return;
        File.Delete(request);Apply();
    }
    public static void Run()
    {batch=true;Apply();}
    static void Apply()
    {
        try
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path!="Assets/_GAME/Scenes/CommandCamp.unity")scene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/CommandCamp.unity");
            var view=UnityEngine.Object.FindFirstObjectByType<CommandCampUi>();
            var root=view.transform.Find("Camp Layout");
            Arrange(root,"News",new Vector2(300,76),new Vector2(620,230),34);
            Arrange(root,"Shop",new Vector2(300,120),new Vector2(620,120),44);
            Arrange(root,"Quests",new Vector2(144,72),new Vector2(542,12),26);
            Arrange(root,"Inventory",new Vector2(144,72),new Vector2(698,12),26);
            EditorSceneManager.SaveScene(scene);
            var canvas=view.GetComponent<Canvas>();
            var cam=Camera.main;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=5;
            view.GetComponent<CanvasScaler>().enabled=false;canvas.scaleFactor=1;
            var rt=new RenderTexture(1600,900,24);cam.targetTexture=rt;
            Canvas.ForceUpdateCanvases();cam.Render();RenderTexture.active=rt;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();
            Directory.CreateDirectory("Docs/Validation");File.WriteAllBytes("Docs/Validation/command-camp-corner.png",image.EncodeToPNG());
            RenderTexture.active=null;cam.targetTexture=null;rt.Release();
            File.WriteAllText("Library/CommandCampCornerLayout.txt","PASS: News 300x76, Shop 300x120, secondary 144x72; shared right edge, 12px column and row gaps. Scene saved before capture-only canvas changes.");
            EditorSceneManager.OpenScene("Assets/_GAME/Scenes/CommandCamp.unity");
            if(batch)EditorApplication.Exit(0);
        }
        catch(Exception e){File.WriteAllText("Library/CommandCampCornerLayout.txt","FAIL "+e);Debug.LogException(e);if(batch)EditorApplication.Exit(1);}
    }
    static void Arrange(Transform root,string name,Vector2 size,Vector2 pos,int fontSize)
    {
        var rect=(RectTransform)root.Find(name);
        if(rect==null)throw new Exception("Missing "+name);
        rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
        rect.sizeDelta=size;rect.anchoredPosition=pos;
        foreach(var label in rect.GetComponentsInChildren<Text>(true))
        {
            var textRect=label.rectTransform;
            textRect.localScale=Vector3.one;textRect.anchorMin=textRect.anchorMax=textRect.pivot=Vector2.one*.5f;
            textRect.anchoredPosition=new Vector2(name=="News"?18:0,0);
            textRect.sizeDelta=size-new Vector2(name=="News"?64:24,12);
            label.fontSize=fontSize;label.resizeTextForBestFit=true;label.resizeTextMaxSize=fontSize;label.resizeTextMinSize=fontSize-2;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;label.alignment=TextAnchor.MiddleCenter;
        }
    }
}
