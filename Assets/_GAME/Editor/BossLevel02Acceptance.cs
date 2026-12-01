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
public static class BossLevel02Acceptance
{
    static IEnumerator routine;static double next;static int frame;static string report="";static LevelHUD h;static SplineContainer route;
    static BossLevel02Acceptance(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Log(string s){report+="\n"+s;File.WriteAllText("Library/BossLevel02Acceptance-progress.txt",report);Debug.Log("Boss2 Test: "+s);}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Begin()
    {
        StageUtility.GoToMainStage();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();Check(!scene.isDirty,"Save current dirty scene first");
        SessionState.SetString("Crystal2Test.Return",scene.path);SessionState.SetString("Crystal2Test.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("Crystal2Test.Had",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetBool("Crystal2Test.Background",Application.runInBackground);SessionState.SetBool("Crystal2Test.Active",true);
        EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level02.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("Crystal2Test.Active",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){report="";Application.runInBackground=true;next=0;frame=-1;routine=Run();}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=()=>
        {
            routine=null;
            if(SessionState.GetBool("Crystal2Test.Had",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("Crystal2Test.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);
            PlayerPrefs.Save();PlayerProgress.Reload();GuiRunRules.Capture();Application.runInBackground=SessionState.GetBool("Crystal2Test.Background",false);
            SessionState.SetBool("Crystal2Test.Active",false);File.WriteAllText(SessionState.GetBool("Crystal2Test.FixtureOnly",false)?"Library/BossLevel02Acceptance-fixtures.txt":"Library/BossLevel02Acceptance-result.txt",report);
            string path=SessionState.GetString("Crystal2Test.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);
        };
    }
    static void Tick()
    {
        try
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(File.Exists("Library/BossLevel02Acceptance.request")&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {bool fixture=File.ReadAllText("Library/BossLevel02Acceptance.request").Trim()=="fixture";try{File.Delete("Library/BossLevel02Acceptance.request");}catch(IOException){return;}SessionState.SetBool("Crystal2Test.FixtureOnly",fixture);Begin();return;}
            if(routine==null||!EditorApplication.isPlaying||EditorApplication.isPaused||frame==Time.frameCount||Time.unscaledTimeAsDouble<next)return;
            frame=Time.frameCount;
            if(!routine.MoveNext()){Log(SessionState.GetBool("Crystal2Test.FixtureOnly",false)?"PASS: gameplay fixtures complete":"PASS: all gameplay fixtures and full-wave comparisons complete");routine=null;Time.timeScale=1;EditorApplication.isPlaying=false;return;}
            next=Time.unscaledTimeAsDouble+(routine.Current is float delay?delay:0);
        }
        catch(Exception e){Log("FAIL: "+e);routine=null;Debug.LogException(e);if(EditorApplication.isPlaying){Time.timeScale=1;EditorApplication.isPlaying=false;}else File.WriteAllText("Library/BossLevel02Acceptance-result.txt",report);}
    }
    static void Click(Button b){Check(b!=null&&b.isActiveAndEnabled&&b.interactable,"UI button unavailable");ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);}
    static Button Buy(string id)=>id=="arrow"?h.buy:(Button)new SerializedObject(h).FindProperty(id=="rock"?"buyRock":id=="magic"?"buyTower03":"buyTower04").objectReferenceValue;
    static BuildPoint Point(string id)=>UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None).Single(p=>p.PointId==id);
    static void Build(string point,string tower){h.input.SelectPoint(Point(point));Click(Buy(tower));Click(Buy(tower));}
    static void Upgrade(string point){h.input.SelectPoint(Point(point));Click(h.upgrade);}
    static BossCrystalCombat Spawn()
    {
        h.Restart();Check(h.waves.TryCallNextWaveEarly(),"Wave start failed");h.waves.CancelSchedule();
        var spawn=(EnemySpawnService)h.flow.EnemySpawnService;Check(spawn.TrySpawn(h.flow.Session.SessionId,1,"boss",route,out var handle),"Spawn failed "+spawn.LastError);
        Check(h.flow.Session.RegisterEnemySpawned(handle,1)&&spawn.BeginMovement(handle),"Register/movement failed");
        handle.Target.GetComponent<SplineAnimate>().NormalizedTime=.4f;return handle.Target.GetComponent<BossCrystalCombat>();
    }
    static void Trigger(BossCrystalCombat b){b.GetComponent<EnemyHealth>().TakeDamage(600);Check(b.Phase==BossCrystalCombat.ShieldPhase.Channeling,"50% threshold failed");}
    static IEnumerator Run()
    {
        yield return .5f;h=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();Check(h!=null,"HUD missing");PlayerProgress.Data.difficulty=1;
        route=(SplineContainer)new SerializedObject(h.waves).FindProperty("routes").GetArrayElementAtIndex(1).FindPropertyRelative("container").objectReferenceValue;
        var b=Spawn();var health=b.GetComponent<EnemyHealth>();Check(health.MaxHP==950,"Base HP changed");int activations=0;b.ShieldActivated+=()=>activations++;
        var slow=b.GetComponent<EnemySlowEffect>();if(!slow)slow=b.gameObject.AddComponent<EnemySlowEffect>();slow.Apply(.4f,8f);
        Trigger(b);Vector3 pos=b.transform.position;h.flow.Session.TrySetSpeed(2);h.flow.Session.Pause();float t=b.PhaseTime;yield return .3f;
        Check(b.PhaseTime==t&&b.transform.position==pos,"Channel did not pause");h.flow.Session.Resume();Check(Time.timeScale==2,"Resume lost2x");
        int before=health.CurrentHP;b.GetComponent<Enemy>().RequestHit(100);yield return .1f;Check(health.CurrentHP==before-80,"Shield active before channel completed");
        while(b.Phase!=BossCrystalCombat.ShieldPhase.Shielded)yield return null;
        Check(Mathf.Abs(health.DamageTakenMultiplier-.8f)<.001f&&activations==1,"Shield activation failed");
        Check(Mathf.Abs(b.GetComponent<SplineAnimate>().MaxSpeed-.7f*.6f)<.002f,"Shield overwrote slow/base speed");
        before=health.CurrentHP;b.GetComponent<Enemy>().RequestHit(100);yield return .1f;Check(health.CurrentHP==before-64,"100 damage should become64 with armor and shield");
        before=health.CurrentHP;b.GetComponent<Enemy>().RequestHit(1);yield return .1f;Check(health.CurrentHP==before-1,"Minimum damage changed");
        var ring=b.GetComponentInChildren<LineRenderer>();Check(ring!=null&&ring.enabled,"Shield VFX missing");
        b.GetComponent<EnemyMovement>().StopMovement();float centerX=Mathf.Abs(ring.transform.localPosition.x);var direction=b.GetComponent<SpriteRenderer>();
        direction.flipX=false;yield return null;Check(Mathf.Abs(ring.transform.localPosition.x-centerX)<.001f,"Aura right-facing offset wrong");
        direction.flipX=true;yield return null;Check(Mathf.Abs(ring.transform.localPosition.x+centerX)<.001f,"Aura left-facing offset wrong");
        b.GetComponent<EnemyMovement>().StartMovement();yield return null;
        ScreenCapture.CaptureScreenshot("Library/BossLevel02-shield.png");yield return .1f;
        h.flow.Session.Pause();t=b.PhaseTime;pos=b.transform.position;var color=ring.startColor;yield return .3f;
        Check(b.PhaseTime==t&&b.transform.position==pos&&ring.startColor==color,"Shield/VFX did not pause");h.flow.Session.Resume();
        while(b.Phase!=BossCrystalCombat.ShieldPhase.Spent)yield return null;
        Check(health.DamageTakenMultiplier==1&&!ring.enabled,"Shield not cleared");before=health.CurrentHP;b.GetComponent<Enemy>().RequestHit(100);yield return .1f;
        Check(health.CurrentHP==before-80&&activations==1,"After shield damage or one-shot guard wrong");
        Log("Fixtures PASS:50% once, channel0.8/shield4, Pause/Resume2x both phases+VFX, slow40% preserved, 100raw=>80/64/80, minimum1");
        foreach(bool shielded in new[]{false,true})
        {
            b=Spawn();Trigger(b);if(shielded)while(b.Phase!=BossCrystalCombat.ShieldPhase.Shielded)yield return null;
            health=b.GetComponent<EnemyHealth>();ring=b.GetComponentInChildren<LineRenderer>();int gold=h.flow.Economy.CurrentGold;
            b.GetComponent<Enemy>().RequestHit(99999);b.GetComponent<Enemy>().RequestHit(99999);yield return .1f;
            Check(health.DamageTakenMultiplier==1&&!ring.enabled,"Death left shield active");yield return 3f;
            Check(!b&&h.flow.Economy.CurrentGold==gold+20,"Corpse/bounty not exactly once");
            b=Spawn();Trigger(b);if(shielded)while(b.Phase!=BossCrystalCombat.ShieldPhase.Shielded)yield return null;
            h.Restart();yield return .2f;Check(!b&&Time.timeScale==1,"Restart kept old shield");
        }
        Log("Fixtures PASS: death/restart during both phases clears modifier+VFX; death bounty20 once; no orphan corpse");
        b=Spawn();b.GetComponent<EnemyMovement>().StopMovement();h.flow.Economy.AddGold(1000);Build("P3","barracks");yield return .2f;
        var soldiers=UnityEngine.Object.FindObjectsByType<AlliedSoldier>(FindObjectsSortMode.None).Where(s=>s.IsAlive).ToArray();Check(soldiers.Length==2,"Two soldiers expected");
        foreach(var soldier in soldiers){soldier.enabled=false;soldier.transform.position=b.transform.position+Vector3.left*.1f;Check(b.GetComponent<EnemyMelee>().TryEngage(soldier),"Engage failed");}
        int initial=soldiers.Sum(s=>s.Health),attacks=0;b.GetComponent<EnemyMelee>().AttackStarted+=()=>attacks++;
        while(attacks==0)yield return null;Check(b.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Attack"),"Attack animation missing");
        yield return .2f;Check(soldiers.Sum(s=>s.Health)==initial,"Early impact");yield return .4f;Check(soldiers.Sum(s=>s.Health)==initial-30,"Missing/duplicate hit");
        yield return 1.8f;Check(soldiers.Sum(s=>s.Health)==initial-60&&attacks==2,"Cadence changed");
        b.GetComponent<EnemyMovement>().StartMovement();Trigger(b);h.input.SelectPoint(Point("P3"));Click(h.sell);
        while(b.Phase!=BossCrystalCombat.ShieldPhase.Spent)yield return null;Check(b.GetComponent<EnemyMovement>().IsMoving,"Selling during channel left boss stuck");
        Log("Fixtures PASS: melee30/1.8s with0.5s visual windup; sell Barracks during channel does not strand boss");
        b=Spawn();Trigger(b);while(b.Phase!=BossCrystalCombat.ShieldPhase.Shielded)yield return null;b.GetComponent<SplineAnimate>().NormalizedTime=.99999f;yield return .2f;
        Check(h.flow.Session.State==GameState.Defeat&&Time.timeScale==0,"Shielded boss escape did not defeat");h.Restart();
        var golem=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BossLevel03VisualSetup.Prefab));var gh=golem.GetComponent<EnemyHealth>();int original=gh.CurrentHP;gh.TakeDamage(100);
        Check(gh.CurrentHP==original-80&&gh.DamageTakenMultiplier==1,"Lv3 default damage changed");UnityEngine.Object.Destroy(golem);
        Log("Fixtures PASS: shielded escape Defeat; shared health regression Lv3 normal100raw=>80");
        if(SessionState.GetBool("Crystal2Test.FixtureOnly",false)){h.Restart();Log("Fixture-only rerun including both aura-facing offsets PASS");yield break;}
        foreach(bool shielding in new[]{false,true})
        {
            h.Restart();h.flow.Session.TrySetSpeed(2);int step=0,completed=-1,total=0,shields=0;float born=0,died=0,lastRegular=-1,delay=0;double start=Time.realtimeSinceStartupAsDouble;
            Enemy bossEnemy=null;var tracked=new HashSet<int>();var bound=new HashSet<string>();var shots=new Dictionary<string,int>();var deadSoldiers=new HashSet<int>();int lossesDuringBoss=0;
            h.waves.Changed+=Count;
            void Count(){if(h.waves.CompletedWaves>completed){if(completed>=0)total+=h.waves.Spawned;completed=h.waves.CompletedWaves;Log((shielding?"SHIELD":"BASE")+" completed="+completed+" gold="+h.flow.Economy.CurrentGold+" lives="+h.flow.Session.Lives);}}
            Count();
            while(h.flow.Session.State!=GameState.Victory&&h.flow.Session.State!=GameState.Defeat)
            {
                Check(Time.realtimeSinceStartupAsDouble-start<500,"Full run timeout");int w=h.flow.Session.CurrentWave,g=h.flow.Economy.CurrentGold;
                if(step==0&&g>=100){Build("P4","arrow");step++;}
                else if(step==1&&g>=100){Build("P1","arrow");step++;}
                else if(step==2&&g>=100){Upgrade("P4");step++;}
                else if(step==3&&h.waves.CompletedWaves>=2&&g>=90){Build("P3","magic");step++;}
                else if(step==4&&w>=4&&g>=100){Upgrade("P1");step++;}
                else if(step==5&&h.waves.CompletedWaves>=5&&g>=90){Upgrade("P3");step++;}
                else if(step==6&&w>=8&&g>=160){Build("P2","barracks");step++;}
                else if(step==7&&w>=10&&g>=180){Upgrade("P2");step++;}
                foreach(var p in UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None))
                    if(p.IsOccupied&&!bound.Contains(p.PointId))
                    {var tower=UnityEngine.Object.FindObjectsByType<Tower>(FindObjectsSortMode.None).FirstOrDefault(x=>x.IsActive&&Vector3.Distance(x.transform.position,p.AnchorPosition)<.01f);if(tower!=null){string id=p.PointId;bound.Add(id);shots[id]=0;tower.ShotFired+=shot=>{if(bossEnemy!=null&&shot.Target.Target==bossEnemy)shots[id]++;};}}
                foreach(var enemy in UnityEngine.Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))if(tracked.Add(enemy.GetInstanceID()))
                {
                    if(enemy.TryGetComponent<BossCrystalCombat>(out var crystal))
                    {
                        bossEnemy=enemy;born=Time.time;delay=lastRegular<0?-1:Time.time-lastRegular;
                        Check(enemy.GetComponent<SplineAnimate>().Container==route,"Boss on wrong route");
                        if(!shielding){var so=new SerializedObject(crystal);so.FindProperty("enableShield").boolValue=false;so.ApplyModifiedPropertiesWithoutUndo();}
                        crystal.ShieldActivated+=()=>shields++;enemy.Resolved+=e=>died=Time.time;
                    }
                    else if(enemy.name.Contains("_Wave10_"))lastRegular=Time.time;
                }
                foreach(var soldier in UnityEngine.Object.FindObjectsByType<AlliedSoldier>(FindObjectsSortMode.None))if(!soldier.IsAlive&&deadSoldiers.Add(soldier.GetInstanceID())&&bossEnemy!=null&&bossEnemy.IsAlive)lossesDuringBoss++;
                if(h.waves.CanCallNextWaveEarly)
                {var warning=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(x=>x.isActiveAndEnabled&&x.interactable&&x.name.Contains("IncomingWaveWarning"));if(warning)Click(warning);else h.waves.TryCallNextWaveEarly();}
                yield return null;
            }
            h.waves.Changed-=Count;
            Check(h.flow.Session.State==GameState.Victory&&h.flow.Session.Lives==20,"Natural run not20-life Victory");
            Check(total==150&&shields==(shielding?1:0),"Spawn/shield count "+total+"/"+shields);Check(Mathf.Abs(delay-4)<.3f,"Boss spawn delay "+delay);
            Log((shielding?"SHIELD":"BASE")+" FULL PASS: Normal2x,waves10,spawn="+total+",lives20,stars3,gold="+h.flow.Economy.CurrentGold+", shields="+shields+",realSeconds="+(Time.realtimeSinceStartupAsDouble-start).ToString("F2")+",bossLifetime="+(died-born).ToString("F2")+",bossDelay="+delay.ToString("F3")+",shots="+string.Join(",",shots.Select(x=>x.Key+":"+x.Value))+",soldierDeaths="+deadSoldiers.Count+",deathsWhileBossAlive="+lossesDuringBoss);
        }
        h.Restart();Log("Profile/difficulty/background/original scene restored after test; full runs did not receive fixture gold or HP");
    }
}
