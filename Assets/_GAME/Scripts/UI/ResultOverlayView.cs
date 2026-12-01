using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class ResultOverlayView : MonoBehaviour
{
    public Button levelSelect,continueButton;
    public Image starsImage;
    public Sprite[] starRatings;
    [Tooltip("Text may include {lives}, {stars}, {ending}.")]
    public Text message;
    public Text finalMessage;
    private Action selectAction,continueAction;
    private string messageTemplate;
    public void Show(int lives,int stars,string ending,bool canContinue,Action onSelect,Action onContinue)
    {
        selectAction=onSelect;continueAction=onContinue;
        if(message!=null){if(messageTemplate==null)messageTemplate=message.text;message.text=messageTemplate.Replace("{lives}",lives.ToString()).Replace("{stars}",stars.ToString()).Replace("{ending}",ending??"");}
        if(starsImage!=null&&starRatings!=null&&starRatings.Length>0)starsImage.sprite=starRatings[Mathf.Clamp(stars,0,starRatings.Length-1)];
        if(continueButton!=null)continueButton.interactable=canContinue;
        if(finalMessage!=null)finalMessage.gameObject.SetActive(!canContinue);
        gameObject.SetActive(true);transform.SetAsLastSibling();
    }
    public void Hide(){gameObject.SetActive(false);}
    private void OnEnable(){if(!Application.isPlaying)return;if(levelSelect!=null)levelSelect.onClick.AddListener(Select);if(continueButton!=null)continueButton.onClick.AddListener(Continue);}
    private void OnDisable(){if(levelSelect!=null)levelSelect.onClick.RemoveListener(Select);if(continueButton!=null)continueButton.onClick.RemoveListener(Continue);}
    private void Select(){GuiAudio.Click();selectAction?.Invoke();}
    private void Continue(){GuiAudio.Click();continueAction?.Invoke();}
}
