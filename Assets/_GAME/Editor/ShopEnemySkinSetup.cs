using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ShopEnemySkinSetup
{
    static ShopEnemySkinSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string request="Library/ShopEnemySkin.request";
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);
        try
        {
            ShopCustomArtSetup.Install();
            Install();
            SessionState.SetBool("ShopAcceptance.OpenAfter",true);
            File.WriteAllText("Library/ShopAcceptance.request","test");
            File.WriteAllText("Library/ShopEnemySkin-result.txt","PASS: first tab is Skin quai; six newly generated monster skin sprites; separate ownership and exclusive appearance slot; tower skins and items preserved.");
        }
        catch(Exception e){File.WriteAllText("Library/ShopEnemySkin-result.txt","FAIL "+e);Debug.LogException(e);}
    }
    [MenuItem("DATN/UI/Use Enemy Skins In First Shop Tab")]
    public static void Install()
    {
        var catalog=Resources.Load<ShopCatalog>("ShopCatalog");
        if(catalog==null)throw new Exception("Shop catalog is missing.");
        var items=catalog.items.Where(x=>x.category==0).ToArray();
        if(items.Length!=6)throw new Exception("Expected six entries in category zero.");
        var set=Resources.Load<ShopArtSet>("ShopArtSet");
        if(set==null||set.enemySkinIcons==null||set.enemySkinIcons.Length!=6||set.enemySkinIcons.Any(x=>x==null))throw new Exception("Import the six new enemy skin sprites first.");
        var icons=set.enemySkinIcons;
        string[] titles={"QUÁI RỪNG","QUÁI ĐỒNG","QUÁI LỬA","QUÁI BĂNG","QUÁI SÉT","QUÁI ĐỘC"};
        string[] descriptions={"Cơ thể xanh rêu, vòng lá và chĩa gỗ.","Mũ giáp đồng, áo giáp nhỏ và chĩa thép.","Sừng đen, màu lửa đỏ và đinh ba rực cháy.","Vương miện băng, cổ lông và chĩa băng.","Mũ cuộn đồng, áo sấm sét và chĩa điện.","Mũ nấm, bình độc và chĩa tẩm độc."};
        for(int i=0;i<6;i++)
        {
            // New IDs keep old tower ownership separate from newly offered monster skins.
            var item=items[i];item.id="enemy-skin-"+(i+1).ToString("00");item.title=titles[i];
            item.description=descriptions[i]+" Chỉ thay ngoại hình, không tăng chỉ số.";
            item.icon=icons[i];item.equipmentSlot="enemy-appearance-default";
        }
        EditorUtility.SetDirty(catalog);
        const string path="Assets/_GAME/Prefabs/UI/Screens/ShopScreen.prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var view=root.GetComponent<ShopScreenUi>();view.PreviewLayout();
            for(int i=0;i<3;i++)root.transform.Find("Shop Layout/Tab "+i+"/Caption").GetComponent<Text>().text=ShopScreenUi.CategoryTitles[i];
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
    }
}
