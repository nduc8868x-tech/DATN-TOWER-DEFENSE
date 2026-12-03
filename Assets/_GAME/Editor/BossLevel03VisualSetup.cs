using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class BossLevel03VisualSetup
{
    public const string Art="Assets/_GAME/Art/Enemies/Bosses/Boss_Level03";
    public const string Anim="Assets/_GAME/Animations/Enemies/BG3/Boss_Level03";
    public const string Prefab="Assets/_GAME/Prefabs/BG3/Enemy_BG3_Golem.prefab";
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Requested;}
    static void Requested()
    {
        if(!File.Exists("Library/BossLevel03VisualSetup.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Requested;return;}
        File.Delete("Library/BossLevel03VisualSetup.request");
        try{Apply();}catch(Exception e){File.WriteAllText("Library/BossLevel03VisualSetup-result.txt",e.ToString());Debug.LogException(e);}
    }
    static void Folder(string p){if(AssetDatabase.IsValidFolder(p))return;var parent=Path.GetDirectoryName(p).Replace('\\','/');Folder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(p));}
    [MenuItem("DATN/Assets/Install Level03 Golem Visual")]
    public static void Apply()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
        UnityEditor.SceneManagement.StageUtility.GoToMainStage();
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var data=AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_GAME/Data/Levels/BG3/EnemyData_boss.asset");
        if(!prefab||data.prefab!=prefab)throw new Exception("BG3 boss reference mismatch");
        if(prefab.GetComponent<BossGolemCombat>())throw new Exception("Gameplay already installed; use the gameplay installer instead of reverting the visual hierarchy");
        string before=EditorJsonUtility.ToJson(data);
        var old=prefab.GetComponent<SpriteRenderer>().sprite;
        // Keep old visible idle height and baseline; root scale and health-bar transform stay untouched.
        string calibration="Library/BossLevel03-calibration.json";
        Calibration size;
        if(File.Exists(calibration))size=JsonUtility.FromJson<Calibration>(File.ReadAllText(calibration));
        else
        {
            if(AssetDatabase.GetAssetPath(old).StartsWith(Art))throw new Exception("Missing original calibration; avoid rescaling a converted prefab");
            size=new Calibration{height=old.bounds.size.y,minY=old.bounds.min.y,centerX=old.bounds.center.x};
            File.WriteAllText(calibration,JsonUtility.ToJson(size));
        }
        float ppu=435f/size.height;
        var pivot=new Vector2((397.5f-size.centerX*ppu)/1100f,(250f-size.minY*ppu)/1100f);
        var pngs=Directory.GetFiles(Art,"*.png");if(pngs.Length!=170)throw new Exception("Expected 170 frames");
        foreach(var path in pngs)
        {
            string p=path.Replace('\\','/');
            var ti=(TextureImporter)AssetImporter.GetAtPath(p);
            ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Single;
            ti.spritePixelsPerUnit=ppu;
            ti.alphaIsTransparency=true;ti.mipmapEnabled=false;ti.isReadable=false;
            ti.textureCompression=TextureImporterCompression.Compressed;ti.maxTextureSize=2048;
            var settings=new TextureImporterSettings();ti.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=pivot;ti.SetTextureSettings(settings);
            ti.SaveAndReimport();
        }
        Folder(Anim);
        var clips=new Dictionary<string,AnimationClip>();
        foreach(string action in new[]{"idle","walk","run","attack","hurt","die","jump","specialty","specialty_2"})
        {
            var sprites=pngs.Where(p=>Path.GetFileName(p).StartsWith("0_boss_"+action+"_")&&Path.GetFileNameWithoutExtension(p).Substring(("0_boss_"+action+"_").Length).All(char.IsDigit)).OrderBy(p=>p,StringComparer.Ordinal).Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\','/'))).ToArray();
            if(sprites.Length!=(action=="run"?10:20)||sprites.Any(s=>!s))throw new Exception("Bad frames "+action);
            string path=Anim+"/Boss_Level03_"+action+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
            clip.name="Boss_Level03_"+action;clip.frameRate=action=="run"?12:20;
            var keys=sprites.Select((sprite,i)=>new ObjectReferenceKeyframe{time=i/clip.frameRate,value=sprite}).ToList();
            keys.Add(new ObjectReferenceKeyframe{time=sprites.Length/clip.frameRate,value=sprites.Last()});
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());
            var cs=AnimationUtility.GetAnimationClipSettings(clip);cs.loopTime=action=="idle"||action=="walk"||action=="run"||action=="specialty_2";AnimationUtility.SetAnimationClipSettings(clip,cs);
            // Sprite-only clips: no root motion and no damage animation events.
            AnimationUtility.SetAnimationEvents(clip,Array.Empty<AnimationEvent>());EditorUtility.SetDirty(clip);clips[action]=clip;
        }
        string controllerPath=Anim+"/Boss_Level03.controller";
        if(!File.Exists(controllerPath))AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(prefab.GetComponent<Animator>().runtimeAnimatorController),controllerPath);
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        foreach(var layer in controller.layers)
        foreach(var state in layer.stateMachine.states)
        {
            string action=state.state.name.ToLowerInvariant();if(action=="roll")action="specialty_2";
            if(!clips.TryGetValue(action,out var clip))throw new Exception("Unexpected controller state "+action);
            state.state.motion=clip;EditorUtility.SetDirty(state.state);
        }
        var sm=controller.layers[0].stateMachine;
        foreach(var pair in new[]{("Specialty","specialty"),("Roll","specialty_2")})
        {
            var state=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name==pair.Item1);
            if(!state)state=sm.AddState(pair.Item1);
            state.motion=clips[pair.Item2];EditorUtility.SetDirty(state);
            // Preview-only states have no transitions until gameplay is approved and balanced.
        }
        EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
        var root=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var animator=root.GetComponent<Animator>();animator.enabled=false;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.updateMode=AnimatorUpdateMode.Normal;
            var sr=root.GetComponent<SpriteRenderer>();sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"/0_boss_idle_000.png");sr.color=Color.white;
            var movement=new SerializedObject(root.GetComponent<EnemyMovement>());movement.FindProperty("spriteFacesRight").boolValue=true;movement.ApplyModifiedPropertiesWithoutUndo();
            animator.enabled=true;PrefabUtility.SaveAsPrefabAsset(root,Prefab);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
        if(EditorJsonUtility.ToJson(data)!=before)throw new Exception("EnemyData unexpectedly changed");
        var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        if(saved.GetComponentsInChildren<Component>(true).Any(c=>!c))throw new Exception("Missing script");
        foreach(var clip in saved.GetComponent<Animator>().runtimeAnimatorController.animationClips)
        foreach(var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
        foreach(var frame in AnimationUtility.GetObjectReferenceCurve(clip,b))
            if(!(frame.value is Sprite)||!AssetDatabase.GetAssetPath(frame.value).StartsWith(Art))throw new Exception("Foreign sprite "+clip.name);
        File.WriteAllText("Library/BossLevel03VisualSetup-result.txt","PASS: 170 frames, 9 clips; BG3 Golem updated in-place, EnemyData/GUID/root scale/bar preserved; Specialty/Roll preview only. PPU="+ppu+" pivot="+pivot);
    }
    [Serializable] class Calibration{public float height,minY,centerX;}
}
