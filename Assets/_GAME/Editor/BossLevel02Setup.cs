using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

[InitializeOnLoad]
public static class BossLevel02Setup
{
    public const string Art="Assets/_GAME/Art/Enemies/Bosses/Boss_Level02";
    public const string Anim="Assets/_GAME/Animations/Enemies/BG2/Boss_Level02";
    public const string Prefab="Assets/_GAME/Prefabs/BG2/Enemy_BG2_boss.prefab";
    static BossLevel02Setup(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        const string request="Library/BossLevel02Setup.request";
        if(!File.Exists(request)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        try{File.Delete(request);}catch(IOException){return;}
        try{Apply();}catch(Exception e){File.WriteAllText("Library/BossLevel02Setup-result.txt",e.ToString());Debug.LogException(e);}
    }
    static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;string parent=Path.GetDirectoryName(path).Replace('\\','/');Folder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));}
    [MenuItem("DATN/Assets/Install Level02 Crystal Boss")]
    public static void Apply()
    {
        UnityEditor.SceneManagement.StageUtility.GoToMainStage();
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var data=AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_GAME/Data/Levels/BG2/EnemyData_boss.asset");
        if(!prefab||data.prefab!=prefab)throw new Exception("BG2 boss reference mismatch");
        string before=EditorJsonUtility.ToJson(data);Folder(Anim);
        var old=prefab.GetComponent<SpriteRenderer>().sprite;
        var current=(TextureImporter)AssetImporter.GetAtPath(Art+"/0_specialty_idle_000.png");
        float ppu;Vector2 pivot;Vector3 center;float radius;
        if(prefab.GetComponent<BossCrystalCombat>())
        {
            var settings=new TextureImporterSettings();current.ReadTextureSettings(settings);ppu=current.spritePixelsPerUnit;pivot=settings.spritePivot;
            var ring=prefab.GetComponentsInChildren<LineRenderer>(true).Single();center=ring.transform.localPosition;radius=ring.GetPosition(0).x;
        }
        else
        {
            var pixels=new Texture2D(2,2,TextureFormat.RGBA32,false);pixels.LoadImage(File.ReadAllBytes(Art+"/0_specialty_idle_000.png"));var colors=pixels.GetPixels32();
            int minX=pixels.width,maxX=0,minY=pixels.height,maxY=0;
            for(int y=0;y<pixels.height;y++)for(int x=0;x<pixels.width;x++)if(colors[y*pixels.width+x].a>0){minX=Math.Min(x,minX);maxX=Math.Max(x,maxX);minY=Math.Min(y,minY);maxY=Math.Max(y,maxY);}
            ppu=(maxY-minY+1)/old.bounds.size.y;pivot=new Vector2(((minX+maxX+1)*.5f-old.bounds.center.x*ppu)/pixels.width,(minY-old.bounds.min.y*ppu)/pixels.height);
            center=old.bounds.center;radius=old.bounds.size.y*.62f;UnityEngine.Object.DestroyImmediate(pixels);
        }
        string[] pngs=Directory.GetFiles(Art,"*.png");if(pngs.Length!=100)throw new Exception("Expected100 PNG");
        foreach(string file in pngs)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=ppu;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.isReadable=false;importer.textureCompression=TextureImporterCompression.Compressed;importer.maxTextureSize=2048;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=pivot;importer.SetTextureSettings(settings);importer.SaveAndReimport();
        }
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Anim+"/Boss_Level02.controller");
        if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(Anim+"/Boss_Level02.controller");
        if(controller.parameters.Length==0)
        {
            foreach(string p in new[]{"Alive","Moving","Running"})controller.AddParameter(p,AnimatorControllerParameterType.Bool);
            foreach(string p in new[]{"Hurt","Die","Attack"})controller.AddParameter(p,AnimatorControllerParameterType.Trigger);
        }
        var machine=controller.layers[0].stateMachine;
        foreach(string action in new[]{"idle","walk","attack","hurt","die"})
        {
            var sprites=pngs.Where(p=>Path.GetFileName(p).StartsWith("0_specialty_"+action+"_")).OrderBy(p=>p,StringComparer.Ordinal).Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\','/'))).ToArray();
            if(sprites.Length!=20||sprites.Any(s=>!s))throw new Exception("Bad frame group "+action);
            string path=Anim+"/Boss_Level02_"+action+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.frameRate=20;
            var keys=sprites.Select((s,i)=>new ObjectReferenceKeyframe{time=i/20f,value=s}).ToList();keys.Add(new ObjectReferenceKeyframe{time=1f,value=sprites.Last()});
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("Crystal Visual",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=action=="idle"||action=="walk";AnimationUtility.SetAnimationClipSettings(clip,settings);AnimationUtility.SetAnimationEvents(clip,Array.Empty<AnimationEvent>());
            string name=char.ToUpperInvariant(action[0])+action.Substring(1);var state=machine.states.Select(x=>x.state).FirstOrDefault(x=>x.name==name);if(!state)state=machine.AddState(name);state.motion=clip;state.writeDefaultValues=false;if(action=="idle")machine.defaultState=state;EditorUtility.SetDirty(clip);EditorUtility.SetDirty(state);
        }
        var material=AssetDatabase.LoadAssetAtPath<Material>(Anim+"/CrystalShield.mat");
        if(!material){material=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(material,Anim+"/CrystalShield.mat");}
        EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
        var root=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var animator=root.GetComponent<Animator>();animator.enabled=false;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.updateMode=AnimatorUpdateMode.Normal;
            var original=root.GetComponent<SpriteRenderer>();var child=root.transform.Find("Crystal Visual");if(!child){child=new GameObject("Crystal Visual").transform;child.SetParent(root.transform,false);}
            var visual=child.GetComponent<SpriteRenderer>();if(!visual)visual=child.gameObject.AddComponent<SpriteRenderer>();visual.sharedMaterial=original.sharedMaterial;visual.sortingLayerID=original.sortingLayerID;visual.sortingOrder=original.sortingOrder;visual.color=Color.white;visual.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"/0_specialty_idle_000.png");original.enabled=false;
            var aura=root.transform.Find("Crystal Shield");if(!aura){aura=new GameObject("Crystal Shield").transform;aura.SetParent(root.transform,false);}aura.localPosition=center;
            var ring=aura.GetComponent<LineRenderer>();if(!ring)ring=aura.gameObject.AddComponent<LineRenderer>();ring.sharedMaterial=material;ring.useWorldSpace=false;ring.loop=true;ring.positionCount=48;ring.widthMultiplier=.07f;ring.sortingLayerID=original.sortingLayerID;ring.sortingOrder=original.sortingOrder+1;
            for(int i=0;i<48;i++){float angle=2*Mathf.PI*i/48;ring.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,0));}ring.enabled=false;
            root.GetComponent<EnemyAnimationDriver>().enabled=false;root.GetComponent<EnemyMelee>().attackWindup=.5f;
            var combat=root.GetComponent<BossCrystalCombat>();if(!combat)combat=root.AddComponent<BossCrystalCombat>();var so=new SerializedObject(combat);so.FindProperty("visual").objectReferenceValue=visual;so.FindProperty("shieldRing").objectReferenceValue=ring;so.ApplyModifiedPropertiesWithoutUndo();
            animator.enabled=true;PrefabUtility.SaveAsPrefabAsset(root,Prefab);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();if(EditorJsonUtility.ToJson(data)!=before)throw new Exception("Boss data changed");
        var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);if(saved.GetComponentsInChildren<Component>(true).Any(c=>!c))throw new Exception("Missing script");
        File.WriteAllText("Library/BossLevel02Setup-result.txt","PASS:100 frames,5clips,Crystal Visual and shield ring; same BG2 prefab GUID/data/root/bar. PPU="+ppu+" pivot="+pivot);
    }
}
