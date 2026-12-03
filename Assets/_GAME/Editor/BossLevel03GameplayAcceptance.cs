using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class BossLevel03GameplayAcceptance
{
    static IEnumerator routine;static double next;static int frame;static string report="";static LevelHUD h;static SplineContainer route;
    static BossLevel03GameplayAcceptance(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Log(string s){report+="\n"+s;File.WriteAllText("Library/BossLevel03GameplayAcceptance-progress.txt",report);Debug.Log("Boss3 Test: "+s);}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Begin()
    {
        StageUtility.GoToMainStage();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();Check(!scene.isDirty,"Save current dirty scene first");
        SessionState.SetString("GolemTest.Return",scene.path);SessionState.SetString("GolemTest.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("GolemTest.Had",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetBool("GolemTest.Background",Application.runInBackground);SessionState.SetBool("GolemTest.Active",true);
        EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level03.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("GolemTest.Active",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){report="";Application.runInBackground=true;next=0;frame=-1;routine=Run();}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=()=>
        {
            routine=null;
            if(SessionState.GetBool("GolemTest.Had",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("GolemTest.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);
            PlayerPrefs.Save();PlayerProgress.Reload();GuiRunRules.Capture();Application.runInBackground=SessionState.GetBool("GolemTest.Background",false);
            SessionState.SetBool("GolemTest.Active",false);File.WriteAllText("Library/BossLevel03GameplayAcceptance-result.txt",report);
            string path=SessionState.GetString("GolemTest.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);
        };
    }
    static void Tick()
    {
        try
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(File.Exists("Library/BossLevel03GameplayAcceptance.request")&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {File.Delete("Library/BossLevel03GameplayAcceptance.request");Begin();return;}
            if(routine==null||!EditorApplication.isPlaying||EditorApplication.isPaused||frame==Time.frameCount||Time.unscaledTimeAsDouble<next)return;
            frame=Time.frameCount;
            if(!routine.MoveNext()){Log("PASS: all gameplay fixtures and full-wave comparisons complete");routine=null;Time.timeScale=1;EditorApplication.isPlaying=false;return;}
            next=Time.unscaledTimeAsDouble+(routine.Current is float delay?delay:0);
        }
        catch(Exception e){Log("FAIL: "+e);routine=null;Debug.LogException(e);if(EditorApplication.isPlaying){Time.timeScale=1;EditorApplication.isPlaying=false;}else File.WriteAllText("Library/BossLevel03GameplayAcceptance-result.txt",report);}
    }
    static void Click(Button b){Check(b!=null&&b.isActiveAndEnabled&&b.interactable,"UI button unavailable");ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);}
    static Button Buy(string id)=>id=="arrow"?h.buy:(Button)new SerializedObject(h).FindProperty(id=="rock"?"buyRock":id=="magic"?"buyTower03":"buyTower04").objectReferenceValue;
    static BuildPoint Point(string id)=>UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None).Single(p=>p.PointId==id);
    static void Build(string point,string tower){h.input.SelectPoint(Point(point));Click(Buy(tower));Click(Buy(tower));}
    static void Upgrade(string point){h.input.SelectPoint(Point(point));Click(h.upgrade);}
    static BossGolemCombat Spawn()
    {
        h.Restart();Check(h.waves.TryCallNextWaveEarly(),"Wave start failed");h.waves.CancelSchedule();
        var spawn=(EnemySpawnService)h.flow.EnemySpawnService;Check(spawn.TrySpawn(h.flow.Session.SessionId,1,"boss",route,out var handle),"Spawn failed "+spawn.LastError);
        Check(h.flow.Session.RegisterEnemySpawned(handle,1)&&spawn.BeginMovement(handle),"Register/movement failed");
        handle.Target.GetComponent<SplineAnimate>().NormalizedTime=.4f;return handle.Target.GetComponent<BossGolemCombat>();
    }
    static void Trigger(BossGolemCombat b){b.GetComponent<EnemyHealth>().TakeDamage(600);Check(b.Phase==BossGolemCombat.RollPhase.Windup,"50% threshold failed");}
    static IEnumerator Run()
    {
        yield return .5f;h=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();Check(h!=null,"HUD missing");PlayerProgress.Data.difficulty=1;
        route=(SplineContainer)new SerializedObject(h.waves).FindProperty("routes").GetArrayElementAtIndex(1).FindPropertyRelative("container").objectReferenceValue;
        var b=Spawn();var speed=b.GetComponent<EnemySlowEffect>();Check(Mathf.Abs(speed.BaseSpeed-.58f)<.001f,"Base speed not initialized from data");
        speed.Apply(.4f,5f);Trigger(b);Vector3 stopped=b.transform.position;
        h.flow.Session.TrySetSpeed(2);h.flow.Session.Pause();float t=b.PhaseTime;yield return .35f;
        Check(b.PhaseTime==t&&b.transform.position==stopped,"Windup moved during pause");h.flow.Session.Resume();Check(Time.timeScale==2,"Resume lost 2x");
        while(b.Phase!=BossGolemCombat.RollPhase.Rolling)yield return null;
        Check(Mathf.Abs(b.GetComponent<SplineAnimate>().MaxSpeed-.58f*1.4f*.6f)<.002f,"Roll overwrote slow");
        Check(b.transform.Find("Golem Visual").localPosition==Vector3.zero,"Visual shifted spline origin");
        ScreenCapture.CaptureScreenshot("Library/BossLevel03-rolling.png");yield return .1f;
        h.flow.Session.Pause();t=b.PhaseTime;stopped=b.transform.position;yield return .3f;
        Check(b.PhaseTime==t&&b.transform.position==stopped,"Roll moved during pause");h.flow.Session.Resume();
        while(b.Phase!=BossGolemCombat.RollPhase.Spent)yield return null;
        Check(Mathf.Abs(b.GetComponent<SplineAnimate>().MaxSpeed-.58f*.6f)<.002f,"Slow not retained after roll");
        b.GetComponent<EnemyHealth>().TakeDamage(1);Check(b.Phase==BossGolemCombat.RollPhase.Spent,"Roll triggered twice");
        yield return 2f;Check(Mathf.Abs(b.GetComponent<SplineAnimate>().MaxSpeed-.58f)<.002f,"Speed not restored after slow expires");
        Log("Fixtures PASS: HP50% once, windup/roll Pause, Resume2x, 40% slow composes with1.4x and expires correctly");
        foreach(bool rolling in new[]{false,true})
        {
            b=Spawn();Trigger(b);if(rolling)while(b.Phase!=BossGolemCombat.RollPhase.Rolling)yield return null;
            int before=h.flow.Economy.CurrentGold;b.GetComponent<Enemy>().RequestHit(99999);b.GetComponent<Enemy>().RequestHit(99999);yield return 3f;
            Check(!b&&h.flow.Economy.CurrentGold==before+40,"Death/cancel/bounty failed "+rolling);
            b=Spawn();Trigger(b);if(rolling)while(b.Phase!=BossGolemCombat.RollPhase.Rolling)yield return null;
            h.Restart();yield return .2f;Check(!b&&Time.timeScale==1,"Restart retained skill/old instance "+rolling);
        }
        Log("Fixtures PASS: death in both skill phases pays40 once and cleans corpse; Restart cancels both phases and restores1x");
        b=Spawn();b.GetComponent<EnemyMovement>().StopMovement();h.flow.Economy.AddGold(1000);Build("P3","barracks");yield return .2f;
        var soldiers=UnityEngine.Object.FindObjectsByType<AlliedSoldier>(FindObjectsSortMode.None).Where(s=>s.IsAlive).ToArray();Check(soldiers.Length==2,"Expected two soldiers");
        foreach(var s in soldiers){s.enabled=false;s.transform.position=b.transform.position+Vector3.left*.1f;Check(b.GetComponent<EnemyMelee>().TryEngage(s),"Engage failed");}
        int initial=soldiers.Sum(s=>s.Health),started=0;b.GetComponent<EnemyMelee>().AttackStarted+=()=>started++;
        while(started==0)yield return null;
        Check(b.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Attack"),"Punch visual not synchronized");
        yield return .2f;Check(soldiers.Sum(s=>s.Health)==initial,"Damage happened before punch impact");
        yield return .4f;Check(soldiers.Sum(s=>s.Health)==initial-30,"Punch damage duplicated/missing");
        yield return 1.8f;Check(soldiers.Sum(s=>s.Health)==initial-60&&started==2,"Melee cadence/damage changed");
        h.input.SelectPoint(Point("P3"));Click(h.sell);b.GetComponent<EnemyMovement>().StartMovement();Trigger(b);while(b.Phase!=BossGolemCombat.RollPhase.Spent)yield return null;
        Check(b.GetComponent<EnemyMovement>().IsMoving,"Selling barracks left boss stuck");
        Log("Fixtures PASS: punch windup0.5s, exactly30 damage every1.8s, no event damage; selling barracks releases engagement without stuck roll");
        b=Spawn();Trigger(b);while(b.Phase!=BossGolemCombat.RollPhase.Rolling)yield return null;b.GetComponent<SplineAnimate>().NormalizedTime=.99999f;yield return .2f;
        Check(h.flow.Session.State==GameState.Defeat&&Time.timeScale==0,"Rolling boss escape did not defeat");h.Restart();
        Log("Fixtures PASS: rolling boss escape still Defeat");
        // Two natural Normal2x runs; runtime-only disabling of roll is the comparison control.
        foreach(bool rolling in new[]{false,true})
        {
            h.Restart();h.flow.Session.TrySetSpeed(2);int step=0,completed=-1,total=0;double start=Time.realtimeSinceStartupAsDouble;float bossBorn=0,bossDied=0,bossCommon=0;int rolls=0;BossGolemCombat boss=null;Enemy bossEnemy=null;
            var tracked=new HashSet<int>();var bound=new HashSet<string>();var hits=new Dictionary<string,int>();
            h.waves.Changed+=Count;
            void Count(){if(h.waves.CompletedWaves>completed){if(completed>=0)total+=h.waves.Spawned;completed=h.waves.CompletedWaves;Log((rolling?"ROLL":"BASE")+" completed="+completed+" gold="+h.flow.Economy.CurrentGold+" lives="+h.flow.Session.Lives);}}
            Count();
            while(h.flow.Session.State!=GameState.Victory&&h.flow.Session.State!=GameState.Defeat)
            {
                Check(Time.realtimeSinceStartupAsDouble-start<500,"Full run timed out");
                int w=h.flow.Session.CurrentWave,g=h.flow.Economy.CurrentGold;
                if(step==0&&g>=100){Build("P4","arrow");step++;}
                else if(step==1&&g>=100){Upgrade("P4");step++;}
                else if(step==2&&w>=2&&g>=100){Build("P2","arrow");step++;}
                else if(step==3&&g>=100){Upgrade("P2");step++;}
                else if(step==4&&w>=3&&g>=90){Build("P3","magic");step++;}
                else if(step==5&&w>=4&&g>=90){Upgrade("P3");step++;}
                else if(step==6&&w>=6&&g>=140){Build("P1","rock");step++;}
                else if(step==7&&w>=8&&g>=140){Upgrade("P1");step++;}
                foreach(var p in UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None))
                    if(p.IsOccupied&&!bound.Contains(p.PointId))
                    {var tower=UnityEngine.Object.FindObjectsByType<Tower>(FindObjectsSortMode.None).FirstOrDefault(x=>x.IsActive&&Vector3.Distance(x.transform.position,p.AnchorPosition)<.01f); if(tower!=null){string key=p.PointId;bound.Add(key);hits[key]=0;tower.ShotFired+=shot=>{if(bossEnemy!=null&&shot.Target.Target==bossEnemy)hits[key]++;};}}
                foreach(var enemy in UnityEngine.Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
                    if(tracked.Add(enemy.GetInstanceID())&&enemy.TryGetComponent<BossGolemCombat>(out var skill))
                    {
                        boss=skill;bossEnemy=enemy;bossBorn=Time.time;
                        if(!rolling){var so=new SerializedObject(skill);so.FindProperty("enableRoll").boolValue=false;so.ApplyModifiedPropertiesWithoutUndo();}
                        skill.RollStarted+=()=>rolls++;enemy.Resolved+=e=>bossDied=Time.time;
                    }
                if(bossEnemy!=null&&bossEnemy.IsAlive&&bossEnemy.Progress>=.5f)bossCommon+=Time.deltaTime;
                if(h.waves.CanCallNextWaveEarly)
                {
                    // Existing warning button uses this exact entry point; use its UI event where possible.
                    var warning=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(x=>x.isActiveAndEnabled&&x.interactable&&x.name.Contains("IncomingWaveWarning"));
                    if(warning)Click(warning);else h.waves.TryCallNextWaveEarly();
                }
                yield return null;
            }
            h.waves.Changed-=Count;
            Check(h.flow.Session.State==GameState.Victory&&h.flow.Session.Lives==20,"Natural run did not reach20-life Victory");
            Check(total==148&&rolls==(rolling?1:0),"Spawn/roll counts wrong: "+total+"/"+rolls);
            Log((rolling?"ROLL":"BASE")+" FULL PASS: Normal2x, waves10, spawn="+total+", lives20, stars3, gold="+h.flow.Economy.CurrentGold+", seconds="+(Time.realtimeSinceStartupAsDouble-start).ToString("F2")+", bossLifetime="+(bossDied-bossBorn).ToString("F2")+", commonTime="+bossCommon.ToString("F2")+", boss-target shots="+string.Join(",",hits.Select(x=>x.Key+":"+x.Value))+", soldierLosses=0 (reference lineup has no barracks)");
        }
        h.Restart();Log("Profile, difficulty and original scene will be restored; no persistent gameplay-data changes");
    }
}
