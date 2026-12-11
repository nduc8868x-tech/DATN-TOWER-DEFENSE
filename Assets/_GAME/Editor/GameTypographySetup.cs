using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class GameTypographySetup
{
    static readonly List<string> report=new List<string>();
    static int labels,assets;
    static GameTypographySetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string request="Library/GameTypography.request";
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);
        try{Run();File.WriteAllText("Library/GameTypography-result.txt","PASS\n"+string.Join("\n",report));}
        catch(Exception e){File.WriteAllText("Library/GameTypography-result.txt","FAIL\n"+e);Debug.LogException(e);}
    }
    [MenuItem("DATN/UI/Unify project typography")]
    public static void Run()
    {
        for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new Exception("Save your edited scenes before typography migration; no scene was overwritten.");
        report.Clear();labels=assets=0;
        string vietnamese="ÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬĐÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴàáảãạăằắẳẵặâầấẩẫậđèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵ";
        foreach(var f in new[]{GameTypography.Display,GameTypography.Body})
        {
            if(f==null)throw new Exception("Missing typography resource");
            UnityEngine.TextCore.LowLevel.FontEngine.LoadFontFace(f,24);
            var missing=vietnamese.Where(c=>!UnityEngine.TextCore.LowLevel.FontEngine.TryGetGlyphWithUnicodeValue(c,UnityEngine.TextCore.LowLevel.GlyphLoadFlags.LOAD_DEFAULT,out var glyph)).Distinct().ToArray();
            if(missing.Length>0)throw new Exception(f.name+" missing Vietnamese glyphs: "+new string(missing));
            report.Add("PASS Vietnamese glyphs: "+f.name);
        }
        MakeTmp(GameTypography.Display,"Display SDF",vietnamese);MakeTmp(GameTypography.Body,"Body SDF",vietnamese);
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_GAME"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);var root=PrefabUtility.LoadPrefabContents(path);
                try{if(Process(root)){PrefabUtility.SaveAsPrefabAsset(root,path);assets++;}}
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            foreach(string guid in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/_GAME"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);bool changed=false;
                foreach(var root in scene.GetRootGameObjects())changed|=Process(root);
                if(changed){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);assets++;}
                report.Add("Checked scene: "+path);
            }
        }
        finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        AssetDatabase.SaveAssets();
        report.Add("PASS: "+labels+" text components; "+assets+" assets saved; every RectTransform unchanged.");
        Directory.CreateDirectory("Docs/Validation");File.WriteAllLines("Docs/Validation/typography.txt",report);
    }
    static void MakeTmp(Font source,string name,string glyphs)
    {
        string path="Assets/_GAME/Resources/Typography/"+name+".asset";
        var previous=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if(previous!=null&&previous.material!=null&&previous.atlasTextures.All(t=>t!=null)&&glyphs.All(c=>previous.characterLookupTable.ContainsKey(c)))return;
        var asset=TMP_FontAsset.CreateFontAsset(source);asset.name=name;asset.atlasPopulationMode=AtlasPopulationMode.Dynamic;
        asset.TryAddCharacters(glyphs+"ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789",out string missing);
        if(!string.IsNullOrEmpty(missing))throw new Exception("TMP missing glyphs: "+missing);
        if(previous!=null)
        {
            EditorUtility.CopySerialized(asset,previous);
            asset.atlasTextures=new Texture2D[0];asset.material=null;
            UnityEngine.Object.DestroyImmediate(asset);asset=previous;asset.ReadFontAssetDefinition();
        }
        else AssetDatabase.CreateAsset(asset,path);
        foreach(var texture in asset.atlasTextures)AssetDatabase.AddObjectToAsset(texture,asset);
        AssetDatabase.AddObjectToAsset(asset.material,asset);
        EditorUtility.SetDirty(asset);
    }
    static bool Process(GameObject root)
    {
        var geometry=root.GetComponentsInChildren<RectTransform>(true).ToDictionary(r=>r,r=>EditorJsonUtility.ToJson(r));
        bool changed=false;
        foreach(var text in root.GetComponentsInChildren<Text>(true))
        {
            if(text.name=="Title"&&text.GetComponentInParent<CommandCampUi>()!=null)
            {text.fontSize=44;text.resizeTextMaxSize=44;}
            GameTypography.Attach(text);var style=text.GetComponent<GameTypography>();style.role=GameTypography.Infer(text);style.Apply();EditorUtility.SetDirty(text);EditorUtility.SetDirty(style);labels++;changed=true;
        }
        foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            var style=text.GetComponent<GameTypography>();if(style==null)style=text.gameObject.AddComponent<GameTypography>();
            style.role=GameTypography.Role.Body;style.Apply();EditorUtility.SetDirty(text);labels++;changed=true;
        }
        foreach(var text in root.GetComponentsInChildren<TextMesh>(true))
        {
            var style=text.GetComponent<GameTypography>();if(style==null)style=text.gameObject.AddComponent<GameTypography>();
            style.role=GameTypography.Role.Body;style.Apply();EditorUtility.SetDirty(text);labels++;changed=true;
        }
        // Serialized font references used by screens that build their contents at runtime.
        foreach(var script in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if(script==null||script is GameTypography)continue;
            var so=new SerializedObject(script);var property=so.GetIterator();bool dirty=false;
            while(property.NextVisible(true))if(property.propertyType==SerializedPropertyType.ObjectReference&&property.objectReferenceValue is Font)
            {property.objectReferenceValue=property.name.ToLowerInvariant().Contains("heading")?GameTypography.Display:GameTypography.Body;dirty=true;}
            if(dirty){so.ApplyModifiedPropertiesWithoutUndo();changed=true;}
        }
        foreach(var pair in geometry)if(EditorJsonUtility.ToJson(pair.Key)!=pair.Value)throw new Exception("Typography changed geometry: "+pair.Key.name);
        return changed;
    }
}
