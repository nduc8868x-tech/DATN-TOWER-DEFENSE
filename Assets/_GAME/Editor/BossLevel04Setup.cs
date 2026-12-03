using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

[InitializeOnLoad]
public static class BossLevel04Setup
{
    public const string Art="Assets/_GAME/Art/Enemies/Bosses/Boss_Level04";
    public const string Anim="Assets/_GAME/Animations/Enemies/BG4/Boss_Level04";
    public const string Prefab="Assets/_GAME/Prefabs/BG4/Enemy_BG4_SealGuardian.prefab";
    static BossLevel04Setup(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        const string request="Library/BossLevel04Setup.request";
        if(!File.Exists(request)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        try{File.Delete(request);}catch(IOException){return;}
        try{Apply();}catch(Exception e){File.WriteAllText("Library/BossLevel04Setup-result.txt",e.ToString());Debug.LogException(e);}
    }
    static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;string parent=Path.GetDirectoryName(path).Replace('\\','/');Folder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));}
    static RectInt Alpha(string path)
    {
        var t=new Texture2D(2,2,TextureFormat.RGBA32,false);t.LoadImage(File.ReadAllBytes(path));var pixels=t.GetPixels32();int minX=t.width,minY=t.height,maxX=-1,maxY=-1;
        for(int y=0;y<t.height;y++)for(int x=0;x<t.width;x++)if(pixels[y*t.width+x].a>0){minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);}
        UnityEngine.Object.DestroyImmediate(t);return maxX<0?new RectInt():new RectInt(minX,minY,maxX-minX+1,maxY-minY+1);
    }
    [MenuItem("DATN/Assets/Install Level04 Seal Guardian")]
    public static void Apply()
    {
        UnityEditor.SceneManagement.StageUtility.GoToMainStage();Folder(Anim);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);var data=AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_GAME/Data/Levels/BG4/EnemyData_boss.asset");
        if(!prefab||data.prefab!=prefab)throw new Exception("BG4 boss reference mismatch");string before=EditorJsonUtility.ToJson(data);
        var old=prefab.GetComponent<SpriteRenderer>().sprite;var idle=Alpha(Art+"/0_boss_idle_000.png");var effect=Alpha(Art+"/0_path_path_004.png");
        float ppu=idle.height/old.bounds.size.y;
        var pivot=new Vector2((idle.center.x-old.bounds.center.x*ppu)/1100f,(idle.yMin-old.bounds.min.y*ppu)/1100f);
        string[] pngs=Directory.GetFiles(Art,"*.png");if(pngs.Length!=190)throw new Exception("Expected190frames");
        foreach(string file in pngs)
        {
            string path=file.Replace('\\','/');var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Single;ti.spritePixelsPerUnit=ppu;ti.alphaIsTransparency=true;ti.mipmapEnabled=false;ti.isReadable=false;ti.maxTextureSize=2048;ti.textureCompression=TextureImporterCompression.Compressed;
            var settings=new TextureImporterSettings();ti.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=pivot;
            string name=Path.GetFileName(file);
            if(name.StartsWith("0_path_path_"))settings.spritePivot=new Vector2(effect.center.x/1100f,effect.center.y/1100f);
            else if(name.StartsWith("0_boss_specialty_")&&!name.StartsWith("0_boss_specialty_2_"))
            {var a=Alpha(file);settings.spritePivot=new Vector2((a.center.x-old.bounds.center.x*ppu)/1100f,(a.yMin-old.bounds.min.y*ppu)/1100f);}
            ti.SetTextureSettings(settings);ti.SaveAndReimport();
        }
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Anim+"/Boss_Level04.controller");if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(Anim+"/Boss_Level04.controller");
        if(controller.parameters.Length==0){foreach(string p in new[]{"Alive","Moving","Running"})controller.AddParameter(p,AnimatorControllerParameterType.Bool);foreach(string p in new[]{"Hurt","Die","Attack","Jump"})controller.AddParameter(p,AnimatorControllerParameterType.Trigger);}
        var machine=controller.layers[0].stateMachine;
        foreach(var entry in new[]{("Idle","idle"),("Walk","walk"),("Run","run"),("Attack","attack"),("Hurt","hurt"),("Die","die"),("Jump","jump"),("Guard","specialty"),("Counter","specialty_2")})
        {
            string prefix="0_boss_"+entry.Item2+"_";
            var sprites=pngs.Where(p=>Path.GetFileName(p).StartsWith(prefix)&&Path.GetFileNameWithoutExtension(p).Substring(prefix.Length).All(char.IsDigit)).OrderBy(p=>p,StringComparer.Ordinal).Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\','/'))).ToArray();if(sprites.Length!=20||sprites.Any(s=>!s))throw new Exception("Invalid group "+entry.Item2);
            string path=Anim+"/Boss_Level04_"+entry.Item2+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.frameRate=20;
            var keys=sprites.Select((s,i)=>new ObjectReferenceKeyframe{time=i/20f,value=s}).ToList();keys.Add(new ObjectReferenceKeyframe{time=1,value=sprites.Last()});AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("Guardian Visual",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=entry.Item2=="idle"||entry.Item2=="walk"||entry.Item2=="run";AnimationUtility.SetAnimationClipSettings(clip,settings);AnimationUtility.SetAnimationEvents(clip,Array.Empty<AnimationEvent>());
            var state=machine.states.Select(x=>x.state).FirstOrDefault(x=>x.name==entry.Item1);if(!state)state=machine.AddState(entry.Item1);state.motion=clip;state.writeDefaultValues=false;if(entry.Item1=="Idle")machine.defaultState=state;EditorUtility.SetDirty(state);EditorUtility.SetDirty(clip);
        }
        var frames=pngs.Where(p=>Path.GetFileName(p).StartsWith("0_path_path_")).OrderBy(p=>p,StringComparer.Ordinal).Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\','/'))).ToArray();if(frames.Length!=10||frames.Any(s=>!s))throw new Exception("Missing pulse frames");
        var material=AssetDatabase.LoadAssetAtPath<Material>(Anim+"/CounterVfx.mat");if(!material){material=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(material,Anim+"/CounterVfx.mat");}EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
        var root=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var animator=root.GetComponent<Animator>();animator.enabled=false;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.updateMode=AnimatorUpdateMode.Normal;
            var original=root.GetComponent<SpriteRenderer>();var child=root.transform.Find("Guardian Visual");if(!child){child=new GameObject("Guardian Visual").transform;child.SetParent(root.transform,false);}var visual=child.GetComponent<SpriteRenderer>();if(!visual)visual=child.gameObject.AddComponent<SpriteRenderer>();visual.sharedMaterial=original.sharedMaterial;visual.sortingLayerID=original.sortingLayerID;visual.sortingOrder=original.sortingOrder;visual.color=Color.white;visual.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"/0_boss_idle_000.png");original.enabled=false;
            var warn=root.transform.Find("Counter Warning");if(!warn){warn=new GameObject("Counter Warning").transform;warn.SetParent(root.transform,false);}var line=warn.GetComponent<LineRenderer>();if(!line)line=warn.gameObject.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=false;line.loop=true;line.widthMultiplier=.06f;line.sortingLayerID=original.sortingLayerID;line.sortingOrder=original.sortingOrder+1;line.enabled=false;
            var effectChild=root.transform.Find("Counter Pulse");if(!effectChild){effectChild=new GameObject("Counter Pulse").transform;effectChild.SetParent(root.transform,false);}var pulse=effectChild.GetComponent<SpriteRenderer>();if(!pulse)pulse=effectChild.gameObject.AddComponent<SpriteRenderer>();pulse.sharedMaterial=material;pulse.sortingLayerID=original.sortingLayerID;pulse.sortingOrder=original.sortingOrder-1;pulse.sprite=frames[0];pulse.enabled=false;
            root.GetComponent<EnemyAnimationDriver>().enabled=false;root.GetComponent<EnemyMelee>().attackWindup=.5f;
            var combat=root.GetComponent<BossSealGuardianCombat>();if(!combat)combat=root.AddComponent<BossSealGuardianCombat>();var so=new SerializedObject(combat);so.FindProperty("visual").objectReferenceValue=visual;so.FindProperty("warning").objectReferenceValue=line;so.FindProperty("pulse").objectReferenceValue=pulse;so.FindProperty("pulseVisibleWidth").floatValue=effect.width/ppu;var a=so.FindProperty("pulseFrames");a.arraySize=10;for(int i=0;i<10;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=frames[i];so.ApplyModifiedPropertiesWithoutUndo();animator.enabled=true;PrefabUtility.SaveAsPrefabAsset(root,Prefab);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}AssetDatabase.SaveAssets();if(EditorJsonUtility.ToJson(data)!=before)throw new Exception("Boss data changed");
        var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);if(saved.GetComponentsInChildren<Component>(true).Any(c=>!c))throw new Exception("Missing script");File.WriteAllText("Library/BossLevel04Setup-result.txt","PASS:190PNG,9clips+10pulseframes, same BG4 GUID/root/bar/data; guardian/counter setup complete");
    }
}
