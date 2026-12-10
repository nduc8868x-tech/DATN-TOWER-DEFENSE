using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class GameGuiCoordinator : MonoBehaviour
{
    public TdGuiTheme theme;
    public LevelHUD hud;
    [TextArea] public string victoryEnding = "";
    private GameSession session;
    [SerializeField] private ResultOverlayView victoryOverlay,defeatOverlay;
    [SerializeField] private GameplayLinksView gameplayLinks;
    [SerializeField] private PauseOverlayView pauseOverlay;
    private int sessionId,startingLives=20,awardedSession,recordedSession;
    private bool suppressPause;
    [SerializeField] private RestartConfirmationView restartConfirmation;
    private bool restartPending,restartWasPaused;
    private int restartSession;
    public bool RestartPromptVisible=>restartConfirmation!=null&&restartConfirmation.IsVisible;
    public void RequestRestart()
    {
        Bind();if(session==null||restartPending)return;
        if(restartConfirmation==null){var library=UiPrefabLibrary.Load();if(library!=null&&library.restartConfirmation!=null)restartConfirmation=Instantiate(library.restartConfirmation,transform,false);}
        if(restartConfirmation==null){Debug.LogError("Assign Restart Confirmation prefab",this);return;}
        restartPending=true;restartSession=session.SessionId;restartWasPaused=session.State==GameState.Paused;
        suppressPause=true;if(session.BuildAllowed)session.Pause();suppressPause=false;
        if(pauseOverlay!=null)pauseOverlay.Hide();
        restartConfirmation.Show(ConfirmRestart,CancelRestart);
    }
    private void ConfirmRestart()
    {
        if(!restartPending||session==null||session.SessionId!=restartSession){DismissRestart();return;}
        DismissRestart();if(hud!=null)hud.Restart();
    }
    private void CancelRestart()
    {
        if(!restartPending)return;bool restore=restartWasPaused;int id=restartSession;DismissRestart();
        if(session==null||session.SessionId!=id)return;
        if(restore&&session.State==GameState.Paused){if(pauseOverlay!=null)pauseOverlay.Show();}
        else if(!restore&&session.State==GameState.Paused)session.Resume();
    }
    private void DismissRestart(){restartPending=false;restartSession=0;if(restartConfirmation!=null)restartConfirmation.Hide();}
    private void Awake()
    {
        // An author can enable the scene instance to preview it in Edit Mode.
        if(pauseOverlay!=null)pauseOverlay.Hide();
        if(restartConfirmation!=null)restartConfirmation.Hide();
        if(victoryOverlay!=null)victoryOverlay.Hide();if(defeatOverlay!=null)defeatOverlay.Hide();
    }
    private void Start()
    {
        if(theme==null)theme=Resources.Load<TdGuiTheme>("TdGuiTheme");GuiAudio.Ensure();
        if(hud==null)hud=GetComponent<LevelHUD>();
        var library=UiPrefabLibrary.Load();
        if(gameplayLinks==null&&library!=null&&library.gameplayLinks!=null)gameplayLinks=Instantiate(library.gameplayLinks,transform,false);
        if(gameplayLinks!=null)gameplayLinks.Configure(()=>Utility(TdGuiScreen.Kind.Settings),()=>Utility(TdGuiScreen.Kind.Help));
        if(pauseOverlay!=null)
            pauseOverlay.Configure(ResumeFromPause,OpenPauseSettings,RestartFromPause,ReturnToLevels);
        else Debug.LogError(name+": Assign Pause Overlay in GameGuiCoordinator.",this);
        Bind();
    }
    private void LateUpdate(){Bind();}
    private void Bind()
    {
        var next=hud!=null&&hud.flow!=null?hud.flow.Session:null;if(session==next)return;
        Unbind();session=next;if(session==null)return;
        session.StateChanged+=StateChanged;session.SnapshotChanged+=Snapshot;Snapshot(session.GetSnapshot());StateChanged(session.State);
    }
    private void Snapshot(SessionSnapshot snapshot)
    {
        if(session!=null&&session.SessionId!=sessionId){sessionId=session.SessionId;startingLives=Mathf.Max(1,snapshot.Lives);DismissRestart();ClearResult();ClearOverlays();}
    }
    private void StateChanged(GameState state)
    {
        if(state==GameState.Victory||state==GameState.Defeat){ClearOverlays();ShowResult(state==GameState.Victory);return;}
        if(state==GameState.Paused&&!suppressPause&&pauseOverlay!=null)
            pauseOverlay.Show();
        if(state==GameState.Preparing||state==GameState.Running){ClearOverlays();ClearResult();}
    }
    private void ResumeFromPause(){if(session!=null&&session.State==GameState.Paused)session.Resume();}
    private void OpenPauseSettings()
    {
        if(session==null||session.State!=GameState.Paused)return;
        pauseOverlay.Hide();
        TdGuiScreen.OpenOverlay(TdGuiScreen.Kind.Settings,theme,transform,()=>{if(this!=null&&pauseOverlay!=null&&session!=null&&session.State==GameState.Paused)pauseOverlay.Show();});
    }
    private void RestartFromPause(){RequestRestart();}
    private bool CameFromCampaignMap => GuiNavigation.ReturnScene == CampaignMapProgress.SceneName;
    private void ReturnToLevels() => GuiNavigation.Go(CameFromCampaignMap ? CampaignMapProgress.SceneName : "Levels", theme);
    private void Utility(TdGuiScreen.Kind kind)
    {
        if(session==null||!session.BuildAllowed)return;suppressPause=true;bool resume=session.Pause();suppressPause=false;
        TdGuiScreen.OpenOverlay(kind,theme,transform,()=>{if(resume&&session!=null&&session.State==GameState.Paused)session.Resume();});
    }
    private void ShowResult(bool won)
    {
        var library=UiPrefabLibrary.Load();var view=won?victoryOverlay:defeatOverlay;
        if(view==null&&library!=null)
        {
            var prefab=won?library.victoryOverlay:library.defeatOverlay;
            if(prefab!=null){view=Instantiate(prefab,transform,false);view.Hide();if(won)victoryOverlay=view;else defeatOverlay=view;}
        }
        if(view==null){Debug.LogError("Missing authored result overlay",this);return;}
        if(view.gameObject.activeSelf)return;
        if (recordedSession != session.SessionId)
        {
            recordedSession = session.SessionId;
            PlayerProgress.RecordCampaignRun(gameObject.scene.name, session.Lives, won);
        }
        int stars=0;
        if(won)
        {
            string scene=gameObject.scene.name;if(awardedSession!=session.SessionId){stars=PlayerProgress.Award(scene,session.Lives,startingLives);awardedSession=session.SessionId;}else stars=PlayerProgress.Stars(scene);
        }
        int level;int.TryParse(gameObject.scene.name.Replace("Level",""),out level);string next="Level"+(level+1).ToString("00");
        bool canContinue=!won||Application.CanStreamedLevelBeLoaded(next);
        string ending=string.IsNullOrEmpty(victoryEnding)?"BEST: "+PlayerProgress.Stars(gameObject.scene.name)+" STARS":victoryEnding;
        view.Show(session.Lives,stars,ending,canContinue,
            ReturnToLevels,
            () =>
            {
                if (!won) hud?.RequestRestart();
                else if (CameFromCampaignMap) GuiNavigation.Go(next, theme);
                else
                {
                    GuiNavigation.PendingLevel = next;
                    GuiNavigation.ReturnScene = "Levels";
                    GuiNavigation.Go("Difficulty", theme);
                }
            });
    }
    private void ClearResult(){if(victoryOverlay!=null)victoryOverlay.Hide();if(defeatOverlay!=null)defeatOverlay.Hide();}
    private void ClearOverlays(){foreach(var gui in GetComponentsInChildren<TdGuiScreen>(true))if(gui.overlay){gui.closed=null;gui.gameObject.SetActive(false);}if(pauseOverlay!=null)pauseOverlay.Hide();}
    private void Unbind(){if(session!=null){session.StateChanged-=StateChanged;session.SnapshotChanged-=Snapshot;}session=null;}
    private void OnDisable(){DismissRestart();Unbind();ClearOverlays();ClearResult();}
}
