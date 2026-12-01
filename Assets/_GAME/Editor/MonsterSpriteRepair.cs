using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class MonsterSpriteRepair
{
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Run;}
    static void Run()
    {
        if(!File.Exists("Library/RepairMonsterSprites.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}
        File.Delete("Library/RepairMonsterSprites.request");
        try
        {
            foreach(string pack in new[]{"MonsterCharacters","MonsterEnemies"})
            for(int n=1;n<=10;n++)
            {
                string id=(pack=="MonsterCharacters"?"MonsterCharacter_":"MonsterEnemy_")+n.ToString("00");
                string folder="Assets/_GAME/Animations/Enemies/"+pack+"/"+id;
                string target=folder+"/"+id+".controller";
                if(!File.Exists(target))AssetDatabase.CopyAsset("Assets/_GAME/Animations/Enemies/Monsters/Monster_01/Monster_01.controller",target);
                var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(target);
                foreach(var layer in controller.layers)
                foreach(var child in layer.stateMachine.states)
                {
                    string action=child.state.name.ToLowerInvariant();
                    child.state.motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(folder+"/"+id+"_"+action+".anim");
                    if(child.state.motion==null)throw new Exception("Missing motion "+id+action);
                    EditorUtility.SetDirty(child.state);
                }
                EditorUtility.SetDirty(controller);AssetDatabase.SaveAssetIfDirty(controller);
                string prefabPath="Assets/_GAME/Prefabs/Enemies/"+pack+"/Enemy_"+id+".prefab";
                var root=PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    var animator=root.GetComponent<Animator>();animator.enabled=false;animator.runtimeAnimatorController=controller;
                    string art="Assets/_GAME/Art/Enemies/"+pack+"/"+n.ToString("00");
                    var png=Directory.GetFiles(art,"*.png").Single(x=>x.ToLowerInvariant().Contains("_walk_000"));
                    root.GetComponent<SpriteRenderer>().sprite=AssetDatabase.LoadAssetAtPath<Sprite>(png.Replace('\\','/'));
                    animator.enabled=true;
                    PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            AssetDatabase.SaveAssets();File.WriteAllText("Library/MonsterSpriteRepair-result.txt","SUCCESS: 20 isolated controllers and sprite references repaired");
        }
        catch(Exception e){File.WriteAllText("Library/MonsterSpriteRepair-result.txt",e.ToString());Debug.LogException(e);}
    }
}
