using System;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PauseOverlayView : MonoBehaviour
{
    [Header("Assign buttons; their names and layout can be edited freely")]
    [SerializeField] private Button closeButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button levelsButton;

    private Action resume,settings,restart,levels;
    private bool listening;
    public bool IsVisible => gameObject.activeInHierarchy;
    public void Configure(Action onResume,Action onSettings,Action onRestart,Action onLevels)
    {resume=onResume;settings=onSettings;restart=onRestart;levels=onLevels;}
    public void Show(){gameObject.SetActive(true);transform.SetAsLastSibling();}
    public void Hide(){gameObject.SetActive(false);}
    private void OnEnable()
    {
        if(!Application.isPlaying||listening)return;
        if(closeButton==null||resumeButton==null||settingsButton==null||restartButton==null||levelsButton==null)
        {Debug.LogError(name+": Pause overlay button reference is missing.",this);return;}
        closeButton.onClick.AddListener(Resume);resumeButton.onClick.AddListener(Resume);
        settingsButton.onClick.AddListener(Settings);restartButton.onClick.AddListener(Restart);levelsButton.onClick.AddListener(Levels);listening=true;
    }
    private void OnDisable()
    {
        if(!listening)return;
        if(closeButton!=null)closeButton.onClick.RemoveListener(Resume);if(resumeButton!=null)resumeButton.onClick.RemoveListener(Resume);
        if(settingsButton!=null)settingsButton.onClick.RemoveListener(Settings);if(restartButton!=null)restartButton.onClick.RemoveListener(Restart);if(levelsButton!=null)levelsButton.onClick.RemoveListener(Levels);listening=false;
    }
    private void Resume(){GuiAudio.Click();resume?.Invoke();}
    private void Settings(){GuiAudio.Click();settings?.Invoke();}
    private void Restart(){GuiAudio.Click();restart?.Invoke();}
    private void Levels(){GuiAudio.Click();levels?.Invoke();}
}
