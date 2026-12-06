using System;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class RestartConfirmationView : MonoBehaviour
{
    [SerializeField] Button confirmButton,cancelButton,closeButton;
    Action confirm,cancel;bool listening;
    public bool IsVisible=>gameObject.activeInHierarchy;
    public Button ConfirmButton=>confirmButton;
    public Button CancelButton=>cancelButton;
    public void Show(Action onConfirm,Action onCancel)
    {confirm=onConfirm;cancel=onCancel;gameObject.SetActive(true);transform.SetAsLastSibling();}
    public void Hide(){confirm=null;cancel=null;gameObject.SetActive(false);}
    void OnEnable()
    {
        if(!Application.isPlaying||listening)return;
        if(confirmButton==null||cancelButton==null){Debug.LogError("Restart confirmation buttons are not assigned",this);return;}
        confirmButton.onClick.AddListener(Confirm);cancelButton.onClick.AddListener(Cancel);if(closeButton!=null)closeButton.onClick.AddListener(Cancel);listening=true;
    }
    void OnDisable()
    {
        if(!listening)return;
        confirmButton.onClick.RemoveListener(Confirm);cancelButton.onClick.RemoveListener(Cancel);if(closeButton!=null)closeButton.onClick.RemoveListener(Cancel);listening=false;
    }
    void Confirm(){var action=confirm;confirm=null;cancel=null;GuiAudio.Click();action?.Invoke();}
    void Cancel(){var action=cancel;confirm=null;cancel=null;GuiAudio.Click();action?.Invoke();}
}
