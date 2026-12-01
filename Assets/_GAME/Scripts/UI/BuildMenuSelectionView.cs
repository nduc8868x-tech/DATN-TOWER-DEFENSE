using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public sealed class BuildMenuSelectionView : MonoBehaviour
{
    [Serializable] public sealed class Description {public string towerId,title;[TextArea] public string body;}
    public Description[] descriptions;
    public RectTransform infoCard;
    public Text titleText,descriptionText,statsText,hintText;
    public float sideGap=14,edgePadding=18;
    public void Show(TowerData data)
    {
        if(infoCard==null||data==null||!data.TryGetLevel(1,out var stats,out _)){Hide();return;}
        var entry=Array.Find(descriptions??new Description[0],x=>x.towerId==data.towerId);
        if(titleText!=null)titleText.text=entry!=null?entry.title:data.name;
        if(descriptionText!=null)descriptionText.text=entry!=null?entry.body:"";
        if(hintText!=null)hintText.text="Bấm dấu tick lần nữa để xây";
        var prefab=data.PrefabForLevel(1);var squad=prefab!=null?prefab.GetComponent<BarracksCombat>():null;
        if(statsText!=null)statsText.text=squad!=null?
            "2 lính · "+squad.soldierHP[0]+" HP/lính\n"+squad.soldierDamage[0]+" sát thương · "+squad.attackInterval[0].ToString("0.##",CultureInfo.InvariantCulture)+" giây/đòn":
            "Sát thương: "+stats.damage+(stats.radius>0?" · Vùng: "+stats.radius.ToString("0.#",CultureInfo.InvariantCulture):"")+"\nTầm: "+stats.range.ToString("0.#",CultureInfo.InvariantCulture)+" · Nhịp: "+stats.cooldown.ToString("0.##",CultureInfo.InvariantCulture)+" giây";
        infoCard.gameObject.SetActive(true);Place();
    }
    public void Hide()
    {
        if(infoCard!=null)infoCard.gameObject.SetActive(false);
        foreach(var button in GetComponentsInChildren<BuildPurchaseButtonView>(true))button.SetSelected(false);
    }
    private void LateUpdate(){if(infoCard!=null&&infoCard.gameObject.activeSelf)Place();}
    private void Place()
    {
        var menu=(RectTransform)transform;var canvas=GetComponentInParent<Canvas>();if(canvas==null)return;var bounds=(RectTransform)canvas.rootCanvas.transform;
        float offset=menu.rect.width*.5f+sideGap+infoCard.rect.width*.5f;
        infoCard.anchoredPosition=new Vector2(offset,0);var corners=new Vector3[4];infoCard.GetWorldCorners(corners);
        if(bounds.InverseTransformPoint(corners[2]).x>bounds.rect.xMax-edgePadding)infoCard.anchoredPosition=new Vector2(-offset,0);
        infoCard.GetWorldCorners(corners);Vector3 min=bounds.InverseTransformPoint(corners[0]),max=bounds.InverseTransformPoint(corners[2]);
        float dx=min.x<bounds.rect.xMin+edgePadding?bounds.rect.xMin+edgePadding-min.x:max.x>bounds.rect.xMax-edgePadding?bounds.rect.xMax-edgePadding-max.x:0;
        float dy=min.y<bounds.rect.yMin+edgePadding?bounds.rect.yMin+edgePadding-min.y:max.y>bounds.rect.yMax-edgePadding?bounds.rect.yMax-edgePadding-max.y:0;
        infoCard.position+=bounds.TransformVector(new Vector3(dx,dy,0));
    }
}
