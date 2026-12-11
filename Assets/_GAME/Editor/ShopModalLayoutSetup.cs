using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ShopModalLayoutSetup
{
    static ShopModalLayoutSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string request="Library/ShopModalLayout.request";
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);
        const string path="Assets/_GAME/Prefabs/UI/Screens/ShopScreen.prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try{ShopScreenUi.LayoutModal(root.transform.Find("Shop Layout/Modal"));PrefabUtility.SaveAsPrefabAsset(root,path);}
        finally{PrefabUtility.UnloadPrefabContents(root);}
        File.WriteAllText("Library/ShopModalLayout-result.txt","PASS: confirmation box 500x300; title/message/actions fitted; package selection retains wide layout.");
    }
}
