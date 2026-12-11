using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Explicit one-shot editor request to apply the completed art set and run acceptance.</summary>
[InitializeOnLoad]
public static class ShopFinalize
{
    static ShopFinalize(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string request="Library/ShopFinalize.request";
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);
        try
        {
            ShopCustomArtSetup.Install();
            if(File.Exists("Assets/_GAME/Art/UI/ShopCustom/enemy-skin-atlas.png"))ShopEnemySkinSetup.Install();
            SessionState.SetBool("ShopAcceptance.OpenAfter",true);
            File.WriteAllText("Library/ShopAcceptance.request","test");
            File.WriteAllText("Library/ShopFinalize-result.txt","PASS: final art imported; acceptance queued.");
        }
        catch(Exception e){File.WriteAllText("Library/ShopFinalize-result.txt","FAIL "+e);Debug.LogException(e);}
    }
}
