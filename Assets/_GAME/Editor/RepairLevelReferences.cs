using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class RepairLevelReferences
{
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Run;}
    static void Run()
    {
        if(!File.Exists("Library/RepairLevelReferences.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}
        File.Delete("Library/RepairLevelReferences.request");var report=new List<string>();
        try
        {
            foreach(string spec in new[]{"BG3/barracks/1","BG3/barracks/2","BG4/barracks/1","BG4/magic/1"})
            {
                var a=spec.Split('/');string path="Assets/_GAME/Prefabs/"+a[0]+"/Tower_"+a[0]+"_"+a[1]+"_Lv"+a[2]+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var body=root.GetComponentsInChildren<SpriteRenderer>(true).Single(x=>x.name=="Body");
                    foreach(var component in root.GetComponents<Component>().Where(x=>x is Tower||x is BarracksCombat))
                    {var so=new SerializedObject(component);so.FindProperty("body").objectReferenceValue=body;so.ApplyModifiedPropertiesWithoutUndo();}
                    PrefabUtility.SaveAsPrefabAsset(root,path);report.Add("RESTORED Body | "+path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            const string scenePath="Assets/_GAME/Scenes/Level03.unity";
            var scene=SceneManager.GetSceneByPath(scenePath);bool opened=!scene.IsValid()||!scene.isLoaded;
            if(opened)scene=EditorSceneManager.OpenScene(scenePath,OpenSceneMode.Additive);
            try
            {
                var roots=scene.GetRootGameObjects();var paths=roots.SelectMany(x=>x.GetComponentsInChildren<SplineContainer>(true)).ToArray();
                var aa=paths.Single(x=>x.name=="Spline A");var bb=paths.Single(x=>x.name=="Spline B");
                string geometry=string.Join("\n",paths.Select(EditorJsonUtility.ToJson));
                var wm=roots.SelectMany(x=>x.GetComponentsInChildren<WaveManager>(true)).Single();
                var so=new SerializedObject(wm);var routes=so.FindProperty("routes");
                for(int i=0;i<routes.arraySize;i++)
                {var r=routes.GetArrayElementAtIndex(i);string id=r.FindPropertyRelative("routeId").stringValue;if(id!="route_a"&&id!="route_b")throw new Exception("Unknown route "+id);r.FindPropertyRelative("container").objectReferenceValue=id=="route_a"?aa:bb;}
                so.ApplyModifiedPropertiesWithoutUndo();
                var feedback=roots.SelectMany(x=>x.GetComponentsInChildren<LevelFeedback>(true)).Single();so=new SerializedObject(feedback);var warnings=so.FindProperty("routeWarningOffsets");
                if(warnings.arraySize!=2)throw new Exception("Expected 2 warning placements");
                warnings.GetArrayElementAtIndex(0).FindPropertyRelative("route").objectReferenceValue=aa;warnings.GetArrayElementAtIndex(1).FindPropertyRelative("route").objectReferenceValue=bb;so.ApplyModifiedPropertiesWithoutUndo();
                if(geometry!=string.Join("\n",paths.Select(EditorJsonUtility.ToJson)))throw new Exception("Spline geometry changed");
                EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save Level03");
                report.Add("RESTORED Level03 route_a -> Spline A, route_b -> Spline B; warning routes restored; spline geometry unchanged");
            }
            finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
            AssetDatabase.SaveAssets();LevelReferenceAudit.Audit();report.Add("Re-ran full reference audit");
            File.WriteAllLines("Library/RepairLevelReferences-result.txt",report);
        }
        catch(Exception e){report.Add("FAIL "+e);File.WriteAllLines("Library/RepairLevelReferences-result.txt",report);Debug.LogException(e);}
    }
}
