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
public static class SettingsLayoutSmoke
{
    static int phase;static double since;static TdGuiScreen overlay;
    static SettingsLayoutSmoke(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Log(string s){SessionState.SetString("SettingsLayout.Report",SessionState.GetString("SettingsLayout.Report","")+"\n"+s);}
    static Transform Control(TdGuiScreen screen,string id)
    {
        var array=new SerializedObject(screen).FindProperty("elements");for(int i=0;i<array.arraySize;i++){var e=array.GetArrayElementAtIndex(i);if(e.FindPropertyRelative("id").stringValue==id)return e.FindPropertyRelative("target").objectReferenceValue as Transform;}throw new Exception("Missing control "+id);
    }
    static void Begin()
    {
        StageUtility.GoToMainStage();var scene=SceneManager.GetActiveScene();if(scene.isDirty&&!EditorSceneManager.SaveScene(scene))throw new Exception("Could not preserve original scene");
        SessionState.SetString("SettingsLayout.Return",scene.path);SessionState.SetString("SettingsLayout.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("SettingsLayout.HadProfile",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetBool("SettingsLayout.Background",Application.runInBackground);SessionState.SetInt("SettingsLayout.Quality",QualitySettings.GetQualityLevel());SessionState.SetString("SettingsLayout.Report","");SessionState.SetBool("SettingsLayout.Running",true);
        EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level04.unity");EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("SettingsLayout.Running",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){phase=1;since=EditorApplication.timeSinceStartup;Application.runInBackground=true;}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Restore;
    }
    static void Restore()
    {
        if(SessionState.GetBool("SettingsLayout.HadProfile",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("SettingsLayout.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);PlayerPrefs.Save();PlayerProgress.Reload();QualitySettings.SetQualityLevel(SessionState.GetInt("SettingsLayout.Quality",0));Application.runInBackground=SessionState.GetBool("SettingsLayout.Background",false);SessionState.SetBool("SettingsLayout.Running",false);
        var path=SessionState.GetString("SettingsLayout.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);File.WriteAllText("Library/SettingsLayoutSmoke-result.txt",SessionState.GetString("SettingsLayout.Report",""));AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_GAME/Prefabs/UI/Overlays/SettingsOverlay.prefab"));
    }
    static void Click(Button b){if(b==null||!b.isActiveAndEnabled||!b.interactable)throw new Exception("Button disabled/missing");ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);}
    static void Next(int p){phase=p;since=EditorApplication.timeSinceStartup;}
    static void Tick()
    {
        try
        {
            if(File.Exists("Library/SettingsLayoutSmoke.request")&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&File.Exists("Library/SyncSettingsLayout-result.txt")&&File.ReadAllText("Library/SyncSettingsLayout-result.txt").StartsWith("PASS"))
            {try{File.Delete("Library/SettingsLayoutSmoke.request");}catch(IOException){return;}Begin();return;}
            if(phase==0||!EditorApplication.isPlaying||EditorApplication.isPaused||EditorApplication.timeSinceStartup-since<(phase==2?1.5:.3))return;
            var h=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();
            if(phase==1){Click(h.speed);Click(h.GetComponentInChildren<GameplayLinksView>(true).settings);Next(2);}
            else if(phase==2)
            {
                overlay=h.GetComponentsInChildren<TdGuiScreen>(true).Single(x=>x.page==TdGuiScreen.Kind.Settings&&x.gameObject.activeInHierarchy);
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_GAME/Prefabs/UI/Screens/SettingsScreen.prefab").GetComponentInChildren<TdGuiScreen>(true);
                foreach(string id in new[]{"Board","Header","Close","Music Label","Music Slider","Music Toggle","Sound Label","Sound Slider","Sound Toggle","Quality Label","Quality Minus","Quality","Quality Plus"})
                {
                    var a=(RectTransform)Control(source,id);var b=(RectTransform)Control(overlay,id);
                    if((a.anchoredPosition3D-b.anchoredPosition3D).sqrMagnitude>1e-6f||(a.sizeDelta-b.sizeDelta).sqrMagnitude>1e-6f)throw new Exception("Runtime layout mismatch: "+id);
                }
                Control(overlay,"Music Slider").GetComponent<Slider>().value=.37f;Control(overlay,"Sound Slider").GetComponent<Slider>().value=.52f;
                if(Mathf.Abs(PlayerProgress.Data.music-.37f)>.001f||Mathf.Abs(PlayerProgress.Data.sound-.52f)>.001f)throw new Exception("Sliders failed");
                Click(Control(overlay,"Music Toggle").GetComponent<Button>());if(PlayerProgress.Data.music!=0)throw new Exception("Music toggle failed");
                Click(Control(overlay,"Sound Toggle").GetComponent<Button>());if(PlayerProgress.Data.sound!=0)throw new Exception("Sound toggle failed");
                int q=QualitySettings.GetQualityLevel();Click(Control(overlay,"Quality Plus").GetComponent<Button>());if(QualitySettings.GetQualityLevel()!=Mathf.Min(q+1,QualitySettings.names.Length-1))throw new Exception("Quality plus failed");
                Click(Control(overlay,"Quality Minus").GetComponent<Button>());
                Log("13 runtime control rectangles match SettingsScreen; music/sound sliders/toggles and quality +/- UI PASS");Click(Control(overlay,"Close").GetComponent<Button>());Next(3);
            }
            else if(phase==3)
            {
                if(overlay.gameObject.activeSelf||Time.timeScale!=2)throw new Exception("Gameplay settings close did not resume2x");
                Click(h.pause);var pause=h.GetComponentInChildren<PauseOverlayView>(true);var so=new SerializedObject(pause);Click((Button)so.FindProperty("settingsButton").objectReferenceValue);Next(4);
            }
            else if(phase==4)
            {if(!overlay.gameObject.activeSelf||Time.timeScale!=0)throw new Exception("Pause settings failed");Click(Control(overlay,"Close").GetComponent<Button>());Next(5);}
            else
            {
                var pause=h.GetComponentInChildren<PauseOverlayView>(true);if(!pause.IsVisible||Time.timeScale!=0)throw new Exception("Close did not return to Pause");
                Click((Button)new SerializedObject(pause).FindProperty("resumeButton").objectReferenceValue);if(Time.timeScale!=2)throw new Exception("Resume did not restore2x");
                Log("Close from gameplay restores2x; Close from Pause returns to Pause at0; Resume restores2x PASS");h.Restart();phase=0;EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){Log("FAIL "+e);phase=0;if(EditorApplication.isPlaying)EditorApplication.isPlaying=false;else if(SessionState.GetBool("SettingsLayout.Running",false))Restore();else File.WriteAllText("Library/SettingsLayoutSmoke-result.txt",e.ToString());Debug.LogException(e);}
    }
}
