using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class GameTypographyAcceptance
{
    const string Key="GameTypographyAcceptance";
    static IEnumerator run;static string report;static int errors;static double started;static float wait;
    static GameTypographyAcceptance(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;}
    public static void BeginBatch(){File.WriteAllText("Library/GameTypographyAcceptance.request","");SessionState.SetBool(Key+".batch",true);}
    static void Log(string m,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception){errors++;report+="ERROR "+m+"\n";}}
    static void State(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){run=Run();report="";errors=0;wait=0;started=EditorApplication.timeSinceStartup;Application.logMessageReceived+=Log;Application.runInBackground=true;}
        if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Key,false)){if(run!=null)File.WriteAllText("Docs/Validation/typography-runtime.txt","INTERRUPTED\n"+report);SessionState.SetBool(Key,false);Application.logMessageReceived-=Log;Application.runInBackground=SessionState.GetBool(Key+".background",false);run=null;if(SessionState.GetBool(Key+".batch",false))EditorApplication.delayCall+=()=>EditorApplication.Exit(File.ReadAllText("Docs/Validation/typography-runtime.txt").StartsWith("PASS")?0:1);}
    }
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists("Library/GameTypographyAcceptance.request")&&!EditorApplication.isPlayingOrWillChangePlaymode)
        {File.Delete("Library/GameTypographyAcceptance.request");SessionState.SetBool(Key+".background",Application.runInBackground);SessionState.SetBool(Key,true);MenuPrototypeWindow.StartAt("CommandCamp");return;}
        if(run==null||!EditorApplication.isPlaying||Time.unscaledTime<wait)return;
        try{if(errors>0)throw new Exception("Runtime errors: "+errors);if(EditorApplication.timeSinceStartup-started>240)throw new Exception("Timeout");if(run.MoveNext()){if(run.Current is float time)wait=time;return;}Finish("PASS\n"+report);}
        catch(Exception e){Finish("FAIL "+e+"\n"+report);}
    }
    static void Finish(string result){File.WriteAllText("Docs/Validation/typography-runtime.txt",result);run=null;EditorApplication.isPlaying=false;}
    static IEnumerator Run()
    {
        Directory.CreateDirectory("Docs/Validation/Typography");
        foreach(string scene in new[]{"CommandCamp","CommanderProfile","Shop","ModeSelect","Difficulty","CampaignMap","CampaignStageDetails","RankedOverview","RankedLeaderboard","RankedLobby","Settings","News","Help","AboutUs","Levels","MainMenu","Level01","Level02","Level03","Level04","Level05","Level06","Level07","Level08","Level09"})
        {
            if(SceneManager.GetActiveScene().name!=scene){var load=SceneManager.LoadSceneAsync(scene);while(!load.isDone)yield return null;}
            yield return Time.unscaledTime+1.5f;
            Canvas.ForceUpdateCanvases();int count=0;
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())foreach(var text in root.GetComponentsInChildren<Text>(true))
            {
                var style=text.GetComponent<GameTypography>();
                if(style==null)throw new Exception(scene+" missing typography: "+text.name);
                style.Apply();if(text.font!=(style.role==GameTypography.Role.Display?GameTypography.Display:GameTypography.Body))throw new Exception("Wrong font "+text.name);
                count++;
            }
            report+="PASS "+scene+": "+count+" Text components use shared typography\n";
            File.WriteAllText("Docs/Validation/typography-runtime.txt","RUNNING\n"+report);
            Capture(scene);
        }
    }
    static void Capture(string scene)
    {
        var canvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).FirstOrDefault(c=>c.isRootCanvas&&c.isActiveAndEnabled);
        var camera=Camera.main;if(canvas==null||camera==null)return;
        var scaler=canvas.GetComponent<CanvasScaler>();bool enabled=scaler!=null&&scaler.enabled;float scale=canvas.scaleFactor,plane=canvas.planeDistance;var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;var target=camera.targetTexture;var active=RenderTexture.active;int mask=camera.cullingMask;
        var rt=new RenderTexture(1600,900,24);var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=5;if(scaler!=null){scaler.enabled=false;canvas.scaleFactor=1600/scaler.referenceResolution.x;}camera.cullingMask=-1;camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes("Docs/Validation/Typography/"+scene+".png",image.EncodeToPNG());}
        finally{canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;camera.targetTexture=target;camera.cullingMask=mask;RenderTexture.active=active;canvas.scaleFactor=scale;if(scaler!=null)scaler.enabled=enabled;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(image);Canvas.ForceUpdateCanvases();}
    }
}
