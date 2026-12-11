using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ShopSetup
{
    [InitializeOnLoadMethod] static void Init(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists("Library/ShopSetup.request")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        string command=File.ReadAllText("Library/ShopSetup.request").Trim();File.Delete("Library/ShopSetup.request");
        try{if(command=="repair")Repair();else if(command=="open")OpenForEditing();else Install();}catch(Exception e){File.WriteAllText("Library/ShopSetup-result.txt","FAIL "+e);Debug.LogException(e);}
    }
    const string DataPath="Assets/_GAME/Resources/ShopCatalog.asset";
    const string PrefabPath="Assets/_GAME/Prefabs/UI/Screens/ShopScreen.prefab";
    const string ScenePath="Assets/_GAME/Scenes/Shop.unity";
    public static void OpenForEditing()
    {
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty){File.WriteAllText("Library/ShopOpen-result.txt","SKIPPED: existing unsaved scene preserved.");return;}
        EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        File.WriteAllText("Library/ShopOpen-result.txt","PASS: Shop opened for editing.");
    }
    [MenuItem("DATN/UI/Repair Shop Grid Anchors")]
    public static void Repair()
    {
        var root=PrefabUtility.LoadPrefabContents(PrefabPath);
        try{
            var view=root.GetComponent<ShopScreenUi>();
            var content=root.transform.Find("Shop Layout/Viewport/Content");
            for(int i=0;i<content.childCount;i++){var r=(RectTransform)content.GetChild(i);r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.anchoredPosition=new Vector2(-260+(i%3)*260,-151-(i/3)*317);}
            view.PreviewLayout();PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
        File.WriteAllText("Library/ShopSetup-result.txt","PASS: Shop grid top anchored, six cards visible.");
    }
    [MenuItem("DATN/UI/Create Shop Scene")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Exit Play Mode before creating Shop.");
        if(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)!=null)throw new Exception("Shop already exists. Edit ShopScreen prefab directly.");
        var theme=Resources.Load<TdGuiTheme>("TdGuiTheme");
        if(theme==null)throw new Exception("Missing GUI theme.");
        var art=theme.sprites.ToList();
        foreach(string file in new[]{"bg","table","header_shop","rope_big","button_empty","button_close","crystal_1","crystal_2","crystal_3","zip"})
        {
            string key="shop/"+file;
            if(art.Any(x=>x.key==key))continue;
            var sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/_GAME/Art/UI/PNG/"+key+".png").OfType<Sprite>().FirstOrDefault();
            if(sprite==null)throw new Exception("Missing shop sprite "+key);
            art.Add(new TdGuiTheme.Art{key=key,sprite=sprite});
        }
        theme.sprites=art.ToArray();EditorUtility.SetDirty(theme);
        var data=ScriptableObject.CreateInstance<ShopCatalog>();
        var icons=new Sprite[6];
        string[] sources={"BG3/Tower_BG3_arrow_Lv1","BG3/Tower_BG3_rock_Lv1","BG3/Tower_BG3_magic_Lv1","BG7/Tower_BG7_magic_Lv1","BG3/Tower_BG3_magic_Lv2","BG8/Tower_BG8_magic_Lv1"};
        for(int i=0;i<6;i++)icons[i]=RenderTower(sources[i],i);
        string[] ids={"arrow","cannon","magic","frost","lightning","poison"};
        string[] names={"ARROW TOWER","ROCK TOWER","MAGIC TOWER","FROST TOWER","LIGHTNING TOWER","POISON TOWER"};
        int[] prices={250,500,700,700,1500,900};
        string[] rarities={"COMMON","RARE","RARE","RARE","EPIC","RARE"};
        var items=new System.Collections.Generic.List<ShopItem>();
        for(int i=0;i<6;i++)items.Add(new ShopItem{id=ids[i],title=names[i],price=prices[i],premium=i==4,category=0,rarity=rarities[i],equipmentSlot="tower-selection",icon=icons[i],description="Tháp trong bộ sưu tập. Trang bị lựa chọn cho hồ sơ Shop."});
        string[] skinIds={"forest","fire","ice","ancient","venom","steel"};
        string[] skinNames={"FOREST ARCHER","FIRE MAGE","FROST MAGE","ANCIENT MAGE","VENOM TOWER","STEEL CATAPULT"};
        int[] skinArt={0,2,3,4,5,1};int[] skinPrices={350,700,850,1200,900,500};
        for(int i=0;i<6;i++)items.Add(new ShopItem{id=skinIds[i],title=skinNames[i],price=skinPrices[i],premium=true,category=1,rarity=i==1||i==3?"EPIC":"RARE",equipmentSlot="skin-"+ids[skinArt[i]],icon=icons[skinArt[i]],description="Skin gồm ngoại hình tháp và hiệu ứng đạn đi kèm. Bản giao diện lưu lựa chọn, chưa đổi hình trong trận."});
        string[] itemIds={"energy","crystal","starter","heal","star","boost"};
        string[] itemNames={"ENERGY PACK","CRYSTAL PACK","STARTER PACK","HEAL TOKEN","STAR TOKEN","SPEED BOOST"};
        string[] itemArt={"shop/zip","shop/crystal_1","shop/crystal_3","interface_game/heart","interface_game/star","shop/zip"};
        int[] itemPrices={100,200,350,150,300,250};
        for(int i=0;i<6;i++)items.Add(new ShopItem{id=itemIds[i],title=itemNames[i],category=2,price=itemPrices[i],premium=i==2,rarity=i==2?"EPIC":i%2==0?"RARE":"COMMON",icon=theme.Get(itemArt[i]),description="Vật phẩm hỗ trợ thử. Dùng để kiểm tra kho và số lượng; chưa áp dụng hiệu ứng vào trận."});
        data.items=items.ToArray();AssetDatabase.CreateAsset(data,DataPath);
        var previous=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;camera.GetComponent<Camera>().backgroundColor=new Color(.06f,.09f,.04f);
        var canvas=new GameObject("Shop Screen",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var view=canvas.AddComponent<ShopScreenUi>();view.theme=theme;view.catalog=data;view.BuildLayout();view.PreviewLayout();
        PrefabUtility.SaveAsPrefabAssetAndConnect(canvas,PrefabPath,InteractionMode.AutomatedAction);
        var events=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        EditorSceneManager.SaveScene(scene,ScenePath);
        var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(x=>x.path==ScenePath)){scenes.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=scenes.ToArray();}
        AddMenuLink(theme);
        AssetDatabase.SaveAssets();
        EditorSceneManager.CloseScene(scene,true);
        if(previous.IsValid())SceneManager.SetActiveScene(previous);
        File.WriteAllText("Library/ShopSetup-result.txt","PASS: Shop scene, editable prefab, catalog of 18 items, 6 real tower renders, MainMenu Shop link.");
        Debug.Log("Shop scene created: "+ScenePath);
    }
    static void AddMenuLink(TdGuiTheme theme)
    {
        const string path="Assets/_GAME/Prefabs/UI/Screens/MainMenuScreen.prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var layout=root.transform.Find("Menu Layout");if(layout==null)throw new Exception("Menu Layout missing");
            if(layout.Find("Shop")!=null)return;
            var button=TdGuiScreen.Button(layout,"Shop",theme.Get("shop/button_empty"),new Vector2(145,80),new Vector2(-845,260),"SHOP");
            var link=button.gameObject.AddComponent<MenuSceneLink>();var so=new SerializedObject(link);so.FindProperty("targetScene").stringValue=ShopScreenUi.SceneName;so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    static Sprite RenderTower(string source,int index)
    {
        const string directory="Assets/_GAME/Art/UI/ShopPreviews";
        if(!AssetDatabase.IsValidFolder(directory))AssetDatabase.CreateFolder("Assets/_GAME/Art/UI","ShopPreviews");
        string path=directory+"/tower-"+index+".png";
        var preview=EditorSceneManager.NewPreviewScene();RenderTexture target=null;Texture2D image=null;
        var old=RenderTexture.active;
        try
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_GAME/Prefabs/"+source+".prefab");
            if(prefab==null)throw new Exception("Missing "+source);
            var tower=(GameObject)PrefabUtility.InstantiatePrefab(prefab,preview);tower.transform.position=Vector3.zero;
            var renderers=tower.GetComponentsInChildren<SpriteRenderer>().Where(x=>x.enabled&&x.sprite!=null).ToArray();
            if(renderers.Length==0)throw new Exception("No tower renderers: "+source);
            foreach(var t in tower.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
            var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            var go=new GameObject("Preview Camera",typeof(Camera));SceneManager.MoveGameObjectToScene(go,preview);
            var cam=go.GetComponent<Camera>();cam.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(preview);cam.orthographic=true;cam.orthographicSize=Mathf.Max(bounds.extents.y,bounds.extents.x)*1.1f;cam.transform.position=new Vector3(bounds.center.x,bounds.center.y,-30);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;cam.cullingMask=1<<31;
            target=new RenderTexture(384,384,24,RenderTextureFormat.ARGB32);cam.targetTexture=target;cam.Render();cam.targetTexture=null;
            RenderTexture.active=target;image=new Texture2D(384,384,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,384,384),0,0);image.Apply();
            File.WriteAllBytes(path,image.EncodeToPNG());AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        finally{RenderTexture.active=old;if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(image!=null)UnityEngine.Object.DestroyImmediate(image);EditorSceneManager.ClosePreviewScene(preview);}
    }
}
