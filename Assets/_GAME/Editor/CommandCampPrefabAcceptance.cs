using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class CommandCampPrefabAcceptance
{
    const string Key="CampPrefabAcceptance.Phase";
    const string Output="Docs/Validation/CampPrefabDrag/";
    [Serializable] public class Pose
    {
        public string path;public Vector3 position,scale;public Vector2 size,min,max,pivot;public Quaternion rotation;
    }
    [Serializable] public class Poses {public List<Pose> values=new List<Pose>();}
    static GameObject runtimeClone;
    static CommandCampUi runtimeSource;
    static Poses runtimeEdited;
    static int readyFrame;
    static CommandCampPrefabAcceptance(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        try
        {
            const string request="Library/CommandCampPrefabAcceptance.request";
            var phase=SessionState.GetString(Key,"");
            if(phase==""&&File.Exists(request)&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                File.Delete(request);Begin();return;
            }
            if(phase=="play"&&EditorApplication.isPlaying&&Time.frameCount>=5)
            {
                var source=UnityEngine.Object.FindFirstObjectByType<CommandCampUi>();
                Check(source.transform.Find("Camp Layout"),JsonUtility.FromJson<Poses>(SessionState.GetString(Key+".poses","")),"Authored scene after Play");
                runtimeSource=source;runtimeClone=UnityEngine.Object.Instantiate(source.gameObject);
                runtimeClone.name="Temporary Camp Layout Test";
                var layout=runtimeClone.transform.Find("Camp Layout");
                EditProps(layout.Find("Camp Environment"));runtimeEdited=Read(layout);
                runtimeSource.gameObject.SetActive(false);readyFrame=Time.frameCount+5;
                SessionState.SetString(Key,"clone");Append("PASS: all authored scene RectTransforms retained after real Play startup.");return;
            }
            if(phase=="clone"&&EditorApplication.isPlaying&&Time.frameCount>=readyFrame)
            {
                Check(runtimeClone.transform.Find("Camp Layout"),runtimeEdited,"Edited prop clone after Start");
                Append("PASS: changed positions, sizeDelta and scale of all 21 prop instances retained after cloned screen Start.");
                UnityEngine.Object.Destroy(runtimeClone);runtimeSource.gameObject.SetActive(true);
                SessionState.SetString(Key,"restore");EditorApplication.isPlaying=false;return;
            }
            if(phase=="restore"&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                var source=UnityEngine.Object.FindFirstObjectByType<CommandCampUi>();
                Check(source.transform.Find("Camp Layout"),JsonUtility.FromJson<Poses>(SessionState.GetString(Key+".poses","")),"Original scene after Stop");
                Append("PASS: original scene restored after Stop; no scene/prefab assets saved by acceptance test.");
                var previous=SceneManager.GetSceneByPath(SessionState.GetString(Key+".previousScene",""));
                if(previous.IsValid())SceneManager.SetActiveScene(previous);
                if(SessionState.GetBool(Key+".opened",false))EditorSceneManager.CloseScene(source.gameObject.scene,true);
                SessionState.SetString(Key,"");File.WriteAllText("Library/CommandCampPrefabAcceptance-result.txt","PASS — see "+Output+"report.txt");
            }
        }
        catch(Exception e)
        {
            Append("FAIL: "+e);File.WriteAllText("Library/CommandCampPrefabAcceptance-result.txt","FAIL: "+e);
            SessionState.SetString(Key,"");if(runtimeSource!=null)runtimeSource.gameObject.SetActive(true);
            if(runtimeClone!=null)UnityEngine.Object.DestroyImmediate(runtimeClone);
            if(EditorApplication.isPlaying)EditorApplication.isPlaying=false;Debug.LogException(e);
        }
    }
    static void Begin()
    {
        Directory.CreateDirectory(Output);File.WriteAllText(Output+"report.txt","CommandCamp independent prop drag and runtime layout verification\n");
        SessionState.SetString(Key+".previousScene",SceneManager.GetActiveScene().path);
        var camp=SceneManager.GetSceneByPath("Assets/_GAME/Scenes/CommandCamp.unity");
        bool opened=!camp.IsValid()||!camp.isLoaded;SessionState.SetBool(Key+".opened",opened);
        if(opened)camp=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/CommandCamp.unity",OpenSceneMode.Additive);
        SceneManager.SetActiveScene(camp);
        var source=UnityEngine.Object.FindFirstObjectByType<CommandCampUi>();
        var original=Read(source.transform.Find("Camp Layout"));
        SessionState.SetString(Key+".poses",JsonUtility.ToJson(original));
        File.WriteAllText("Library/CommandCampPrefabAcceptance-original.json",JsonUtility.ToJson(original,true));
        TestDrag(source);
        Check(source.transform.Find("Camp Layout"),original,"Source after preview drag tests");
        SessionState.SetString(Key,"play");EditorApplication.isPlaying=true;
    }
    static void TestDrag(CommandCampUi source)
    {
        var scene=EditorSceneManager.NewPreviewScene();GameObject clone=null;RenderTexture target=null;
        try
        {
            clone=UnityEngine.Object.Instantiate(source.gameObject);SceneManager.MoveGameObjectToScene(clone,scene);
            // No behavior runs during preview capture: only the editable environment and UI.
            clone.GetComponent<CommandCampUi>().enabled=false;
            var cameraObject=new GameObject("Acceptance Camera",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraObject,scene);
            var camera=cameraObject.GetComponent<Camera>();camera.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(scene);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            var canvas=clone.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=5;
            clone.GetComponent<CanvasScaler>().enabled=false;canvas.scaleFactor=1;
            target=new RenderTexture(1600,900,24);camera.targetTexture=target;
            var layout=clone.transform.Find("Camp Layout");var env=layout.Find("Camp Environment");
            if(layout.Find("Background").gameObject.activeSelf)throw new Exception("Baked background is active");
            var props=env.Cast<Transform>().Where(t=>t.name!="Terrain").Select(t=>(RectTransform)t).ToArray();
            var baseline=Capture(camera,target,Output+"00-baseline.png");
            for(int i=0;i<props.Length;i++)
            {
                var prop=props[i];var old=prop.anchoredPosition;
                prop.anchoredPosition+=new Vector2(old.x<0?450:-450,old.y>0?-170:170);
                var moved=Capture(camera,target,Output+(i+1).ToString("00")+"-"+prop.name+".png");
                int changed=0;for(int p=0;p<baseline.Length;p++)if(Different(baseline[p],moved[p]))changed++;
                if(changed<50)throw new Exception("Moving "+prop.name+" did not change rendered image");
                prop.anchoredPosition=old;
                Append("PASS drag "+(i+1)+": "+prop.name+"; changed pixels="+changed+"; original transform restored.");
            }
            foreach(var prop in props)prop.anchoredPosition+=new Vector2(4000,4000);
            Capture(camera,target,Output+"99-all-props-moved-away.png");
            Append("PASS: individually moved all "+props.Length+" instances; captured original terrain after moving every prop offscreen.");
        }
        finally
        {
            if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
    static bool Different(Color32 a,Color32 b){return Math.Abs(a.r-b.r)>6||Math.Abs(a.g-b.g)>6||Math.Abs(a.b-b.b)>6;}
    static Color32[] Capture(Camera camera,RenderTexture target,string path)
    {
        Canvas.ForceUpdateCanvases();camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
        var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try{image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());return image.GetPixels32();}
        finally{RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);}
    }
    static void EditProps(Transform env)
    {
        int i=0;foreach(RectTransform rect in env)
        {
            if(rect.name=="Terrain")continue;
            rect.anchoredPosition+=new Vector2(31+i*2,-23-i);rect.sizeDelta=new Vector2(rect.sizeDelta.x*.83f,rect.sizeDelta.y*1.11f);
            rect.localScale=new Vector3(.92f,1.04f,1);i++;
        }
    }
    static Poses Read(Transform root)
    {
        var result=new Poses();foreach(var rect in root.GetComponentsInChildren<RectTransform>(true))
        {
            string path=AnimationUtility.CalculateTransformPath(rect,root);
            result.values.Add(new Pose{path=path,position=rect.anchoredPosition3D,size=rect.sizeDelta,scale=rect.localScale,rotation=rect.localRotation,min=rect.anchorMin,max=rect.anchorMax,pivot=rect.pivot});
        }
        return result;
    }
    static void Check(Transform root,Poses expected,string label)
    {
        var actual=Read(root);if(actual.values.Count!=expected.values.Count)throw new Exception(label+": transform count changed");
        for(int i=0;i<actual.values.Count;i++)
        {
            var a=actual.values[i];var b=expected.values[i];
            if(a.path!=b.path||(a.position-b.position).sqrMagnitude>.0001f||(a.size-b.size).sqrMagnitude>.0001f||(a.scale-b.scale).sqrMagnitude>.0001f||Quaternion.Angle(a.rotation,b.rotation)>.01f||(a.min-b.min).sqrMagnitude>.0001f||(a.max-b.max).sqrMagnitude>.0001f||(a.pivot-b.pivot).sqrMagnitude>.0001f)
                throw new Exception(label+": layout changed at "+b.path);
        }
    }
    static void Append(string message){Directory.CreateDirectory(Output);File.AppendAllText(Output+"report.txt",message+"\n");}
}
