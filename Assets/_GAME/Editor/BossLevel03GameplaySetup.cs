using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

[InitializeOnLoad]
public static class BossLevel03GameplaySetup
{
    const string Prefab=BossLevel03VisualSetup.Prefab;
    const string Art=BossLevel03VisualSetup.Art;
    const string Anim=BossLevel03VisualSetup.Anim;
    static BossLevel03GameplaySetup(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(!File.Exists("Library/BossLevel03GameplaySetup.request")||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        File.Delete("Library/BossLevel03GameplaySetup.request");
        try{Apply();File.WriteAllText("Library/BossLevel03GameplaySetup-result.txt","PASS: visual child, aligned curl/roll sprites, sprite-only controller, single-roll component and melee windup installed; root/data untouched");}
        catch(Exception e){File.WriteAllText("Library/BossLevel03GameplaySetup-result.txt",e.ToString());Debug.LogException(e);}
    }
    [MenuItem("DATN/Assets/Install Level03 Golem Gameplay")]
    public static void Apply()
    {
        UnityEditor.SceneManagement.StageUtility.GoToMainStage();
        var idle=(TextureImporter)AssetImporter.GetAtPath(Art+"/0_boss_idle_000.png");var reference=new TextureImporterSettings();idle.ReadTextureSettings(reference);
        foreach(string file in Directory.GetFiles(Art,"0_boss_specialty*.png"))
        {
            string path=file.Replace('\\','/');var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(file));
            var pixels=texture.GetPixels32();int minX=texture.width,minY=texture.height,maxX=0;
            for(int y=0;y<texture.height;y++)for(int x=0;x<texture.width;x++)if(pixels[y*texture.width+x].a>0){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);}
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
            settings.spriteAlignment=(int)SpriteAlignment.Custom;
            settings.spritePivot=reference.spritePivot+new Vector2(((minX+maxX+1)*.5f-397.5f)/1100f,(minY-250f)/1100f);
            importer.SetTextureSettings(settings);importer.SaveAndReimport();UnityEngine.Object.DestroyImmediate(texture);
        }
        string pathController=Anim+"/Boss_Level03_Gameplay.controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(pathController);
        if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(pathController);
        var machine=controller.layers[0].stateMachine;
        if(controller.parameters.Length==0)
        {
            foreach(string p in new[]{"Alive","Moving","Running"})controller.AddParameter(p,AnimatorControllerParameterType.Bool);
            foreach(string p in new[]{"Hurt","Die","Attack","Jump"})controller.AddParameter(p,AnimatorControllerParameterType.Trigger);
        }
        foreach(var entry in new[]{("Idle","idle"),("Walk","walk"),("Run","run"),("Attack","attack"),("Hurt","hurt"),("Die","die"),("Jump","jump"),("Specialty","specialty"),("Roll","specialty_2")})
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim+"/Boss_Level03_"+entry.Item2+".anim");
            foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                var keys=AnimationUtility.GetObjectReferenceCurve(clip,binding);
                AnimationUtility.SetObjectReferenceCurve(clip,binding,null);
                AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("Golem Visual",typeof(SpriteRenderer),"m_Sprite"),keys);
            }
            AnimationUtility.SetAnimationEvents(clip,Array.Empty<AnimationEvent>());
            var state=machine.states.Select(x=>x.state).FirstOrDefault(x=>x.name==entry.Item1);if(!state)state=machine.AddState(entry.Item1);
            state.motion=clip;state.writeDefaultValues=false;EditorUtility.SetDirty(state);EditorUtility.SetDirty(clip);
            if(entry.Item1=="Idle")machine.defaultState=state;
        }
        EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
        var root=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var animator=root.GetComponent<Animator>();animator.enabled=false;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
            var original=root.GetComponent<SpriteRenderer>();var child=root.transform.Find("Golem Visual");
            if(!child){child=new GameObject("Golem Visual").transform;child.SetParent(root.transform,false);}
            var visual=child.GetComponent<SpriteRenderer>();if(!visual)visual=child.gameObject.AddComponent<SpriteRenderer>();
            visual.sharedMaterial=original.sharedMaterial;visual.sortingLayerID=original.sortingLayerID;visual.sortingOrder=original.sortingOrder;visual.color=Color.white;
            visual.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"/0_boss_idle_000.png");original.enabled=false;
            root.GetComponent<EnemyAnimationDriver>().enabled=false;
            if(!root.GetComponent<EnemySlowEffect>())root.AddComponent<EnemySlowEffect>();
            var combat=root.GetComponent<BossGolemCombat>();if(!combat)combat=root.AddComponent<BossGolemCombat>();
            var so=new SerializedObject(combat);so.FindProperty("visual").objectReferenceValue=visual;so.ApplyModifiedPropertiesWithoutUndo();
            root.GetComponent<EnemyMelee>().attackWindup=.5f;
            animator.enabled=true;PrefabUtility.SaveAsPrefabAsset(root,Prefab);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
    }
}
