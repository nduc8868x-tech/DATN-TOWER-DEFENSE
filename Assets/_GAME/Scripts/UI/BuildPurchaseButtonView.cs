using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public sealed class BuildPurchaseButtonView : MonoBehaviour
{
    public Text priceText;
    public Graphic icon;
    public GameObject confirmationTick;
    public CanvasGroup visualGroup;
    [Range(.1f,1f)] public float unavailableAlpha=.38f;
    private void OnEnable(){EnsureGroup();}
    private void EnsureGroup(){if(visualGroup==null)visualGroup=GetComponent<CanvasGroup>();if(visualGroup==null)visualGroup=gameObject.AddComponent<CanvasGroup>();}
    public void Refresh(Button button,string price,bool selected)
    {
        EnsureGroup();
        if(priceText!=null){priceText.text=price;priceText.color=button.interactable?new Color(1,.86f,.15f):new Color(.85f,.68f,.3f);}
        if(visualGroup!=null)visualGroup.alpha=button.interactable?1:unavailableAlpha;
        SetSelected(selected);
    }
    public void SetSelected(bool selected){if(icon!=null)icon.gameObject.SetActive(!selected);if(confirmationTick!=null)confirmationTick.SetActive(selected);}
}
