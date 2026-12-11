using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class CampSocialAcceptance
{
    const string Key="CampSocialAcceptance";
    static IEnumerator test;
    static string report;
    static double begin;
    static float waitUntil;
    static int errors;
    static void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception){errors++;report+="ERROR "+message+"\n";}}
    static CampSocialAcceptance(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;}
    public static void BeginBatch(){File.WriteAllText("Library/CampSocialAcceptance.request","");SessionState.SetBool(Key+".batch",true);}
    static void State(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){test=Run();begin=EditorApplication.timeSinceStartup;waitUntil=0;errors=0;Application.runInBackground=true;Application.logMessageReceived+=Log;}
        if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Key,false))
        {SessionState.SetBool(Key,false);Application.logMessageReceived-=Log;Application.runInBackground=SessionState.GetBool(Key+".background",false);File.WriteAllText("Library/CampSocialAcceptance-result.txt",SessionState.GetString(Key+".report","Test stopped"));test=null;if(SessionState.GetBool(Key+".batch",false))EditorApplication.delayCall+=()=>EditorApplication.Exit(SessionState.GetString(Key+".report","").StartsWith("PASS")?0:1);}
    }
    static void Tick()
    {
        const string request="Library/CampSocialAcceptance.request";
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(request)&&!EditorApplication.isPlayingOrWillChangePlaymode)
        {File.Delete(request);SessionState.SetBool(Key+".background",Application.runInBackground);SessionState.SetBool(Key,true);MenuPrototypeWindow.StartAt("CommandCamp");return;}
        if(test==null||!EditorApplication.isPlaying)return;
        try{if(errors>0)throw new Exception("Runtime UI errors: "+errors);if(EditorApplication.timeSinceStartup-begin>60)throw new Exception("Timed out");if(Time.unscaledTime<waitUntil)return;if(test.MoveNext()){if(test.Current is float until)waitUntil=until;return;}Finish("PASS: "+report);}
        catch(Exception e){Finish("FAIL: "+e+"\n"+report);}
    }
    static void Finish(string value){report=value;SessionState.SetString(Key+".report",value);File.WriteAllText("Docs/Validation/camp-social-tests.txt",value);test=null;EditorApplication.isPlaying=false;}
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);report+="PASS "+label+"\n";}
    static void Click(Button button)
    {
        Check(button!=null&&button.gameObject.activeInHierarchy&&button.IsInteractable(),"active button "+button?.name);
        Canvas.ForceUpdateCanvases();var canvas=button.GetComponentInParent<Canvas>().rootCanvas;
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var rect=(RectTransform)button.transform;var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
        var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"unblocked click "+button.name+" (hit "+(hits.Count>0?hits[0].gameObject.name:"nothing")+")");
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    static IEnumerator Run()
    {
        report="";yield return null;yield return null;
        var ui=UnityEngine.Object.FindFirstObjectByType<CampSocialUi>();Check(ui!=null,"social scene loaded");
        var layout=ui.transform.parent;var poses=new Dictionary<RectTransform,string>();
        foreach(var r in layout.GetComponentsInChildren<RectTransform>(true))if(!r.IsChildOf(ui.transform)&&r!=layout)poses[r]=EditorJsonUtility.ToJson(r);
        Check(!ui.FriendsOpen&&!ui.ChatOpen,"collapsed initially");Capture(ui,"camp-social-collapsed");
        Click(ui.compactFriends);yield return Wait();Check(ui.FriendsOpen&&!ui.compactFriends.gameObject.activeSelf&&!ui.compactChat.gameObject.activeSelf,"expanded friends replaces compact controls");Capture(ui,"camp-social-friends");
        var scroll=ui.friendContent.GetComponentInParent<ScrollRect>();scroll.verticalNormalizedPosition=0;yield return null;Capture(ui,"camp-social-friends-scroll");scroll.verticalNormalizedPosition=1;yield return null;
        Click(ui.friendContent.GetChild(0).Find("Chat").GetComponent<Button>());yield return Wait();
        Check(ui.ChatOpen&&!ui.FriendsOpen&&ui.Recipient==ui.friends[0].id,"friend chat icon opens correct recipient");
        ui.messageInput.text="Tin nhắn thử cho Ranger";Click(ui.send);yield return null;Check(ui.messageContent.GetChild(0).GetComponent<Text>().text.Contains("Ranger"),"send private draft");Capture(ui,"camp-social-direct");
        Click(ui.tabs[0]);yield return null;Check(!ui.messageContent.GetChild(0).GetComponent<Text>().text.Contains("Ranger"),"private message isolated from world");
        ui.messageInput.text="Xin chào thế giới";Click(ui.send);yield return null;Capture(ui,"camp-social-world");
        Click(ui.tabs[1]);yield return null;Check(ui.friendsChatPage.activeSelf,"friends tab shows friend list");
        Click(ui.chatFriendContent.GetChild(1).Find("Chat").GetComponent<Button>());yield return Wait();Check(ui.Recipient==ui.friends[1].id,"second friend opens separate conversation");
        Check(!ui.messageContent.GetChild(0).GetComponent<Text>().text.Contains("Ranger"),"friend conversations isolated");
        Click(ui.tabs[2]);yield return null;Check(ui.Channel=="direct","direct tab retains selected friend");
        Click(ui.chatClose);yield return null;Check(ui.compactFriends.gameObject.activeSelf&&ui.compactChat.gameObject.activeSelf,"close restores compact controls");
        Click(ui.compactFriends);yield return Wait();
        // Outside target uses a point away from all social panels, not its covered center.
        var canvas=ui.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var outsidePoint=RectTransformUtility.WorldToScreenPoint(camera,layout.TransformPoint(new Vector3(100,260,0)));
        var pointer=new PointerEventData(EventSystem.current){position=outsidePoint,button=PointerEventData.InputButton.Left};var results=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,results);
        Check(results.Count>0&&results[0].gameObject.GetComponentInParent<Button>()==ui.outside,"outside click reaches dismiss layer");ExecuteEvents.Execute(ui.outside.gameObject,pointer,ExecuteEvents.pointerClickHandler);yield return null;
        Check(!ui.FriendsOpen&&!ui.ChatOpen&&ui.compactFriends.gameObject.activeSelf,"outside click collapses friends");
        Click(ui.compactChat);yield return Wait();Check(ui.ChatOpen,"compact chat reopens");Click(ui.chatClose);yield return null;
        foreach(var pair in poses)Check(EditorJsonUtility.ToJson(pair.Key)==pair.Value,"unchanged authored RectTransform "+pair.Key.name);
    }
    static float Wait()=>Time.unscaledTime+.25f;
    static void Capture(CampSocialUi ui,string name)
    {
        var canvas=ui.GetComponentInParent<Canvas>();var camera=Camera.main;var scaler=canvas.GetComponent<CanvasScaler>();
        bool enabled=scaler.enabled;float scale=canvas.scaleFactor,plane=canvas.planeDistance;var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;var target=camera.targetTexture;var active=RenderTexture.active;int mask=camera.cullingMask;
        var rt=new RenderTexture(1600,900,24);var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=5;scaler.enabled=false;canvas.scaleFactor=1600/scaler.referenceResolution.x;camera.cullingMask=-1;camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes("Docs/Validation/"+name+".png",image.EncodeToPNG());}
        finally{canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;camera.targetTexture=target;camera.cullingMask=mask;RenderTexture.active=active;canvas.scaleFactor=scale;scaler.enabled=enabled;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(image);Canvas.ForceUpdateCanvases();}
    }
}
