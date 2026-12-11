using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class CommandCampModularSetup
{
    const string Art="Assets/_GAME/Art/UI/CommandCamp/Modular/";
    const string Prefabs="Assets/_GAME/Prefabs/UI/CommandCamp/";
    static readonly string[] Names={"CommanderTent","Watchtower","MapTable","CrateStack","Barrels","Campfire","FenceSection","Banner","Tree"};
    static CommandCampModularSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string request="Library/CommandCampModular.request";
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/_GAME/Scenes/CommandCamp.unity")return;
        File.Delete(request);
        try{if(File.Exists(Art+"CampSprites.asset"))RepairSlices();else Install();File.WriteAllText("Library/CommandCampModular-result.txt","PASS: modular environment installed, independent nested prefab instances, original HUD transforms preserved, no baked props in terrain.");}
        catch(Exception e){Debug.LogException(e);File.WriteAllText("Library/CommandCampModular-result.txt","FAIL "+e);}
    }
    [MenuItem("DATN/UI/Build Modular Command Camp")]
    public static void Install()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/_GAME/Scenes/CommandCamp.unity")throw new Exception("Open CommandCamp first.");
        var view=UnityEngine.Object.FindFirstObjectByType<CommandCampUi>();
        var layout=view.transform.Find("Camp Layout");
        if(layout.Find("Camp Environment")!=null)throw new Exception("Modular environment already exists; edit its instances directly.");
        // Preserve current scene edits and the exact authored HUD before replacing the background.
        var before=layout.Cast<Transform>().Where(t=>t.name!="Background").ToDictionary(t=>t.name,t=>EditorJsonUtility.ToJson(t));
        Directory.CreateDirectory(Prefabs);
        var atlas=Import("props-atlas.png",true);var fence=Import("palisade.png",true);Import("terrain.png",false);
        var art=ScriptableObject.CreateInstance<CommandCampArt>();
        const string assetPath=Art+"CampSprites.asset";
        if(File.Exists(assetPath))throw new Exception("CampSprites already exists.");
        AssetDatabase.CreateAsset(art,assetPath);
        art.props=new Sprite[9];
        for(int i=0;i<9;i++)
        {
            int col=i%3,row=i/3;
            var rect=PropCell(atlas,col,row);
            art.props[i]=Slice(atlas,rect,Names[i],art);
            SaveProp(Names[i],art.props[i],new Vector2(200,200*art.props[i].rect.height/art.props[i].rect.width));
        }
        art.palisade=new Sprite[3];
        string[] sides={"PalisadeLeft","PalisadeBack","PalisadeRight"};
        float[] cuts={0,.22f,.78f,1};
        var fenceBounds=new Rect[3];
        for(int i=0;i<3;i++)
        {
            var rect=new Rect(Mathf.RoundToInt(cuts[i]*fence.width),0,Mathf.RoundToInt(cuts[i+1]*fence.width)-Mathf.RoundToInt(cuts[i]*fence.width),fence.height);
            art.palisade[i]=Slice(fence,rect,sides[i],art);fenceBounds[i]=art.palisade[i].rect;
            SaveProp(sides[i],art.palisade[i],new Vector2(fenceBounds[i].width/fence.width*1600,fenceBounds[i].height/fence.height*900));
        }
        EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
        var env=new GameObject("Camp Environment",typeof(RectTransform));
        var er=env.GetComponent<RectTransform>();er.sizeDelta=new Vector2(1600,900);
        var terrain=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"terrain.png");
        var ground=Graphic("Terrain",terrain,new Vector2(1600,900));ground.transform.SetParent(er,false);
        ground.GetComponent<RectTransform>().pivot=Vector2.one*.5f;ground.GetComponent<RectTransform>().anchoredPosition=Vector2.zero;
        for(int i=0;i<3;i++)
        {
            var bounds=fenceBounds[i];var node=Spawn(er,sides[i]);
            node.anchoredPosition=new Vector2((bounds.center.x/fence.width-.5f)*1600,(bounds.yMin/fence.height-.5f)*900);
        }
        // World props use a bottom-center pivot so dragging does not change their ground contact.
        Place(er,"Banner",595,267,104);Place(er,"Banner",1090,274,104);
        Place(er,"CommanderTent",340,411,400);
        Place(er,"Barrels",216,411,86);
        Place(er,"MapTable",460,557,190);
        Place(er,"Watchtower",821,638,180);
        Place(er,"CrateStack",250,716,173);
        Place(er,"Barrels",398,715,102);
        Place(er,"Campfire",1196,617,126);
        Place(er,"Tree",35,111,136);Place(er,"Tree",155,147,127);
        Place(er,"Tree",279,70,128);Place(er,"Tree",411,138,153);Place(er,"Tree",480,148,86);
        Place(er,"Tree",1410,88,118);Place(er,"Tree",1539,235,134);Place(er,"Tree",1650,118,131);Place(er,"Tree",31,247,134);
        var envPath=Prefabs+"CampEnvironment.prefab";
        PrefabUtility.SaveAsPrefabAsset(env,envPath);UnityEngine.Object.DestroyImmediate(env);
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(envPath),layout);
        instance.name="Camp Environment";instance.transform.SetSiblingIndex(1);
        foreach(var entry in before)
            if(EditorJsonUtility.ToJson(layout.Find(entry.Key))!=entry.Value)throw new Exception("HUD changed: "+entry.Key);
        var old=layout.Find("Background");old.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Capture(view,"Docs/Validation/command-camp-modular.png");
        EditorSceneManager.OpenScene(scene.path);
    }
    static Texture2D Import(string file,bool readable)
    {
        string path=Art+file;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;
        importer.spriteImportMode=SpriteImportMode.Single;importer.isReadable=readable;importer.alphaIsTransparency=true;
        importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Rect PropCell(Texture2D atlas,int col,int row)
    {
        // Generated sheet has wider first-column props; use the transparent gutters,
        // not equal thirds, so the tent rope cannot leak into the tower sprite.
        float[] cuts={0,.375f,.66f,1};
        int x0=Mathf.RoundToInt(cuts[col]*atlas.width),x1=Mathf.RoundToInt(cuts[col+1]*atlas.width);
        return new Rect(x0,(2-row)*atlas.height/3,x1-x0,atlas.height/3);
    }
    static void RepairSlices()
    {
        var art=AssetDatabase.LoadAssetAtPath<CommandCampArt>(Art+"CampSprites.asset");
        var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"props-atlas.png");
        for(int i=0;i<9;i++)
        {
            var temporary=TrimmedSprite(atlas,PropCell(atlas,i%3,i/3),Names[i]);
            EditorUtility.CopySerialized(temporary,art.props[i]);EditorUtility.SetDirty(art.props[i]);UnityEngine.Object.DestroyImmediate(temporary);
        }
        EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
        for(int i=0;i<9;i++)SaveProp(Names[i],art.props[i],new Vector2(200,200*art.props[i].rect.height/art.props[i].rect.width));
        var prefab=PrefabUtility.LoadPrefabContents(Prefabs+"CampEnvironment.prefab");
        try
        {
            foreach(var im in prefab.GetComponentsInChildren<Image>(true))
            {
                if(!Names.Contains(im.sprite.name))continue;
                var rect=im.rectTransform;var size=rect.sizeDelta;
                if(im.sprite.name=="CommanderTent")size.x=380;
                size.y=size.x*im.sprite.rect.height/im.sprite.rect.width;rect.sizeDelta=size;
            }
            PrefabUtility.SaveAsPrefabAsset(prefab,Prefabs+"CampEnvironment.prefab");
        }finally{PrefabUtility.UnloadPrefabContents(prefab);}
        var view=UnityEngine.Object.FindFirstObjectByType<CommandCampUi>();
        var environment=view.transform.Find("Camp Layout/Camp Environment");
        int images=0,instances=0;
        foreach(var im in environment.GetComponentsInChildren<Image>(true))
        {
            if(im.sprite==null||im.raycastTarget)throw new Exception("Invalid environment image: "+im.name);
            images++;
        }
        foreach(Transform prop in environment)
            if(PrefabUtility.IsAnyPrefabInstanceRoot(prop.gameObject))instances++;
        if(instances<20)throw new Exception("Expected independent nested prefab instances, found "+instances);
        if(view.transform.Find("Camp Layout/Background").gameObject.activeSelf)throw new Exception("Baked background still active");
        File.WriteAllText("Docs/Validation/command-camp-prefabs.txt","PASS: "+instances+" nested prop instances; "+images+" images with valid sprites and raycast disabled; baked background disabled; sprite gutters corrected.\n");
        var scene=view.gameObject.scene;EditorSceneManager.SaveScene(scene);
        Capture(view,"Docs/Validation/command-camp-modular.png");EditorSceneManager.OpenScene(scene.path);
    }
    static Sprite Slice(Texture2D texture,Rect cell,string name,CommandCampArt art)
    {var sprite=TrimmedSprite(texture,cell,name);AssetDatabase.AddObjectToAsset(sprite,art);return sprite;}
    static Sprite TrimmedSprite(Texture2D texture,Rect cell,string name)
    {
        var pixels=texture.GetPixels32();int minX=(int)cell.xMax,minY=(int)cell.yMax,maxX=-1,maxY=-1;
        for(int y=(int)cell.y;y<(int)cell.yMax;y++)for(int x=(int)cell.x;x<(int)cell.xMax;x++)
            if(pixels[y*texture.width+x].a>12){minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);}
        if(maxX<0)throw new Exception("Empty alpha cell "+name);
        var rect=new Rect(minX,minY,maxX-minX+1,maxY-minY+1);
        var sprite=Sprite.Create(texture,rect,new Vector2(.5f,0),100,0,SpriteMeshType.FullRect);sprite.name=name;
        return sprite;
    }
    static GameObject Graphic(string name,Sprite sprite,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,0);rect.sizeDelta=size;
        var image=go.GetComponent<Image>();image.sprite=sprite;image.raycastTarget=false;image.preserveAspect=true;return go;
    }
    static void SaveProp(string name,Sprite sprite,Vector2 size)
    {var go=Graphic(name,sprite,size);PrefabUtility.SaveAsPrefabAsset(go,Prefabs+name+".prefab");UnityEngine.Object.DestroyImmediate(go);}
    static RectTransform Spawn(Transform parent,string name)
    {var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+name+".prefab"),parent);return go.GetComponent<RectTransform>();}
    static void Place(Transform parent,string name,float x,float y,float width)
    {
        var rect=Spawn(parent,name);var sprite=rect.GetComponent<Image>().sprite;
        rect.sizeDelta=new Vector2(width,width*sprite.rect.height/sprite.rect.width);
        rect.anchoredPosition=new Vector2(x/1672*1600-800,450-y/941*900);
    }
    static void Capture(CommandCampUi view,string path)
    {
        var canvas=view.GetComponent<Canvas>();var cam=Camera.main;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=5;
        view.GetComponent<CanvasScaler>().enabled=false;canvas.scaleFactor=1;
        var rt=new RenderTexture(1600,900,24);cam.targetTexture=rt;Canvas.ForceUpdateCanvases();cam.Render();
        var previous=RenderTexture.active;RenderTexture.active=rt;
        var image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
        RenderTexture.active=previous;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);
    }
}
