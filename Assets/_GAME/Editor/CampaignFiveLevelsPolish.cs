using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CampaignFiveLevelsPolish
{
    static CampaignFiveLevelsPolish(){EditorApplication.update+=Poll;}
    static void Poll(){if(!File.Exists("Library/CampaignFiveLevelsPolish.request")||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;File.Delete("Library/CampaignFiveLevelsPolish.request");try{Apply();File.WriteAllText("Library/CampaignFiveLevelsPolish-result.txt","PASS: source prefab data, boss/specialty clips, warning layout, Lv4 bridge ending and shared path curves");}catch(Exception e){File.WriteAllText("Library/CampaignFiveLevelsPolish-result.txt",e.ToString());Debug.LogException(e);}}
    public static void Apply()
    {
        string folder="Assets/_GAME/Data/Enemies/Campaign";if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/_GAME/Data/Enemies","Campaign");
        foreach(var d in CampaignFiveLevelsSetup.Read().levels)
        for(int i=0;i<4;i++)
        {
            string id=d.visual[i];if(id.StartsWith("MC")||id.StartsWith("ME"))continue;string path="Assets/_GAME/Prefabs/Enemies/Campaign/Enemy_"+id+".prefab",dataPath=folder+"/EnemyData_"+id+".asset";var source=AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_GAME/Data/Levels/BG"+d.level+"/EnemyData_"+new[]{"normal","runner","armored","boss"}[i]+".asset");var data=AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);if(data==null){data=UnityEngine.Object.Instantiate(source);data.name="EnemyData_"+id;AssetDatabase.CreateAsset(data,dataPath);}data.enemyId=id.ToLowerInvariant();data.prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);EditorUtility.SetDirty(data);var root=PrefabUtility.LoadPrefabContents(path);try{var so=new SerializedObject(root.GetComponent<EnemyHealth>());so.FindProperty("data").objectReferenceValue=data;so.ApplyModifiedPropertiesWithoutUndo();root.GetComponent<EnemyMelee>().boss=i==3;PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        string hud5="Assets/_GAME/Prefabs/UI/Screens/HUD_Level05.prefab";var hud=PrefabUtility.LoadPrefabContents(hud5);try{((RectTransform)hud.GetComponentsInChildren<WaveEntryWarning>(true).Single(w=>w.name=="IncomingWaveWarning_A").transform).anchoredPosition=new Vector2(-820,180);PrefabUtility.SaveAsPrefabAsset(hud,hud5);}finally{PrefabUtility.UnloadPrefabContents(hud);}
        string hud4="Assets/_GAME/Prefabs/UI/Screens/HUD_Level04.prefab";hud=PrefabUtility.LoadPrefabContents(hud4);try{hud.GetComponent<GameGuiCoordinator>().victoryEnding="Phong ấn đã khép. Đội hộ tống tiếp tục tới Làng Giới Tuyến.";PrefabUtility.SaveAsPrefabAsset(hud,hud4);}finally{PrefabUtility.UnloadPrefabContents(hud);}
        foreach(int n in new[]{5,6,7,8,9})
        {
            string hp="Assets/_GAME/Prefabs/UI/Screens/HUD_Level"+n.ToString("00")+".prefab";var canvas=PrefabUtility.LoadPrefabContents(hp);
            try{
                var hs=new SerializedObject(canvas.GetComponent<LevelHUD>());
                foreach(var item in new[]{new[]{"goldText","120"},new[]{"livesText","20"},new[]{"waveText","1 / 10"}}){var text=hs.FindProperty(item[0]).objectReferenceValue as TMPro.TMP_Text;if(text!=null)text.text=item[1];}
                foreach(var w in canvas.GetComponentsInChildren<WaveEntryWarning>(true))
                {
                    if(n==7&&w.name=="IncomingWaveWarning_A")((RectTransform)w.transform).anchoredPosition=new Vector2(855,225);
                    if(n==9&&w.name=="IncomingWaveWarning_B")((RectTransform)w.transform).anchoredPosition=new Vector2(449,300);
                    var text=w.transform.Find("Route Label");if(text!=null&&text.GetComponent<UnityEngine.UI.Outline>()==null){var outline=text.gameObject.AddComponent<UnityEngine.UI.Outline>();outline.effectColor=new Color(0,0,0,.9f);outline.effectDistance=new Vector2(1.5f,-1.5f);}
                }
                if(n==6)((RectTransform)canvas.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="ResourcesPanel").Find("Wave")).anchoredPosition=new Vector2(300,0);
                PrefabUtility.SaveAsPrefabAsset(canvas,hp);
            }finally{PrefabUtility.UnloadPrefabContents(canvas);}
        }
        string original=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;var scene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level05.unity");var marker=UnityEngine.Object.FindObjectsByType<WaveEntryWarning>(FindObjectsSortMode.None).Single(w=>w.name=="IncomingWaveWarning_A");((RectTransform)marker.transform).anchoredPosition=new Vector2(-820,180);PrefabUtility.RecordPrefabInstancePropertyModifications(marker.transform);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);if(!string.IsNullOrEmpty(original))EditorSceneManager.OpenScene(original);
        string savedScene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        foreach(var d in CampaignFiveLevelsSetup.Read().levels)
        {
            var edited=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level"+d.level.ToString("00")+".unity");
            var map=edited.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<SpriteRenderer>()).OrderBy(x=>x.sortingOrder).First();var bounds=map.bounds;
            foreach(var point in UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None))
            {
                int index=int.Parse(point.PointId.Substring(1))-1;var pixel=d.points[index];float x=Mathf.Clamp(pixel.x,190,1730),y=Mathf.Clamp(pixel.y,190,890);
                var anchor=point.transform.Find("MenuAnchor");if(anchor==null){anchor=new GameObject("MenuAnchor").transform;anchor.SetParent(point.transform,false);}
                anchor.position=new Vector3(bounds.min.x+x/1920*bounds.size.x,bounds.max.y-y/1080*bounds.size.y,0);
                var so=new SerializedObject(point);so.FindProperty("menuAnchor").objectReferenceValue=anchor;so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(edited);EditorSceneManager.SaveScene(edited);
        }
        if(!string.IsNullOrEmpty(savedScene))EditorSceneManager.OpenScene(savedScene);
        foreach(var d in CampaignFiveLevelsSetup.Read().levels)
        {
            var preview=EditorSceneManager.OpenPreviewScene("Assets/_GAME/Scenes/Level"+d.level.ToString("00")+".unity");try{var routes=preview.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<UnityEngine.Splines.SplineContainer>()).OrderBy(x=>x.name).ToArray();if(routes.Length<2)continue;for(int k=0;k<d.common.Length-1;k++){var a=routes[0].Spline.GetCurve(d.a.Length+k);var b=routes[1].Spline.GetCurve(d.b.Length+k);if(Unity.Mathematics.math.distance(a.P0,b.P0)+Unity.Mathematics.math.distance(a.P1,b.P1)+Unity.Mathematics.math.distance(a.P2,b.P2)+Unity.Mathematics.math.distance(a.P3,b.P3)>.0001f)throw new Exception("Shared route mismatch Level"+d.level);}
            if(d.level==8)for(int k=0;k<5;k++){var a=routes[0].Spline.GetCurve(k);var b=routes[1].Spline.GetCurve(k);if(Unity.Mathematics.math.distance(a.P0,b.P0)+Unity.Mathematics.math.distance(a.P1,b.P1)+Unity.Mathematics.math.distance(a.P2,b.P2)+Unity.Mathematics.math.distance(a.P3,b.P3)>.0001f)throw new Exception("Swamp entrance mismatch");}}
            finally{EditorSceneManager.ClosePreviewScene(preview);}
        }
        AssetDatabase.SaveAssets();
    }
}
