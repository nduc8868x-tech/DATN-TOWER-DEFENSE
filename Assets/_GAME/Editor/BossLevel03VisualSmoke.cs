using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Splines;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class BossLevel03VisualSmoke
{
    static int phase;static double since;static Enemy boss;static Sprite sprite;static Vector3 position;static float progress,delta1;static int gold;static SplineContainer route;
    static BossLevel03VisualSmoke(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Log(string s){SessionState.SetString("Boss3.Report",SessionState.GetString("Boss3.Report","")+"\n"+s);}
    static void Require(bool b,string message){if(!b)throw new Exception(message);}
    static void Next(int n){phase=n;since=Time.unscaledTimeAsDouble;}
    static void Begin()
    {
        StageUtility.GoToMainStage();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.isDirty)throw new Exception("Save the current dirty scene before this test");
        SessionState.SetString("Boss3.Return",scene.path);SessionState.SetBool("Boss3.Background",Application.runInBackground);
        SessionState.SetString("Boss3.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("Boss3.HadProfile",PlayerPrefs.HasKey(PlayerProgress.SaveKey));
        SessionState.SetBool("Boss3.Testing",true);SessionState.SetString("Boss3.Report","");
        EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level03.unity");
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange s)
    {
        if(!SessionState.GetBool("Boss3.Testing",false))return;
        if(s==PlayModeStateChange.EnteredPlayMode){Application.runInBackground=true;Next(1);}
        if(s==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=()=>
        {
            if(SessionState.GetBool("Boss3.HadProfile",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("Boss3.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);
            PlayerPrefs.Save();PlayerProgress.Reload();Application.runInBackground=SessionState.GetBool("Boss3.Background",false);
            SessionState.SetBool("Boss3.Testing",false);File.WriteAllText("Library/BossLevel03VisualSmoke-result.txt",SessionState.GetString("Boss3.Report",""));
            string path=SessionState.GetString("Boss3.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);
        };
    }
    static void Finish(){phase=0;Time.timeScale=1;EditorApplication.isPlaying=false;}
    static Enemy Spawn(LevelHUD h)
    {
        var spawn=(EnemySpawnService)h.flow.EnemySpawnService;
        Require(spawn.TrySpawn(h.flow.Session.SessionId,1,"boss",route,out var handle),"Spawn failed: "+spawn.LastError);
        Require(h.flow.Session.RegisterEnemySpawned(handle,1),"Session registration failed");Require(spawn.BeginMovement(handle),"Movement failed");
        return handle.Target;
    }
    static void Tick()
    {
        try
        {
            if(File.Exists("Library/BossLevel03VisualSmoke.request")&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating)
            {
                if(!File.Exists("Library/BossLevel03VisualSetup-result.txt")||!File.ReadAllText("Library/BossLevel03VisualSetup-result.txt").StartsWith("PASS"))return;
                File.Delete("Library/BossLevel03VisualSmoke.request");Begin();return;
            }
            if(phase==0||!EditorApplication.isPlaying||EditorApplication.isPaused)return;
            double elapsed=Time.unscaledTimeAsDouble-since;
            if(elapsed<(phase==7?3.8:.7))return;
            var h=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();Require(h!=null,"HUD missing");
            var session=h.flow.Session;
            if(phase==1)
            {
                h.Restart();Require(h.waves.TryCallNextWaveEarly(),"Cannot start wave");h.waves.CancelSchedule();
                var routes=new SerializedObject(h.waves).FindProperty("routes");route=(SplineContainer)routes.GetArrayElementAtIndex(1).FindPropertyRelative("container").objectReferenceValue;
                Require(route!=null,"Route B missing");boss=Spawn(h);
                Require(boss.GetComponent<EnemyHealth>().MaxHP==Mathf.RoundToInt(950*GuiRunRules.EnemyHealthMultiplier),"HP changed");
                var animator=boss.GetComponent<Animator>();var driver=boss.GetComponent<EnemyAnimationDriver>();var renderer=boss.transform.Find("Golem Visual")?.GetComponent<SpriteRenderer>()??boss.GetComponent<SpriteRenderer>();
                var skill=boss.GetComponent<BossGolemCombat>();if(skill)skill.enabled=false;bool driverEnabled=driver.enabled;
                driver.enabled=false;position=boss.transform.position;
                foreach(string state in new[]{"Idle","Walk","Run","Attack","Hurt","Jump","Specialty","Roll"})
                {
                    animator.Play(state,0,.25f);animator.Update(0);
                    Require(AssetDatabase.GetAssetPath(renderer.sprite).StartsWith(BossLevel03VisualSetup.Art),"Wrong runtime sprite "+state);
                    Require(boss.transform.position==position,"Animation moved spline root "+state);
                }
                driver.enabled=driverEnabled;if(skill)skill.enabled=true;animator.Play("Walk",0,0);animator.Update(0);
                boss.GetComponent<SplineAnimate>().NormalizedTime=.4f;progress=boss.Progress;sprite=renderer.sprite;
                Log("PASS: real BG3 catalog spawn on route B; HP/damage data retained; 8 visual states use golem sprites and do not move root");Next(2);
            }
            else if(phase==2)
            {
                Require(boss.Progress>progress,"Boss did not move");Require((boss.transform.Find("Golem Visual")?.GetComponent<SpriteRenderer>()??boss.GetComponent<SpriteRenderer>()).sprite!=sprite,"Walk not animated");

                session.Pause();progress=boss.Progress;sprite=(boss.transform.Find("Golem Visual")?.GetComponent<SpriteRenderer>()??boss.GetComponent<SpriteRenderer>()).sprite;position=boss.transform.position;Next(3);
            }
            else if(phase==3)
            {
                Require(Time.timeScale==0&&boss.Progress==progress&&boss.transform.position==position&&(boss.transform.Find("Golem Visual")?.GetComponent<SpriteRenderer>()??boss.GetComponent<SpriteRenderer>()).sprite==sprite,"Pause did not freeze boss");
                Require(session.Resume(),"Resume failed");session.TrySetSpeed(1);progress=boss.Progress;Next(4);
            }
            else if(phase==4)
            {
                ScreenCapture.CaptureScreenshot("Library/BossLevel03-play.png");
                delta1=(boss.Progress-progress)/(float)elapsed;Require(delta1>0,"1x movement stalled");session.TrySetSpeed(2);progress=boss.Progress;Next(5);
            }
            else if(phase==5)
            {
                float ratio=(boss.Progress-progress)/(float)elapsed/delta1;Require(ratio>1.4f&&ratio<2.6f,"2x progression ratio "+ratio);
                Log("PASS: Pause/Resume freezes both sprite and route, 2x/1x progress ratio="+ratio.ToString("F2"));
                session.TrySetSpeed(1);boss.GetComponent<EnemyMovement>().StopMovement();gold=h.flow.Economy.CurrentGold;
                int before=boss.GetComponent<EnemyHealth>().CurrentHP;SessionState.SetInt("Boss3.BeforeHP",before);boss.RequestHit(100);Next(6);
            }
            else if(phase==6)
            {
                Require(boss.GetComponent<EnemyHealth>().CurrentHP==SessionState.GetInt("Boss3.BeforeHP",0)-80,"Armor damage changed");
                boss.RequestHit(99999);boss.RequestHit(99999);Next(7);
            }
            else if(phase==7)
            {
                Require(boss==null,"Corpse not cleaned");Require(h.flow.Economy.CurrentGold==gold+40,"Bounty not exactly once");
                Log("PASS: 100 raw -> 80 HP after armor, double lethal request gives bounty40 once, Die corpse cleaned");
                h.Restart();h.waves.TryCallNextWaveEarly();h.waves.CancelSchedule();boss=Spawn(h);boss.GetComponent<SplineAnimate>().NormalizedTime=.99999f;Next(8);
            }
            else if(phase==8)
            {
                Require(session.State==GameState.Defeat&&Time.timeScale==0,"Boss escape did not defeat");
                h.Restart();Require(Time.timeScale==1&&session.Lives==20,"Restart failed");
                Require(!boss||!boss.gameObject.activeSelf,"Restart kept old boss");
                Log("PASS: escape defeats, restart restores 1x/20 lives and removes old boss; fixture only, no full wave run");Log("PASS");Finish();
            }
        }
        catch(Exception e)
        {
            Log("FAIL: "+e);Debug.LogException(e);phase=0;
            if(EditorApplication.isPlaying)Finish();else {File.WriteAllText("Library/BossLevel03VisualSmoke-result.txt",SessionState.GetString("Boss3.Report",""));}
        }
    }
}
