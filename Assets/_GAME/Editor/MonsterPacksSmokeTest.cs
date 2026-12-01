using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class MonsterPacksSmokeTest
{
    static readonly List<GameObject> instances=new List<GameObject>();
    static readonly List<Sprite> sprites=new List<Sprite>();
    static double phaseTime;
    static int phase;
    static readonly List<string> report=new List<string>();
    static MonsterPacksSmokeTest(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("DATN/Assets/Test 20 Monster Prefabs")]
    public static void Begin()
    {
        if(EditorApplication.isPlaying)return;
        StageUtility.GoToMainStage();
        foreach(string folder in new[]{"MonsterCharacters","MonsterEnemies"})
        foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_GAME/Prefabs/Enemies/"+folder}))AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid),ImportAssetOptions.ForceUpdate);
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.isDirty&&!EditorSceneManager.SaveScene(scene))throw new Exception("Could not preserve original scene");
        SessionState.SetString("MonsterPacks.ReturnScene",scene.path);
        SessionState.SetBool("MonsterPacks.Background",Application.runInBackground);
        SessionState.SetBool("MonsterPacks.Testing",true);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("MonsterPacks.Testing",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            try
            {
                instances.Clear();sprites.Clear();report.Clear();Application.runInBackground=true;Time.timeScale=1;
                foreach(string folder in new[]{"MonsterCharacters","MonsterEnemies"})
                foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_GAME/Prefabs/Enemies/"+folder}))
                {
                    var source=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    string expected="Assets/_GAME/Art/Enemies/"+folder+"/"+source.name.Substring(source.name.Length-2)+"/";
                    if(!AssetDatabase.GetAssetPath(source.GetComponent<SpriteRenderer>().sprite).StartsWith(expected,StringComparison.Ordinal))throw new Exception("Wrong prefab sprite: "+source.name+" actual="+AssetDatabase.GetAssetPath(source.GetComponent<SpriteRenderer>().sprite)+" expected="+expected);
                    var root=UnityEngine.Object.Instantiate(source);
                    root.GetComponent<EnemyAnimationDriver>().enabled=false;
                    var animator=root.GetComponent<Animator>();animator.SetBool("Alive",true);animator.SetBool("Moving",true);animator.Play("Walk",0,0);animator.Update(0);
                    if(!AssetDatabase.GetAssetPath(root.GetComponent<SpriteRenderer>().sprite).StartsWith(expected,StringComparison.Ordinal))throw new Exception("Wrong runtime sprite: "+root.name);
                    foreach(var clip in root.GetComponent<Animator>().runtimeAnimatorController.animationClips)
                    foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                    foreach(var key in AnimationUtility.GetObjectReferenceCurve(clip,binding))
                        if(key.value is Sprite&&!AssetDatabase.GetAssetPath(key.value).StartsWith(expected,StringComparison.Ordinal))throw new Exception("Wrong clip sprite: "+clip.name);
                    instances.Add(root);sprites.Add(root.GetComponent<SpriteRenderer>().sprite);
                }
                if(instances.Count!=20)throw new Exception("Expected 20 instances, got "+instances.Count);
                report.Add("20/20 prefab, runtime and all clip sprite references match their own source folder");phase=1;phaseTime=EditorApplication.timeSinceStartup;
            }
            catch(Exception e){Fail(e);}
        }
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            Application.runInBackground=SessionState.GetBool("MonsterPacks.Background",false);
            SessionState.SetBool("MonsterPacks.Testing",false);phase=0;
            var path=SessionState.GetString("MonsterPacks.ReturnScene","");if(!string.IsNullOrEmpty(path))EditorSceneManager.OpenScene(path);
        }
    }
    static void Fail(Exception e){report.Add("FAIL: "+e);Finish();}
    static void Finish(){File.WriteAllLines("Library/MonsterPacks-smoke.txt",report);Time.timeScale=1;EditorApplication.isPlaying=false;phase=0;}
    static void Tick()
    {
        if(File.Exists("Library/TestMonsterPacks.request")&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&!EditorApplication.isPlaying&&File.Exists("Library/MonsterPacks-result.txt")&&File.ReadAllText("Library/MonsterPacks-result.txt").StartsWith("SUCCESS"))
        {File.Delete("Library/TestMonsterPacks.request");Begin();return;}
        if(phase==0||!EditorApplication.isPlaying||EditorApplication.isPaused)return;
        double elapsed=EditorApplication.timeSinceStartup-phaseTime;
        try
        {
            if(phase==1&&elapsed>.35)
            {
                for(int i=0;i<instances.Count;i++)if(instances[i].GetComponent<SpriteRenderer>().sprite==sprites[i])throw new Exception("Walk did not animate: "+instances[i].name);
                report.Add("20/20 Walk animations advanced in Play Mode");sprites.Clear();foreach(var x in instances)sprites.Add(x.GetComponent<SpriteRenderer>().sprite);
                Time.timeScale=0;phase=2;phaseTime=EditorApplication.timeSinceStartup;
            }
            else if(phase==2&&elapsed>.3)
            {
                for(int i=0;i<instances.Count;i++)if(instances[i].GetComponent<SpriteRenderer>().sprite!=sprites[i])throw new Exception("Animation continued during Pause: "+instances[i].name);
                report.Add("20/20 animations paused at timeScale=0");Time.timeScale=1;
                foreach(var x in instances){x.GetComponent<EnemyHealth>().TakeDamage(99999);x.GetComponent<Animator>().SetBool("Alive",false);}
                phase=3;phaseTime=EditorApplication.timeSinceStartup;
            }
            else if(phase==3&&elapsed>.2)
            {
                foreach(var x in instances)
                {
                    if(x.GetComponent<Enemy>().IsAlive||x.GetComponentInChildren<EnemyHealthBar>().IsVisible)throw new Exception("Death/bar failed: "+x.name);
                    if(!x.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Die"))throw new Exception("Die animation failed: "+x.name);
                }
                report.Add("20/20 entered Die and hid health bars");phase=4;phaseTime=EditorApplication.timeSinceStartup;
            }
            else if(phase==4&&elapsed>4)
            {
                if(instances.Any(x=>x!=null))throw new Exception("Corpse not cleaned up");
                report.Add("20/20 corpses destroyed; isolated empty scene, no wave/profile changes");report.Add("PASS");Finish();
            }
        }
        catch(Exception e){Fail(e);}
    }
}
