using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using Unity.Mathematics;

// Explicit, one-time construction. Refuses to replace an existing level or HUD.
[InitializeOnLoad]
public static class CampaignFiveLevelsSetup
{
    [Serializable] public class Point { public float x,y; public Vector2 V=>new Vector2(x,y); }
    [Serializable] public class Wave { public int[] a,b; public float gap; }
    [Serializable] public class Definition { public int level,rallyPoint; public string title,bossName,mapSource,bossRoute,ending; public Point[] points,a,b,common; public Point rally; public int[] hp; public float[] speed,armor; public string[] visual,notices; public Wave[] waves; }
    [Serializable] public class Definitions { public Definition[] levels; }
    const string Spec="Assets/_GAME/Editor/Level05_09.json", Request="Library/CampaignFiveLevelsSetup.request";
    const string Pack="craftpix-net-519305-tower-defense-2d-game-kit/";
    static readonly List<string> report=new List<string>();
    static CampaignFiveLevelsSetup(){EditorApplication.update+=Poll;}
    static void Poll(){if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(Request);try{Build();}catch(Exception e){File.WriteAllText("Library/CampaignFiveLevelsSetup-result.txt",string.Join("\n",report)+"\nFAIL: "+e);Debug.LogException(e);}}
    public static Definitions Read()=>JsonUtility.FromJson<Definitions>(File.ReadAllText(Spec));
    static void Folder(string p){if(AssetDatabase.IsValidFolder(p))return;var parent=Path.GetDirectoryName(p).Replace('\\','/');Folder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(p));}
    static void Ref(UnityEngine.Object o,string f,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(f).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
    static T Copy<T>(string source,string target) where T:UnityEngine.Object {if(AssetDatabase.LoadMainAssetAtPath(target)!=null)throw new Exception("Existing asset: "+target);if(!AssetDatabase.CopyAsset(source,target))throw new Exception("Copy failed "+source);return AssetDatabase.LoadAssetAtPath<T>(target);}
    static Sprite Import(string source,string dest,float ppu=100){Folder(Path.GetDirectoryName(dest).Replace('\\','/'));if(!File.Exists(dest))File.Copy(source,dest);AssetDatabase.ImportAsset(dest);var t=(TextureImporter)AssetImporter.GetAtPath(dest);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=ppu;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=2048;t.textureCompression=TextureImporterCompression.Uncompressed;t.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(dest);}
    static GameObject Visual(string id)
    {
        if(id.StartsWith("MC")||id.StartsWith("ME"))return AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_GAME/Prefabs/Enemies/"+(id.StartsWith("MC")?"MonsterCharacters/Enemy_MonsterCharacter_":"MonsterEnemies/Enemy_MonsterEnemy_")+id.Substring(2)+".prefab");
        string folder="Assets/_GAME/Prefabs/Enemies/Campaign",path=folder+"/Enemy_"+id+".prefab";Folder(folder);var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
        bool boss=id.StartsWith("B");int number=int.Parse(id.Substring(boss?1:2));string source=Pack+(boss?"boss-monster-game-sprites/boss_"+number+"/PNG":"tower-defense-monster-2d-sprites/PNG/"+number);
        string art="Assets/_GAME/Art/Enemies/Campaign/"+id,anim="Assets/_GAME/Animations/Enemies/Campaign/"+id;Folder(art);Folder(anim);
        var files=Directory.GetFiles(source,"*.png").Where(f=>!boss||Path.GetFileName(f).StartsWith("0_boss_",StringComparison.Ordinal)).Where(f=>new[]{"walk","run","idle","attack","hurt","die","jump"}.Any(a=>Path.GetFileName(f).IndexOf("_"+a+"_",StringComparison.OrdinalIgnoreCase)>=0)).OrderBy(f=>f,StringComparer.Ordinal).ToArray();
        foreach(var file in files)Import(file,art+"/"+Path.GetFileName(file));
        var clips=new Dictionary<string,AnimationClip>();
        foreach(string action in new[]{"walk","run","idle","attack","hurt","die","jump"})
        {
            var fs=files.Where(f=>Path.GetFileName(f).IndexOf("_"+action+"_",StringComparison.OrdinalIgnoreCase)>=0).ToArray();if(fs.Length==0)fs=files.Where(f=>f.IndexOf("_walk_",StringComparison.OrdinalIgnoreCase)>=0).Take(1).ToArray();if(fs.Length==0)throw new Exception("Missing frames "+id+action);
            var sprites=fs.Select(f=>AssetDatabase.LoadAssetAtPath<Sprite>(art+"/"+Path.GetFileName(f))).ToArray();float fps=boss?20:16;var clip=new AnimationClip{name=id+"_"+action,frameRate=fps};var keys=sprites.Select((s,i)=>new ObjectReferenceKeyframe{time=i/fps,value=s}).ToList();keys.Add(new ObjectReferenceKeyframe{time=sprites.Length/fps,value=sprites.Last()});AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=action=="walk"||action=="run"||action=="idle";AnimationUtility.SetAnimationClipSettings(clip,settings);AssetDatabase.CreateAsset(clip,anim+"/"+action+".anim");clips[action]=clip;
        }
        var template=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_GAME/Prefabs/Enemies/MonsterCharacters/Enemy_MonsterCharacter_10.prefab");
        var controller=Copy<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(template.GetComponent<Animator>().runtimeAnimatorController),anim+"/"+id+".controller");foreach(var layer in controller.layers)foreach(var state in layer.stateMachine.states){state.state.motion=clips[state.state.name.ToLowerInvariant()];EditorUtility.SetDirty(state.state);}EditorUtility.SetDirty(controller);
        var root=PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(template));try{var sprite=(Sprite)AnimationUtility.GetObjectReferenceCurve(clips["walk"],EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"))[0].value;float old=root.transform.localScale.x,scale=(boss?1.5f:.78f)/sprite.bounds.size.y;root.transform.localScale=Vector3.one*scale;root.name="Enemy_"+id;var animator=root.GetComponent<Animator>();animator.enabled=false;animator.runtimeAnimatorController=controller;root.GetComponent<SpriteRenderer>().sprite=sprite;root.GetComponent<SpriteRenderer>().color=Color.white;animator.enabled=true;var bar=root.GetComponentInChildren<EnemyHealthBar>(true);if(bar!=null){bar.transform.localScale*=old/scale;bar.transform.localPosition=new Vector3(0,(boss?1.6f:.87f)/scale,0);}var melee=root.GetComponent<EnemyMelee>();if(melee==null)melee=root.AddComponent<EnemyMelee>();melee.boss=boss;melee.damage=boss?30:10;melee.attackInterval=boss?1.8f:1.2f;return PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    static SplineContainer Route(string name,Point[] branch,Point[] common,Func<Point,Vector3> world)
    {
        var c=new GameObject(name).AddComponent<SplineContainer>();var ps=branch.Concat(common).Select(world).ToArray();var spline=new Spline();
        // Segment-specific handles: identical common knots produce identical shared geometry,
        // including the merge knot, regardless of the previous branch's direction.
        for(int i=0;i<ps.Length;i++){Vector3 tin=i==0?Vector3.zero:(ps[i-1]-ps[i])/3f,tout=i+1==ps.Length?Vector3.zero:(ps[i+1]-ps[i])/3f;
            if(i>0&&i+1<ps.Length&&i!=branch.Length&&!(Mathf.Abs(ps[i].x-world(new Point{x=606,y=662}).x)<.0001f&&Mathf.Abs(ps[i].y-world(new Point{x=606,y=662}).y)<.0001f)){var d=(ps[i+1]-ps[i-1])/6f;tin=-d;tout=d;}
            spline.Add(new BezierKnot((float3)ps[i],(float3)tin,(float3)tout,quaternion.identity),TangentMode.Broken);}
        c.Spline=spline;return c;
    }
    static WaveData[] Waves(Definition d,string folder)
    {
        var all=new List<WaveData>();string[] ids={"normal","runner","armored"};
        for(int w=0;w<10;w++){var def=d.waves[w];int[][] q={def.a.ToArray(),def.b.ToArray()};int[] cursor={0,0};Func<int,int> left=r=>q[r].Sum();int route=left(1)>left(0)?1:0;var groups=new List<WaveGroup>();
            while(left(0)+left(1)>0){if(left(route)==0)route=1-route;int k;
                if(w==0)k=q[route][0]>0?0:q[route][1]>0?1:2;
                else {int tries=0;do{k=cursor[route]++%3;if(++tries>3)throw new Exception("Invalid quota");}while(q[route][k]==0);}
                q[route][k]--;groups.Add(new WaveGroup{enemyId=ids[k],routeId=route==0?"route_a":"route_b",count=1,interval=def.gap,delayBeforeGroup=groups.Count==0?0:def.gap});route=1-route;}
            if(w==9)groups.Add(new WaveGroup{enemyId="boss",routeId=d.bossRoute,count=1,interval=def.gap,delayBeforeGroup=4});
            var wave=ScriptableObject.CreateInstance<WaveData>();wave.groups=groups.ToArray();wave.overrideClearReward=true;wave.clearReward=0;AssetDatabase.CreateAsset(wave,folder+"/Wave_BG"+d.level+"_"+(w+1).ToString("00")+".asset");all.Add(wave);}
        return all.ToArray();
    }
    static void Entries(UnityEngine.Object o,UnityEngine.Object[] values){var so=new SerializedObject(o);var p=so.FindProperty("entries");p.arraySize=values.Length;for(int i=0;i<values.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=values[i];so.ApplyModifiedPropertiesWithoutUndo();}
    // Save HUD with all scene-object references restored as instance overrides.
    static void Connect(GameObject root,string path)
    {
        var refs=new List<Tuple<Component,string,UnityEngine.Object>>();foreach(var c in root.GetComponentsInChildren<Component>(true)){if(!c)throw new Exception("Missing script");var p=new SerializedObject(c).GetIterator();while(p.Next(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceValue!=null&&!new[]{"m_Script","m_GameObject","m_CorrespondingSourceObject","m_PrefabInstance","m_PrefabAsset"}.Contains(p.propertyPath))refs.Add(Tuple.Create(c,p.propertyPath,p.objectReferenceValue));}
        if(PrefabUtility.IsPartOfPrefabInstance(root))PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.OutermostRoot,InteractionMode.AutomatedAction);
        PrefabUtility.SaveAsPrefabAssetAndConnect(root,path,InteractionMode.AutomatedAction);foreach(var r in refs){var so=new SerializedObject(r.Item1);var p=so.FindProperty(r.Item2);if(p!=null&&p.objectReferenceValue!=r.Item3){p.objectReferenceValue=r.Item3;so.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(r.Item1);}}
    }
    static void Configure(Definition d)
    {
        string scenePath="Assets/_GAME/Scenes/Level"+d.level.ToString("00")+".unity",folder="Assets/_GAME/Data/Levels/BG"+d.level,bgName="BG"+d.level;
        if(File.Exists(scenePath))throw new Exception("Refusing existing scene "+scenePath);
        Copy<SceneAsset>("Assets/_GAME/Scenes/Level04.unity",scenePath);var scene=EditorSceneManager.OpenScene(scenePath);Folder(folder);Folder("Assets/_GAME/Prefabs/"+bgName);
        var roots=scene.GetRootGameObjects();var bg=roots.SelectMany(x=>x.GetComponentsInChildren<SpriteRenderer>()).OrderBy(x=>x.sortingOrder).First();var bounds=bg.bounds;var sprite=Import(Pack+"td-tilesets1-2/"+d.mapSource,"Assets/_GAME/Art/Maps/Level"+d.level.ToString("00")+"/background.png");bg.sprite=sprite;bg.name="Map_Level"+d.level.ToString("00");bg.transform.localScale=new Vector3(bounds.size.x/sprite.bounds.size.x,bounds.size.y/sprite.bounds.size.y,1);bg.transform.position=bounds.center;bounds=bg.bounds;Func<Point,Vector3> world=p=>new Vector3(bounds.min.x+p.x/1920*bounds.size.x,bounds.max.y-p.y/1080*bounds.size.y,0);
        var oldPoints=roots.SelectMany(x=>x.GetComponentsInChildren<BuildPoint>(true)).OrderBy(x=>x.PointId).ToArray();var template=UnityEngine.Object.Instantiate(oldPoints[0]);template.gameObject.SetActive(false);
        foreach(var point in oldPoints)UnityEngine.Object.DestroyImmediate(point.gameObject);
        foreach(var old in roots.Where(x=>x!=null).SelectMany(x=>x.GetComponentsInChildren<SplineContainer>(true)))UnityEngine.Object.DestroyImmediate(old.gameObject);
        var routes=new List<SplineContainer>{Route("Spline A",d.a,d.common,world)};if(d.b.Length>0)routes.Add(Route("Spline B",d.b,d.common,world));
        for(int i=0;i<d.points.Length;i++){var p=UnityEngine.Object.Instantiate(template);p.name="BuildPoint_"+(i+1).ToString("00");p.gameObject.SetActive(true);p.SetPointId("P"+(i+1));p.transform.position=world(d.points[i]);if(p.rallyAnchor!=null)UnityEngine.Object.DestroyImmediate(p.rallyAnchor.gameObject);p.rallyAnchor=null;if(i+1==d.rallyPoint){var r=new GameObject("RallyAnchor").transform;r.SetParent(p.transform,false);r.position=world(d.rally);p.rallyAnchor=r;}var menu=new SerializedObject(p).FindProperty("menuAnchor").objectReferenceValue as Transform;if(menu!=null)menu.position=p.AnchorPosition+Vector3.up*(d.points[i].y<250?-.5f:.25f);}
        UnityEngine.Object.DestroyImmediate(template.gameObject);
        var towers=new[]{"arrow","rock","magic","barracks"}.Select(id=>Copy<TowerData>("Assets/_GAME/Data/Levels/BG4/TowerData_"+id+".asset",folder+"/TowerData_"+id+".asset")).ToArray();var tc=Copy<TowerCatalog>("Assets/_GAME/Data/Levels/BG4/TowerCatalog_BG4.asset",folder+"/TowerCatalog_"+bgName+".asset");Entries(tc,towers);
        string[] ids={"normal","runner","armored","boss"};var enemies=new EnemyData[4];
        for(int i=0;i<4;i++){var e=Copy<EnemyData>("Assets/_GAME/Data/Levels/BG4/EnemyData_"+ids[i]+".asset",folder+"/EnemyData_"+ids[i]+".asset");e.enemyId=ids[i];e.prefab=Visual(d.visual[i]);e.maxHP=d.hp[i];e.speed=d.speed[i];e.armor=d.armor[i];e.bounty=new[]{4,3,10,40}[i];e.leakDamage=i==3?20:i==2?2:1;e.defeatOnEscape=i==3;e.openingWaveBounties=i==0?new[]{30,8}:i==1?new[]{14,6}:Array.Empty<int>();e.floorDamageAfterArmor=true;EditorUtility.SetDirty(e);enemies[i]=e;}
        var ec=Copy<EnemyCatalog>("Assets/_GAME/Data/Levels/BG4/EnemyCatalog_BG4.asset",folder+"/EnemyCatalog_"+bgName+".asset");Entries(ec,enemies);var rules=Copy<LevelRules>("Assets/_GAME/Data/Levels/BG4/LevelRules_BG4.asset",folder+"/LevelRules_"+bgName+".asset");rules.useWaveUnlocks=false;rules.pointIds=Enumerable.Range(1,d.points.Length).Select(i=>"P"+i).ToArray();rules.pointUnlockWaves=Enumerable.Repeat(1,d.points.Length).ToArray();rules.preparationMessages=Enumerable.Range(0,10).Select(i=>i==0?d.notices[0]:i==5?d.notices[1]:i==9?d.notices[2]:d.title+" — W"+(i+1)+": Giữ cả tuyến đường. 20 mạng để đạt 3 sao.").ToArray();EditorUtility.SetDirty(rules);AssetDatabase.SaveAssets();LevelPrefabIsolation.Ensure(bgName);
        var systems=scene.GetRootGameObjects().First(x=>x.GetComponent<FlowBootstrapper>()!=null);var hud=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<LevelHUD>(true)).Single();
        var flow=new SerializedObject(systems.GetComponent<FlowBootstrapper>());flow.FindProperty("startingGold").intValue=120;flow.FindProperty("startingLives").intValue=20;flow.ApplyModifiedPropertiesWithoutUndo();systems.GetComponent<BuildManager>().rules=rules;Ref(systems.GetComponent<BuildManager>(),"catalog",tc);Ref(systems.GetComponent<TowerFactory>(),"catalog",tc);Ref(systems.GetComponent<EnemySpawnService>(),"catalog",ec);
        var waves=Waves(d,folder);var wso=new SerializedObject(systems.GetComponent<WaveManager>());var wa=wso.FindProperty("waves");wa.arraySize=10;for(int i=0;i<10;i++)wa.GetArrayElementAtIndex(i).objectReferenceValue=waves[i];var rs=wso.FindProperty("routes");rs.arraySize=routes.Count;for(int i=0;i<routes.Count;i++){rs.GetArrayElementAtIndex(i).FindPropertyRelative("routeId").stringValue=i==0?"route_a":"route_b";rs.GetArrayElementAtIndex(i).FindPropertyRelative("container").objectReferenceValue=routes[i];}wso.FindProperty("path").objectReferenceValue=routes[0];wso.FindProperty("initialPreparation").floatValue=15;wso.FindProperty("interWavePreparation").floatValue=15;wso.ApplyModifiedPropertiesWithoutUndo();
        hud.GetComponent<Level02Presentation>().bossDisplayName=d.bossName;hud.GetComponent<GameGuiCoordinator>().victoryEnding=d.ending;
        var fs=new SerializedObject(hud.GetComponent<LevelFeedback>());var placements=fs.FindProperty("routeWarningOffsets");var warnings=hud.GetComponentsInChildren<WaveEntryWarning>(true);int warningCount=d.level==8?1:routes.Count;placements.arraySize=warningCount;
        for(int i=0;i<warnings.Length;i++){if(i>=warningCount){UnityEngine.Object.DestroyImmediate(warnings[i].gameObject);continue;}var marker=warnings[i];marker.name=d.level==8?"IncomingWaveWarning_Common":"IncomingWaveWarning_"+(i==0?"A":"B");var p=placements.GetArrayElementAtIndex(i);p.FindPropertyRelative("route").objectReferenceValue=routes[i];p.FindPropertyRelative("warning").objectReferenceValue=marker;p.FindPropertyRelative("alternateRoute").objectReferenceValue=d.level==8?routes[1]:null;var pixel=i==0?d.a[0]:d.b[0];((RectTransform)marker.transform).anchoredPosition=new Vector2(Mathf.Clamp(pixel.x,105,1815)-960,540-Mathf.Clamp(pixel.y,110,970));var ms=new SerializedObject(marker);ms.FindProperty("useScenePosition").boolValue=true;ms.ApplyModifiedPropertiesWithoutUndo();
            var go=new GameObject("Route Label",typeof(RectTransform),typeof(UnityEngine.UI.Text));go.transform.SetParent(marker.transform,false);var text=go.GetComponent<UnityEngine.UI.Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=24;text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.raycastTarget=false;var rt=(RectTransform)go.transform;rt.sizeDelta=new Vector2(180,35);rt.anchoredPosition=new Vector2(0,85);Ref(marker,"routeLabel",text);}
        fs.ApplyModifiedPropertiesWithoutUndo();Connect(hud.gameObject,"Assets/_GAME/Prefabs/UI/Screens/HUD_Level"+d.level.ToString("00")+".prefab");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();report.Add("CREATED Level"+d.level.ToString("00")+": "+d.title+", "+d.points.Length+" points, "+routes.Count+" routes, "+waves.Sum(w=>w.groups.Sum(g=>g.count))+" enemies");File.WriteAllLines("Library/CampaignFiveLevelsSetup-progress.txt",report);
    }
    static void ConfigureMenu(LevelsMenu menu){var so=new SerializedObject(menu);var levels=so.FindProperty("levels");int old=levels.arraySize;levels.arraySize=9;for(int i=0;i<9;i++){var p=levels.GetArrayElementAtIndex(i);p.FindPropertyRelative("sceneName").stringValue="Level"+(i+1).ToString("00");if(i>=old){p.FindPropertyRelative("unlocked").boolValue=false;p.FindPropertyRelative("earnedStars").intValue=0;}}so.ApplyModifiedPropertiesWithoutUndo();}
    [MenuItem("DATN/Integration/Create Levels 05–09 From GDD")]
    public static void Build()
    {
        StageUtility.GoToMainStage();var original=SceneManager.GetActiveScene();if(original.isDirty)throw new Exception("Current scene has unsaved edits; save first");string returnPath=original.path;var defs=Read();report.Clear();
        foreach(var d in defs.levels)if(File.Exists("Assets/_GAME/Scenes/Level"+d.level.ToString("00")+".unity"))throw new Exception("Scene already exists; refusing overwrite");
        try{foreach(var d in defs.levels)Configure(d);
            var build=EditorBuildSettings.scenes.ToList();foreach(var d in defs.levels){string p="Assets/_GAME/Scenes/Level"+d.level.ToString("00")+".unity";if(!build.Any(x=>x.path==p))build.Add(new EditorBuildSettingsScene(p,true));}EditorBuildSettings.scenes=build.ToArray();
            var prefabPath="Assets/_GAME/Prefabs/UI/Screens/LevelsScreen.prefab";var prefab=PrefabUtility.LoadPrefabContents(prefabPath);try{ConfigureMenu(prefab.GetComponentInChildren<LevelsMenu>(true));PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);}finally{PrefabUtility.UnloadPrefabContents(prefab);}
            var menuScene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Levels.unity");ConfigureMenu(UnityEngine.Object.FindFirstObjectByType<LevelsMenu>());EditorSceneManager.MarkSceneDirty(menuScene);EditorSceneManager.SaveScene(menuScene);
            var l4=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level04.unity");UnityEngine.Object.FindFirstObjectByType<GameGuiCoordinator>().victoryEnding="Phong ấn đã khép. Đội hộ tống tiếp tục tới Làng Giới Tuyến.";EditorSceneManager.MarkSceneDirty(l4);EditorSceneManager.SaveScene(l4);
            AssetDatabase.SaveAssets();CampaignFiveLevelsFinish.Finish();CampaignFiveLevelsPolish.Apply();report.Add("PASS: five scenes; independent BG5–9 combat graphs; 9 levels / existing 8-slot paging; progression enabled");File.WriteAllLines("Library/CampaignFiveLevelsSetup-result.txt",report);
        }finally{if(!string.IsNullOrEmpty(returnPath))EditorSceneManager.OpenScene(returnPath);}
    }
}
