using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

// Explicit migration: copies prefab graphs, never overwrites a locally authored prefab.
public static class LevelPrefabIsolation
{
    [MenuItem("DATN/Integration/Make BG3 BG4 Prefabs Independent")]
    public static void Both() { Ensure("BG3"); Ensure("BG4"); }

    static GameObject Copy(GameObject source,string target,Dictionary<string,GameObject> replacements,List<string> paths)
    {
        if(source==null)throw new InvalidOperationException("Missing source prefab: "+target);
        string sourcePath=AssetDatabase.GetAssetPath(source);
        var copy=AssetDatabase.LoadAssetAtPath<GameObject>(target);
        if(copy==null)
        {
            var contents=PrefabUtility.LoadPrefabContents(sourcePath);
            try
            {
                foreach(var t in contents.GetComponentsInChildren<Transform>(true))
                    if(PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
                        PrefabUtility.UnpackPrefabInstance(t.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                contents.name=System.IO.Path.GetFileNameWithoutExtension(target);
                copy=PrefabUtility.SaveAsPrefabAsset(contents,target);
                if(copy==null)throw new InvalidOperationException("Cannot save "+target);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }
        if(!replacements.ContainsKey(sourcePath))replacements.Add(sourcePath,copy);
        if(!paths.Contains(target))paths.Add(target);
        return copy;
    }

    public static void Ensure(string bg)
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
        if(!System.Text.RegularExpressions.Regex.IsMatch(bg,@"^BG[3-9]$"))throw new ArgumentException("Expected BG3 through BG9.");
        string folder="Assets/_GAME/Prefabs/"+bg+"/",dataFolder="Assets/_GAME/Data/Levels/"+bg+"/";
        if(!AssetDatabase.IsValidFolder(folder.TrimEnd('/')))throw new InvalidOperationException("Missing folder: "+folder);
        var replacements=new Dictionary<string,GameObject>();var paths=new List<string>();
        var towerOwners=new Dictionary<string,TowerData>();var enemyOwners=new Dictionary<string,EnemyData>();
        foreach(string id in new[]{"arrow","rock","magic","barracks"})
        {
            var data=AssetDatabase.LoadAssetAtPath<TowerData>(dataFolder+"TowerData_"+id+".asset");
            if(data==null)throw new InvalidOperationException("Missing TowerData "+id);
            var towers=new GameObject[data.LevelCount];var projectiles=new GameObject[data.LevelCount];
            for(int lv=1;lv<=data.LevelCount;lv++)
            {
                towers[lv-1]=Copy(data.PrefabForLevel(lv),folder+"Tower_"+bg+"_"+id+"_Lv"+lv+".prefab",replacements,paths);
                towerOwners[AssetDatabase.GetAssetPath(towers[lv-1])]=data;
                if(!data.TryGetLevel(lv,out var stats,out var error))throw new InvalidOperationException(error);
                if(stats.projectilePrefab!=null)
                    projectiles[lv-1]=Copy(stats.projectilePrefab,folder+"Projectile_"+bg+"_"+id+"_Lv"+lv+".prefab",replacements,paths);
                var squad=towers[lv-1].GetComponent<BarracksCombat>();
                if(squad!=null&&squad.soldierPrefab!=null)
                    Copy(squad.soldierPrefab.gameObject,folder+"AlliedSoldier_"+bg+".prefab",replacements,paths);
            }
            data.levelPrefabs=towers;data.prefab=towers[0];
            var so=new SerializedObject(data);var levels=so.FindProperty("levels");
            for(int i=0;i<projectiles.Length;i++)if(projectiles[i]!=null)levels.GetArrayElementAtIndex(i).FindPropertyRelative("projectilePrefab").objectReferenceValue=projectiles[i];
            so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);
        }
        foreach(string id in new[]{"normal","runner","armored","boss"})
        {
            var data=AssetDatabase.LoadAssetAtPath<EnemyData>(dataFolder+"EnemyData_"+id+".asset");
            if(data==null)throw new InvalidOperationException("Missing EnemyData "+id);
            string source=AssetDatabase.GetAssetPath(data.prefab);
            string target=source.StartsWith(folder,StringComparison.Ordinal)?source:folder+"Enemy_"+bg+"_"+id+".prefab";
            data.prefab=Copy(data.prefab,target,replacements,paths);enemyOwners[target]=data;EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);
        }
        // Remap external component references (e.g. BarracksCombat.soldierPrefab),
        // nested prefab links and legacy serialized Tower/EnemyData references.
        foreach(var path in paths)
        {
            var contents=PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach(var component in contents.GetComponentsInChildren<Component>(true))
                {
                    if(component==null)throw new InvalidOperationException("Missing script in "+path);
                    var so=new SerializedObject(component);var p=so.GetIterator();bool changed=false;
                    while(p.Next(true))
                    {
                        if(p.propertyType!=SerializedPropertyType.ObjectReference||p.objectReferenceValue==null)continue;
                        var old=p.objectReferenceValue;UnityEngine.Object next=old;
                        if(old is TowerData towerData)next=towerOwners.TryGetValue(path,out var owner)?owner:AssetDatabase.LoadAssetAtPath<TowerData>(dataFolder+"TowerData_"+towerData.towerId+".asset")??towerData;
                        else if(old is EnemyData enemyData)next=enemyOwners.TryGetValue(path,out var enemyOwner)?enemyOwner:AssetDatabase.LoadAssetAtPath<EnemyData>(dataFolder+"EnemyData_"+enemyData.enemyId+".asset")??enemyData;
                        else if(replacements.TryGetValue(AssetDatabase.GetAssetPath(old),out var newRoot))
                        {
                            var oldRoot=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(old));
                            if(old is GameObject go)next=Find(newRoot.transform,AnimationUtility.CalculateTransformPath(go.transform,oldRoot.transform))?.gameObject;
                            else if(old is Component c)
                            {
                                var t=Find(newRoot.transform,AnimationUtility.CalculateTransformPath(c.transform,oldRoot.transform));
                                int index=Array.IndexOf(c.GetComponents(c.GetType()),c);
                                var list=t==null?new Component[0]:t.GetComponents(c.GetType());next=index>=0&&index<list.Length?list[index]:null;
                            }
                        }
                        if(next==null)throw new InvalidOperationException("Cannot remap "+old+" in "+path);
                        if(next!=old){p.objectReferenceValue=next;changed=true;}
                    }
                    if(changed)so.ApplyModifiedPropertiesWithoutUndo();
                }
                if(towerOwners.TryGetValue(path,out var towerOwner))
                {
                    var setup=new SerializedObject(contents.GetComponent<Tower>());
                    setup.FindProperty("data").objectReferenceValue=towerOwner;setup.ApplyModifiedPropertiesWithoutUndo();
                }
                if(enemyOwners.TryGetValue(path,out var healthOwner))
                {
                    var setup=new SerializedObject(contents.GetComponent<EnemyHealth>());
                    setup.FindProperty("data").objectReferenceValue=healthOwner;setup.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(contents,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }
        Debug.Log(bg+": independent prefab graph ready ("+paths.Count+" prefabs); sprites/materials/scripts intentionally shared.");
    }
    static Transform Find(Transform root,string path)=>string.IsNullOrEmpty(path)?root:root.Find(path);
}
