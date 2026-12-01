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
public static class PauseOverlaySmokeTest
{
    static int phase,oldSession;static double since;static PauseOverlayView view;
    static PauseOverlaySmokeTest(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Log(string s){SessionState.SetString("PauseEdit.Report",SessionState.GetString("PauseEdit.Report","")+"\n"+s);}
    static void Begin()
    {
        StageUtility.GoToMainStage();var scene=SceneManager.GetActiveScene();if(scene.isDirty&&!EditorSceneManager.SaveScene(scene))throw new Exception("Cannot preserve original scene");
        SessionState.SetString("PauseEdit.Return",scene.path);SessionState.SetString("PauseEdit.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("PauseEdit.HadProfile",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetBool("PauseEdit.Background",Application.runInBackground);
        SessionState.SetString("PauseEdit.Report","");SessionState.SetInt("PauseEdit.Scene",1);SessionState.SetBool("PauseEdit.Running",true);SessionState.SetBool("PauseEdit.Failed",false);Open();
    }
    static void Open(){EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level0"+SessionState.GetInt("PauseEdit.Scene",1)+".unity");EditorApplication.isPlaying=true;}
    static void RestoreProfile()
    {
        if(SessionState.GetBool("PauseEdit.HadProfile",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("PauseEdit.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);PlayerPrefs.Save();PlayerProgress.Reload();Application.runInBackground=SessionState.GetBool("PauseEdit.Background",false);
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("PauseEdit.Running",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){phase=1;since=EditorApplication.timeSinceStartup;Application.runInBackground=true;}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=AfterStop;
    }
    static void AfterStop()
    {
        int n=SessionState.GetInt("PauseEdit.Scene",1);
        if(n<4&&!SessionState.GetBool("PauseEdit.Failed",false)){SessionState.SetInt("PauseEdit.Scene",n+1);Open();return;}
        RestoreProfile();SessionState.SetBool("PauseEdit.Running",false);
        var path=SessionState.GetString("PauseEdit.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);
        File.WriteAllText("Library/PauseOverlaySmokeTest-result.txt",SessionState.GetString("PauseEdit.Report",""));
        if(!SessionState.GetBool("PauseEdit.Failed",false))PauseOverlaySetup.Open();
    }
    static UnityEngine.Object Ref(UnityEngine.Object o,string field)=>new SerializedObject(o).FindProperty(field).objectReferenceValue;
    static void Click(Button b){if(b==null||!b.isActiveAndEnabled||!b.interactable)throw new Exception("Button disabled/missing");ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);}
    static void Press(string field){Click((Button)Ref(view,field));}
    static void Next(int n){phase=n;since=EditorApplication.timeSinceStartup;}
    static void Tick()
    {
        try
        {
            if(File.Exists("Library/PauseOverlaySmokeTest.request")&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&File.Exists("Library/PauseOverlaySetup-result.txt")&&File.ReadAllText("Library/PauseOverlaySetup-result.txt").StartsWith("PASS"))
            {try{File.Delete("Library/PauseOverlaySmokeTest.request");}catch(IOException){return;}Begin();return;}
            if(phase==0||!EditorApplication.isPlaying||EditorApplication.isPaused||GuiNavigation.Loading||EditorApplication.timeSinceStartup-since<.3)return;
            var h=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();int n=SessionState.GetInt("PauseEdit.Scene",1);
            switch(phase)
            {
                case 1:
                    var coordinator=h.GetComponent<GameGuiCoordinator>();view=(PauseOverlayView)Ref(coordinator,"pauseOverlay");
                    if(view==null||view.IsVisible)throw new Exception("Missing authored overlay or visible at start");
                    if(h.GetComponentsInChildren<PauseOverlayView>(true).Length!=1)throw new Exception("Duplicate pause overlay");
                    Click(h.speed);Click(h.pause);Next(2);break;
                case 2:
                    if(!view.IsVisible||Time.timeScale!=0||h.flow.Session.SelectedSpeed!=2)throw new Exception("Pause2x failed");
                    if(h.GetComponentsInChildren<TdGuiScreen>(true).Any(x=>x.page==TdGuiScreen.Kind.Pause))throw new Exception("Legacy generated Pause still present");
                    Press("closeButton");Next(3);break;
                case 3:
                    if(view.IsVisible||Time.timeScale!=2)throw new Exception("Close did not resume2x");Click(h.pause);Press("settingsButton");Next(4);break;
                case 4:
                    if(view.IsVisible||Time.timeScale!=0||h.flow.Session.State!=GameState.Paused)throw new Exception("Settings did not keep game paused");
                    var settings=h.GetComponentsInChildren<TdGuiScreen>(true).Single(x=>x.page==TdGuiScreen.Kind.Settings&&x.gameObject.activeInHierarchy);
                    Click(settings.transform.Find("GUI Page/Close").GetComponent<Button>());Next(5);break;
                case 5:
                    if(!view.IsVisible||Time.timeScale!=0)throw new Exception("Settings close did not restore Pause");Press("resumeButton");Next(6);break;
                case 6:
                    if(view.IsVisible||Time.timeScale!=2)throw new Exception("Resume2x failed");oldSession=h.flow.Session.SessionId;Click(h.pause);Press("restartButton");Next(7);break;
                case 7:
                    if(view.IsVisible||Time.timeScale!=1||h.flow.Session.SessionId!=oldSession+1)throw new Exception("Restart failed or duplicate callback");
                    for(int i=0;i<3;i++){Click(h.pause);Press("resumeButton");}
                    if(Time.timeScale!=1||view.IsVisible)throw new Exception("Repeated enable/disable failed");
                    Log("Level0"+n+": authored prefab start hidden, Pause/Close/Resume at2x, Settings-return, Restart exactly once, 3 reopen cycles PASS");
                    Click(h.pause);Press("levelsButton");Next(8);break;
                case 8:
                    if(SceneManager.GetActiveScene().name!="Levels")break;
                    Log("Level0"+n+": Pause -> Level Select UI PASS");phase=0;RestoreProfile();EditorApplication.isPlaying=false;break;
            }
        }
        catch(Exception e){Log("FAIL "+e);SessionState.SetBool("PauseEdit.Failed",true);phase=0;if(EditorApplication.isPlaying){RestoreProfile();EditorApplication.isPlaying=false;}else if(SessionState.GetBool("PauseEdit.Running",false))AfterStop();else File.WriteAllText("Library/PauseOverlaySmokeTest-result.txt",e.ToString());Debug.LogException(e);}
    }
}

