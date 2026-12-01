using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class LevelEnemyVisualSetup
{
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Requested;}
    static void Requested()
    {
        if(!File.Exists("Library/LevelEnemyVisualSetup.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isUpdating||EditorApplication.isCompiling){EditorApplication.delayCall+=Requested;return;}
        File.Delete("Library/LevelEnemyVisualSetup.request");
        try{Apply();}catch(Exception e){File.WriteAllText("Library/LevelEnemyVisualSetup-result.txt",e.ToString());Debug.LogException(e);}
    }
    [MenuItem("DATN/Integration/Apply Selected BG3 BG4 Enemy Visuals")]
    public static void Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode first");
        var report=new List<string>();
        foreach(string bg in new[]{"BG3","BG4"})
        {
            string folder="Assets/_GAME/Animations/Enemies/"+bg;
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/_GAME/Animations/Enemies",bg);
            string[] roles={"normal","runner","armored"};
            string[] names=bg=="BG3"?new[]{"MonsterCharacter_10","MonsterCharacter_08","MonsterCharacter_07"}:new[]{"MonsterEnemy_04","MonsterEnemy_01","MonsterEnemy_03"};
            string pack=bg=="BG3"?"MonsterCharacters":"MonsterEnemies";
            for(int i=0;i<roles.Length;i++)
            {
                string role=roles[i],id=names[i];
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_GAME/Prefabs/Enemies/"+pack+"/Enemy_"+id+".prefab");
                var data=AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_GAME/Data/Levels/"+bg+"/EnemyData_"+role+".asset");
                string before=EditorJsonUtility.ToJson(data);
                string targetPath=AssetDatabase.GetAssetPath(data.prefab);
                if(!targetPath.StartsWith("Assets/_GAME/Prefabs/"+bg+"/",StringComparison.Ordinal))throw new Exception("Expected local prefab "+targetPath);
                string controllerPath=folder+"/Enemy_"+bg+"_"+role+"_"+id+".controller";
                if(!File.Exists(controllerPath)&&!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source.GetComponent<Animator>().runtimeAnimatorController),controllerPath))throw new Exception("Cannot copy controller");
                var controller=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
                var root=PrefabUtility.LoadPrefabContents(targetPath);
                try
                {
                    var sr=root.GetComponent<SpriteRenderer>();var sprite=source.GetComponent<SpriteRenderer>().sprite;
                    float height=sr.sprite.bounds.size.y*root.transform.localScale.y;
                    float ratio=height/(sprite.bounds.size.y*root.transform.localScale.y);
                    var bar=root.GetComponentInChildren<EnemyHealthBar>(true);
                    root.transform.localScale*=ratio;
                    if(bar!=null){bar.transform.localScale/=ratio;bar.transform.localPosition/=ratio;}
                    var animator=root.GetComponent<Animator>();bool enabled=animator.enabled;animator.enabled=false;animator.runtimeAnimatorController=controller;
                    sr.color=Color.white;sr.sprite=sprite;animator.enabled=enabled;
                    PrefabUtility.SaveAsPrefabAsset(root,targetPath);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
                AssetDatabase.ImportAsset(targetPath,ImportAssetOptions.ForceUpdate);
                var saved=AssetDatabase.LoadAssetAtPath<GameObject>(targetPath);
                string expected="Assets/_GAME/Art/Enemies/"+pack+"/"+id.Substring(id.Length-2)+"/";
                if(!AssetDatabase.GetAssetPath(saved.GetComponent<SpriteRenderer>().sprite).StartsWith(expected,StringComparison.Ordinal))throw new Exception("Wrong sprite "+targetPath);
                foreach(var clip in saved.GetComponent<Animator>().runtimeAnimatorController.animationClips)
                foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                foreach(var frame in AnimationUtility.GetObjectReferenceCurve(clip,binding))
                    if(frame.value is Sprite&&!AssetDatabase.GetAssetPath(frame.value).StartsWith(expected,StringComparison.Ordinal))throw new Exception("Wrong clip source "+clip.name);
                if(before!=EditorJsonUtility.ToJson(data))throw new Exception("EnemyData changed "+role);
                var health=new SerializedObject(saved.GetComponent<EnemyHealth>());
                if(health.FindProperty("data").objectReferenceValue!=data)throw new Exception("EnemyHealth data mismatch");
                report.Add(bg+" "+role+" -> "+id+"; sprite/clips/data verified; world height preserved");
            }
        }
        AssetDatabase.SaveAssets();report.Add("PASS: 6 visuals replaced; EnemyData, waves, bosses and scenes unchanged");
        File.WriteAllLines("Library/LevelEnemyVisualSetup-result.txt",report);Debug.Log(string.Join("\n",report));
    }
}
