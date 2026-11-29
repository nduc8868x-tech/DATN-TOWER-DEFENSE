using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using UnityEngine.UI;

// Configures BG2 only. Does not run automatically or modify the authored routes/map.
public static class Level02Setup
{
    private const string Data="Assets/_GAME/Data/Levels/BG2";
    private const string Prefabs="Assets/_GAME/Prefabs/BG2";
    private static T Asset<T>(string path) where T:UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);
    private static T Definition<T>(string name) where T:ScriptableObject
    {
        var path=Data+"/"+name+".asset";var value=Asset<T>(path);
        if(value==null){value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);}return value;
    }
    private static void Ref(UnityEngine.Object target,string field,UnityEngine.Object value)
    {var so=new SerializedObject(target);var p=so.FindProperty(field);if(p==null)throw new Exception(target.name+" missing "+field);p.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    private static void Entries(UnityEngine.Object target,UnityEngine.Object[] values)
    {var so=new SerializedObject(target);var a=so.FindProperty("entries");a.arraySize=values.Length;for(int i=0;i<values.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=values[i];so.ApplyModifiedPropertiesWithoutUndo();}
    private static GameObject Clone(string source,string name,Action<GameObject> configure)
    {
        var existing=Asset<GameObject>(Prefabs+"/"+name+".prefab");
        if(name.StartsWith("Tower_BG2_") && existing!=null)return existing;
        var go=UnityEngine.Object.Instantiate(Asset<GameObject>(source));go.name=name;
        configure(go);var saved=PrefabUtility.SaveAsPrefabAsset(go,Prefabs+"/"+name+".prefab");UnityEngine.Object.DestroyImmediate(go);return saved;
    }
    private static string TowerPath(string n)=>"Assets/_GAME/Prefabs/Towers/"+n+".prefab";
    private static string MonsterPath(int n)=>"Assets/_GAME/Prefabs/Enemies/Monsters/Enemy_Monster_"+n.ToString("00")+".prefab";
    private static Sprite Body(GameObject go)
    {
        var tower=go.GetComponent<Tower>();
        if(tower!=null){var renderer=new SerializedObject(tower).FindProperty("body").objectReferenceValue as SpriteRenderer;if(renderer!=null)return renderer.sprite;}
        return go.GetComponentInChildren<SpriteRenderer>().sprite;
    }
    [MenuItem("DATN/Integration/Configure Level02 BG2")]
    public static void Configure()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode before setup.");
        var scene=SceneManager.GetActiveScene();if(scene.name!="Level02")throw new Exception("Open the authored Level02 scene first.");
        System.IO.Directory.CreateDirectory(Data);System.IO.Directory.CreateDirectory(Prefabs);AssetDatabase.Refresh();
        var rules=Definition<LevelRules>("LevelRules_BG2");
        rules.useWaveUnlocks=false;rules.upgradeWave=1;
        rules.pointUnlockWaves=new[]{1,1,1,1};rules.towerUnlockWaves=new[]{1,1,1,1};
        rules.preparationMessages=new[]{"W1: Cả 4 ô và 4 loại tháp sẵn sàng. 120 vàng ban đầu. Quái W1 thưởng 30 vàng; tích 100 để nâng Cung.","W2: Quái từ cả hai cửa. Giữ vàng để nâng tháp đúng lúc.","W3: Ưu tiên nâng sát thương tại tuyến đang chịu áp lực.","W4: Quái Giáp xuất hiện. Kết hợp sát thương và làm chậm.","W5: Lính giữ đoạn cuối; mỗi lính chặn một quái thường.","W6: Cân nhắc nâng Đá hoặc tăng sát thương đơn mục tiêu.","W7: Phép Lv2 làm chậm 40%, không cộng dồn.","W8: Lính Lv2 có 3 người, hồi sinh 9 giây.","W9: Dành ngân sách hoàn thiện đội hình trước boss.","W10: Boss ra sau quái cuối 4 giây. Boss thoát là thua!"};
        EditorUtility.SetDirty(rules);
        var soldier=CreateSoldier();
        var towers=new List<TowerData>();
        towers.Add(TowerDefinition("arrow","Tower_Arrow","Tower_Arrow lv2","Arrow",new[]{16,28},new[]{.8f,.65f},new[]{3.5f,3.8f},new[]{100,100},null,soldier));
        towers.Add(TowerDefinition("rock","Tower_Rock","Tower_Rock_Lv2","Rock",new[]{30,50},new[]{2f,1.8f},new[]{3.2f,3.4f},new[]{140,140},new[]{1f,1.25f},soldier));
        towers.Add(TowerDefinition("magic","Tower_Fire_Lv1","Tower_Fire_Lv2","Fire",new[]{6,10},new[]{1f,.9f},new[]{3.1f,3.4f},new[]{90,90},null,soldier));
        towers.Add(TowerDefinition("barracks","Tower_Barracks_Lv1","Tower_Barracks_Lv2",null,new[]{8,12},new[]{1.1f,1f},new[]{1.2f,1.4f},new[]{160,180},null,soldier));
        var tc=Definition<TowerCatalog>("TowerCatalog_BG2");Entries(tc,towers.Cast<UnityEngine.Object>().ToArray());
        var enemies=new[]{EnemyDefinition("normal",9,60,1.2f,0,4,1,10,1.2f,false),EnemyDefinition("runner",7,40,1.9f,0,3,1,7,.9f,false),EnemyDefinition("armored",4,220,.75f,.3f,10,2,18,1.5f,false),EnemyDefinition("boss",4,950,.7f,.2f,20,20,30,1.8f,true)};
        var ec=Definition<EnemyCatalog>("EnemyCatalog_BG2");Entries(ec,enemies.Cast<UnityEngine.Object>().ToArray());
        var waveData=CreateWaves();
        if(!scene.GetRootGameObjects().Any(r=>r.name=="Systems"))
        {
            var template=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level01.unity",OpenSceneMode.Additive);
            foreach(var root in template.GetRootGameObjects())if(new[]{"Systems","LevelHUD","EventSystem","Global Light 2D"}.Contains(root.name))SceneManager.MoveGameObjectToScene(root,scene);
            EditorSceneManager.CloseScene(template,true);SceneManager.SetActiveScene(scene);
        }
        var systems=scene.GetRootGameObjects().First(r=>r.name=="Systems");
        var flow=systems.GetComponent<FlowBootstrapper>();var builds=systems.GetComponent<BuildManager>();var waves=systems.GetComponent<WaveManager>();
        var flowSettings=new SerializedObject(flow);flowSettings.FindProperty("startingGold").intValue=120;flowSettings.ApplyModifiedPropertiesWithoutUndo();
        builds.rules=rules;Ref(builds,"catalog",tc);Ref(systems.GetComponent<TowerFactory>(),"catalog",tc);Ref(systems.GetComponent<EnemySpawnService>(),"catalog",ec);
        var camera=scene.GetRootGameObjects().Select(r=>r.GetComponent<Camera>()).First(c=>c!=null);Ref(systems.GetComponent<BuildInputController>(),"mainCamera",camera);
        var paths=scene.GetRootGameObjects().Select(r=>r.GetComponent<SplineContainer>()).Where(p=>p!=null).OrderBy(p=>p.name).ToArray();
        if(paths.Length!=2)throw new Exception("BG2 requires the two authored splines.");
        var wso=new SerializedObject(waves);var wa=wso.FindProperty("waves");wa.arraySize=10;for(int i=0;i<10;i++)wa.GetArrayElementAtIndex(i).objectReferenceValue=waveData[i];
        var routes=wso.FindProperty("routes");routes.arraySize=2;for(int i=0;i<2;i++){routes.GetArrayElementAtIndex(i).FindPropertyRelative("routeId").stringValue=i==0?"route_left":"route_right";routes.GetArrayElementAtIndex(i).FindPropertyRelative("container").objectReferenceValue=paths[i];}
        wso.FindProperty("path").objectReferenceValue=paths[0];wso.FindProperty("initialPreparation").floatValue=15;wso.FindProperty("interWavePreparation").floatValue=15;wso.ApplyModifiedPropertiesWithoutUndo();
        var hud=scene.GetRootGameObjects().Select(r=>r.GetComponent<LevelHUD>()).First(h=>h!=null);Ref(hud,"worldCamera",camera);Ref(hud.GetComponent<LevelFeedback>(),"worldCamera",camera);
        SetupButtons(hud,towers);
        if(hud.GetComponent<Level02Presentation>()==null)hud.gameObject.AddComponent<Level02Presentation>().hud=hud;
        var bg=scene.GetRootGameObjects().Select(r=>r.GetComponent<SpriteRenderer>()).First(r=>r!=null);var bounds=bg.bounds;
        var coords=new[]{new Vector2(602,448),new Vector2(1335,531),new Vector2(853,776),new Vector2(418,769)};
        for(int i=0;i<4;i++)
        {
            string id="P"+(i+1);if(scene.GetRootGameObjects().Any(r=>r.GetComponent<BuildPoint>()!=null && r.GetComponent<BuildPoint>().PointId==id))continue;
            var go=PrefabUtility.InstantiatePrefab(Asset<GameObject>("Assets/_GAME/Prefabs/Building/BuildPoint.prefab"),scene) as GameObject;go.name=id;
            go.transform.position=new Vector3(bounds.min.x+coords[i].x/1920*bounds.size.x,bounds.max.y-coords[i].y/1080*bounds.size.y,0);
            go.transform.localScale=Vector3.one*.65f;go.layer=LayerMask.NameToLayer("BuildPoint");
            var point=go.GetComponent<BuildPoint>();point.SetPointId(id);
            var anchor=go.transform.Find("BuildAnchor");if(anchor==null){anchor=new GameObject("BuildAnchor").transform;anchor.SetParent(go.transform,false);}anchor.localPosition=Vector3.zero;
            Ref(point,"buildAnchor",anchor);Ref(point,"visualRenderer",go.GetComponent<SpriteRenderer>());
        }
        foreach(var point in scene.GetRootGameObjects().Select(r=>r.GetComponent<BuildPoint>()).Where(p=>p!=null)) { var renderer=point.GetComponent<SpriteRenderer>();renderer.sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/_GAME/Art/BuildPoint/36_1.png").OfType<Sprite>().First();renderer.sortingOrder=3; }
        var fourth=scene.GetRootGameObjects().Select(r=>r.GetComponent<BuildPoint>()).First(p=>p!=null && p.PointId=="P4");
        if(fourth.rallyAnchor==null)
        {
            var rally=fourth.transform.Find("RallyAnchor");if(rally==null){rally=new GameObject("RallyAnchor").transform;rally.SetParent(fourth.transform,false);}
            Vector3 expected=new Vector3(bounds.min.x+615f/1920*bounds.size.x,bounds.max.y-820f/1080*bounds.size.y,0);
            float nearest=float.PositiveInfinity;Vector3 position=expected;
            foreach(var path in paths)for(int sample=0;sample<=500;sample++){Vector3 candidate=path.EvaluatePosition(sample/500f);float distance=((Vector2)(candidate-expected)).sqrMagnitude;if(distance<nearest){nearest=distance;position=candidate;}}
            rally.position=position;Ref(fourth,"rallyAnchor",rally);PrefabUtility.RecordPrefabInstancePropertyModifications(fourth);EditorUtility.SetDirty(fourth);
        }
        var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(s=>s.path==scene.path))scenes.Add(new EditorBuildSettingsScene(scene.path,true));EditorBuildSettings.scenes=scenes.ToArray();
        // Level menu resolves Level02 by name. It remains progression-locked until Level01 is won.
        var levelScene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Levels.unity",OpenSceneMode.Additive);
        var menu=levelScene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<LevelsMenu>(true)).First();var mso=new SerializedObject(menu);var levels=mso.FindProperty("levels");if(levels.arraySize>1)levels.GetArrayElementAtIndex(1).FindPropertyRelative("sceneName").stringValue="Level02";mso.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(levelScene);EditorSceneManager.CloseScene(levelScene,true);SceneManager.SetActiveScene(scene);
        Level02BuildPointSetup.Align();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("BG2 configured: 4 points, 10 waves, 149 enemies + 1 placeholder boss. Authored map/camera/splines preserved.");
    }
    private static AlliedSoldier CreateSoldier()
    {
        var source=Asset<GameObject>(MonsterPath(4));var go=new GameObject("AlliedSoldier_Placeholder");var visual=new GameObject("Visual");visual.transform.SetParent(go.transform,false);
        var sr=visual.AddComponent<SpriteRenderer>();sr.sprite=source.GetComponent<SpriteRenderer>().sprite;sr.color=new Color(.55f,.9f,1f);sr.sortingOrder=25;
        visual.transform.localScale=source.transform.localScale*.8f;
        var unit=go.AddComponent<AlliedSoldier>();var controller=source.GetComponent<Animator>().runtimeAnimatorController;
        foreach(var clip in controller.animationClips)
        {
            Sprite[] frames=AnimationUtility.GetObjectReferenceCurveBindings(clip).Where(b=>b.propertyName=="m_Sprite").SelectMany(b=>AnimationUtility.GetObjectReferenceCurve(clip,b)).Select(k=>k.value as Sprite).Where(s=>s!=null).ToArray();
            if(clip.name.ToLowerInvariant().Contains("walk"))unit.walkFrames=frames;
            if(clip.name.ToLowerInvariant().Contains("attack"))unit.attackFrames=frames;
            if(clip.name.ToLowerInvariant().Contains("die"))unit.deathFrames=frames;
        }
        var saved=PrefabUtility.SaveAsPrefabAsset(go,Prefabs+"/AlliedSoldier_Placeholder.prefab");UnityEngine.Object.DestroyImmediate(go);return saved.GetComponent<AlliedSoldier>();
    }
    private static EnemyData EnemyDefinition(string id,int source,int hp,float speed,float armor,int gold,int leak,int damage,float interval,bool boss)
    {
        var prefab=Clone(MonsterPath(source),"Enemy_BG2_"+id,go=>{var m=go.AddComponent<EnemyMelee>();m.damage=damage;m.attackInterval=interval;m.boss=boss;if(boss){go.transform.localScale*=1.65f;go.GetComponent<SpriteRenderer>().color=new Color(.7f,.55f,1f);}});
        var data=Definition<EnemyData>("EnemyData_"+id);data.enemyId=id;data.prefab=prefab;data.maxHP=hp;data.speed=speed;data.armor=armor;data.bounty=gold;data.openingWaveBounties=id=="normal"?new[]{30,12,8}:id=="runner"?new[]{3,12,8}:new int[0];data.leakDamage=leak;data.floorDamageAfterArmor=true;data.defeatOnEscape=boss;EditorUtility.SetDirty(data);return data;
    }
    private static TowerData TowerDefinition(string id,string first,string second,string source,int[] damage,float[] cooldown,float[] range,int[] cost,float[] radius,AlliedSoldier soldier)
    {
        var firstPrefab=Asset<GameObject>(TowerPath(first));var secondPrefab=Asset<GameObject>(TowerPath(second));
        var definition=Definition<TowerData>("TowerData_"+id);definition.towerId=id;definition.icon=Body(firstPrefab);
        var prefab=Clone(TowerPath(first),"Tower_BG2_"+id+"_Lv1",go=>
        {
            if(id!="barracks")return;
            var old=go.GetComponent<BarracksTowerPrefab>();if(old!=null)UnityEngine.Object.DestroyImmediate(old);
            var combat=go.AddComponent<BarracksCombat>();combat.soldierPrefab=soldier;combat.levelOneSprite=Body(firstPrefab);combat.levelTwoSprite=Body(secondPrefab);combat.body=go.GetComponentsInChildren<SpriteRenderer>().First(r=>r.name=="Body");
            var tower=go.AddComponent<Tower>();Ref(tower,"body",combat.body);var muzzle=new GameObject("Muzzle");muzzle.transform.SetParent(go.transform,false);Ref(tower,"muzzle",muzzle.transform);
        });definition.prefab=prefab;
        var oldData=source==null?null:Asset<TowerData>("Assets/_GAME/Data/Towers/TowerData_"+source+".asset");
        var so=new SerializedObject(definition);var array=so.FindProperty("levels");array.arraySize=2;
        for(int i=0;i<2;i++)
        {
            TowerLevelStats stats=default;if(oldData!=null)oldData.TryGetLevel(i+1,out stats,out _);
            stats.damage=damage[i];stats.cooldown=cooldown[i];stats.range=range[i];stats.cost=cost[i];stats.bodySprite=Body(i==0?firstPrefab:secondPrefab);stats.projectileSpeed=Mathf.Max(1,stats.projectileSpeed);if(radius!=null)stats.radius=radius[i];
            if(id=="magic")
            {
                int index=i;var shot=Clone("Assets/_GAME/Prefabs/Projectiles/Projectile_Fire_Lv"+(i+1)+".prefab","Projectile_BG2_Magic_Lv"+(i+1),go=>
                {var p=new SerializedObject(go.GetComponent<MagicProjectile>());p.FindProperty("slowFraction").floatValue=index==0?.3f:.4f;p.FindProperty("slowDuration").floatValue=index==0?1.5f:1.8f;p.FindProperty("maximumTargets").intValue=1;p.ApplyModifiedPropertiesWithoutUndo();
                    // The artwork points up; Projectile steers its local +X toward the target.
                    var root=go.GetComponent<SpriteRenderer>();
                    root.sprite=Asset<Sprite>("Assets/_GAME/Art/Towers/Thap/Lightning/"+(index==0?"23":"24")+".png");
                    root.enabled=false;
                    var visual=go.transform.Find("LightningVisual");
                    if(visual==null){visual=new GameObject("LightningVisual").transform;visual.SetParent(go.transform,false);}
                    visual.localRotation=Quaternion.Euler(0,0,-90);
                    visual.localScale=Vector3.one*.7f;
                    var renderer=visual.GetComponent<SpriteRenderer>();if(renderer==null)renderer=visual.gameObject.AddComponent<SpriteRenderer>();
                    renderer.sprite=root.sprite;renderer.sharedMaterial=root.sharedMaterial;renderer.sortingLayerID=root.sortingLayerID;renderer.sortingOrder=root.sortingOrder;renderer.color=Color.white;
                });stats.projectilePrefab=shot;
            }
            var p=array.GetArrayElementAtIndex(i);p.FindPropertyRelative("damage").intValue=stats.damage;p.FindPropertyRelative("cooldown").floatValue=stats.cooldown;p.FindPropertyRelative("range").floatValue=stats.range;p.FindPropertyRelative("cost").intValue=stats.cost;p.FindPropertyRelative("radius").floatValue=stats.radius;p.FindPropertyRelative("projectileSpeed").floatValue=stats.projectileSpeed;p.FindPropertyRelative("projectilePrefab").objectReferenceValue=stats.projectilePrefab;p.FindPropertyRelative("bodySprite").objectReferenceValue=stats.bodySprite;p.FindPropertyRelative("launchRearSprite").objectReferenceValue=stats.launchRearSprite;p.FindPropertyRelative("launchFrontSprite").objectReferenceValue=stats.launchFrontSprite;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        var secondPath=Prefabs+"/Tower_BG2_"+id+"_Lv2.prefab";
        var secondLevel=Asset<GameObject>(secondPath);
        if(secondLevel==null)
        {
            var go=UnityEngine.Object.Instantiate(prefab);go.name="Tower_BG2_"+id+"_Lv2";
            definition.TryGetLevel(2,out var levelTwo,out _);
            var tower=go.GetComponent<Tower>();var setup=new SerializedObject(tower);
            ((SpriteRenderer)setup.FindProperty("body").objectReferenceValue).sprite=levelTwo.bodySprite;
            var lift=go.GetComponent<RockTowerLift>();if(lift!=null)lift.ApplyLevelVisuals(levelTwo);
            var squad=go.GetComponent<BarracksCombat>();if(squad!=null)squad.level=2;
            secondLevel=PrefabUtility.SaveAsPrefabAsset(go,secondPath);UnityEngine.Object.DestroyImmediate(go);
        }
        definition.levelPrefabs=new[]{prefab,secondLevel};
        EditorUtility.SetDirty(definition);return definition;
    }
    private static WaveData[] CreateWaves()
    {
        int[,] counts={{6,0,0,6},{6,2,0,4},{7,3,0,5},{7,4,1,6},{8,5,1,5},{8,6,2,8},{9,7,2,7},{8,8,3,9},{8,10,4,11},{9,10,5,12}};
        float[] intervals={2.7f,2.4f,2.2f,2.1f,2f,1.9f,1.8f,1.7f,1.6f,1.5f};
        string[] patterns={"N","NNR","NRN","NNRA","NRNRA","NRANR","RNNA","NARR","RANR","ARNR"};string[] ids={"normal","runner","armored"};
        var result=new WaveData[10];
        for(int w=0;w<10;w++)
        {
            int[] remaining={counts[w,0],counts[w,1],counts[w,2]};int total=remaining.Sum(),cursor=0,left=counts[w,3],right=total-left;var groups=new List<WaveGroup>();
            while(groups.Count<total)
            {
                char type=patterns[w][cursor++%patterns[w].Length];int index=type=='N'?0:type=='R'?1:2;if(remaining[index]==0)continue;remaining[index]--;
                bool useLeft=left>0&&(right==0 || groups.Count%2==0);if(useLeft)left--;else right--;
                groups.Add(new WaveGroup{enemyId=ids[index],routeId=useLeft?"route_left":"route_right",count=1,interval=intervals[w],delayBeforeGroup=groups.Count==0?0:intervals[w]});
            }
            if(w==9)groups.Add(new WaveGroup{enemyId="boss",routeId="route_right",count=1,interval=1.5f,delayBeforeGroup=4});
            var wave=Definition<WaveData>("Wave"+(w+1).ToString("00"));wave.groups=groups.ToArray();wave.overrideClearReward=true;wave.clearReward=0;EditorUtility.SetDirty(wave);result[w]=wave;
        }
        return result;
    }
    private static void SetupButtons(LevelHUD hud,List<TowerData> data)
    {
        var so=new SerializedObject(hud);string[] fields={"buy","buyRock","buyTower03","buyTower04"};
        for(int i=0;i<4;i++)
        {
            var button=so.FindProperty(fields[i]).objectReferenceValue as Button;if(button==null)throw new Exception("Missing authored radial button "+fields[i]);
            var image=button.GetComponent<Image>();if(image!=null)image.sprite=data[i].icon;
            button.onClick=new Button.ButtonClickedEvent();EditorUtility.SetDirty(button);
        }
    }
}
