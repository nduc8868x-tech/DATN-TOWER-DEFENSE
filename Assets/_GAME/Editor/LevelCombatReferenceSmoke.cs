using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class LevelCombatReferenceSmoke
{
    static int phase;static double since;static bool sawMagic;
    static readonly List<Enemy> enemies=new List<Enemy>();static Tower magic,barracks;static Enemy target;static int hp;
    static LevelCombatReferenceSmoke(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Log(string s){SessionState.SetString("CombatRef.Report",SessionState.GetString("CombatRef.Report","")+"\n"+s);}
    static void Begin()
    {
        StageUtility.GoToMainStage();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.isDirty&&!EditorSceneManager.SaveScene(scene))throw new Exception("Cannot save original scene");
        SessionState.SetString("CombatRef.Return",scene.path);SessionState.SetString("CombatRef.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("CombatRef.HadProfile",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetBool("CombatRef.Background",Application.runInBackground);
        SessionState.SetString("CombatRef.Report","");SessionState.SetInt("CombatRef.Scene",2);SessionState.SetBool("CombatRef.Running",true);SessionState.SetBool("CombatRef.Failed",false);Open();
    }
    static void Open(){EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level0"+SessionState.GetInt("CombatRef.Scene",2)+".unity");EditorApplication.isPlaying=true;}
    static void Restore()
    {
        if(SessionState.GetBool("CombatRef.HadProfile",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("CombatRef.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);PlayerPrefs.Save();PlayerProgress.Reload();Application.runInBackground=SessionState.GetBool("CombatRef.Background",false);
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("CombatRef.Running",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){phase=1;since=EditorApplication.timeSinceStartup;Application.runInBackground=true;enemies.Clear();sawMagic=false;}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=AfterStop;
    }
    static void AfterStop()
    {
        int n=SessionState.GetInt("CombatRef.Scene",2);
        if(n<4&&!SessionState.GetBool("CombatRef.Failed",false)){SessionState.SetInt("CombatRef.Scene",n+1);Open();return;}
        Restore();SessionState.SetBool("CombatRef.Running",false);var path=SessionState.GetString("CombatRef.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);
        File.WriteAllText("Library/LevelCombatReferenceSmoke-result.txt",SessionState.GetString("CombatRef.Report",""));
    }
    static void Click(UnityEngine.UI.Button b){if(!b||!b.isActiveAndEnabled||!b.interactable)throw new Exception("Button missing/disabled");ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);}
    static UnityEngine.Object Ref(UnityEngine.Object o,string field)=>new SerializedObject(o).FindProperty(field).objectReferenceValue;
    static void Tick()
    {
        try
        {
            if(File.Exists("Library/LevelCombatReferenceSmoke.request")&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating)
            {try{File.Delete("Library/LevelCombatReferenceSmoke.request");}catch(IOException){return;}Begin();return;}
            if(phase==0||!EditorApplication.isPlaying||EditorApplication.isPaused)return;
            if(UnityEngine.Object.FindObjectsByType<MagicProjectile>(FindObjectsSortMode.None).Any(x=>x.isActiveAndEnabled))sawMagic=true;
            if(EditorApplication.timeSinceStartup-since<.6)return;
            var h=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();int n=SessionState.GetInt("CombatRef.Scene",2);
            if(phase==1)
            {
                h.Restart();h.flow.Economy.AddGold(1000);
                var points=UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None);
                h.input.SelectPoint(points.Single(x=>x.PointId=="P1"));Click((UnityEngine.UI.Button)Ref(h,"buyTower03"));Click((UnityEngine.UI.Button)Ref(h,"buyTower03"));
                h.input.SelectPoint(points.Single(x=>x.PointId=="P2"));Click((UnityEngine.UI.Button)Ref(h,"buyTower04"));Click((UnityEngine.UI.Button)Ref(h,"buyTower04"));
                if(!points.Single(x=>x.PointId=="P1").IsOccupied||!points.Single(x=>x.PointId=="P2").IsOccupied)throw new Exception("Build magic/barracks failed Level0"+n);
                magic=UnityEngine.Object.FindObjectsByType<Tower>(FindObjectsSortMode.None).Single(x=>x.IsActive&&x.Data.towerId=="magic");
                barracks=UnityEngine.Object.FindObjectsByType<Tower>(FindObjectsSortMode.None).Single(x=>x.IsActive&&x.Data.towerId=="barracks");
                if(!h.waves.TryCallNextWaveEarly())throw new Exception("Cannot start wave");h.waves.CancelSchedule();
                var spawn=(EnemySpawnService)h.flow.EnemySpawnService;var catalog=(EnemyCatalog)Ref(spawn,"catalog");
                var routes=new SerializedObject(h.waves).FindProperty("routes");
                for(int i=0;i<routes.arraySize;i++)
                {
                    var path=(SplineContainer)routes.GetArrayElementAtIndex(i).FindPropertyRelative("container").objectReferenceValue;
                    if(path==null||path.Splines.Count!=1)throw new Exception("Invalid route");
                    var start=(Vector3)path.EvaluatePosition(0);var end=(Vector3)path.EvaluatePosition(1);
                    Log("Level0"+n+" PATH "+path.name+": knots="+path.Spline.Count+", length="+path.CalculateLength().ToString("F2")+", start="+start+", exit="+end);
                    foreach(string id in new[]{"normal","runner","armored","boss"})
                    {
                        if(!catalog.TryGet(id,out _))throw new Exception("Missing enemy "+id);
                        if(!spawn.TrySpawn(h.flow.Session.SessionId,1,id,path,out var handle))throw new Exception("Spawn failed "+spawn.LastError);
                        if(!h.flow.Session.RegisterEnemySpawned(handle,1))throw new Exception("Register spawn failed");if(!spawn.BeginMovement(handle))throw new Exception("BeginMovement failed");enemies.Add(handle.Target);
                    }
                }
                Log("Level0"+n+" UI build Magic/Barracks Lv1 PASS; 8 role/route spawn combinations PASS");phase=2;
            }
            else if(phase==2)
            {
                if(enemies.Any(x=>x==null||x.GetComponent<EnemyMovement>().Progress<=0))throw new Exception("Enemy did not advance on route");
                var squad=barracks.GetComponent<BarracksCombat>();if(squad.AliveSoldiers!=2)throw new Exception("Lv1 expected 2 soldiers");
                float nearest=float.PositiveInfinity;foreach(var path in UnityEngine.Object.FindObjectsByType<SplineContainer>(FindObjectsSortMode.None))for(int i=0;i<=200;i++)nearest=Mathf.Min(nearest,Vector3.Distance(squad.RallyPosition,(Vector3)path.EvaluatePosition(i/200f)));
                Log("Level0"+n+" movement on both routes PASS; 2 soldiers; rally-to-route distance="+nearest.ToString("F3"));
                target=enemies[0];foreach(var other in enemies.Where(x=>x!=target)){other.GetComponent<EnemyMovement>().StopMovement();other.transform.position=magic.transform.position+Vector3.right*100;}target.GetComponent<EnemyMovement>().StopMovement();target.transform.position=magic.transform.position+Vector3.up*.8f;hp=target.GetComponent<EnemyHealth>().CurrentHP;
                phase=3;
            }
            else if(phase==3)
            {
                if(!sawMagic){if(EditorApplication.timeSinceStartup-since<3)return;throw new Exception("No magic projectile observed");}
                if(target!=null&&target.GetComponent<EnemyHealth>().CurrentHP>=hp){if(EditorApplication.timeSinceStartup-since<3)return;throw new Exception("Target took no damage");}
                Log("Level0"+n+" MagicProjectile observed and target damaged PASS");
                var points=UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None);
                h.input.SelectPoint(points.Single(x=>x.PointId=="P1"));Click(h.upgrade);h.input.SelectPoint(points.Single(x=>x.PointId=="P2"));Click(h.upgrade);
                if(points.Single(x=>x.PointId=="P1").CurrentLevel!=2||points.Single(x=>x.PointId=="P2").CurrentLevel!=2)throw new Exception("UI upgrade failed");phase=4;
            }
            else
            {
                var squad=UnityEngine.Object.FindObjectsByType<BarracksCombat>(FindObjectsSortMode.None).Single(x=>x.gameObject.activeInHierarchy);
                if(squad.AliveSoldiers!=3)throw new Exception("Lv2 expected 3 soldiers");
                Log("Level0"+n+" UI upgrade Magic/Barracks Lv2 PASS; 3 soldiers PASS");
                h.Restart();phase=0;Restore();EditorApplication.isPlaying=false;
            }
            since=EditorApplication.timeSinceStartup;
        }
        catch(Exception e)
        {
            Log("FAIL "+e);SessionState.SetBool("CombatRef.Failed",true);phase=0;
            if(EditorApplication.isPlaying){Restore();EditorApplication.isPlaying=false;}else{if(SessionState.GetBool("CombatRef.Running",false))AfterStop();else File.WriteAllText("Library/LevelCombatReferenceSmoke-result.txt",e.ToString());}Debug.LogException(e);
        }
    }
}
