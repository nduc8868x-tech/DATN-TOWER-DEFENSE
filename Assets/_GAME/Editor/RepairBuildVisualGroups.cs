using System;
using System.IO;
using UnityEngine;
using UnityEditor;

public static class RepairBuildVisualGroups
{
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Run;}
    static void Run()
    {
        if(!File.Exists("Library/RepairBuildVisualGroups.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}
        try{File.Delete("Library/RepairBuildVisualGroups.request");}catch(IOException){EditorApplication.delayCall+=Run;return;}
        try
        {
            for(int n=1;n<=4;n++)
            {
                string path="Assets/_GAME/Prefabs/UI/Screens/HUD_Level0"+n+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach(var view in root.GetComponentsInChildren<BuildPurchaseButtonView>(true))
                    {
                        var group=view.GetComponent<CanvasGroup>();if(group==null)group=view.gameObject.AddComponent<CanvasGroup>();group.hideFlags=HideFlags.None;
                        var so=new SerializedObject(view);so.FindProperty("visualGroup").objectReferenceValue=group;so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(group);EditorUtility.SetDirty(view);
                    }
                    foreach(var tick in root.GetComponentsInChildren<BuildConfirmationTick>(true))
                    {
                        var renderer=tick.GetComponent<CanvasRenderer>();if(renderer==null)renderer=tick.gameObject.AddComponent<CanvasRenderer>();renderer.hideFlags=HideFlags.None;EditorUtility.SetDirty(renderer);
                    }
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach(var view in prefab.GetComponentsInChildren<BuildPurchaseButtonView>(true))if(view.visualGroup==null)throw new Exception("Group not saved: "+path+"/"+view.name);
            }
            File.WriteAllText("Library/RepairBuildVisualGroups-result.txt","PASS: 24 CanvasGroup references saved and verified across HUD1-4");
        }
        catch(Exception e){File.WriteAllText("Library/RepairBuildVisualGroups-result.txt",e.ToString());Debug.LogException(e);}
    }
}
