using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

public static class SyncSettingsLayout
{
    const string Source="Assets/_GAME/Prefabs/UI/Screens/SettingsScreen.prefab";
    const string Target="Assets/_GAME/Prefabs/UI/Overlays/SettingsOverlay.prefab";
    static readonly Dictionary<Transform,Transform> mapping=new Dictionary<Transform,Transform>();
    static int matched,added;
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Requested;}
    static void Requested()
    {
        if(!File.Exists("Library/SyncSettingsLayout.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isUpdating||EditorApplication.isCompiling){EditorApplication.delayCall+=Requested;return;}
        try{File.Delete("Library/SyncSettingsLayout.request");}catch(IOException){EditorApplication.delayCall+=Requested;return;}
        try{Sync();}catch(Exception e){File.WriteAllText("Library/SyncSettingsLayout-result.txt",e.ToString());Debug.LogException(e);}
    }
    static Dictionary<string,Transform> Bindings(TdGuiScreen screen)
    {
        var result=new Dictionary<string,Transform>();var array=new SerializedObject(screen).FindProperty("elements");
        for(int i=0;i<array.arraySize;i++)
        {var e=array.GetArrayElementAtIndex(i);string id=e.FindPropertyRelative("id").stringValue;var t=e.FindPropertyRelative("target").objectReferenceValue as Transform;if(t!=null)result[id]=t;}
        return result;
    }
    static void Visual(Transform src,Transform dst)
    {
        var a=src as RectTransform;var b=dst as RectTransform;
        if(a!=null&&b!=null){b.anchorMin=a.anchorMin;b.anchorMax=a.anchorMax;b.pivot=a.pivot;b.sizeDelta=a.sizeDelta;b.anchoredPosition3D=a.anchoredPosition3D;b.localRotation=a.localRotation;b.localScale=a.localScale;}
        var image=src.GetComponent<Image>();var target=dst.GetComponent<Image>();
        if(image!=null&&target!=null){target.sprite=image.sprite;target.color=image.color;target.material=image.material;target.type=image.type;target.preserveAspect=image.preserveAspect;target.fillCenter=image.fillCenter;target.fillMethod=image.fillMethod;target.fillOrigin=image.fillOrigin;target.fillClockwise=image.fillClockwise;target.enabled=image.enabled;}
        var text=src.GetComponent<Text>();var label=dst.GetComponent<Text>();
        if(text!=null&&label!=null){label.font=text.font;label.fontSize=text.fontSize;label.fontStyle=text.fontStyle;label.alignment=text.alignment;label.color=text.color;label.lineSpacing=text.lineSpacing;label.horizontalOverflow=text.horizontalOverflow;label.verticalOverflow=text.verticalOverflow;label.resizeTextForBestFit=text.resizeTextForBestFit;label.resizeTextMinSize=text.resizeTextMinSize;label.resizeTextMaxSize=text.resizeTextMaxSize;label.supportRichText=text.supportRichText;label.text=text.text;label.enabled=text.enabled;}
        var button=src.GetComponent<Button>();var control=dst.GetComponent<Button>();if(button!=null&&control!=null){control.colors=button.colors;control.transition=button.transition;control.spriteState=button.spriteState;}
        foreach(var effect in src.GetComponents<Shadow>())
        {
            var copy=dst.GetComponents<Shadow>().FirstOrDefault(x=>x.GetType()==effect.GetType())??(Shadow)dst.gameObject.AddComponent(effect.GetType());copy.effectColor=effect.effectColor;copy.effectDistance=effect.effectDistance;copy.useGraphicAlpha=effect.useGraphicAlpha;copy.enabled=effect.enabled;
        }
        dst.gameObject.SetActive(src.gameObject.activeSelf);
    }
    static void Tree(Transform src,Transform dst)
    {
        mapping[src]=dst;Visual(src,dst);matched++;
        var used=new HashSet<Transform>();int index=0;
        foreach(Transform child in src)
        {
            if(child.name=="Background")continue;
            if(!mapping.TryGetValue(child,out var next))next=dst.Find(child.name);
            if(next==null){next=UnityEngine.Object.Instantiate(child.gameObject,dst,false).transform;next.name=child.name;added++;}
            next.name=child.name;next.SetSiblingIndex(index++);used.Add(next);Tree(child,next);
        }
        foreach(Transform child in dst)if(!used.Contains(child))child.gameObject.SetActive(false);
    }
    static void Validate(Transform src,Transform dst)
    {
        var a=(RectTransform)src;var b=(RectTransform)dst;
        if((a.anchorMin-b.anchorMin).sqrMagnitude>1e-8f||(a.anchorMax-b.anchorMax).sqrMagnitude>1e-8f||(a.pivot-b.pivot).sqrMagnitude>1e-8f||(a.sizeDelta-b.sizeDelta).sqrMagnitude>1e-7f||(a.anchoredPosition3D-b.anchoredPosition3D).sqrMagnitude>1e-7f||(a.localScale-b.localScale).sqrMagnitude>1e-8f||Quaternion.Angle(a.localRotation,b.localRotation)>.001f||src.gameObject.activeSelf!=dst.gameObject.activeSelf)throw new Exception("Layout differs: "+src.name);
    }
    [MenuItem("DATN/UI/Copy SettingsScreen Layout To Overlay")]
    public static void Sync()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode first");mapping.Clear();matched=added=0;
        var source=PrefabUtility.LoadPrefabContents(Source);var target=PrefabUtility.LoadPrefabContents(Target);
        try
        {
            var ss=source.GetComponentInChildren<TdGuiScreen>(true);var ts=target.GetComponent<TdGuiScreen>();
            var sourceBindings=Bindings(ss);var targetBindings=Bindings(ts);
            foreach(var pair in sourceBindings)if(targetBindings.TryGetValue(pair.Key,out var dest))mapping[pair.Value]=dest;
            string bindingsBefore=new SerializedObject(ts).FindProperty("elements").arraySize.ToString();
            Tree(ss.transform.Find("GUI Page"),ts.transform.Find("GUI Page"));
            foreach(var pair in mapping)Validate(pair.Key,pair.Value);
            if(!ts.overlay||ts.page!=TdGuiScreen.Kind.Settings)throw new Exception("Overlay mode changed");
            foreach(string key in new[]{"Close","Music Slider","Sound Slider","Music Toggle","Sound Toggle","Quality Minus","Quality Plus","Quality"})if(!targetBindings.TryGetValue(key,out var control)||control==null)throw new Exception("Control binding missing: "+key);
            PrefabUtility.SaveAsPrefabAsset(target,Target);
            File.WriteAllText("Library/SyncSettingsLayout-result.txt","PASS: "+matched+" RectTransforms/styles match SettingsScreen; new decorative objects="+added+"; control references and overlay mode preserved; standalone Background excluded");
        }
        finally{PrefabUtility.UnloadPrefabContents(target);PrefabUtility.UnloadPrefabContents(source);}
    }
}
