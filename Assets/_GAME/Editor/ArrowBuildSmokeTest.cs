using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class ArrowBuildSmokeTest
{
    static readonly List<string> report=new List<string>();
    static int point,phase;
    static double since;
    static ArrowBuildSmokeTest(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Begin()
    {
        StageUtility.GoToMainStage();var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(original.isDirty&&!EditorSceneManager.SaveScene(original))throw new Exception("Cannot preserve original scene");
        SessionState.SetString("ArrowTest.Return",original.path);SessionState.SetString("ArrowTest.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("ArrowTest.HadProfile",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetBool("ArrowTest.Background",Application.runInBackground);
        report.Clear();
        foreach(string bg in new[]{"BG3","BG4"})
        for(int lv=1;lv<=2;lv++)
        {
            string path="Assets/_GAME/Prefabs/"+bg+"/Tower_"+bg+"_arrow_Lv"+lv+".prefab";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            var data=AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_GAME/Data/Levels/"+bg+"/TowerData_arrow.asset");
            if(!data.PrefabForLevel(lv).GetComponent<Tower>().TryValidateCombatLevel(data,lv,out _,out var error))throw new Exception(bg+" Lv"+lv+": "+error);
            report.Add(bg+" arrow Lv"+lv+" combat validation PASS");
        }
        SessionState.SetString("ArrowTest.Report",string.Join("\n",report));SessionState.SetInt("ArrowTest.Scene",3);SessionState.SetBool("ArrowTest.Running",true);Open();
    }
    static void Open(){EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level0"+SessionState.GetInt("ArrowTest.Scene",3)+".unity");EditorApplication.isPlaying=true;}
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("ArrowTest.Running",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){point=1;phase=1;since=EditorApplication.timeSinceStartup;Application.runInBackground=true;}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=AfterStop;
    }
    static void Record(string line){SessionState.SetString("ArrowTest.Report",SessionState.GetString("ArrowTest.Report","")+"\n"+line);}
    static void RestoreProfile()
    {
        if(SessionState.GetBool("ArrowTest.HadProfile",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("ArrowTest.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);
        PlayerPrefs.Save();PlayerProgress.Reload();Application.runInBackground=SessionState.GetBool("ArrowTest.Background",false);
    }
    static void AfterStop()
    {
        if(SessionState.GetInt("ArrowTest.Scene",3)==3&&!SessionState.GetBool("ArrowTest.Failed",false)){SessionState.SetInt("ArrowTest.Scene",4);Open();return;}
        RestoreProfile();SessionState.SetBool("ArrowTest.Running",false);
        var path=SessionState.GetString("ArrowTest.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);
        File.WriteAllText("Library/ArrowBuildSmokeTest-result.txt",SessionState.GetString("ArrowTest.Report",""));
    }
    static void Click(UnityEngine.UI.Button button)
    {
        if(button==null||!button.isActiveAndEnabled||!button.interactable)throw new Exception("Button is disabled or missing");
        ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
    }
    static void Tick()
    {
        try
        {
            if(File.Exists("Library/ArrowBuildSmokeTest.request")&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating)
            {File.Delete("Library/ArrowBuildSmokeTest.request");SessionState.SetBool("ArrowTest.Failed",false);Begin();return;}
            if(phase==0||!EditorApplication.isPlaying||EditorApplication.isPaused||EditorApplication.timeSinceStartup-since<.25)return;
            var h=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();
            var p=UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None).Single(x=>x.PointId=="P"+point);
            if(phase==1)
            {
                h.Restart();h.input.SelectPoint(p);Click(h.buy);Click(h.buy);
                if(!p.IsOccupied||p.CurrentTowerId!="arrow"||p.CurrentLevel!=1)throw new Exception("UI build failed at "+p.PointId);
                Record("Level0"+SessionState.GetInt("ArrowTest.Scene",3)+" "+p.PointId+" UI buy arrow Lv1 PASS (initial gold only)");phase=2;
            }
            else
            {
                h.flow.Economy.AddGold(100);h.input.SelectPoint(p);Click(h.upgrade);
                if(p.CurrentLevel!=2)throw new Exception("UI upgrade failed at "+p.PointId);
                Record("Level0"+SessionState.GetInt("ArrowTest.Scene",3)+" "+p.PointId+" UI upgrade Lv2 PASS (100 fixture gold)");
                if(++point>4){h.Restart();phase=0;RestoreProfile();EditorApplication.isPlaying=false;}else phase=1;
            }
            since=EditorApplication.timeSinceStartup;
        }
        catch(Exception e)
        {
            Record("FAIL "+e);SessionState.SetBool("ArrowTest.Failed",true);phase=0;
            if(EditorApplication.isPlaying){RestoreProfile();EditorApplication.isPlaying=false;}
            else{File.WriteAllText("Library/ArrowBuildSmokeTest-result.txt",SessionState.GetString("ArrowTest.Report",""));if(SessionState.GetBool("ArrowTest.Running",false))AfterStop();}
            Debug.LogException(e);
        }
    }
}
