using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Mathematics;

// Explicit editor command only; never runs on scene load or changes Level01/02 assets.
public static class Level04Setup
{
    const string Data="Assets/_GAME/Data/Levels/BG4";
    static void Ref(UnityEngine.Object obj,string field,UnityEngine.Object value)
    {var s=new SerializedObject(obj);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    static T Copy<T>(string name) where T:UnityEngine.Object
    {
        string from="Assets/_GAME/Data/Levels/BG2/"+name+".asset", to=Data+"/"+name.Replace("_BG2","_BG4")+".asset";
        var asset=AssetDatabase.LoadAssetAtPath<T>(to);if(asset==null){if(!AssetDatabase.CopyAsset(from,to))throw new Exception(from);asset=AssetDatabase.LoadAssetAtPath<T>(to);}return asset;
    }
    static void Entries(UnityEngine.Object obj,UnityEngine.Object[] entries)
    {var s=new SerializedObject(obj);var a=s.FindProperty("entries");a.arraySize=entries.Length;for(int i=0;i<entries.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=entries[i];s.ApplyModifiedPropertiesWithoutUndo();}
    [MenuItem("DATN/Integration/Configure Level04 BG4")]
    public static void Configure()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode first.");
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="Level04")scene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level04.unity",OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene); // Preserve the user's unsaved map before configuration.
        System.IO.File.Copy(scene.path, "Temp/Level04-before-wiring.unity", true);
        if(scene.GetRootGameObjects().Any(x=>x.GetComponent<FlowBootstrapper>()!=null))throw new Exception("Level04 already wired. Edit its data/scene directly; setup will not overwrite authored geometry.");
        System.IO.Directory.CreateDirectory(Data);System.IO.Directory.CreateDirectory("Assets/_GAME/Prefabs/BG4");AssetDatabase.Refresh();
        var camera=scene.GetRootGameObjects().Select(x=>x.GetComponent<Camera>()).First(x=>x!=null);
        var sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/_GAME/Art/Maps/game_background_4/game_background_4.png").OfType<Sprite>().First();
        var bg=scene.GetRootGameObjects().Select(x=>x.GetComponent<SpriteRenderer>()).FirstOrDefault(x=>x!=null);
        if(bg==null){bg=new GameObject("Map_Level04").AddComponent<SpriteRenderer>();bg.sprite=sprite;bg.sharedMaterial=AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");bg.sortingOrder=-100;float height=camera.orthographicSize*2;bg.transform.localScale=Vector3.one*(height/sprite.bounds.size.y);bg.transform.position=new Vector3(camera.transform.position.x,camera.transform.position.y,0);}
        var b=bg.bounds;Func<Vector2,Vector3> world=p=>new Vector3(b.min.x+p.x/1920*b.size.x,b.max.y-p.y/1080*b.size.y,0);
        Vector2[] common={new Vector2(948,721),new Vector2(850,810),new Vector2(825,910),new Vector2(823,1040),new Vector2(823,1110)};
        Vector2[] first={new Vector2(-30,835),new Vector2(190,823),new Vector2(265,750),new Vector2(305,645),new Vector2(350,540),new Vector2(440,493),new Vector2(620,488),new Vector2(780,510),new Vector2(860,570),new Vector2(910,675)};
        Vector2[] second={new Vector2(1950,462),new Vector2(1760,463),new Vector2(1690,420),new Vector2(1640,375),new Vector2(1430,375),new Vector2(1230,400),new Vector2(1170,470),new Vector2(1160,550),new Vector2(1130,620),new Vector2(1075,697)};
        var paths=new[]{Route("Spline A",first,common,world),Route("Spline B",second,common,world)};
        var source=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level02.unity",OpenSceneMode.Additive);
        var points=source.GetRootGameObjects().Select(x=>x.GetComponent<BuildPoint>()).Where(x=>x!=null).ToArray();
        Vector2[] centers={new Vector2(718,647),new Vector2(1366,529),new Vector2(1027,881),new Vector2(1467,220)};
        for(int i=0;i<4;i++)
        {
            var template=points.First(x=>x.PointId=="P"+(i+1));var point=UnityEngine.Object.Instantiate(template);SceneManager.MoveGameObjectToScene(point.gameObject,scene);point.name="BuildPoint_"+(i+1).ToString("00");point.transform.position=world(centers[i]);
            if(point.rallyAnchor!=null){UnityEngine.Object.DestroyImmediate(point.rallyAnchor.gameObject);point.rallyAnchor=null;}
            if(i==3){var rally=new GameObject("RallyAnchor").transform;rally.SetParent(point.transform,false);rally.position=world(new Vector2(1467,375));point.rallyAnchor=rally;}
        }
        foreach(var root in source.GetRootGameObjects())if(new[]{"Systems","LevelHUD","EventSystem","Global Light 2D"}.Contains(root.name))SceneManager.MoveGameObjectToScene(root,scene);
        EditorSceneManager.CloseScene(source,true);SceneManager.SetActiveScene(scene);
        var systems=scene.GetRootGameObjects().First(x=>x.name=="Systems");var hud=scene.GetRootGameObjects().First(x=>x.name=="LevelHUD").GetComponent<LevelHUD>();
        var towers=new[]{"arrow","rock","magic","barracks"}.Select(x=>Copy<TowerData>("TowerData_"+x)).ToArray();
        // Initial templates are copied below into an independent prefab graph for this level.
        var tc=Copy<TowerCatalog>("TowerCatalog_BG2");tc.name="TowerCatalog_BG4";Entries(tc,towers.Cast<UnityEngine.Object>().ToArray());
        string[] ids={"normal","runner","armored","boss"};int[] hp={60,40,200,1100};float[] speeds={1.20f,1.90f,.72f,.56f};float[] armor={0,0,.30f,.20f};int[] gold={4,3,10,40};var enemies=new EnemyData[4];
        for(int i=0;i<4;i++){var e=Copy<EnemyData>("EnemyData_"+ids[i]);e.maxHP=hp[i];e.speed=speeds[i];e.armor=armor[i];e.bounty=gold[i];e.openingWaveBounties=i==0?new[]{30,8}:i==1?new[]{14,6}:new int[0];e.floorDamageAfterArmor=true;enemies[i]=e;EditorUtility.SetDirty(e);}
        string bossPath="Assets/_GAME/Prefabs/BG4/Enemy_BG4_SealGuardian.prefab";AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(enemies[3].prefab),bossPath);var boss=PrefabUtility.LoadPrefabContents(bossPath);boss.name="Enemy_BG4_SealGuardian";foreach(var sr in boss.GetComponentsInChildren<SpriteRenderer>())sr.color=new Color(.8f,.8f,.85f);PrefabUtility.SaveAsPrefabAsset(boss,bossPath);PrefabUtility.UnloadPrefabContents(boss);enemies[3].prefab=AssetDatabase.LoadAssetAtPath<GameObject>(bossPath);EditorUtility.SetDirty(enemies[3]);
        var ec=Copy<EnemyCatalog>("EnemyCatalog_BG2");ec.name="EnemyCatalog_BG4";Entries(ec,enemies.Cast<UnityEngine.Object>().ToArray());
        var rules=Copy<LevelRules>("LevelRules_BG2");rules.name="LevelRules_BG4";rules.useWaveUnlocks=false;rules.preparationMessages=new[]{"W1: Đưa lõi xuống điện ấn. 120 vàng: Cung giữ vòng cua A.","W2: Cổng phải mở. Bổ sung hỏa lực cho B khi đủ vàng.","W3: Phép ở đoạn chung làm chậm quái từ cả hai cửa.","W4: Hộ vệ giáp đi cả A và B. Nâng hỏa lực đúng tuyến.","W5: Giáp dồn B, Runner ở A. Giữ hỏa lực cả hai tuyến.","W6: Lõi vào ổ khóa. Giữ đoạn chung; vòng đá đang khép.","W7: Cả 5 quái giáp đi A. Đừng bỏ trống vòng cua trái!","W8: Hai đường đều có giáp. Lính và Phép hỗ trợ đoạn chung.","W9: Giữ 20 mạng để đạt 3 sao. Hộ Vệ Nứt Ấn sắp tới B!","W10: Hộ Vệ Nứt Ấn từ B. Giữ A trước 7 Runner!"};EditorUtility.SetDirty(rules);
        var flow=new SerializedObject(systems.GetComponent<FlowBootstrapper>());flow.FindProperty("startingGold").intValue=120;flow.FindProperty("startingLives").intValue=20;flow.ApplyModifiedPropertiesWithoutUndo();
        var builds=systems.GetComponent<BuildManager>();builds.rules=rules;Ref(builds,"catalog",tc);Ref(systems.GetComponent<TowerFactory>(),"catalog",tc);Ref(systems.GetComponent<EnemySpawnService>(),"catalog",ec);Ref(systems.GetComponent<BuildInputController>(),"mainCamera",camera);Ref(hud,"worldCamera",camera);Ref(hud.GetComponent<LevelFeedback>(),"worldCamera",camera);
        var wso=new SerializedObject(systems.GetComponent<WaveManager>());var waveArray=wso.FindProperty("waves");var definitions=Waves();waveArray.arraySize=10;for(int i=0;i<10;i++)waveArray.GetArrayElementAtIndex(i).objectReferenceValue=definitions[i];var bindings=wso.FindProperty("routes");bindings.arraySize=2;for(int i=0;i<2;i++){bindings.GetArrayElementAtIndex(i).FindPropertyRelative("routeId").stringValue=i==0?"route_a":"route_b";bindings.GetArrayElementAtIndex(i).FindPropertyRelative("container").objectReferenceValue=paths[i];}wso.FindProperty("path").objectReferenceValue=paths[0];wso.FindProperty("initialPreparation").floatValue=15;wso.FindProperty("interWavePreparation").floatValue=15;wso.ApplyModifiedPropertiesWithoutUndo();
        var presentation=hud.GetComponent<Level02Presentation>();presentation.bossDisplayName="Hộ Vệ Nứt Ấn";hud.GetComponent<GameGuiCoordinator>().victoryEnding="Phong ấn đã khép.\nÁnh sáng trở lại.";
        var feedback=new SerializedObject(hud.GetComponent<LevelFeedback>());var offsets=feedback.FindProperty("routeWarningOffsets");for(int i=0;i<2;i++){var p=offsets.GetArrayElementAtIndex(i);p.FindPropertyRelative("route").objectReferenceValue=paths[i];var warning=(WaveEntryWarning)p.FindPropertyRelative("warning").objectReferenceValue;warning.name="IncomingWaveWarning_"+(i==0?"A_Left":"B_Right");((RectTransform)warning.transform).anchoredPosition=i==0?new Vector2(-850,-200):new Vector2(850,160);var cg=warning.GetComponent<CanvasGroup>();cg.alpha=1;cg.interactable=false;cg.blocksRaycasts=false;}feedback.ApplyModifiedPropertiesWithoutUndo();
        var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(x=>x.path==scene.path))scenes.Add(new EditorBuildSettingsScene(scene.path,true));EditorBuildSettings.scenes=scenes.ToArray();
        var menuScene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Levels.unity",OpenSceneMode.Additive);var menu=menuScene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<LevelsMenu>(true)).First();var ms=new SerializedObject(menu);ms.FindProperty("levels").GetArrayElementAtIndex(3).FindPropertyRelative("sceneName").stringValue="Level04";ms.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(menuScene);EditorSceneManager.CloseScene(menuScene,true);SceneManager.SetActiveScene(scene);
        LevelPrefabIsolation.Ensure("BG4");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("LEVEL03_READY: 168 enemies + Seal Guardian, 120 gold, isolated BG4 data, shared Lv1/Lv2 tower prefabs.");
    }
    static SplineContainer Route(string name,Vector2[] branch,Vector2[] common,Func<Vector2,Vector3> world)
    {
        var container=new GameObject(name).AddComponent<SplineContainer>();var points=branch.Concat(common).Select(world).ToArray();var spline=new Spline();
        for(int i=0;i<points.Length;i++){Vector3 prev=points[Mathf.Max(0,i-1)],next=points[Mathf.Min(points.Length-1,i+1)];Vector3 tangent=(next-prev)/6;Vector3 tin=-tangent,tout=tangent;if(i==branch.Length){tin=(prev-points[i])/3;tout=(next-points[i])/3;}spline.Add(new BezierKnot((float3)points[i],(float3)tin,(float3)tout,quaternion.identity),TangentMode.Broken);}container.Spline=spline;return container;
    }
    static WaveData[] Waves()
    {
        int[,] quotaA={{7,3,0},{2,2,1},{1,3,1},{2,4,2},{2,5,0},{2,4,2},{0,3,5},{4,4,3},{3,3,4},{4,7,0}};
        int[,] quotaB={{0,0,0},{5,2,0},{5,2,1},{5,1,1},{5,0,4},{4,2,3},{7,4,0},{3,3,3},{4,5,3},{3,1,9}};
        string[] patterns={"NNNNR","NRNG","NRG","GNR","GNGR","GGRN","RGNR","GNRG","RGGN","GRGN"};float[] gap={4,1.9f,1.85f,1.75f,1.65f,1.6f,1.55f,1.5f,1.45f,1.4f};string[] ids={"normal","runner","armored"};var result=new WaveData[10];
        for(int w=0;w<10;w++){var groups=new List<WaveGroup>();var q=new int[2,3];for(int t=0;t<3;t++){q[0,t]=quotaA[w,t];q[1,t]=quotaB[w,t];}Func<int,int> left=r=>q[r,0]+q[r,1]+q[r,2];int route=left(1)>left(0)?1:0;int cursor=0;
            while(left(0)+left(1)>0){if(left(route)==0)route=1-route;int type=-1;for(int scan=0;scan<patterns[w].Length;scan++){char ch=patterns[w][cursor++%patterns[w].Length];int k=ch=='N'?0:ch=='R'?1:2;if(q[route,k]>0){type=k;break;}}if(type<0)throw new Exception("Quota pattern invalid");q[route,type]--;groups.Add(new WaveGroup{enemyId=ids[type],routeId=route==0?"route_a":"route_b",count=1,interval=gap[w],delayBeforeGroup=groups.Count==0?0:gap[w]});route=1-route;}
            if(w==9)groups.Add(new WaveGroup{enemyId="boss",routeId="route_b",count=1,interval=gap[w],delayBeforeGroup=4});
            var data=ScriptableObject.CreateInstance<WaveData>();data.groups=groups.ToArray();data.overrideClearReward=true;data.clearReward=0;AssetDatabase.CreateAsset(data,Data+"/Wave_BG4_"+(w+1).ToString("00")+".asset");result[w]=data;}
        return result;
    }
}
