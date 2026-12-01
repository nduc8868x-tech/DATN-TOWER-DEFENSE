using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class MonsterPacksSetup
{
    const string Request="Library/CreateMonsterPacks.request";
    [InitializeOnLoadMethod] static void CheckRequest()
    {
        if(File.Exists(Request))EditorApplication.delayCall+=RunRequested;
    }
    static void RunRequested()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying){EditorApplication.delayCall+=RunRequested;return;}
        if(!File.Exists(Request))return;
        File.Delete(Request);
        try{Build();File.WriteAllText("Library/MonsterPacks-result.txt","SUCCESS: 20 prefabs created and validated");}
        catch(Exception ex){File.WriteAllText("Library/MonsterPacks-result.txt",ex.ToString());Debug.LogException(ex);}
    }
    static void Folder(string path)
    {
        if(AssetDatabase.IsValidFolder(path))return;
        Folder(Path.GetDirectoryName(path).Replace('\\','/'));AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\','/'),Path.GetFileName(path));
    }
    [MenuItem("DATN/Assets/Create 20 Monster Pack Prefabs")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
        var template=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_GAME/Prefabs/Enemies/Monsters/Enemy_Monster_01.prefab");
        var baseController=template.GetComponent<Animator>().runtimeAnimatorController;
        foreach(string pack in new[]{"MonsterCharacters","MonsterEnemies"})
        {
            string prefabs="Assets/_GAME/Prefabs/Enemies/"+pack;
            string dataFolder="Assets/_GAME/Data/Enemies/"+pack;
            string animationFolder="Assets/_GAME/Animations/Enemies/"+pack;
            Folder(prefabs);Folder(dataFolder);Folder(animationFolder);
            for(int n=1;n<=10;n++)
            {
                string id=(pack=="MonsterCharacters"?"MonsterCharacter_":"MonsterEnemy_")+n.ToString("00");
                string art="Assets/_GAME/Art/Enemies/"+pack+"/"+n.ToString("00");
                string anim=animationFolder+"/"+id;Folder(anim);
                var clips=new Dictionary<string,AnimationClip>();
                foreach(string action in new[]{"walk","run","idle","attack","hurt","die","jump"})
                {
                    var files=Directory.GetFiles(art,"*.png").Where(x=>Path.GetFileName(x).IndexOf("_"+action+"_",StringComparison.OrdinalIgnoreCase)>=0).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
                    bool fallback=files.Length==0;
                    if(fallback)files=Directory.GetFiles(art,"*.png").Where(x=>Path.GetFileName(x).IndexOf("_walk_",StringComparison.OrdinalIgnoreCase)>=0).OrderBy(x=>x,StringComparer.Ordinal).Take(1).ToArray();
                    var sprites=files.Select(x=>AssetDatabase.LoadAssetAtPath<Sprite>(x.Replace('\\','/'))).ToArray();
                    if(sprites.Length==0||sprites.Any(x=>x==null))throw new Exception("Missing sprites "+art+" "+action);
                    string clipPath=anim+"/"+id+"_"+action+".anim";
                    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                    if(clip==null)
                    {
                        float fps=pack=="MonsterCharacters"?10:20;
                        clip=new AnimationClip{name=id+"_"+action,frameRate=fps};
                        var keys=new List<ObjectReferenceKeyframe>();
                        for(int i=0;i<sprites.Length;i++)keys.Add(new ObjectReferenceKeyframe{time=i/fps,value=sprites[i]});
                        keys.Add(new ObjectReferenceKeyframe{time=sprites.Length/fps,value=sprites[sprites.Length-1]});
                        AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());
                        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=action=="idle"||action=="walk"||action=="run";AnimationUtility.SetAnimationClipSettings(clip,settings);
                        AssetDatabase.CreateAsset(clip,clipPath);
                    }
                    clips[action]=clip;
                }
                string controllerPath=anim+"/"+id+".controller";
                var controller=AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(controllerPath);
                if(controller==null)
                {
                    AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(baseController),controllerPath);
                    controller=AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(controllerPath);
                    foreach(var layer in controller.layers)
                    foreach(var state in layer.stateMachine.states)
                    {
                        state.state.motion=clips[state.state.name.ToLowerInvariant()];EditorUtility.SetDirty(state.state);
                    }
                    EditorUtility.SetDirty(controller);AssetDatabase.SaveAssetIfDirty(controller);
                }
                string dataPath=dataFolder+"/EnemyData_"+id+".asset";
                var data=AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
                if(data==null){data=ScriptableObject.CreateInstance<EnemyData>();data.enemyId=id.ToLowerInvariant();data.maxHP=60;data.speed=1.2f;data.bounty=8;data.leakDamage=1;AssetDatabase.CreateAsset(data,dataPath);}
                string prefabPath=prefabs+"/Enemy_"+id+".prefab";
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if(prefab==null)
                {
                    var root=PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(template));
                    try
                    {
                        foreach(var t in root.GetComponentsInChildren<Transform>(true))if(PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))PrefabUtility.UnpackPrefabInstance(t.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                        root.name="Enemy_"+id;
                        var sprite=(Sprite)AnimationUtility.GetObjectReferenceCurve(clips["walk"],EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"))[0].value;
                        float oldScale=root.transform.localScale.x;float scale=.78f/sprite.bounds.size.y;
                        root.transform.localScale=Vector3.one*scale;
                        var renderer=root.GetComponent<SpriteRenderer>();renderer.color=Color.white;
                        root.GetComponent<Animator>().enabled=false;
                        root.GetComponent<Animator>().runtimeAnimatorController=controller;
                        // Assign after controller: controller replacement can restore the template sprite.
                        renderer.sprite=sprite;
                        root.GetComponent<Animator>().enabled=true;
                        var health=new SerializedObject(root.GetComponent<EnemyHealth>());health.FindProperty("data").objectReferenceValue=data;health.ApplyModifiedPropertiesWithoutUndo();
                        var bar=root.GetComponentInChildren<EnemyHealthBar>(true);
                        if(bar!=null){bar.transform.localScale*=oldScale/scale;bar.transform.localPosition=new Vector3(0,.87f/scale,0);}
                        if(root.GetComponent<EnemyMelee>()==null)root.AddComponent<EnemyMelee>();
                        prefab=PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
                    }
                    finally{PrefabUtility.UnloadPrefabContents(root);}
                }
                data.prefab=prefab;EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);
                if(prefab==null||prefab.GetComponent<Enemy>()==null||prefab.GetComponent<EnemyHealth>()==null||prefab.GetComponent<EnemyMovement>()==null||prefab.GetComponentInChildren<EnemyHealthBar>(true)==null||prefab.GetComponentsInChildren<Component>(true).Any(x=>x==null))throw new Exception("Invalid prefab "+prefabPath);
                Debug.Log("Created/validated "+prefabPath);
            }
        }
        AssetDatabase.SaveAssets();Debug.Log("MonsterPacks: 20 prefabs ready; existing waves unchanged.");
    }
}
