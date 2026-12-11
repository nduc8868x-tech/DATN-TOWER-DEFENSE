using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class ShopCustomArtSetup
{
    const string Folder="Assets/_GAME/Art/UI/ShopCustom/";
    const string SetPath="Assets/_GAME/Resources/ShopArtSet.asset";
    [InitializeOnLoadMethod] static void Init(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists("Library/ShopCustomArt.request")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete("Library/ShopCustomArt.request");
        try{Install();File.WriteAllText("Library/ShopCustomArt-result.txt","PASS: custom board, card/preview/paper, blank buttons/counters/ribbons, SHOP title and 6 new skin sprites.");}
        catch(Exception e){File.WriteAllText("Library/ShopCustomArt-result.txt","FAIL "+e);Debug.LogException(e);}
    }
    [MenuItem("DATN/UI/Apply Custom Shop Art")]
    public static void Install()
    {
        var set=AssetDatabase.LoadAssetAtPath<ShopArtSet>(SetPath);
        if(set==null){set=ScriptableObject.CreateInstance<ShopArtSet>();AssetDatabase.CreateAsset(set,SetPath);}
        var board=Load("board.png");set.board=Slice(set,board,"Board",new RectInt(0,0,board.width,board.height));
        var money=Load("currencies.png");
        set.blueCurrency=Slice(set,money,"Blue Currency",new RectInt(0,0,money.width/2,money.height));
        set.premiumCurrency=Slice(set,money,"Premium Currency",new RectInt(money.width/2,0,money.width/2,money.height));
        var nav=Load("navigation.png");
        set.backButton=Slice(set,nav,"Back",new RectInt(0,0,nav.width/2,nav.height));
        set.closeButton=Slice(set,nav,"Close",new RectInt(nav.width/2,0,nav.width/2,nav.height));
        var title=Load("header.png");set.header=Slice(set,title,"Header",new RectInt(0,0,title.width,title.height));
        var kit=Load("ui-kit.png");
        var pieces=new Sprite[9];string[] names={"Item Card","Preview Frame","Description Panel","Button","Selected Button","Counter","Common Ribbon","Rare Ribbon","Epic Ribbon"};
        for(int row=0;row<3;row++)for(int col=0;col<3;col++)
        {
            int i=row*3+col;
            int[] top={0,Mathf.RoundToInt(kit.height*.44f),Mathf.RoundToInt(kit.height*.72f),kit.height};
            pieces[i]=Slice(set,kit,names[i],new RectInt(col*kit.width/3,kit.height-top[row+1],kit.width/3,top[row+1]-top[row]));
        }
        set.itemCard=pieces[0];set.previewFrame=pieces[1];set.descriptionPanel=pieces[2];set.button=pieces[3];set.selectedButton=pieces[4];set.counter=pieces[5];set.rarityRibbons=pieces.Skip(6).ToArray();
        var skins=Load("skin-atlas.png");set.skinIcons=new Sprite[6];
        string[] skinNames={"Forest Archer","Bronze Cannon","Inferno Archer","Frost Tower","Lightning Tower","Poison Tower"};
        for(int row=0;row<2;row++)for(int col=0;col<3;col++)set.skinIcons[row*3+col]=Slice(set,skins,skinNames[row*3+col],new RectInt(col*skins.width/3,(1-row)*skins.height/2,skins.width/3,skins.height/2));
        if(File.Exists(Folder+"enemy-skin-atlas.png"))
        {
            var enemies=Load("enemy-skin-atlas.png");set.enemySkinIcons=new Sprite[6];
            string[] enemyNames={"Forest Monster","Bronze Monster","Fire Monster","Frost Monster","Thunder Monster","Poison Monster"};
            for(int row=0;row<2;row++)for(int col=0;col<3;col++)set.enemySkinIcons[row*3+col]=Slice(set,enemies,enemyNames[row*3+col],new RectInt(col*enemies.width/3,(1-row)*enemies.height/2,enemies.width/3,enemies.height/2));
        }
        EditorUtility.SetDirty(set);
        var catalog=Resources.Load<ShopCatalog>("ShopCatalog");
        int[] map={0,2,3,4,5,1};
        string[] titles={"FOREST ARCHER","INFERNO ARCHER","FROST TOWER","LIGHTNING TOWER","POISON TOWER","BRONZE CANNON"};
        var skinItems=catalog.items.Where(x=>x.category==1).ToArray();
        string[] slots={"skin-arrow","skin-arrow","skin-frost","skin-lightning","skin-poison","skin-cannon"};
        string[] descriptions={
            "Nỏ rừng cổ, cờ xanh và dây leo phủ quanh chân tháp.",
            "Nỏ vàng, cờ lửa đỏ và hai ngọn đuốc. Hiệu ứng đạn đi cùng skin.",
            "Tháp pha lê băng xanh với tuyết phủ và cờ hoa tuyết.",
            "Cuộn dây vàng, tia điện tím và huy hiệu sấm sét.",
            "Vạc độc xanh, ống đồng và cờ đầu lâu.",
            "Pháo bọc đồng, đai thép và giáp bảo vệ chân tháp."
        };
        for(int i=0;i<skinItems.Length&&i<6;i++){skinItems[i].icon=set.skinIcons[map[i]];skinItems[i].title=titles[i];skinItems[i].equipmentSlot=slots[i];skinItems[i].description=descriptions[i];}
        // The third card in Towers is a featured skin, as in the approved reference.
        EditorUtility.SetDirty(catalog);
        const string path="Assets/_GAME/Prefabs/UI/Screens/ShopScreen.prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var view=root.GetComponent<ShopScreenUi>();view.artSet=set;
            view.headingFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Examples & Extras/Fonts/Oswald-Bold.ttf");
            view.readingFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Examples & Extras/Fonts/Roboto-Bold.ttf");
            var content=root.transform.Find("Shop Layout/Viewport/Content");
            for(int i=0;i<content.childCount;i++){var r=(RectTransform)content.GetChild(i);r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.anchoredPosition=new Vector2(-260+(i%3)*260,-151-(i/3)*317);}
            view.PreviewLayout();
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
        var live=new System.Collections.Generic.HashSet<Sprite>(new[]{set.board,set.header,set.itemCard,set.previewFrame,set.descriptionPanel,set.button,set.selectedButton,set.counter,set.blueCurrency,set.premiumCurrency,set.backButton,set.closeButton});
        foreach(var sprite in set.rarityRibbons)live.Add(sprite);
        foreach(var sprite in set.skinIcons)live.Add(sprite);
        if(set.enemySkinIcons!=null)foreach(var sprite in set.enemySkinIcons)live.Add(sprite);
        foreach(var sprite in AssetDatabase.LoadAllAssetsAtPath(SetPath).OfType<Sprite>().ToArray())
            if(!live.Contains(sprite))UnityEngine.Object.DestroyImmediate(sprite,true);
        AssetDatabase.SaveAssets();
    }
    static Texture2D Load(string file)
    {
        string path=Folder+file;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        if(importer==null)throw new Exception("Missing custom art "+file);
        importer.isReadable=true;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Sprite Slice(ShopArtSet set,Texture2D texture,string name,RectInt region)
    {
        var pixels=texture.GetPixels32();int minX=region.xMax,minY=region.yMax,maxX=-1,maxY=-1;
        for(int y=region.yMin;y<region.yMax;y++)for(int x=region.xMin;x<region.xMax;x++)
        {
            if(pixels[y*texture.width+x].a<38)continue;
            minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);
        }
        if(maxX<minX)throw new Exception("No alpha content in "+name);
        minX=Math.Max(region.xMin,minX-2);minY=Math.Max(region.yMin,minY-2);maxX=Math.Min(region.xMax-1,maxX+2);maxY=Math.Min(region.yMax-1,maxY+2);
        var sprite=Sprite.Create(texture,new Rect(minX,minY,maxX-minX+1,maxY-minY+1),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,set);return sprite;
    }
}
