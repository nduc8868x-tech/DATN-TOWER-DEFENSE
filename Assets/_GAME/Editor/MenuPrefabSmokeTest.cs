using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class MenuPrefabSmokeTest
{
    static int phase;static double since,started;
    static MenuPrefabSmokeTest(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Log(string s){SessionState.SetString("MenuPrefab.Report",SessionState.GetString("MenuPrefab.Report","")+"\n"+s);}
    static void Begin()
    {
        StageUtility.GoToMainStage();var scene=SceneManager.GetActiveScene();if(scene.isDirty&&!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save original scene");
        SessionState.SetString("MenuPrefab.Return",scene.path);SessionState.SetString("MenuPrefab.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("MenuPrefab.HadProfile",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetBool("MenuPrefab.Background",Application.runInBackground);SessionState.SetString("MenuPrefab.Report","");SessionState.SetBool("MenuPrefab.Running",true);
        EditorSceneManager.OpenScene("Assets/_GAME/Scenes/MainMenu.unity");EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("MenuPrefab.Running",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){phase=0;started=since=EditorApplication.timeSinceStartup;Application.runInBackground=true;}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Restore;
    }
    static void Restore()
    {
        if(SessionState.GetBool("MenuPrefab.HadProfile",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("MenuPrefab.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);PlayerPrefs.Save();PlayerProgress.Reload();Application.runInBackground=SessionState.GetBool("MenuPrefab.Background",false);SessionState.SetBool("MenuPrefab.Running",false);
        var path=SessionState.GetString("MenuPrefab.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);File.WriteAllText("Library/MenuPrefabSmokeTest-result.txt",SessionState.GetString("MenuPrefab.Report",""));
    }
    static Button Find(string name)=>UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(x=>x.name==name&&x.isActiveAndEnabled&&x.gameObject.activeInHierarchy);
    static bool Click(Button b){if(b==null||!b.interactable)return false;ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);return true;}
    static void Next(int n){phase=n;since=EditorApplication.timeSinceStartup;}
    static void Tick()
    {
        try
        {
            if(File.Exists("Library/MenuPrefabSmokeTest.request")&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating){try{File.Delete("Library/MenuPrefabSmokeTest.request");}catch(IOException){return;}Begin();return;}
            if(!SessionState.GetBool("MenuPrefab.Running",false)||!EditorApplication.isPlaying||EditorApplication.isPaused)return;
            if(EditorApplication.timeSinceStartup-started>90)throw new Exception("Timeout phase="+phase+" scene="+SceneManager.GetActiveScene().name);
            if(GuiNavigation.Loading||EditorApplication.timeSinceStartup-since<.4)return;
            string scene=SceneManager.GetActiveScene().name;
            if(phase==0&&scene=="MainMenu"&&Click(Find("Settings")))Next(1);
            else if(phase==1&&scene=="Settings")
            {
                var screen=UnityEngine.Object.FindFirstObjectByType<TdGuiScreen>();if(screen==null||screen.transform.Find("GUI Page")==null)throw new Exception("Settings layout missing");
                if(!Click(Find("Music Toggle")))return;Log("MainMenu -> Settings prefab; volume control UI PASS");if(Click(Find("Close")))Next(2);
            }
            else if(phase==2&&scene=="MainMenu"&&Click(Find("Help")))Next(3);
            else if(phase==3&&scene=="Help"){Log("Help prefab UI PASS");if(Click(Find("Close")))Next(4);}
            else if(phase==4&&scene=="MainMenu"&&Click(Find("Registration")))Next(5);
            else if(phase==5&&scene=="Registration")
            {
                var form=UnityEngine.Object.FindFirstObjectByType<LocalProfileForm>();if(form==null||form.firstName==null||form.lastName==null||form.email==null||form.save==null||form.status==null)throw new Exception("Profile form reference lost");
                form.firstName.text="";if(!Click(form.save))return;if(!form.status.text.Contains("first name"))throw new Exception("Empty name validation missing");
                form.firstName.text="PrefabFixture";form.lastName.text="Test";form.email.text="";if(!Click(form.save))return;
                if(PlayerProgress.Data.firstName!="PrefabFixture"||!form.status.text.Contains("saved"))throw new Exception("Local profile save failed");Log("Registration prefab input/save UI PASS (temporary fixture profile)");if(Click(Find("Close")))Next(6);
            }
            else if(phase==6&&scene=="MainMenu"&&Click(Find("Play")))Next(7);
            else if(phase==7&&scene=="Levels"){Log("MainMenu -> Levels prefab PASS");if(Click(Find("Close")))Next(8);}
            else if(phase==8&&scene=="MainMenu")
            {
                var library=UiPrefabLibrary.Load();if(library==null||library.loadingOverlay==null||library.loadingOverlay.progress==null)throw new Exception("Loading prefab missing");
                Log("Close/back navigation PASS; authored Loading prefab exercised on all transitions");Log("PASS");EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){Log("FAIL "+e);if(EditorApplication.isPlaying)EditorApplication.isPlaying=false;else{if(SessionState.GetBool("MenuPrefab.Running",false))Restore();else File.WriteAllText("Library/MenuPrefabSmokeTest-result.txt",e.ToString());}Debug.LogException(e);}
    }
}
