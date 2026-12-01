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
public static class Level34GuiSmoke
{
    static int phase;static double since,started;
    static Level34GuiSmoke(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Log(string text){SessionState.SetString("Gui34.Report",SessionState.GetString("Gui34.Report","")+"\n"+text);}
    static void Begin()
    {
        StageUtility.GoToMainStage();var scene=SceneManager.GetActiveScene();if(scene.isDirty&&!EditorSceneManager.SaveScene(scene))throw new Exception("Cannot save original scene");
        SessionState.SetString("Gui34.Return",scene.path);SessionState.SetString("Gui34.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("Gui34.HadProfile",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetBool("Gui34.Background",Application.runInBackground);
        SessionState.SetString("Gui34.Report","");SessionState.SetBool("Gui34.Running",true);
        EditorSceneManager.OpenScene("Assets/_GAME/Scenes/MainMenu.unity");EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("Gui34.Running",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){phase=0;started=since=EditorApplication.timeSinceStartup;Application.runInBackground=true;PlayerProgress.Award("Level02",20,20);}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Restore;
    }
    static void Restore()
    {
        if(SessionState.GetBool("Gui34.HadProfile",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("Gui34.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);PlayerPrefs.Save();PlayerProgress.Reload();Application.runInBackground=SessionState.GetBool("Gui34.Background",false);
        SessionState.SetBool("Gui34.Running",false);var path=SessionState.GetString("Gui34.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);File.WriteAllText("Library/Level34GuiSmoke-result.txt",SessionState.GetString("Gui34.Report",""));
    }
    static Button Button(string name)=>UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(x=>x.name==name&&x.gameObject.activeInHierarchy&&x.isActiveAndEnabled);
    static bool Click(Button b){if(b==null||!b.interactable)return false;ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);return true;}
    static bool Slot(int index)
    {
        var menu=UnityEngine.Object.FindFirstObjectByType<LevelsMenu>();if(menu==null)return false;var so=new SerializedObject(menu);var entry=so.FindProperty("levels").GetArrayElementAtIndex(index);string expected="Level"+(index+1).ToString("00");if(entry.FindPropertyRelative("sceneName").stringValue!=expected)throw new Exception("Wrong level slot binding");
        return Click((Button)so.FindProperty("slots").GetArrayElementAtIndex(index).FindPropertyRelative("button").objectReferenceValue);
    }
    static void Next(int p){phase=p;since=EditorApplication.timeSinceStartup;}
    static void Tick()
    {
        try
        {
            if(File.Exists("Library/Level34GuiSmoke.request")&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating)
            {try{File.Delete("Library/Level34GuiSmoke.request");}catch(IOException){return;}Begin();return;}
            if(!SessionState.GetBool("Gui34.Running",false)||!EditorApplication.isPlaying||EditorApplication.isPaused)return;
            if(EditorApplication.timeSinceStartup-started>100)throw new Exception("Timeout phase="+phase+" scene="+SceneManager.GetActiveScene().name);
            if(GuiNavigation.Loading||EditorApplication.timeSinceStartup-since<.3)return;
            string scene=SceneManager.GetActiveScene().name;var hud=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();
            switch(phase)
            {
                case 0:if(scene=="MainMenu"&&Click(Button("Play"))){Log("MainMenu Play UI -> Levels");Next(1);}break;
                case 1:if(scene=="Levels"&&Slot(2)){Log("Levels slot3 UI -> Difficulty; progression unlock works");Next(2);}break;
                case 2:if(scene=="Difficulty"&&GuiNavigation.PendingLevel=="Level03"&&Click(Button("Normal")))Next(3);break;
                case 3:case 5:
                    if(hud==null||!hud.flow.IsWired)break;
                    string expected=phase==3?"Level03":"Level04";if(scene!=expected)throw new Exception("Wrong gameplay scene "+scene);
                    if(hud.flow.Economy.CurrentGold!=120||hud.flow.Session.Lives!=20)throw new Exception("Wrong initial session");
                    var factory=(TowerFactory)hud.flow.TowerFactory;if(!factory.catalog.TryGet("arrow",out var arrow)||!AssetDatabase.GetAssetPath(arrow).Contains("/BG"+(phase==3?3:4)+"/"))throw new Exception("Wrong level data");
                    Log(scene+" loaded own data, 120 gold/20 lives PASS");Next(20);break;
                case 4:if(scene=="Difficulty"&&GuiNavigation.PendingLevel=="Level04"&&Click(Button("Normal")))Next(5);break;
                case 6:if(scene=="Levels"&&Slot(3)){Log("Levels slot4 UI -> Difficulty PASS");Next(7);}break;
                case 7:if(scene=="Difficulty"&&GuiNavigation.PendingLevel=="Level04"&&Click(Button("Normal")))Next(8);break;
                case 8:if(scene=="Level04"&&hud!=null&&hud.flow.IsWired){Log("Slot4 -> Difficulty -> Level04 PASS; profile stars recorded for Level03/04");Log("PASS; temporary progress fixtures will be restored");hud.Restart();EditorApplication.isPlaying=false;}break;
                case 20:if(Click(hud.pause))Next(21);break;
                case 21:if(hud.flow.Session.State!=GameState.Paused||Time.timeScale!=0)throw new Exception("Pause failed");if(Click(Button("Resume"))){Log(scene+" Pause/Resume UI PASS");Next(22);}break;
                case 22:if(Click(Button("Settings")))Next(23);break;
                case 23:if(!UnityEngine.Object.FindObjectsByType<TdGuiScreen>(FindObjectsSortMode.None).Any(x=>x.overlay&&x.page==TdGuiScreen.Kind.Settings))throw new Exception("Settings overlay missing");if(Click(Button("Close")))Next(24);break;
                case 24:if(Click(Button("Help")))Next(25);break;
                case 25:if(!UnityEngine.Object.FindObjectsByType<TdGuiScreen>(FindObjectsSortMode.None).Any(x=>x.overlay&&x.page==TdGuiScreen.Kind.Help))throw new Exception("Help overlay missing");if(Click(Button("Close"))){Log(scene+" Settings/Help UI open/close PASS");Next(26);}break;
                case 26:if(Click(hud.restart)){hud.flow.Session.ForceDefeat();Next(27);}break;
                case 27:if(hud.flow.Session.State!=GameState.Defeat||Time.timeScale!=0)throw new Exception("Defeat not stopped");if(Click(Button("Retry")))Next(28);break;
                case 28:if(hud.flow.Session.State!=GameState.Preparing||hud.flow.Session.Lives!=20||hud.flow.Economy.CurrentGold!=120)throw new Exception("Retry failed");Log(scene+" Restart/Defeat Retry UI PASS");if(!hud.flow.Session.MarkVictory())throw new Exception("Cannot fixture victory");Next(29);break;
                case 29:
                    if(hud.flow.Session.State!=GameState.Victory||Time.timeScale!=0)throw new Exception("Victory not stopped");
                    if(PlayerProgress.Stars(scene)!=3)throw new Exception("Victory stars not saved");
                    if(scene=="Level03"){if(Click(Button("Next"))){Log("Level03 Victory 3 stars -> Next -> Difficulty(Level04) PASS");Next(4);}}
                    else{var b=Button("Next");if(b==null||b.interactable)throw new Exception("Level04 final Next should be disabled");if(Click(Button("Level Select"))){Log("Level04 Victory/Campaign end/Level Select UI PASS");Next(6);}}
                    break;
            }
        }
        catch(Exception e){Log("FAIL "+e);if(EditorApplication.isPlaying)EditorApplication.isPlaying=false;else{File.WriteAllText("Library/Level34GuiSmoke-result.txt",e.ToString());if(SessionState.GetBool("Gui34.Running",false))Restore();}Debug.LogException(e);}
    }
}
