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
public static class Level03Setup
{
    const string Data="Assets/_GAME/Data/Levels/BG3";
    static void Ref(UnityEngine.Object obj,string field,UnityEngine.Object value)
    {var s=new SerializedObject(obj);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    static T Copy<T>(string name) where T:UnityEngine.Object
    {
        string from="Assets/_GAME/Data/Levels/BG2/"+name+".asset", to=Data+"/"+name.Replace("_BG2","_BG3")+".asset";
        var asset=AssetDatabase.LoadAssetAtPath<T>(to);if(asset==null){if(!AssetDatabase.CopyAsset(from,to))throw new Exception(from);asset=AssetDatabase.LoadAssetAtPath<T>(to);}return asset;
    }
    static void Entries(UnityEngine.Object obj,UnityEngine.Object[] entries)
    {var s=new SerializedObject(obj);var a=s.FindProperty("entries");a.arraySize=entries.Length;for(int i=0;i<entries.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=entries[i];s.ApplyModifiedPropertiesWithoutUndo();}
    [MenuItem("DATN/Integration/Configure Level03 BG3")]
    public static void Configure()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode first.");
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="Level03")scene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level03.unity",OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene); // Preserve the user's unsaved map before configuration.
        System.IO.File.Copy(scene.path, "Temp/Level03-before-wiring.unity", true);
        if(scene.GetRootGameObjects().Any(x=>x.GetComponent<FlowBootstrapper>()!=null))throw new Exception("Level03 already wired. Edit its data/scene directly; setup will not overwrite authored geometry.");
        System.IO.Directory.CreateDirectory(Data);System.IO.Directory.CreateDirectory("Assets/_GAME/Prefabs/BG3");AssetDatabase.Refresh();
        var camera=scene.GetRootGameObjects().Select(x=>x.GetComponent<Camera>()).First(x=>x!=null);
        var sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/_GAME/Art/Maps/game_background_3/game_background_3 (2).png").OfType<Sprite>().First();
        var bg=scene.GetRootGameObjects().Select(x=>x.GetComponent<SpriteRenderer>()).FirstOrDefault(x=>x!=null);
        if(bg==null){bg=new GameObject("Map_Level03").AddComponent<SpriteRenderer>();bg.sprite=sprite;bg.sharedMaterial=AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");bg.sortingOrder=-100;float height=camera.orthographicSize*2;bg.transform.localScale=Vector3.one*(height/sprite.bounds.size.y);bg.transform.position=new Vector3(camera.transform.position.x,camera.transform.position.y,0);}
        var b=bg.bounds;Func<Vector2,Vector3> world=p=>new Vector3(b.min.x+p.x/1920*b.size.x,b.max.y-p.y/1080*b.size.y,0);
        Vector2[] common={new Vector2(1055,637),new Vector2(930,580),new Vector2(730,580),new Vector2(560,500),new Vector2(300,480),new Vector2(190,445),new Vector2(110,390),new Vector2(70,280),new Vector2(-20,150)};
        Vector2[] first={new Vector2(1945,400),new Vector2(1810,360),new Vector2(1685,322),new Vector2(1500,320),new Vector2(1320,355),new Vector2(1250,450),new Vector2(1238,550),new Vector2(1200,575),new Vector2(1160,625),new Vector2(1105,637)};
        Vector2[] second={new Vector2(1650,1110),new Vector2(1640,1030),new Vector2(1570,950),new Vector2(1470,915),new Vector2(1330,905),new Vector2(1180,880),new Vector2(1080,810),new Vector2(1035,735),new Vector2(1022,670)};
        bool lowerRightEntry=bg.sprite.name.Contains("(2)");
        if(lowerRightEntry)second=new[]{new Vector2(1945,1005),new Vector2(1810,965),new Vector2(1680,925),new Vector2(1470,915),new Vector2(1330,905),new Vector2(1180,880),new Vector2(1080,810),new Vector2(1035,735),new Vector2(1022,670)};
        var paths=new[]{Route("Spline A",first,common,world),Route("Spline B",second,common,world)};
        var source=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level02.unity",OpenSceneMode.Additive);
        var points=source.GetRootGameObjects().Select(x=>x.GetComponent<BuildPoint>()).Where(x=>x!=null).ToArray();
        Vector2[] centers={new Vector2(1654,445),new Vector2(1260,774),new Vector2(820,732),new Vector2(310,337)};
        for(int i=0;i<4;i++)
        {
            var template=points.First(x=>x.PointId=="P"+(i+1));var point=UnityEngine.Object.Instantiate(template);SceneManager.MoveGameObjectToScene(point.gameObject,scene);point.name="BuildPoint_"+(i+1).ToString("00");point.transform.position=world(centers[i]);
            if(point.rallyAnchor!=null){UnityEngine.Object.DestroyImmediate(point.rallyAnchor.gameObject);point.rallyAnchor=null;}
            if(i==2){var rally=new GameObject("RallyAnchor").transform;rally.SetParent(point.transform,false);rally.position=world(new Vector2(820,580));point.rallyAnchor=rally;}
        }
        foreach(var root in source.GetRootGameObjects())if(new[]{"Systems","LevelHUD","EventSystem","Global Light 2D"}.Contains(root.name))SceneManager.MoveGameObjectToScene(root,scene);
        EditorSceneManager.CloseScene(source,true);SceneManager.SetActiveScene(scene);
        var systems=scene.GetRootGameObjects().First(x=>x.name=="Systems");var hud=scene.GetRootGameObjects().First(x=>x.name=="LevelHUD").GetComponent<LevelHUD>();
        var towers=new[]{"arrow","rock","magic","barracks"}.Select(x=>Copy<TowerData>("TowerData_"+x)).ToArray();
        // Initial templates are copied below into an independent prefab graph for this level.
        var tc=Copy<TowerCatalog>("TowerCatalog_BG2");tc.name="TowerCatalog_BG3";Entries(tc,towers.Cast<UnityEngine.Object>().ToArray());
        string[] ids={"normal","runner","armored","boss"};int[] hp={60,40,200,950};float[] speeds={1.15f,1.85f,.70f,.58f};float[] armor={0,0,.30f,.20f};int[] gold={4,3,10,40};var enemies=new EnemyData[4];
        for(int i=0;i<4;i++){var e=Copy<EnemyData>("EnemyData_"+ids[i]);e.maxHP=hp[i];e.speed=speeds[i];e.armor=armor[i];e.bounty=gold[i];e.openingWaveBounties=i==0?new[]{30,8}:i==1?new[]{14,6}:new int[0];e.floorDamageAfterArmor=true;enemies[i]=e;EditorUtility.SetDirty(e);}
        string bossPath="Assets/_GAME/Prefabs/BG3/Enemy_BG3_Golem.prefab";AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(enemies[3].prefab),bossPath);var boss=PrefabUtility.LoadPrefabContents(bossPath);boss.name="Enemy_BG3_Golem";foreach(var sr in boss.GetComponentsInChildren<SpriteRenderer>())sr.color=new Color(.8f,.8f,.85f);PrefabUtility.SaveAsPrefabAsset(boss,bossPath);PrefabUtility.UnloadPrefabContents(boss);enemies[3].prefab=AssetDatabase.LoadAssetAtPath<GameObject>(bossPath);EditorUtility.SetDirty(enemies[3]);
        var ec=Copy<EnemyCatalog>("EnemyCatalog_BG2");ec.name="EnemyCatalog_BG3";Entries(ec,enemies.Cast<UnityEngine.Object>().ToArray());
        var rules=Copy<LevelRules>("LevelRules_BG2");rules.name="LevelRules_BG3";rules.useWaveUnlocks=false;rules.preparationMessages=new[]{(lowerRightEntry?"W1: Hai cửa phải trên/phải dưới. 120 vàng: Cung giữ lối rút bên trái.":"W1: Hai cửa phải và dưới. 120 vàng: Cung giữ lối rút bên trái."),"W2: Giáp đầu tiên từ B. Nâng Cung hoặc chuẩn bị Đá tại ngã ba.","W3: Đá P2 hỗ trợ cả B và đoạn hợp lưu.","W4: Mở cả 4 ô. Chọn nâng hỏa lực trước khi xây thêm.","W5: Quái giáp tăng; Đá Lv2 có vùng nổ lớn hơn.","W6: Bản chép chỉ về điện ấn. Giữ đoạn chung cho trinh sát rút.","W7: Lính giữ cụm, Cung dứt điểm Runner sát lối thoát.","W8: Hai tuyến dồn giáp về ngã ba. Phối hợp Đá và Lính.","W9: Giữ 20 mạng để đạt 3 sao. Cự Nhân Đá sắp ra tuyến B!","W10: Cự Nhân Đá ra B sau quái cuối 4 giây. Boss lọt là thua!"};EditorUtility.SetDirty(rules);
        var flow=new SerializedObject(systems.GetComponent<FlowBootstrapper>());flow.FindProperty("startingGold").intValue=120;flow.FindProperty("startingLives").intValue=20;flow.ApplyModifiedPropertiesWithoutUndo();
        var builds=systems.GetComponent<BuildManager>();builds.rules=rules;Ref(builds,"catalog",tc);Ref(systems.GetComponent<TowerFactory>(),"catalog",tc);Ref(systems.GetComponent<EnemySpawnService>(),"catalog",ec);Ref(systems.GetComponent<BuildInputController>(),"mainCamera",camera);Ref(hud,"worldCamera",camera);Ref(hud.GetComponent<LevelFeedback>(),"worldCamera",camera);
        var wso=new SerializedObject(systems.GetComponent<WaveManager>());var waveArray=wso.FindProperty("waves");var definitions=Waves();waveArray.arraySize=10;for(int i=0;i<10;i++)waveArray.GetArrayElementAtIndex(i).objectReferenceValue=definitions[i];var bindings=wso.FindProperty("routes");bindings.arraySize=2;for(int i=0;i<2;i++){bindings.GetArrayElementAtIndex(i).FindPropertyRelative("routeId").stringValue=i==0?"route_a":"route_b";bindings.GetArrayElementAtIndex(i).FindPropertyRelative("container").objectReferenceValue=paths[i];}wso.FindProperty("path").objectReferenceValue=paths[0];wso.FindProperty("initialPreparation").floatValue=15;wso.FindProperty("interWavePreparation").floatValue=15;wso.ApplyModifiedPropertiesWithoutUndo();
        var presentation=hud.GetComponent<Level02Presentation>();presentation.bossDisplayName="Cự Nhân Đá";
        var feedback=new SerializedObject(hud.GetComponent<LevelFeedback>());var offsets=feedback.FindProperty("routeWarningOffsets");for(int i=0;i<2;i++){var p=offsets.GetArrayElementAtIndex(i);p.FindPropertyRelative("route").objectReferenceValue=paths[i];var warning=(WaveEntryWarning)p.FindPropertyRelative("warning").objectReferenceValue;warning.name="IncomingWaveWarning_"+(i==0?"A_Right":(lowerRightEntry?"B_LowerRight":"B_Bottom"));((RectTransform)warning.transform).anchoredPosition=i==0?new Vector2(850,200):(lowerRightEntry?new Vector2(850,-360):new Vector2(640,-420));var cg=warning.GetComponent<CanvasGroup>();cg.alpha=1;cg.interactable=false;cg.blocksRaycasts=false;}feedback.ApplyModifiedPropertiesWithoutUndo();
        var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(x=>x.path==scene.path))scenes.Add(new EditorBuildSettingsScene(scene.path,true));EditorBuildSettings.scenes=scenes.ToArray();
        var menuScene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Levels.unity",OpenSceneMode.Additive);var menu=menuScene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<LevelsMenu>(true)).First();var ms=new SerializedObject(menu);ms.FindProperty("levels").GetArrayElementAtIndex(2).FindPropertyRelative("sceneName").stringValue="Level03";ms.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(menuScene);EditorSceneManager.CloseScene(menuScene,true);SceneManager.SetActiveScene(scene);
        LevelPrefabIsolation.Ensure("BG3");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("LEVEL03_READY: 147 enemies + Golem, 120 gold, isolated BG3 data, shared Lv1/Lv2 tower prefabs.");
    }
    static SplineContainer Route(string name,Vector2[] branch,Vector2[] common,Func<Vector2,Vector3> world)
    {
        var container=new GameObject(name).AddComponent<SplineContainer>();var points=branch.Concat(common).Select(world).ToArray();var spline=new Spline();
        for(int i=0;i<points.Length;i++){Vector3 prev=points[Mathf.Max(0,i-1)],next=points[Mathf.Min(points.Length-1,i+1)];Vector3 tangent=(next-prev)/6;Vector3 tin=-tangent,tout=tangent;if(i==branch.Length){tin=(prev-points[i])/3;tout=(next-points[i])/3;}spline.Add(new BezierKnot((float3)points[i],(float3)tin,(float3)tout,quaternion.identity),TangentMode.Broken);}container.Spline=spline;return container;
    }
    static WaveData[] Waves()
    {
        int[,] quotaA={{5,1,0},{5,1,0},{5,1,0},{6,0,0},{0,4,2},{3,2,2},{5,0,3},{1,4,3},{0,5,4},{4,1,4}};
        int[,] quotaB={{3,1,0},{2,2,1},{2,2,2},{1,3,3},{6,0,2},{3,2,3},{1,4,3},{5,1,4},{5,0,4},{1,5,5}};
        string[] patterns={"NNNNR","NRNG","NGNR","GNRN","GGNR","GGRN","GGNR","GGGRN","RGGN","GGRN"};float[] gap={4,1.9f,1.8f,1.75f,1.7f,1.6f,1.55f,1.5f,1.45f,1.4f};string[] ids={"normal","runner","armored"};var result=new WaveData[10];
        for(int w=0;w<10;w++){var groups=new List<WaveGroup>();var q=new int[2,3];for(int t=0;t<3;t++){q[0,t]=quotaA[w,t];q[1,t]=quotaB[w,t];}Func<int,int> left=r=>q[r,0]+q[r,1]+q[r,2];int route=left(1)>left(0)?1:0;int cursor=0;
            while(left(0)+left(1)>0){if(left(route)==0)route=1-route;int type=-1;for(int scan=0;scan<patterns[w].Length;scan++){char ch=patterns[w][cursor++%patterns[w].Length];int k=ch=='N'?0:ch=='R'?1:2;if(q[route,k]>0){type=k;break;}}if(type<0)throw new Exception("Quota pattern invalid");q[route,type]--;groups.Add(new WaveGroup{enemyId=ids[type],routeId=route==0?"route_a":"route_b",count=1,interval=gap[w],delayBeforeGroup=groups.Count==0?0:gap[w]});route=1-route;}
            if(w==9)groups.Add(new WaveGroup{enemyId="boss",routeId="route_b",count=1,interval=gap[w],delayBeforeGroup=4});
            var data=ScriptableObject.CreateInstance<WaveData>();data.groups=groups.ToArray();data.overrideClearReward=true;data.clearReward=0;AssetDatabase.CreateAsset(data,Data+"/Wave_BG3_"+(w+1).ToString("00")+".asset");result[w]=data;}
        return result;
    }
}
