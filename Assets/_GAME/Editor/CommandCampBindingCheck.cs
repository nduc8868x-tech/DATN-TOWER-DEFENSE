using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class CommandCampBindingCheck
{
    const string Key="CommandCampBindingCheck.Active";
    [InitializeOnLoadMethod]
    static void Install(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        var scene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/CommandCamp.unity");
        var view=UnityEngine.Object.FindFirstObjectByType<CommandCampUi>();
        SessionState.SetString(Key+".Attack",EditorJsonUtility.ToJson(view.transform.Find("Camp Layout/Attack")));
        SessionState.SetBool(Key,true);
        EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        var view=UnityEngine.Object.FindFirstObjectByType<CommandCampUi>();
        if(view==null||Time.frameCount<3)return;
        SessionState.SetBool(Key,false);
        try
        {
            var layout=view.transform.Find("Camp Layout");
            if(SessionState.GetString(Key+".Attack","")!=EditorJsonUtility.ToJson(layout.Find("Attack")))
                throw new Exception("Start changed attack layout");
            layout.Find("Mail").GetComponent<Button>().onClick.Invoke();
            if(!layout.Find("Modal").gameObject.activeSelf)throw new Exception("Mail did not open modal");
            layout.Find("Modal/Box/Close").GetComponent<Button>().onClick.Invoke();
            if(layout.Find("Modal").gameObject.activeSelf)throw new Exception("Close did not dismiss modal");
            File.WriteAllText("Library/CommandCampBindingCheck.txt","PASS: actual Play mode Start, Mail/Close listeners, attack layout unchanged. Name plate present: "+(layout.Find("Player Name")!=null));
            EditorApplication.Exit(0);
        }
        catch(Exception e){File.WriteAllText("Library/CommandCampBindingCheck.txt","FAIL: "+e);Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
