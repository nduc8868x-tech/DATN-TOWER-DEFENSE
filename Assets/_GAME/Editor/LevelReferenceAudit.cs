using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class LevelReferenceAudit
{
    static readonly List<string> lines=new List<string>();
    static readonly HashSet<string> scanned=new HashSet<string>();
    static int missing,checkedObjects;
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Requested;}
    static void Requested()
    {
        if(!File.Exists("Library/LevelReferenceAudit.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isUpdating||EditorApplication.isCompiling){EditorApplication.delayCall+=Requested;return;}
        File.Delete("Library/LevelReferenceAudit.request");
        try{Audit();}catch(Exception e){File.WriteAllText("Library/LevelReferenceAudit-result.txt",string.Join("\n",lines)+"\nAUDIT ERROR: "+e);Debug.LogException(e);}
    }
    static void Issue(string where,string error){lines.Add("MISSING/INVALID | "+where+" | "+error);missing++;}
    static UnityEngine.Object Ref(UnityEngine.Object obj,string field)=>new SerializedObject(obj).FindProperty(field)?.objectReferenceValue;
    static void Require(UnityEngine.Object obj,string label,params string[] fields)
    {foreach(string field in fields)if(Ref(obj,field)==null)Issue(label,field+" is null");}
    static string Name(Component c)=>c.gameObject.scene.name+"/"+AnimationUtility.CalculateTransformPath(c.transform,null)+"/"+c.GetType().Name;
    static void Scan(UnityEngine.Object obj,string label)
    {
        if(obj==null)return;checkedObjects++;
        var so=new SerializedObject(obj);var p=so.GetIterator();
        while(p.Next(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceValue==null&&p.objectReferenceInstanceIDValue!=0)Issue(label,p.propertyPath+" has broken serialized reference");
    }
    static void ScanRoot(GameObject root,string label)
    {
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
        {
            int count=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);if(count>0)Issue(label+"/"+t.name,count+" missing scripts");
            foreach(var c in t.GetComponents<Component>())if(c!=null)Scan(c,label+"/"+t.name+"/"+c.GetType().Name);
        }
    }
    [MenuItem("DATN/Diagnostics/Audit Level02 Level03 Level04 References")]
    public static void Audit() => AuditLevels(2,4);
    public static void AuditLevels(int first,int last)
    {
        lines.Clear();scanned.Clear();missing=checkedObjects=0;
        for(int n=first;n<=last;n++)
        {
            string bg="BG"+n,scenePath="Assets/_GAME/Scenes/Level0"+n+".unity";
            lines.Add("=== Level0"+n+" ===");int before=missing;
            var scene=EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                var components=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Component>(true)).Where(x=>x!=null).ToArray();
                foreach(var root in scene.GetRootGameObjects())ScanRoot(root,"Level0"+n);
                foreach(var flow in components.OfType<FlowBootstrapper>())Require(flow,Name(flow),"gameSession","economyManager","enemySpawnServiceProvider","towerFactoryProvider","combatResolver","waveManager");
                foreach(var factory in components.OfType<TowerFactory>())Require(factory,Name(factory),"catalog","resolver");
                foreach(var spawn in components.OfType<EnemySpawnService>())Require(spawn,Name(spawn),"catalog","resolver");
                foreach(var build in components.OfType<BuildManager>())Require(build,Name(build),"gameSession","economyManager","bootstrapper","catalog","rules");
                foreach(var hud in components.OfType<LevelHUD>())
                {
                    Require(hud,Name(hud),"flow","waves","builds","input","livesText","goldText","waveText","pause","speed","restart","buy","buyRock","upgrade","sell","buildMenu","hudCanvas","worldCamera","buyTower03","buyTower04","resultPanel","resultRestart");
                    if(Ref(hud,"speedText")==null&&Ref(hud,"speedTMPText")==null)Issue(Name(hud),"no speed label");
                }
                foreach(var feedback in components.OfType<LevelFeedback>())
                {
                    Require(feedback,Name(feedback),"hud","warningCanvas","worldCamera","damageFlash","livesLabel");
                    var offsets=new SerializedObject(feedback).FindProperty("routeWarningOffsets");
                    for(int i=0;i<offsets.arraySize;i++)foreach(string field in new[]{"route","warning"})if(offsets.GetArrayElementAtIndex(i).FindPropertyRelative(field).objectReferenceValue==null)Issue(Name(feedback),"routeWarningOffsets["+i+"]."+field+" is null");
                }
                foreach(var wm in components.OfType<WaveManager>())
                {
                    var so=new SerializedObject(wm);var routes=so.FindProperty("routes");var bindings=new Dictionary<string,SplineContainer>();
                    for(int i=0;i<routes.arraySize;i++)
                    {
                        var r=routes.GetArrayElementAtIndex(i);string id=r.FindPropertyRelative("routeId").stringValue;var path=r.FindPropertyRelative("container").objectReferenceValue as SplineContainer;
                        if(bindings.ContainsKey(id))Issue(Name(wm),"duplicate route "+id);else bindings[id]=path;
                        if(path==null)Issue(Name(wm),"routes["+i+"] "+id+" missing container");else if(path.Splines.Count!=1||path.Spline.Count<2)Issue(Name(wm),id+" must have one spline with >=2 knots");
                    }
                    var waves=so.FindProperty("waves");int total=0;
                    var enemyCatalog=components.OfType<EnemySpawnService>().Select(x=>Ref(x,"catalog") as EnemyCatalog).FirstOrDefault();
                    for(int i=0;i<waves.arraySize;i++)
                    {
                        var wave=waves.GetArrayElementAtIndex(i).objectReferenceValue as WaveData;
                        if(wave==null){Issue(Name(wm),"missing wave "+(i+1));continue;}
                        if(!wave.IsValid)Issue(AssetDatabase.GetAssetPath(wave),"invalid wave groups");
                        foreach(var group in wave.GetGroups())
                        {
                            total+=group.count;
                            if(!bindings.ContainsKey(group.routeId))Issue(Name(wm),"wave "+(i+1)+" unknown route "+group.routeId);
                            if(enemyCatalog==null||!enemyCatalog.TryGet(group.enemyId,out _))Issue(Name(wm),"wave "+(i+1)+" missing enemy "+group.enemyId);
                        }
                    }
                    lines.Add("WAVES | "+waves.arraySize+" waves; "+total+" enemies; "+bindings.Count+" routes");
                }
                foreach(var point in components.OfType<BuildPoint>())
                {
                    if(point.GetComponent<Collider2D>()==null)Issue(Name(point),"missing Collider2D");
                    lines.Add("POINT | "+point.PointId+" anchor="+point.AnchorPosition);
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
            foreach(var guid in AssetDatabase.FindAssets("t:TowerData",new[]{"Assets/_GAME/Data/Levels/"+bg}))
            {
                var data=AssetDatabase.LoadAssetAtPath<TowerData>(AssetDatabase.GUIDToAssetPath(guid));
                if(!data.TryValidate(out var err))Issue(AssetDatabase.GetAssetPath(data),err);
                for(int lv=1;lv<=data.LevelCount;lv++)
                {
                    var prefab=data.PrefabForLevel(lv);var tower=prefab==null?null:prefab.GetComponent<Tower>();
                    if(tower==null)Issue(data.name,"Lv"+lv+" missing Tower prefab");
                    else if(!tower.TryValidateCombatLevel(data,lv,out _,out err))Issue(AssetDatabase.GetAssetPath(prefab),err);
                    else lines.Add("TOWER PASS | "+bg+" "+data.towerId+" Lv"+lv);
                    if(tower!=null&&Ref(tower,"data")!=data)Issue(AssetDatabase.GetAssetPath(prefab),"Tower.data mismatches level data");
                }
            }
            foreach(var guid in AssetDatabase.FindAssets("t:EnemyData",new[]{"Assets/_GAME/Data/Levels/"+bg}))
            {
                var data=AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(guid));var prefab=data.prefab;
                if(prefab==null){Issue(data.name,"missing enemy prefab");continue;}
                foreach(var type in new[]{typeof(Enemy),typeof(EnemyHealth),typeof(EnemyMovement),typeof(Animator),typeof(EnemyAnimationDriver),typeof(EnemyMelee)})if(prefab.GetComponent(type)==null)Issue(AssetDatabase.GetAssetPath(prefab),"missing "+type.Name);
                var animator=prefab.GetComponent<Animator>();if(animator!=null&&animator.runtimeAnimatorController==null)Issue(prefab.name,"missing controller");
                var health=prefab.GetComponent<EnemyHealth>();if(health!=null&&Ref(health,"data")!=data)Issue(prefab.name,"EnemyHealth.data mismatch");
                var bar=prefab.GetComponentInChildren<EnemyHealthBar>(true);if(bar==null)Issue(prefab.name,"missing health bar");else Require(bar,prefab.name+"/EnemyHealthBar","health","fill","display");
            }
            foreach(string path in AssetDatabase.GetDependencies(scenePath,true))
            {
                if(!scanned.Add(path))continue;
                if(File.Exists(path)&&(path.EndsWith(".prefab")||path.EndsWith(".unity")||path.EndsWith(".asset")||path.EndsWith(".controller")||path.EndsWith(".anim")))
                foreach(var guid in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(path),@"guid: ([0-9a-f]{32})").Cast<System.Text.RegularExpressions.Match>().Select(x=>x.Groups[1].Value).Distinct())
                    if(!guid.StartsWith("0000000000000000")&&string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid)))Issue(path,"unresolved GUID "+guid);

                if(path.EndsWith(".prefab")){var root=PrefabUtility.LoadPrefabContents(path);try{ScanRoot(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}}
                else if(path.EndsWith(".asset")||path.EndsWith(".controller")||path.EndsWith(".anim"))foreach(var obj in AssetDatabase.LoadAllAssetsAtPath(path))if(obj!=null)Scan(obj,path+"/"+obj.name);
            }
            lines.Add("LEVEL SUMMARY | "+bg+" issues="+(missing-before));
        }
        lines.Add("TOTAL | issues="+missing+"; serialized objects scanned="+checkedObjects+"; dependency paths="+scanned.Count);
        File.WriteAllLines("Library/LevelReferenceAudit-result.txt",lines);Debug.Log(lines.Last());
    }
}
