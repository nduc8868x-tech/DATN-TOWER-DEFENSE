using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class RouteRebalanceChecks
{
    static IEnumerator routine;static int frame;static double next;static string report;
    static RouteRebalanceChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static void Log(string value){report+=value+"\n";File.WriteAllText("Library/RouteRebalanceChecks-progress.txt",report);}
    static void Tick()
    {
        try {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(File.Exists("Library/RouteRebalanceChecks.request")&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                File.Delete("Library/RouteRebalanceChecks.request");Check(!SceneManager.GetActiveScene().isDirty,"Save authored scene before test");
                SessionState.SetString("RRC.Scene",SceneManager.GetActiveScene().path);SessionState.SetBool("RRC.Had",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetString("RRC.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("RRC.Background",Application.runInBackground);SessionState.SetBool("RRC.Active",true);
                EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level05.unity");EditorApplication.isPlaying=true;return;
            }
            if(routine==null||!EditorApplication.isPlaying||EditorApplication.isPaused||frame==Time.frameCount||Time.realtimeSinceStartupAsDouble<next)return;
            frame=Time.frameCount;
            if(!routine.MoveNext()){Log("COMPLETE: profile and scene restored after Play Mode.");routine=null;EditorApplication.isPlaying=false;return;}
            next=Time.realtimeSinceStartupAsDouble+(routine.Current is float seconds?seconds:0);
        } catch(Exception e){Log("FAIL: "+e);routine=null;EditorApplication.isPlaying=false;}
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("RRC.Active",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){Application.runInBackground=true;report="";next=0;frame=-1;routine=Run();}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=()=>{
            routine=null;
            if(SessionState.GetBool("RRC.Had",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("RRC.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);
            PlayerPrefs.Save();PlayerProgress.Reload();GuiRunRules.Capture();Application.runInBackground=SessionState.GetBool("RRC.Background",false);
            SessionState.SetBool("RRC.Active",false);File.WriteAllText("Library/RouteRebalanceChecks-result.txt",report);EditorSceneManager.OpenScene(SessionState.GetString("RRC.Scene",""));
        };
    }
    static void Click(Button b){Check(b&&b.isActiveAndEnabled&&b.interactable,"Native UI button unavailable");ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);}
    static void Early(){var w=UnityEngine.Object.FindObjectsByType<WaveEntryWarning>(FindObjectsSortMode.None).FirstOrDefault(w=>w.IsVisible&&w.GetComponent<Button>().interactable);Check(w,"Warning missing");Click(w.GetComponent<Button>());}
    static IEnumerator Run()
    {
        for(int level=5;level<=9;level++)
        {
            if(SceneManager.GetActiveScene().name!=$"Level{level:00}"){SceneManager.LoadScene($"Level{level:00}");yield return .4f;}else yield return .4f;
            PlayerProgress.Data.difficulty=1;var h=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();h.Restart();yield return .1f;
            var so=new SerializedObject(h.waves);var waves=so.FindProperty("waves");var original=waves.GetArrayElementAtIndex(0).objectReferenceValue;
            var feedback=h.GetComponent<LevelFeedback>();
            for(int wave=1;wave<=10;wave++)
            {
                var data=AssetDatabase.LoadAssetAtPath<WaveData>($"Assets/_GAME/Data/Levels/BG{level}/Wave_BG{level}_{wave:00}.asset");
                so.Update();so.FindProperty("waves").GetArrayElementAtIndex(0).objectReferenceValue=data;so.ApplyModifiedPropertiesWithoutUndo();h.Restart();yield return .05f;
                int expected=(level==5||level==8)?1:data.groups.Select(g=>g.routeId).Distinct().Count();
                Check(feedback.VisibleWarningCount==expected,$"Lv{level} W{wave} expected {expected} warnings, got {feedback.VisibleWarningCount}");
                foreach(var marker in UnityEngine.Object.FindObjectsByType<WaveEntryWarning>(FindObjectsSortMode.None).Where(m=>m.IsVisible))
                {
                    var canvas=marker.GetComponentInParent<Canvas>().rootCanvas;
                    var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                    var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(camera,marker.transform.position)};
                    var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                    Check(hits.Count>0&&hits[0].gameObject.transform.IsChildOf(marker.transform),$"Lv{level} W{wave} warning center is blocked by UI");
                    float entryDistance=h.waves.IncomingRoutes.Min(route=>{
                        Vector2 entry;RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)marker.transform.parent,Camera.main.WorldToScreenPoint((Vector3)route.EvaluatePosition(0)),camera,out entry);
                        return Vector2.Distance(entry,marker.transform.localPosition);
                    });
                    Check(entryDistance<310,$"Lv{level} W{wave} warning no longer matches an authored entrance");
                }
                foreach(var point in UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None))
                {
                    var hits=new System.Collections.Generic.List<RaycastResult>();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=Camera.main.WorldToScreenPoint(point.AnchorPosition)},hits);
                    Check(hits.Count==0,$"Lv{level} W{wave} warning/UI covers BuildPoint {point.PointId}");
                }
                var names=UnityEngine.Object.FindObjectsByType<WaveEntryWarning>(FindObjectsSortMode.None).Where(w=>w.IsVisible).SelectMany(w=>w.GetComponentsInChildren<Text>(true)).Select(t=>t.text).ToArray();
                if(level==5&&wave>=3)Check(names.Any(t=>t=="A + B + C"),"Grouped C label missing");
                if(wave==10){ScreenCapture.CaptureScreenshot($"Library/RouteRebalance-Warnings-Level{level:00}.png");yield return .1f;}
            }
            so.Update();so.FindProperty("waves").GetArrayElementAtIndex(0).objectReferenceValue=original;so.ApplyModifiedPropertiesWithoutUndo();h.Restart();yield return .05f;
            var routes=UnityEngine.Object.FindObjectsByType<SplineContainer>(FindObjectsSortMode.None).OrderBy(r=>r.name).ToArray();
            foreach(var route in routes)
            {
                h.Restart();yield return .05f;Early();h.waves.CancelSchedule();
                var spawn=(EnemySpawnService)h.flow.EnemySpawnService;
                Check(spawn.TrySpawn(h.flow.Session.SessionId,1,"normal",route,out var handle),"Spawn rejected on "+route.name);
                Check(h.flow.Session.RegisterEnemySpawned(handle,1)&&spawn.BeginMovement(handle),"Route register/move rejected");
                var movement=handle.Target.GetComponent<SplineAnimate>();float before=movement.NormalizedTime;yield return .2f;Check(movement.NormalizedTime>before,"Enemy did not move on "+route.name);
                Click(h.speed);Check(Time.timeScale==2,"Speed 2x");Click(h.pause);before=movement.NormalizedTime;yield return .15f;Check(Time.timeScale==0&&Mathf.Abs(movement.NormalizedTime-before)<.00001f&&!h.speed.interactable,"Pause did not freeze movement");Click((Button)new SerializedObject(h.GetComponentInChildren<PauseOverlayView>(true)).FindProperty("resumeButton").objectReferenceValue);Check(Time.timeScale==2,"Resume lost 2x");
                h.Restart();yield return .05f;Check(Time.timeScale==1&&h.flow.Economy.CurrentGold==120&&h.flow.Session.Lives==20&&!handle.Target,"Restart cleanup failed");
            }
            h.Restart();h.waves.CancelSchedule();
            var barracksButton=(Button)new SerializedObject(h).FindProperty("buyTower04").objectReferenceValue;
            foreach(var point in UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None))
            {
                h.flow.Economy.AddGold(500);h.input.SelectPoint(point);Click(barracksButton);Click(barracksButton);yield return .03f;
                var squad=UnityEngine.Object.FindObjectsByType<BarracksCombat>(FindObjectsSortMode.None).Single(s=>Vector3.Distance(s.transform.position,point.AnchorPosition)<.01f);Check(squad,"Barracks component missing");
                float distance=routes.SelectMany(r=>Enumerable.Range(0,1001).Select(i=>(Vector3)r.EvaluatePosition(i/1000f))).Min(v=>Vector2.Distance(v,squad.RallyPosition));
                Check(distance<.2f,"Rally does not touch an authored road at "+point.PointId);
                h.input.SelectPoint(point);Click(h.upgrade);yield return null;Check(point.CurrentLevel==2,"Barracks upgrade failed");Click(h.sell);yield return null;Check(!point.IsOccupied,"Barracks sell cleanup failed");
            }
            h.Restart();yield return .05f;
            ScreenCapture.CaptureScreenshot($"Library/RouteRebalance-Level{level:00}.png");yield return .1f;
            Log($"PASS Level{level:00}: 10 upcoming-wave warning combinations/click handler references; all {routes.Length} authored routes spawn/move; 2x/Pause/Resume/Restart cleanup; barracks build/Lv2/sell and rally on new road at every point (extra gold used only in fixture).");
        }
    }
}
