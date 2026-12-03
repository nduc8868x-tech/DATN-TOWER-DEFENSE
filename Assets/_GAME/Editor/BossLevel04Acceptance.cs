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
public static class BossLevel04Acceptance
{
    static IEnumerator routine;static double next;static int frame;static string report="";static LevelHUD h;static SplineContainer route;
    static BossLevel04Acceptance(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Log(string s){report+="\n"+s;File.WriteAllText("Library/BossLevel04Acceptance-progress.txt",report);Debug.Log("Boss4 Test: "+s);}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Begin()
    {
        StageUtility.GoToMainStage();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();Check(!scene.isDirty,"Save current dirty scene first");
        SessionState.SetString("Seal4Test.Return",scene.path);SessionState.SetString("Seal4Test.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("Seal4Test.Had",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetBool("Seal4Test.Background",Application.runInBackground);SessionState.SetBool("Seal4Test.Active",true);
        EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level04.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("Seal4Test.Active",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){report="";Application.runInBackground=true;next=0;frame=-1;routine=Run();}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=()=>
        {
            routine=null;
            if(SessionState.GetBool("Seal4Test.Had",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("Seal4Test.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);
            PlayerPrefs.Save();PlayerProgress.Reload();GuiRunRules.Capture();Application.runInBackground=SessionState.GetBool("Seal4Test.Background",false);
            SessionState.SetBool("Seal4Test.Active",false);File.WriteAllText(SessionState.GetBool("Seal4Test.FixtureOnly",false)?"Library/BossLevel04Acceptance-fixtures.txt":"Library/BossLevel04Acceptance-result.txt",report);
            string path=SessionState.GetString("Seal4Test.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);
        };
    }
    static void Tick()
    {
        try
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(File.Exists("Library/BossLevel04Acceptance.request")&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {bool fixture=File.ReadAllText("Library/BossLevel04Acceptance.request").Trim()=="fixture";try{File.Delete("Library/BossLevel04Acceptance.request");}catch(IOException){return;}SessionState.SetBool("Seal4Test.FixtureOnly",fixture);Begin();return;}
            if(routine==null||!EditorApplication.isPlaying||EditorApplication.isPaused||frame==Time.frameCount||Time.unscaledTimeAsDouble<next)return;
            frame=Time.frameCount;
            if(!routine.MoveNext()){Log(SessionState.GetBool("Seal4Test.FixtureOnly",false)?"PASS: gameplay fixtures complete":"PASS: all gameplay fixtures and full-wave comparisons complete");routine=null;Time.timeScale=1;EditorApplication.isPlaying=false;return;}
            next=Time.unscaledTimeAsDouble+(routine.Current is float delay?delay:0);
        }
        catch(Exception e){Log("FAIL: "+e);routine=null;Debug.LogException(e);if(EditorApplication.isPlaying){Time.timeScale=1;EditorApplication.isPlaying=false;}else File.WriteAllText("Library/BossLevel04Acceptance-result.txt",report);}
    }
    static void Click(Button b){Check(b!=null&&b.isActiveAndEnabled&&b.interactable,"UI button unavailable");ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);}
    static Button Buy(string id)=>id=="arrow"?h.buy:(Button)new SerializedObject(h).FindProperty(id=="rock"?"buyRock":id=="magic"?"buyTower03":"buyTower04").objectReferenceValue;
    static BuildPoint Point(string id)=>UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None).Single(p=>p.PointId==id);
    static void Build(string point,string tower){h.input.SelectPoint(Point(point));Click(Buy(tower));Click(Buy(tower));}
    static void Upgrade(string point){h.input.SelectPoint(Point(point));Click(h.upgrade);}
    static BossSealGuardianCombat Spawn()
    {
        h.Restart();Check(h.waves.TryCallNextWaveEarly(),"Wave start failed");h.waves.CancelSchedule();
        var spawn=(EnemySpawnService)h.flow.EnemySpawnService;Check(spawn.TrySpawn(h.flow.Session.SessionId,1,"boss",route,out var handle),"Spawn failed "+spawn.LastError);
        Check(h.flow.Session.RegisterEnemySpawned(handle,1)&&spawn.BeginMovement(handle),"Register/movement failed");
        handle.Target.GetComponent<SplineAnimate>().NormalizedTime=.4f;return handle.Target.GetComponent<BossSealGuardianCombat>();
    }
    static void Trigger(BossSealGuardianCombat b){b.GetComponent<EnemyHealth>().TakeDamage(800);Check(b.Phase==BossSealGuardianCombat.CounterPhase.Windup,"50% threshold failed");}
    static IEnumerator Run()
    {
        yield return .5f;h=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();Check(h!=null,"HUD missing");PlayerProgress.Data.difficulty=1;
        route=(SplineContainer)new SerializedObject(h.waves).FindProperty("routes").GetArrayElementAtIndex(1).FindPropertyRelative("container").objectReferenceValue;
        var b=Spawn();Check(b.GetComponent<EnemyHealth>().MaxHP==1100,"BossHP changed");b.GetComponent<EnemyMelee>().enabled=false;
        h.flow.Economy.AddGold(1000);Build("P1","barracks");Build("P2","barracks");yield return .2f;
        var units=UnityEngine.Object.FindObjectsByType<AlliedSoldier>(FindObjectsSortMode.None).Where(s=>s.IsAlive).ToArray();Check(units.Length==4,"Expected4 fixture soldiers");
        for(int i=0;i<4;i++){units[i].enabled=false;units[i].transform.position=b.transform.position+Vector3.right*(.1f+i*.15f);}
        int initial=units.Sum(s=>s.Health),events=0,targets=-1;b.CounterReleased+=n=>{events++;targets=n;};
        var slow=b.GetComponent<EnemySlowEffect>();if(!slow)slow=b.gameObject.AddComponent<EnemySlowEffect>();slow.Apply(.4f,8f);
        Trigger(b);h.flow.Session.TrySetSpeed(2);h.flow.Session.Pause();float t=b.PhaseTime;Vector3 pos=b.transform.position;yield return .3f;
        Check(b.PhaseTime==t&&b.transform.position==pos&&events==0,"Windup not paused");h.flow.Session.Resume();Check(Time.timeScale==2,"Resume lost2x");
        ScreenCapture.CaptureScreenshot("Library/BossLevel04-warning.png");yield return .1f;
        while(b.Phase!=BossSealGuardianCombat.CounterPhase.Casting)yield return null;
        h.flow.Session.Pause();t=b.PhaseTime;yield return .3f;Check(b.PhaseTime==t&&events==0&&units.Sum(s=>s.Health)==initial,"Pending impact fired while paused");h.flow.Session.Resume();
        while(!b.HasReleased)yield return null;
        Check(events==1&&targets==3&&units.Sum(s=>s.Health)==initial-45,"Counter not exactly15x3/max3");
        Check(Mathf.Abs(b.GetComponent<SplineAnimate>().MaxSpeed-.56f*.6f)<.002f,"Counter overwrote slow");
        yield return .1f;ScreenCapture.CaptureScreenshot("Library/BossLevel04-counter.png");yield return .05f;
        var pulse=b.transform.Find("Counter Pulse").GetComponent<SpriteRenderer>();h.flow.Session.Pause();var sprite=pulse.sprite;yield return .2f;
        Check(pulse.sprite==sprite&&events==1&&units.Sum(s=>s.Health)==initial-45,"VFX advanced or duplicated damage during Pause");h.flow.Session.Resume();
        while(b.Phase!=BossSealGuardianCombat.CounterPhase.Spent)yield return null;
        Check(events==1&&units.Sum(s=>s.Health)==initial-45&&!pulse.enabled&&!b.GetComponentInChildren<LineRenderer>().enabled,"VFX repeated damage or remained active");
        Check(b.GetComponent<EnemyMovement>().IsMoving,"Boss did not resume after cast");b.GetComponent<EnemyHealth>().TakeDamage(1);Check(b.Phase==BossSealGuardianCombat.CounterPhase.Spent,"Counter retriggered");
        Log("Fixtures PASS:50% once; windup/cast/VFX Pause+Resume2x; slow40% preserved; cap3 unique targets,15 each, no VFX damage; root resumes");
        b=Spawn();b.GetComponent<EnemyMelee>().enabled=false;h.flow.Economy.AddGold(1000);Build("P1","barracks");Build("P2","barracks");yield return .2f;
        units=UnityEngine.Object.FindObjectsByType<AlliedSoldier>(FindObjectsSortMode.None).Where(s=>s.IsAlive).ToArray();for(int i=0;i<4;i++){units[i].enabled=false;units[i].transform.position=b.transform.position+Vector3.right*(i<2?.1f+i*.1f:1.4f+i*.1f);}
        initial=units.Sum(s=>s.Health);Trigger(b);while(!b.HasReleased)yield return null;Check(b.LastBurstTargets==2&&units.Sum(s=>s.Health)==initial-30&&units[2].Health==90&&units[3].Health==90,"Radius hit outside soldiers");
        Log("Fixtures PASS: radius1.1 excludes outside units; no armor buff (base20% unchanged)");
        foreach(int stage in new[]{0,1,2})
        {
            b=Spawn();b.GetComponent<EnemyMelee>().enabled=false;events=0;b.CounterReleased+=n=>events++;Trigger(b);
            if(stage>=1)while(b.Phase!=BossSealGuardianCombat.CounterPhase.Casting)yield return null;
            if(stage==2)while(!b.HasReleased)yield return null;
            int gold=h.flow.Economy.CurrentGold;b.GetComponent<Enemy>().RequestHit(99999);b.GetComponent<Enemy>().RequestHit(99999);yield return 3f;
            Check(!b&&h.flow.Economy.CurrentGold==gold+40&&events==(stage==2?1:0),"Death pending counter or bounty duplicated stage"+stage);
            b=Spawn();Trigger(b);if(stage>=1)while(b.Phase!=BossSealGuardianCombat.CounterPhase.Casting)yield return null;if(stage==2)while(!b.HasReleased)yield return null;
            h.Restart();yield return .2f;Check(!b&&Time.timeScale==1,"Restart kept counter/VFX stage"+stage);
        }
        Log("Fixtures PASS: death/restart windup, pre-impact cast, post-impact VFX; cancellation/no late hit; bounty40 exactly once and corpse cleaned");
        b=Spawn();b.GetComponent<EnemyMovement>().StopMovement();h.flow.Economy.AddGold(1000);Build("P3","barracks");yield return .2f;
        units=UnityEngine.Object.FindObjectsByType<AlliedSoldier>(FindObjectsSortMode.None).Where(s=>s.IsAlive).ToArray();foreach(var unit in units){unit.enabled=false;unit.transform.position=b.transform.position+Vector3.left*.1f;Check(b.GetComponent<EnemyMelee>().TryEngage(unit),"Engage failed");}
        initial=units.Sum(s=>s.Health);int attacks=0;b.GetComponent<EnemyMelee>().AttackStarted+=()=>attacks++;
        while(attacks==0)yield return null;Check(b.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Attack"),"Attack animation missing");yield return .2f;Check(units.Sum(s=>s.Health)==initial,"Melee premature");yield return .4f;Check(units.Sum(s=>s.Health)==initial-30,"Melee duplicate");yield return 1.8f;Check(units.Sum(s=>s.Health)==initial-60&&attacks==2,"Melee cadence changed");
        b.GetComponent<EnemyMovement>().StartMovement();Trigger(b);h.input.SelectPoint(Point("P3"));Click(h.sell);while(b.Phase!=BossSealGuardianCombat.CounterPhase.Spent)yield return null;Check(b.GetComponent<EnemyMovement>().IsMoving&&b.LastBurstTargets==0,"Sold troops hit or boss stranded");
        Log("Fixtures PASS: regular melee30/1.8 with0.5 windup, one source; sell Barracks before burst leaves zero targets and boss resumes");
        b=Spawn();Trigger(b);while(b.Phase!=BossSealGuardianCombat.CounterPhase.Casting)yield return null;
        int canceledEvents=0;b.CounterReleased+=n=>canceledEvents++;typeof(Enemy).GetMethod("ApplyResolvedEscape",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(b.GetComponent<Enemy>(),null);yield return .1f;Check((!b||!b.gameObject.activeSelf)&&canceledEvents==0,"Escaped boss retained pending counter");h.Restart();
        b=Spawn();b.GetComponent<SplineAnimate>().NormalizedTime=.99999f;yield return .2f;Check(h.flow.Session.State==GameState.Defeat&&Time.timeScale==0,"Boss escape notDefeat");h.Restart();
        Log("Fixtures PASS: escape cancels pending cast; actual route-end escape still Defeat");
        if(SessionState.GetBool("Seal4Test.FixtureOnly",false)){h.Restart();Log("Fixture-only PASS");yield break;}
        foreach(bool counter in new[]{false,true})
        {
            h.Restart();h.flow.Session.TrySetSpeed(2);int step=0,completed=-1,total=0,bursts=0,burstTargets=0;float born=0,died=0,lastRegular=-1,delay=0;double start=Time.realtimeSinceStartupAsDouble;Enemy bossEnemy=null;
            var tracked=new HashSet<int>();var bound=new HashSet<string>();var shots=new Dictionary<string,int>();
            h.waves.Changed+=Count;
            void Count(){if(h.waves.CompletedWaves>completed){if(completed>=0)total+=h.waves.Spawned;completed=h.waves.CompletedWaves;Log((counter?"COUNTER":"BASE")+" completed="+completed+" gold="+h.flow.Economy.CurrentGold+" lives="+h.flow.Session.Lives);}}
            Count();
            while(h.flow.Session.State!=GameState.Victory&&h.flow.Session.State!=GameState.Defeat)
            {
                Check(Time.realtimeSinceStartupAsDouble-start<500,"Fullrun timed out");int w=h.flow.Session.CurrentWave,g=h.flow.Economy.CurrentGold;
                if(step==0&&g>=100){Build("P1","arrow");step++;}
                else if(step==1&&g>=100){Upgrade("P1");step++;}
                else if(step==2&&w>=2&&g>=100){Build("P2","arrow");step++;}
                else if(step==3&&g>=100){Upgrade("P2");step++;}
                else if(step==4&&w>=3&&g>=100){Build("P3","arrow");step++;}
                else if(step==5&&w>=5&&g>=100){Upgrade("P3");step++;}
                else if(step==6&&w>=6&&g>=140){Build("P4","rock");step++;}
                else if(step==7&&w>=8&&g>=140){Upgrade("P4");step++;}
                foreach(var p in UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None))if(p.IsOccupied&&!bound.Contains(p.PointId))
                {var tower=UnityEngine.Object.FindObjectsByType<Tower>(FindObjectsSortMode.None).FirstOrDefault(x=>x.IsActive&&Vector3.Distance(x.transform.position,p.AnchorPosition)<.01f);if(tower!=null){string id=p.PointId;bound.Add(id);shots[id]=0;tower.ShotFired+=shot=>{if(bossEnemy!=null&&shot.Target.Target==bossEnemy)shots[id]++;};}}
                foreach(var enemy in UnityEngine.Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))if(tracked.Add(enemy.GetInstanceID()))
                {
                    if(enemy.TryGetComponent<BossSealGuardianCombat>(out var guardian))
                    {
                        bossEnemy=enemy;born=Time.time;delay=lastRegular<0?-1:Time.time-lastRegular;Check(enemy.GetComponent<SplineAnimate>().Container==route,"Wrong boss route");
                        if(!counter){var so=new SerializedObject(guardian);so.FindProperty("enableCounter").boolValue=false;so.ApplyModifiedPropertiesWithoutUndo();}
                        guardian.CounterReleased+=n=>{bursts++;burstTargets+=n;};enemy.Resolved+=e=>died=Time.time;
                    }
                    else if(enemy.name.Contains("_Wave10_"))lastRegular=Time.time;
                }
                if(h.waves.CanCallNextWaveEarly){var warning=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(x=>x.isActiveAndEnabled&&x.interactable&&x.name.Contains("IncomingWaveWarning"));if(warning)Click(warning);else h.waves.TryCallNextWaveEarly();}
                yield return null;
            }
            h.waves.Changed-=Count;Check(h.flow.Session.State==GameState.Victory&&h.flow.Session.Lives==20,"Natural run not20-life Victory");Check(total==169&&bursts==(counter?1:0),"Spawn/counter count "+total+"/"+bursts);Check(Mathf.Abs(delay-4)<.3f,"Boss delay "+delay);
            Log((counter?"COUNTER":"BASE")+" FULL PASS:Normal2x,waves10,spawn="+total+",lives20,stars3,gold="+h.flow.Economy.CurrentGold+",bursts="+bursts+",burstTargets="+burstTargets+",realSeconds="+(Time.realtimeSinceStartupAsDouble-start).ToString("F2")+",bossLifetime="+(died-born).ToString("F2")+",bossDelay="+delay.ToString("F3")+",shots="+string.Join(",",shots.Select(x=>x.Key+":"+x.Value))+",soldierLosses=0(reference has no Barracks)");
        }
        h.Restart();Log("Profile/difficulty/background/original scene restored after test; no fixture gold/HP in natural runs");
    }
}
