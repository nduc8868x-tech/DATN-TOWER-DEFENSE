using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CampaignFiveLevelsFinish
{
    static CampaignFiveLevelsFinish(){EditorApplication.update+=Poll;}
    static void Poll(){if(!File.Exists("Library/CampaignFiveLevelsFinish.request")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete("Library/CampaignFiveLevelsFinish.request");try{Finish();}catch(Exception e){File.WriteAllText("Library/CampaignFiveLevelsFinish-result.txt",e.ToString());Debug.LogException(e);}}
    public static void Finish()
    {
        var log=new System.Collections.Generic.List<string>();
        foreach(var d in CampaignFiveLevelsSetup.Read().levels)
        {
            string path="Assets/_GAME/Prefabs/BG"+d.level+"/Enemy_BG"+d.level+"_boss.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try{var melee=root.GetComponent<EnemyMelee>();melee.boss=true;melee.damage=30;melee.attackInterval=1.8f;if(d.level==5){var sr=root.GetComponent<SpriteRenderer>();float ratio=1.5f/(sr.sprite.bounds.size.y*root.transform.localScale.y);root.transform.localScale*=ratio;var bar=root.GetComponentInChildren<EnemyHealthBar>(true);if(bar!=null){bar.transform.localScale/=ratio;bar.transform.localPosition=new Vector3(0,1.6f/root.transform.localScale.y,0);}}PrefabUtility.SaveAsPrefabAsset(root,path);log.Add("Boss role set: BG"+d.level+", shared melee30/1.8; visual from "+d.visual[3]);}finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        // boss_4 also contains specialty/minion animations; never concatenate those
        // into the guardian's own walk/death clips.
        foreach(string id in new[]{"B01","B02","B03","B04"})
        foreach(string action in new[]{"walk","run","idle","attack","hurt","die","jump"})
        {
            string art="Assets/_GAME/Art/Enemies/Campaign/"+id;
            var files=Directory.GetFiles(art,"0_boss_"+action+"_*.png").OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            if(files.Length==0)files=Directory.GetFiles(art,"0_boss_walk_*.png").OrderBy(x=>x,StringComparer.Ordinal).Take(1).ToArray();
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_GAME/Animations/Enemies/Campaign/"+id+"/"+action+".anim");
            var keys=files.Select((f,i)=>new ObjectReferenceKeyframe{time=i/20f,value=AssetDatabase.LoadAssetAtPath<Sprite>(f.Replace('\\','/'))}).ToList();
            keys.Add(new ObjectReferenceKeyframe{time=files.Length/20f,value=keys.Last().value});
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());EditorUtility.SetDirty(clip);
        }
        // The bridge entry is directly behind the resource HUD; keep the warning below it.
        var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;var scene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level05.unity");var warning=UnityEngine.Object.FindObjectsByType<WaveEntryWarning>(FindObjectsSortMode.None).Single(x=>x.name=="IncomingWaveWarning_A");((RectTransform)warning.transform).anchoredPosition=new Vector2(-820,260);PrefabUtility.RecordPrefabInstancePropertyModifications(warning.transform);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);if(!string.IsNullOrEmpty(original))EditorSceneManager.OpenScene(original);AssetDatabase.SaveAssets();
        LevelReferenceAudit.AuditLevels(5,9);log.Add("Reference audit: "+File.ReadAllLines("Library/LevelReferenceAudit-result.txt").Last());File.WriteAllLines("Library/CampaignFiveLevelsFinish-result.txt",log);
    }
}
