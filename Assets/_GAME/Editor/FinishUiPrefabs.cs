using System;
using System.IO;
using UnityEngine;
using UnityEditor;

public static class FinishUiPrefabs
{
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Run;}
    static void Run()
    {
        if(!File.Exists("Library/FinishUiPrefabs.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}
        try{File.Delete("Library/FinishUiPrefabs.request");}catch(IOException){EditorApplication.delayCall+=Run;return;}
        const string path="Assets/_GAME/Prefabs/UI/Screens/RegistrationScreen.prefab";
        try
        {
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var form=root.GetComponentInChildren<LocalProfileForm>(true);
                if(form.status==null)
                {
                    var button=(RectTransform)form.save.transform;
                    var text=TdGuiScreen.Label(button.parent,"Profile Status","",new Vector2(700,55),button.anchoredPosition+Vector2.down*(button.sizeDelta.y*.5f+32),23);
                    form.status=text;EditorUtility.SetDirty(form);PrefabUtility.SaveAsPrefabAsset(root,path);
                }
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            File.WriteAllText("Library/FinishUiPrefabs-result.txt","PASS Registration status label assigned");
        }
        catch(Exception e){File.WriteAllText("Library/FinishUiPrefabs-result.txt",e.ToString());Debug.LogException(e);}
    }
}
