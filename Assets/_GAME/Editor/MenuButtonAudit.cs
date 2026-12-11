using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TowerDefense.Ranked;

public static class MenuButtonAudit
{
    public const string Folder="Docs/Validation/MenuButtonAudit/";
    static int shots,presses;
    static readonly HashSet<string> seen=new HashSet<string>();
    public static void Reset(){Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"report.txt","Menu button / visual audit\n");seen.Clear();shots=presses=0;}
    public static void Note(string message){File.AppendAllText(Folder+"report.txt",message+"\n");}
    static Button[] Buttons()=>UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(x=>x.gameObject.scene==SceneManager.GetActiveScene()).ToArray();
    static Button Find(string name)=>Buttons().LastOrDefault(x=>x.name==name&&x.IsInteractable());
    public static void Press(Button b)
    {
        if(b==null||!b.IsInteractable())throw new Exception("Missing or disabled audit button "+b?.name);
        Canvas.ForceUpdateCanvases();var canvas=b.GetComponentInParent<Canvas>().rootCanvas;
        var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var rect=(RectTransform)b.transform;
        var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();RaycastResult hit=default;
        var scroll=b.GetComponentInParent<ScrollRect>();
        for(int attempt=0;attempt<(scroll!=null?12:1);attempt++)
        {
            if(attempt>0){scroll.verticalNormalizedPosition=1-(attempt-1)/10f;Canvas.ForceUpdateCanvases();}
            data.position=RectTransformUtility.WorldToScreenPoint(cam,rect.TransformPoint(rect.rect.center));
            hits.Clear();EventSystem.current.RaycastAll(data,hits);hit=hits.FirstOrDefault();
            if(hit.gameObject!=null&&hit.gameObject.GetComponentInParent<Button>()==b)break;
        }
        if(hit.gameObject==null||hit.gameObject.GetComponentInParent<Button>()!=b)
            throw new Exception("Button center blocked: "+b.name+" by "+hit.gameObject?.name);
        EventSystem.current.SetSelectedGameObject(b.gameObject);
        ExecuteEvents.Execute(b.gameObject,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(b.gameObject,data,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(b.gameObject,data,ExecuteEvents.pointerClickHandler);
        presses++;Note("CLICK "+SceneManager.GetActiveScene().name+" / "+AnimationUtility.CalculateTransformPath(b.transform,null));
    }
    static void P(string name)=>Press(Find(name));
    static void Ensure(bool value,string message){if(!value)throw new Exception(message);Note("PASS "+message);}
    public static IEnumerator Probe(string scene)
    {
        if(!seen.Add(scene))yield break;
        yield return null;yield return null;
        Note("\nSCENE "+scene);
        foreach(var b in Buttons())Note((b.IsInteractable()?"CONTROL ":"DISABLED ")+AnimationUtility.CalculateTransformPath(b.transform,null));
        Capture(scene+"-initial");
        if(scene=="CommandCamp")
        {
            foreach(string name in new[]{"Mail","Friends 0","Friends 1","Friends 2","Quests"})
            {P(name);yield return null;Capture("camp-"+name);Press(Buttons().Single(b=>b.name=="Close"));yield return null;}
        }
        if(scene=="CommanderProfile")
        {
            P("Bản đồ chiến dịch");yield return null;Capture("profile-banner");P("Đấu trường");yield return null;
            P("Chi tiết Elo");yield return null;Capture("profile-elo");P("Đóng");yield return null;
            P("Đổi ảnh đại diện");yield return null;
            var choices=Buttons().Where(b=>b.transform.Find("Portrait")!=null).Select(b=>b.name).ToArray();
            foreach(string name in choices){P(name);yield return null;}
            Capture("profile-avatar");P("Lưu ảnh");yield return null;
            P("Đổi ảnh đại diện");yield return null;P("Đóng");yield return null;
            string saved=JsonUtility.ToJson(PlayerProgress.Data);string remembered=PlayerPrefs.GetString("RankedLocal.LastName","");
            PlayerProgress.Data.renamedAt=0;
            P("Đổi tên");yield return null;
            var input=UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single(x=>x.gameObject.activeInHierarchy);
            input.text="";P("Tiếp tục");yield return null;Capture("profile-name-validation");
            input.text=PlayerProgress.DisplayName=="AuditCmd7"?"AuditCmd8":"AuditCmd7";
            P("Tiếp tục");yield return null;Capture("profile-name-confirm");
            // Modal Back shares its caption with the page Back, select the one inside Modal.
            Press(Buttons().Last(b=>b.name=="Quay lại"&&b.GetComponentsInParent<Transform>().Any(t=>t.name=="Modal")));yield return null;
            P("Tiếp tục");yield return null;P("Xác nhận");yield return null;
            Ensure(PlayerProgress.Data.renamedAt>0,"rename confirmation applies 30-day lock");
            P("Đổi tên");yield return null;Capture("profile-name-cooldown");P("Đóng");yield return null;
            PlayerPrefs.SetString(PlayerProgress.SaveKey,saved);PlayerPrefs.SetString("RankedLocal.LastName",remembered);PlayerProgress.Reload();
            typeof(CommanderProfileUi).GetMethod("RefreshIdentity",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(UnityEngine.Object.FindFirstObjectByType<CommanderProfileUi>(),null);
            P("Đổi tên");yield return null;
            if(Find("Hủy")!=null)P("Hủy");else P("Đóng");yield return null;
            P("Lịch sử đấu");yield return null;
            foreach(string filter in new[]{"Đấu hạng 1v1","Phòng riêng","Phó bản"}){P(filter);yield return null;ScrollAll();Capture("profile-history-"+filter);}
            // The profile tab and history filter both use Phó bản; choose the navigation side.
            Press(Buttons().First(b=>b.name=="Phó bản"&&b.transform.parent.name=="Profile and navigation"));yield return null;
            var rowNames=Buttons().Where(b=>b.GetComponentsInParent<ScrollRect>().Length>0).Select(b=>b.name).ToArray();
            foreach(string name in rowNames)
            {
                var b=Find(name);BringIntoView(b);yield return null;Press(b);yield return null;P("Đóng");yield return null;
            }
            ScrollAll();Capture("profile-campaign-scroll");P("Tổng quan");yield return null;
        }
        if(scene=="Shop")
        {
            var view=UnityEngine.Object.FindFirstObjectByType<ShopScreenUi>();var root=view.transform.Find("Shop Layout");
            string saved=PlayerPrefs.GetString(ShopProgress.SaveKey,"");
            PlayerPrefs.SetString(ShopProgress.SaveKey,JsonUtility.ToJson(new ShopProgress.Save{crystals=50000,gems=50000}));ShopProgress.Reload();
            for(int tab=0;tab<3;tab++)
            {
                P("Tab "+tab);yield return null;
                var items=view.catalog.items.Where(x=>x.category==tab).ToArray();
                for(int i=0;i<items.Length;i++)
                {
                    Press(root.Find("Viewport/Content/Card "+i).GetComponent<Button>());yield return null;
                    int before=ShopProgress.Quantity(items[i].id);
                    Press(root.Find("Viewport/Content/Card "+i+"/Buy").GetComponent<Button>());yield return null;
                    if(i==0)Capture("shop-confirm-"+tab);
                    P("Action 0");yield return null;Ensure(ShopProgress.Quantity(items[i].id)==before,"cancel purchase "+items[i].id);
                    P("Primary");yield return null;P("Action 1");yield return null;
                    Ensure(ShopProgress.Quantity(items[i].id)==before+1,"buy "+items[i].id);
                    if(items[i].Consumable){P("Use");yield return null;Ensure(ShopProgress.Quantity(items[i].id)==before,"use "+items[i].id);}
                    else {P("Primary");yield return null;Ensure(ShopProgress.Equipped(items[i]),"equip "+items[i].id);}
                }
                Capture("shop-tab-"+tab);
            }
            Press(root.Find("Gems/Topup").GetComponent<Button>());yield return null;Capture("shop-topup");
            foreach(int amount in new[]{100,500,1200})
            {
                if(!view.ModalOpen)view.ShowTopup();yield return null;
                P("Pack "+amount);yield return null;P("Action 0");yield return null;
                int old=ShopProgress.Data.gems;P("Pack "+amount);yield return null;P("Action 1");yield return null;
                Ensure(ShopProgress.Data.gems==old+amount,"test topup "+amount);
            }
            view.HideModal();
            PlayerPrefs.SetString(ShopProgress.SaveKey,JsonUtility.ToJson(new ShopProgress.Save{crystals=0,gems=0}));ShopProgress.Reload();view.OpenCategory(0);
            P("Primary");yield return null;P("Action 1");yield return null;Capture("shop-no-funds");
            Ensure(view.ModalOpen,"insufficient funds displays feedback");
            P("Action 1");yield return null;view.HideModal();
            if(saved=="")PlayerPrefs.DeleteKey(ShopProgress.SaveKey);else PlayerPrefs.SetString(ShopProgress.SaveKey,saved);
            ShopProgress.Reload();view.OpenCategory(0);
        }
        if(scene=="Settings")
        {
            foreach(string name in new[]{"Music Toggle","Sound Toggle","Quality Minus","Quality Plus"}){P(name);yield return null;P(name);yield return null;}
            foreach(var slider in UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsSortMode.None)){float old=slider.value;slider.value=0;yield return null;slider.value=1;yield return null;slider.value=old;}
            Capture("settings-controls");
        }
        if(scene=="CampaignStageDetails")
        {
            var view=UnityEngine.Object.FindFirstObjectByType<CampaignStageDetails>();var so=new SerializedObject(view);var pages=so.FindProperty("pages");
            if(pages!=null)for(int i=0;i<pages.arraySize;i++){Press((Button)pages.GetArrayElementAtIndex(i).FindPropertyRelative("tab").objectReferenceValue);yield return null;ScrollAll();Capture("stage-tab-"+i);}
        }
        if(scene=="RankedOverview")
        {
            P("Rank Badge");yield return null;Capture("rank-gallery");
            for(int i=0;i<6&&Find("Previous Tier")!=null;i++){P("Previous Tier");yield return null;}
            for(int i=0;i<6&&Find("Next Tier")!=null;i++){P("Next Tier");yield return null;}
            P("Close");yield return null;P("Roster");yield return null;Capture("rank-roster");P("Close");yield return null;
            P("Room ID");yield return null;P("Join by ID");yield return null;Capture("rank-room-validation");P("Close");yield return null;
        }
        if(scene=="RankedLobby")
        {
            P("Find Match");yield return null;yield return null;Capture("rank-search");P("Cancel");yield return null;
            P("Create Private Room");yield return null;yield return null;Capture("rank-private-room");
            string clipboard=GUIUtility.systemCopyBuffer;P("Copy Room ID");yield return null;GUIUtility.systemCopyBuffer=clipboard;
            P("Ready");yield return null;Capture("rank-ready");P("Ready");yield return null;
            P("Back");yield return null;yield return null;
            Ensure(!RankedSession.Current.InPrivateRoom,"private room Back returns to matchmaking");
        }
        if(scene=="RankedLeaderboard"||scene=="News"||scene=="Help"||scene=="AboutUs")
        {ScrollAll();Capture(scene+"-scroll");}
        AuditText();Note("FINISHED "+scene+"; cumulative clicks="+presses);
    }
    static void BringIntoView(Button button)
    {
        var scroll=button.GetComponentInParent<ScrollRect>();if(scroll==null)return;
        Canvas.ForceUpdateCanvases();var pos=scroll.content.InverseTransformPoint(button.transform.position);
        float top=scroll.content.rect.yMax;float range=scroll.content.rect.height-scroll.viewport.rect.height;
        if(range>0)scroll.verticalNormalizedPosition=1-Mathf.Clamp01((top-pos.y-scroll.viewport.rect.height*.5f)/range);
        Canvas.ForceUpdateCanvases();
    }
    static void ScrollAll(){foreach(var scroll in UnityEngine.Object.FindObjectsByType<ScrollRect>(FindObjectsSortMode.None)){scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();scroll.verticalNormalizedPosition=1;}}
    static void AuditText()
    {
        Canvas.ForceUpdateCanvases();
        foreach(var text in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
        {
            if(!text.enabled||!text.gameObject.activeInHierarchy||string.IsNullOrWhiteSpace(text.text)||text.GetComponentInParent<InputField>()!=null)continue;
            var settings=text.GetGenerationSettings(text.rectTransform.rect.size);var generator=new TextGenerator();generator.Populate(text.text,settings);
            int size=text.resizeTextForBestFit?generator.fontSizeUsedForBestFit:text.fontSize;
            settings.resizeTextForBestFit=false;settings.fontSize=Mathf.Max(1,size);
            float height=generator.GetPreferredHeight(text.text,settings)/text.pixelsPerUnit;
            float width=generator.GetPreferredWidth(text.text,settings)/text.pixelsPerUnit;
            if(height>text.rectTransform.rect.height+3||(text.horizontalOverflow==HorizontalWrapMode.Overflow&&width>text.rectTransform.rect.width+3))
                Note("REVIEW TEXT "+SceneManager.GetActiveScene().name+" / "+AnimationUtility.CalculateTransformPath(text.transform,null)+" / "+text.text.Replace('\n',' ') +" measured="+width+"x"+height+" rect="+text.rectTransform.rect.size);
        }
    }
    static void Capture(string label)
    {
        AuditText();var canvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).FirstOrDefault(c=>c.isRootCanvas&&c.gameObject.scene==SceneManager.GetActiveScene());
        var camera=Camera.main!=null?Camera.main:UnityEngine.Object.FindFirstObjectByType<Camera>();if(canvas==null||camera==null)return;
        var scaler=canvas.GetComponent<CanvasScaler>();bool enabled=scaler!=null&&scaler.enabled;float factor=canvas.scaleFactor;
        var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;float plane=canvas.planeDistance;var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;int culling=camera.cullingMask;
        var rt=new RenderTexture(1600,900,24);var texture=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try
        {
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=5;
            camera.cullingMask=-1;
            if(scaler!=null)scaler.enabled=false;canvas.scaleFactor=scaler!=null?1600/scaler.referenceResolution.x:1;camera.targetTexture=rt;
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1600,900),0,0);texture.Apply();
            foreach(char invalid in Path.GetInvalidFileNameChars())label=label.Replace(invalid,'_');
            File.WriteAllBytes(Folder+(++shots).ToString("000")+"-"+label+".png",texture.EncodeToPNG());
        }
        finally{canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;camera.cullingMask=culling;camera.targetTexture=oldTarget;RenderTexture.active=oldActive;canvas.scaleFactor=factor;if(scaler!=null)scaler.enabled=enabled;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(texture);Canvas.ForceUpdateCanvases();}
    }
}
