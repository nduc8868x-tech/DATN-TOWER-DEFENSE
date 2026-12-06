using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using Newtonsoft.Json.Linq;

public static class RouteRebalanceSetup
{
    public static string LayoutRevision() => "projection4";
    static void Record(UnityEngine.Object target)
    {
        if(PrefabUtility.IsPartOfPrefabInstance(target))PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        EditorUtility.SetDirty(target);
    }
    public static string Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new Exception("Save the authored scene and stop Play Mode first.");
        string original=SceneManager.GetActiveScene().path;
        var plan=JObject.Parse(File.ReadAllText("Assets/_GAME/Editor/RouteRebalancePlan.json"));
        try {
            foreach(var levelPlan in plan["levels"])
            {
                int level=(int)levelPlan["level"];
                foreach(var wp in levelPlan["waves"])
                {
                    int w=(int)wp["wave"];
                    var data=AssetDatabase.LoadAssetAtPath<WaveData>($"Assets/_GAME/Data/Levels/BG{level}/Wave_BG{level}_{w:00}.asset");
                    var groups=wp["groups"].Select(g=>new WaveGroup {enemyId=(string)g["enemyId"],routeId=(string)g["routeId"],count=(int)g["count"],interval=(float)g["interval"],delayBeforeGroup=(float)g["delayBeforeGroup"]}).ToArray();
                    foreach(string id in new[]{"normal","runner","armored","boss"})
                        if(data.GetGroups().Where(g=>g.enemyId==id).Sum(g=>g.count)!=groups.Where(g=>g.enemyId==id).Sum(g=>g.count))throw new Exception("Quota changed: "+level+" W"+w+" "+id);
                    Undo.RecordObject(data,"Adapt waves to authored routes");data.groups=groups;EditorUtility.SetDirty(data);
                }
                var sc=EditorSceneManager.OpenScene($"Assets/_GAME/Scenes/Level{level:00}.unity");
                var routes=UnityEngine.Object.FindObjectsByType<SplineContainer>(FindObjectsSortMode.None).OrderBy(r=>r.name).ToArray();
                var waves=UnityEngine.Object.FindFirstObjectByType<WaveManager>();
                var so=new SerializedObject(waves);var bindings=so.FindProperty("routes");bindings.arraySize=routes.Length;
                for(int i=0;i<routes.Length;i++){var b=bindings.GetArrayElementAtIndex(i);b.FindPropertyRelative("routeId").stringValue="route_"+(char)('a'+i);b.FindPropertyRelative("container").objectReferenceValue=routes[i];}
                so.ApplyModifiedProperties();
                var hud=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();
                var feedback=hud.GetComponent<LevelFeedback>();
                var fs=new SerializedObject(feedback);var placements=fs.FindProperty("routeWarningOffsets");
                var oldWarnings=UnityEngine.Object.FindObjectsByType<WaveEntryWarning>(FindObjectsInactive.Include,FindObjectsSortMode.None).OrderBy(w=>w.name).ToArray();
                if(oldWarnings.Length==0)throw new Exception("Existing warning template missing.");
                bool grouped=level==5||level==8;placements.arraySize=grouped?1:routes.Length;
                while(oldWarnings.Length<placements.arraySize)
                {
                    var clone=UnityEngine.Object.Instantiate(oldWarnings[0],oldWarnings[0].transform.parent);
                    clone.name="IncomingWaveWarning_"+(char)('A'+oldWarnings.Length);
                    oldWarnings=oldWarnings.Concat(new[]{clone}).ToArray();
                }
                var canvas=(Canvas)fs.FindProperty("warningCanvas").objectReferenceValue;
                var camera=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).Single(c=>c.CompareTag("MainCamera"));
                Canvas.ForceUpdateCanvases();
                for(int i=0;i<placements.arraySize;i++)
                {
                    var placement=placements.GetArrayElementAtIndex(i);var marker=oldWarnings[i];marker.gameObject.SetActive(true);
                    placement.FindPropertyRelative("route").objectReferenceValue=routes[i];
                    placement.FindPropertyRelative("alternateRoute").objectReferenceValue=grouped?routes[1]:null;
                    placement.FindPropertyRelative("warning").objectReferenceValue=marker;
                    var extra=placement.FindPropertyRelative("additionalRoutes");extra.arraySize=grouped&&routes.Length>2?routes.Length-2:0;
                    for(int e=0;e<extra.arraySize;e++)extra.GetArrayElementAtIndex(e).objectReferenceValue=routes[e+2];
                    var ws=new SerializedObject(marker);ws.FindProperty("useScenePosition").boolValue=true;ws.ApplyModifiedProperties();
                    var rt=(RectTransform)marker.transform;var parent=(RectTransform)rt.parent;
                    // Avoid a cached Camera.main/projection matrix while several scenes are opened in one editor call.
                    var entry=camera.transform.InverseTransformPoint((Vector3)routes[i].EvaluatePosition(0));
                    float pixelsPerUnit=parent.rect.height/(2*camera.orthographicSize);
                    Vector2 offset=level==5?new Vector2(125,-230):level==6?(i==0?new Vector2(110,0):new Vector2(130,-90)):level==7?(i==0?new Vector2(0,145):new Vector2(-145,-50)):level==8?new Vector2(-140,65):(i==0?new Vector2(-145,45):new Vector2(0,-270));
                    var position=new Vector2(entry.x,entry.y)*pixelsPerUnit+offset;
                    position.x=Mathf.Clamp(position.x,parent.rect.xMin+100,parent.rect.xMax-100);position.y=Mathf.Clamp(position.y,parent.rect.yMin+100,parent.rect.yMax-150);
                    var rectState=new SerializedObject(rt);
                    rectState.FindProperty("m_AnchorMin").vector2Value=new Vector2(.5f,.5f);
                    rectState.FindProperty("m_AnchorMax").vector2Value=new Vector2(.5f,.5f);
                    rectState.FindProperty("m_AnchoredPosition").vector2Value=position;
                    rectState.ApplyModifiedPropertiesWithoutUndo();
                    if(grouped&&routes.Length>2)
                    {
                        var label=(UnityEngine.UI.Text)ws.FindProperty("routeLabel").objectReferenceValue;
                        if(label!=null){label.fontSize=22;label.rectTransform.sizeDelta=new Vector2(180,35);Record(label);Record(label.rectTransform);}
                    }
                    Record(marker);Record(rt);Record(marker.gameObject);
                }
                for(int i=placements.arraySize;i<oldWarnings.Length;i++){oldWarnings[i].gameObject.SetActive(false);Record(oldWarnings[i].gameObject);}
                fs.ApplyModifiedProperties();
                foreach(var point in UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None))
                    if(point.rallyAnchor!=null)
                    {
                        var nearest=routes.SelectMany(r=>Enumerable.Range(0,2001).Select(i=>(Vector3)r.EvaluatePosition(i/2000f))).OrderBy(v=>(v-point.AnchorPosition).sqrMagnitude).First();
                        Undo.RecordObject(point.rallyAnchor,"Align rally with authored road");point.rallyAnchor.position=nearest;
                        Record(point.rallyAnchor);
                    }
                EditorSceneManager.MarkSceneDirty(sc);EditorSceneManager.SaveScene(sc);
            }
            AssetDatabase.SaveAssets();
        } finally {EditorSceneManager.OpenScene(original);}
        return "Applied route bindings, warning entries, rally alignment and 50 wave schedules; preserved authored road/build geometry, prices, gold and enemy totals.";
    }
}
