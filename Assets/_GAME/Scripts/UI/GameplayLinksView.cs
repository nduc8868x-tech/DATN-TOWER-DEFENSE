using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameplayLinksView : MonoBehaviour
{
    public Button settings,help;
    private Action settingsAction,helpAction;
    public void Configure(Action onSettings,Action onHelp){settingsAction=onSettings;helpAction=onHelp;}
    private void OnEnable(){if(!Application.isPlaying)return;if(settings!=null)settings.onClick.AddListener(Settings);if(help!=null)help.onClick.AddListener(Help);}
    private void OnDisable(){if(settings!=null)settings.onClick.RemoveListener(Settings);if(help!=null)help.onClick.RemoveListener(Help);}
    private void Settings(){GuiAudio.Click();settingsAction?.Invoke();}
    private void Help(){GuiAudio.Click();helpAction?.Invoke();}
}
