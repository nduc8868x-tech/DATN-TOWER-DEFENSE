using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class ShopScreenUi : MonoBehaviour
{
    public const string SceneName = "Shop";
    public static int EntryCategory;
    public static bool OpenTopupOnEntry;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetEntry(){EntryCategory=0;OpenTopupOnEntry=false;}
    public static readonly string[] CategoryTitles={"SKIN QUÁI","SKIN THÁP","VẬT PHẨM"};
    public TdGuiTheme theme;
    public ShopCatalog catalog;
    public ShopArtSet artSet;
    public Font headingFont, readingFont;
    [Tooltip("Mô phỏng nạp kim cương, không thanh toán thật.")]
    public bool allowTestTopup = true;
    public string returnScene = "MainMenu";
    static readonly Color Cream = new Color32(255, 235, 193, 255);
    static readonly Color Paper = new Color32(228, 197, 142, 255);
    static readonly Color Ink = new Color32(67, 39, 16, 255);
    static readonly Color Brown = new Color32(98, 55, 27, 255);
    ShopItem[] visible = Array.Empty<ShopItem>();
    ShopItem selected;
    int category;
    RectTransform content, detail, modal, toast;
    Text crystals, gems;
    Button[] tabs;
    string toastMessage;
    float toastUntil;
    bool bound;
    public int Category => category;
    public string SelectedId => selected?.id;
    public bool ModalOpen => modal != null && modal.gameObject.activeSelf;
    Sprite Art(string key) => theme != null ? theme.Get(key) : null;
    static RectTransform R(Transform p, string n, Vector2 s, Vector2 a) => TdGuiScreen.Rect(p,n,s,a);
    static Text T(Transform p,string n,string value,Vector2 s,Vector2 at,int font,Color color)
    {
        var t=TdGuiScreen.Label(p,n,value,s,at,font);t.color=color;t.fontStyle=FontStyle.Bold;
        t.resizeTextForBestFit=true;t.resizeTextMinSize=12;t.resizeTextMaxSize=font;
        t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
        var o=t.GetComponent<Outline>();o.enabled=color!=Ink;return t;
    }
    static Image P(Transform p,string n,Vector2 s,Vector2 at,Color color)
    {var im=TdGuiScreen.Picture(p,n,null,s,at);im.color=color;return im;}
    Button B(Transform p,string n,string text,Vector2 s,Vector2 at,UnityAction action=null)
    {
        var b=TdGuiScreen.Button(p,n,artSet!=null?artSet.button:Art("shop/button_empty"),s,at);
        var caption=T(b.transform,"Caption",text,s-new Vector2(30,10),Vector2.zero,24,Cream);
        if(headingFont!=null){caption.font=headingFont;caption.fontStyle=FontStyle.Normal;}
        if(action!=null)b.onClick.AddListener(()=>{GuiAudio.Click();action();});return b;
    }
    public void BuildLayout()
    {
        if(transform.Find("Shop Layout")!=null)return;
        if(theme==null)theme=Resources.Load<TdGuiTheme>("TdGuiTheme");
        var root=R(transform,"Shop Layout",new Vector2(1600,900),Vector2.zero);
        var forest=TdGuiScreen.Picture(root,"Forest",Art("shop/bg"),new Vector2(1600,900),Vector2.zero);
        forest.color=new Color(.62f,.62f,.62f,1);
        TdGuiScreen.Picture(root,"Board",Art("shop/table"),new Vector2(1398,747),new Vector2(0,-50));
        TdGuiScreen.Picture(root,"Left Rope",Art("shop/rope_big"),new Vector2(27,179),new Vector2(-344,385));
        TdGuiScreen.Picture(root,"Right Rope",Art("shop/rope_big"),new Vector2(27,179),new Vector2(318,385));
        TdGuiScreen.Picture(root,"Header",Art("shop/header_shop"),new Vector2(394,157),new Vector2(0,354));
        var back=TdGuiScreen.Button(root,"Back",Art("levels/button_left"),new Vector2(100,100),new Vector2(-710,362));
        var close=TdGuiScreen.Button(root,"Close",Art("shop/button_close"),new Vector2(92,92),new Vector2(710,362));
        Wallet(root,"Crystals",new Vector2(317,360),false);
        Wallet(root,"Gems",new Vector2(537,360),true);
        for(int i=0;i<3;i++)B(root,"Tab "+i,CategoryTitles[i],new Vector2(221,96),new Vector2(-543,160-i*130));
        var viewport=R(root,"Viewport",new Vector2(768,620),new Vector2(-14,-62));
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit=P(viewport,"Scroll Hit",viewport.sizeDelta,Vector2.zero,new Color(0,0,0,0));hit.raycastTarget=true;
        var list=R(viewport,"Content",new Vector2(768,620),Vector2.zero);
        list.anchorMin=list.anchorMax=new Vector2(.5f,1);list.pivot=new Vector2(.5f,1);list.anchoredPosition=Vector2.zero;
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=list;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;
        for(int i=0;i<6;i++)CreateCell(list,i);
        var pane=R(root,"Detail",new Vector2(233,620),new Vector2(515,-62));
        P(pane,"Frame",pane.sizeDelta,Vector2.zero,new Color32(180,177,158,255));
        P(pane,"Body",pane.sizeDelta-new Vector2(7,7),Vector2.zero,new Color32(65,42,28,255));
        var preview=TdGuiScreen.Picture(pane,"Preview",null,new Vector2(205,233),new Vector2(0,174));preview.preserveAspect=true;
        P(pane,"Title Back",new Vector2(207,48),new Vector2(0,25),Brown);
        T(pane,"Title","",new Vector2(198,44),new Vector2(0,25),23,Cream);
        P(pane,"Paper",new Vector2(207,190),new Vector2(0,-103),Paper);
        T(pane,"Description","",new Vector2(187,132),new Vector2(0,-84),20,Ink);
        T(pane,"Status","",new Vector2(187,37),new Vector2(0,-173),16,Ink);
        PriceButton(pane,"Primary",new Vector2(204,66),new Vector2(0,-262));
        B(pane,"Use","DÙNG",new Vector2(165,36),new Vector2(0,-218));
        var shade=P(root,"Modal",new Vector2(1600,900),Vector2.zero,new Color(0,0,0,.80f));shade.raycastTarget=true;
        var box=R(shade.transform,"Box",new Vector2(900,550),Vector2.zero);
        TdGuiScreen.Picture(box,"Board",Art("shop/table"),box.sizeDelta,Vector2.zero);
        T(box,"Title","",new Vector2(780,65),new Vector2(0,190),35,Cream);
        T(box,"Message","",new Vector2(740,170),new Vector2(0,70),24,Cream);
        R(box,"Actions",new Vector2(760,90),new Vector2(0,-190));
        R(box,"Packs",new Vector2(760,220),new Vector2(0,-22));
        shade.gameObject.SetActive(false);
        var message=R(root,"Toast",new Vector2(900,55),new Vector2(0,-410));
        P(message,"Back",message.sizeDelta,Vector2.zero,new Color32(56,37,22,245));
        T(message,"Message","",new Vector2(870,50),Vector2.zero,23,Cream);message.gameObject.SetActive(false);
    }
    void Wallet(Transform p,string name,Vector2 at,bool premium)
    {
        var r=R(p,name,new Vector2(205,60),at);P(r,"Frame",r.sizeDelta,Vector2.zero,new Color32(180,177,158,255));P(r,"Wood",r.sizeDelta-new Vector2(7,7),Vector2.zero,Brown);
        var im=TdGuiScreen.Picture(r,"Icon",Art("shop/crystal_"+(premium?2:1)),new Vector2(30,30),new Vector2(-73,0));im.preserveAspect=true;if(premium)im.color=new Color(.85f,.5f,1);
        T(r,"Value","0",new Vector2(premium?100:135,50),new Vector2(premium?-3:11,0),31,Cream);
        if(premium){B(r,"Topup","+",new Vector2(40,43),new Vector2(77,0));StyleTopup(r.Find("Topup").GetComponent<Button>());}
    }
    void CreateCell(RectTransform list,int i)
    {
        var cell=R(list,"Card "+i,new Vector2(242,301),new Vector2(-260+(i%3)*260,-151-(i/3)*317));
        cell.anchorMin=cell.anchorMax=new Vector2(.5f,1);
        cell.anchoredPosition=new Vector2(-260+(i%3)*260,-151-(i/3)*317);
        var back=P(cell,"Frame",cell.sizeDelta,Vector2.zero,new Color32(150,106,58,255));back.raycastTarget=true;
        cell.gameObject.AddComponent<Button>().targetGraphic=back;
        P(cell,"Paper",cell.sizeDelta-new Vector2(6,6),Vector2.zero,Paper);
        P(cell,"Title Back",new Vector2(224,40),new Vector2(0,122),Brown);
        T(cell,"Title","",new Vector2(216,38),new Vector2(0,122),21,Cream);
        P(cell,"Rarity Back",new Vector2(128,23),new Vector2(0,85),Color.gray);
        T(cell,"Rarity","COMMON",new Vector2(124,22),new Vector2(0,85),16,Color.white);
        var icon=TdGuiScreen.Picture(cell,"Icon",null,new Vector2(198,128),new Vector2(0,2));icon.preserveAspect=true;
        PriceButton(cell,"Buy",new Vector2(186,48),new Vector2(0,-116));
        StyleCell(cell);
    }
    void PriceButton(Transform p,string name,Vector2 size,Vector2 at)
    {
        var b=B(p,name,"",size,at);
        var price=TdGuiScreen.Picture(b.transform,"Currency",Art("shop/crystal_1"),new Vector2(23,23),new Vector2(-46,0));price.preserveAspect=true;
        var label=b.transform.Find("Caption").GetComponent<Text>();label.rectTransform.sizeDelta=new Vector2(size.x-64,size.y-10);label.rectTransform.anchoredPosition=new Vector2(16,0);
    }
    void Start()
    {
        if(catalog==null){Debug.LogError("Shop Catalog is missing.",this);enabled=false;return;}
        if(transform.Find("Shop Layout")==null)BuildLayout();
        Bind();ApplyArtSet();GuiAudio.Ensure();OpenCategory(EntryCategory);EntryCategory=0;
        if(GuiNavigation.ReturnScene==CommandCampUi.SceneName)returnScene=CommandCampUi.SceneName;
        if(OpenTopupOnEntry){OpenTopupOnEntry=false;ShowTopup();}
    }
    public void PreviewLayout(){Bind();ApplyArtSet();OpenCategory(0);HideModal();}
    public void ApplyArtSet()
    {
        if(artSet==null)return;
        var root=transform.Find("Shop Layout");
        SetArt(root,"Board",artSet.board);SetArt(root,"Header",artSet.header);
        SetArt(root,"Back",artSet.backButton);SetArt(root,"Close",artSet.closeButton);
        SetArt(root,"Modal/Box/Board",artSet.board);
        for(int i=0;i<3;i++){var tab=root.Find("Tab "+i);((RectTransform)tab).anchoredPosition=new Vector2(-543,160-i*130);var label=tab.Find("Caption").GetComponent<Text>();label.text=CategoryTitles[i];label.fontSize=36;label.resizeTextMaxSize=36;}
        foreach(string name in new[]{"Crystals","Gems"})
        {
            SetArt(root,name+"/Frame",artSet.counter);
            root.Find(name+"/Wood").GetComponent<Image>().color=Color.clear;
            var currency=root.Find(name+"/Icon").GetComponent<Image>();currency.sprite=Currency(name=="Gems");currency.color=Color.white;
        }
        foreach(var b in root.GetComponentsInChildren<Button>(true))
        {
            if(b.name=="Back"||b.name=="Close"||b.name=="Topup")continue;
            b.image.sprite=artSet.button;b.image.color=Color.white;
        }
        for(int i=0;i<content.childCount;i++)StyleCell(content.GetChild(i));
        SetArt(detail,"Frame",artSet.previewFrame);detail.Find("Body").GetComponent<Image>().color=Color.clear;
        SetArt(detail,"Title Back",artSet.button);SetArt(detail,"Paper",artSet.descriptionPanel);
        SetArt(detail,"Primary",artSet.selectedButton);
        foreach(var text in root.GetComponentsInChildren<Text>(true))
        {
            var font=text.name=="Description"||text.name=="Message"||text.name=="Status"?readingFont:headingFont;
            if(font!=null){text.font=font;text.fontStyle=FontStyle.Normal;}
        }
    }
    static void SetArt(Transform root,string path,Sprite sprite)
    {
        if(sprite==null)return;var im=root.Find(path).GetComponent<Image>();im.sprite=sprite;im.type=Image.Type.Simple;im.color=Color.white;
    }
    void StyleCell(Transform cell)
    {
        if(artSet==null)return;
        SetArt(cell,"Frame",artSet.itemCard);cell.Find("Paper").GetComponent<Image>().color=Color.clear;
        SetArt(cell,"Title Back",artSet.button);SetArt(cell,"Buy",artSet.button);
    }
    void Bind()
    {
        if(bound)return;bound=true;var root=transform.Find("Shop Layout");
        crystals=root.Find("Crystals/Value").GetComponent<Text>();gems=root.Find("Gems/Value").GetComponent<Text>();
        content=(RectTransform)root.Find("Viewport/Content");detail=(RectTransform)root.Find("Detail");modal=(RectTransform)root.Find("Modal");toast=(RectTransform)root.Find("Toast");
        tabs=new Button[3];for(int i=0;i<3;i++){int n=i;tabs[i]=root.Find("Tab "+i).GetComponent<Button>();tabs[i].onClick.AddListener(()=>{GuiAudio.Click();OpenCategory(n);});}
        root.Find("Back").GetComponent<Button>().onClick.AddListener(Return);
        root.Find("Close").GetComponent<Button>().onClick.AddListener(Return);
        var topup=root.Find("Gems/Topup").GetComponent<Button>();StyleTopup(topup);topup.onClick.AddListener(ShowTopup);
        detail.Find("Primary").GetComponent<Button>().onClick.AddListener(Act);
        detail.Find("Use").GetComponent<Button>().onClick.AddListener(()=>{if(ShopProgress.Use(selected)){Refresh();Notify("Đã dùng thử "+selected.title+". Chưa áp dụng vào trận.");}});
    }
    void Return(){if(ModalOpen){HideModal();return;}GuiAudio.Click();GuiNavigation.Go(returnScene);}
    public static void StyleTopup(Button button)
    {
        // Button.image casts targetGraphic to Image. This control targets its Text
        // for hover feedback, so read the transparent hit Image from the object.
        var hitImage=button.GetComponent<Image>();
        hitImage.sprite=null;hitImage.color=Color.clear;hitImage.raycastTarget=true;
        var caption=button.transform.Find("Caption").GetComponent<Text>();
        caption.text="+";caption.rectTransform.sizeDelta=new Vector2(40,43);caption.rectTransform.anchoredPosition=Vector2.zero;
        caption.fontSize=36;caption.resizeTextMinSize=30;caption.resizeTextMaxSize=36;caption.color=Cream;
        button.targetGraphic=caption;
    }
    public void OpenCategory(int index)
    {
        category=Mathf.Clamp(index,0,2);visible=catalog.items.Where(x=>x.category==category).ToArray();selected=visible.FirstOrDefault();
        int count=Math.Max(6,visible.Length);for(int i=content.childCount;i<count;i++)CreateCell(content,i);
        content.sizeDelta=new Vector2(768,Math.Max(620,((count+2)/3)*317));content.anchoredPosition=Vector2.zero;
        Refresh();
    }
    public void SelectItem(string id){var item=visible.FirstOrDefault(x=>x.id==id);if(item!=null){selected=item;Refresh();}}
    void Refresh()
    {
        crystals.text=ShopProgress.Data.crystals.ToString("N0");gems.text=ShopProgress.Data.gems.ToString("N0");
        for(int i=0;i<tabs.Length;i++){tabs[i].image.color=artSet!=null?Color.white:i==category?new Color(1,.85f,.5f):Color.white;if(artSet!=null)tabs[i].image.sprite=i==category?artSet.selectedButton:artSet.button;}
        for(int i=0;i<content.childCount;i++)
        {
            var cell=content.GetChild(i);cell.gameObject.SetActive(i<visible.Length);if(i>=visible.Length)continue;
            var item=visible[i];SetText(cell,"Title",item.title);SetText(cell,"Rarity",item.rarity);
            var rarity=cell.Find("Rarity Back").GetComponent<Image>();
            int rarityIndex=item.rarity=="EPIC"?2:item.rarity=="RARE"?1:0;
            if(artSet!=null&&artSet.rarityRibbons!=null&&artSet.rarityRibbons.Length>rarityIndex){rarity.sprite=artSet.rarityRibbons[rarityIndex];rarity.color=Color.white;}
            else rarity.color=rarityIndex==2?new Color32(153,73,187,255):rarityIndex==1?new Color32(39,140,182,255):new Color32(120,129,138,255);
            cell.Find("Frame").GetComponent<Image>().color=artSet!=null?Color.white:item==selected?new Color32(255,208,102,255):new Color32(150,106,58,255);
            var frame=cell.Find("Frame");
            var selectedOutline=frame.GetComponent<Outline>();
            if(artSet!=null){if(selectedOutline==null)selectedOutline=frame.gameObject.AddComponent<Outline>();selectedOutline.effectColor=new Color(1,.72f,.16f,.8f);selectedOutline.effectDistance=new Vector2(2,2);selectedOutline.enabled=item==selected;}
            SetIcon(cell.Find("Icon").GetComponent<Image>(),item.icon);
            SetPrice(cell.Find("Buy"),item);
            var button=cell.GetComponent<Button>();button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>SelectItem(item.id));
            var buy=cell.Find("Buy").GetComponent<Button>();buy.onClick.RemoveAllListeners();buy.onClick.AddListener(()=>{SelectItem(item.id);Act();});
        }
        detail.gameObject.SetActive(selected!=null);if(selected==null)return;
        SetText(detail,"Title",selected.title);SetText(detail,"Description",selected.description);
        SetText(detail,"Status",selected.rarity+(selected.Consumable?" · TRONG KHO: "+ShopProgress.Quantity(selected.id):ShopProgress.Quantity(selected.id)>0?" · ĐÃ SỞ HỮU":""));
        SetIcon(detail.Find("Preview").GetComponent<Image>(),selected.icon);SetPrice(detail.Find("Primary"),selected);
        detail.Find("Use").gameObject.SetActive(selected.Consumable&&ShopProgress.Quantity(selected.id)>0);
    }
    void SetPrice(Transform button,ShopItem item)
    {
        bool owned=!item.Consumable&&ShopProgress.Quantity(item.id)>0;
        SetText(button,"Caption",owned?(ShopProgress.Equipped(item)?"ĐANG DÙNG":"TRANG BỊ"):item.price.ToString("N0"));
        var currency=button.Find("Currency").GetComponent<Image>();currency.gameObject.SetActive(!owned);currency.sprite=Currency(item.premium);
        var text=button.Find("Caption").GetComponent<Text>();text.rectTransform.anchoredPosition=owned?Vector2.zero:new Vector2(16,0);text.rectTransform.sizeDelta=new Vector2(((RectTransform)button).sizeDelta.x-(owned?24:64),((RectTransform)button).sizeDelta.y-10);
    }
    static void SetText(Transform p,string path,string value)=>p.Find(path).GetComponent<Text>().text=value;
    Sprite Currency(bool premium)=>artSet!=null&&(premium?artSet.premiumCurrency:artSet.blueCurrency)!=null?(premium?artSet.premiumCurrency:artSet.blueCurrency):Art("shop/crystal_"+(premium?2:1));
    static void SetIcon(Image image,Sprite sprite){image.sprite=sprite;image.color=sprite!=null?Color.white:Color.clear;image.preserveAspect=true;}
    public void Act()
    {
        if(selected==null||ModalOpen)return;GuiAudio.Click();var item=selected;
        if(!item.Consumable&&ShopProgress.Quantity(item.id)>0){ShopProgress.Equip(item);Refresh();Notify("Đã trang bị "+item.title);return;}
        ShowModal("XÁC NHẬN MUA",item.title+"\nGiá "+item.price.ToString("N0")+" "+(item.premium?"kim cương":"tinh thể xanh"),new[]{"HỦY","XÁC NHẬN"},new UnityAction[]{HideModal,()=>{
            if(ShopProgress.Purchase(item,out string error)){HideModal();Refresh();Notify("Mua thành công · "+item.title);}
            else ShowModal("KHÔNG THỂ MUA",error,item.premium?new[]{"ĐÓNG","NẠP THỬ"}:new[]{"ĐÓNG"},item.premium?new UnityAction[]{HideModal,ShowTopup}:new UnityAction[]{HideModal});
        }});
    }
    public void ShowTopup()
    {
        GuiAudio.Click();
        if(!allowTestTopup){ShowModal("NẠP KIM CƯƠNG","Thanh toán chưa được kết nối.",new[]{"ĐÓNG"},new UnityAction[]{HideModal});return;}
        ShowModal("NẠP THỬ KIM CƯƠNG","Chỉ mô phỏng giao diện, không thu tiền.",new[]{"ĐÓNG"},new UnityAction[]{HideModal},true);
        var packRoot=modal.Find("Box/Packs");
        int[] amounts={100,500,1200};string[] prices={"20.000đ","90.000đ","199.000đ"};
        for(int i=0;i<3;i++)
        {
            int amount=amounts[i];string price=prices[i];var b=B(packRoot,"Pack "+amount,"",new Vector2(216,160),new Vector2((i-1)*245,0));
            T(b.transform,"Package",amount+"\n"+price+"\nCHỌN GÓI",new Vector2(184,126),Vector2.zero,25,Cream);
            b.onClick.AddListener(()=>ShowModal("XÁC NHẬN NẠP THỬ","Thêm "+amount+" kim cương thử?\nKhông phát sinh thanh toán.",new[]{"HỦY","NẠP THỬ"},new UnityAction[]{ShowTopup,()=>{
                if(ShopProgress.AddTestGems(amount)){HideModal();Refresh();Notify("Đã nhận "+amount+" kim cương thử.");}
            }}));
        }
    }
    void ShowModal(string title,string message,string[] labels,UnityAction[] actions,bool packages=false)
    {
        modal.gameObject.SetActive(true);modal.SetAsLastSibling();
        LayoutModal(modal,packages);
        SetText(modal,"Box/Title",title);SetText(modal,"Box/Message",message);
        Clear(modal.Find("Box/Actions"));Clear(modal.Find("Box/Packs"));
        for(int i=0;i<labels.Length;i++){var action=actions[i];B(modal.Find("Box/Actions"),"Action "+i,labels[i],packages?new Vector2(255,70):new Vector2(185,54),new Vector2((i-(labels.Length-1)*.5f)*(packages?285:205),0),action);}
    }
    public static void LayoutModal(Transform overlay,bool packages=false)
    {
        var box=(RectTransform)overlay.Find("Box");
        box.sizeDelta=packages?new Vector2(900,550):new Vector2(500,300);
        ((RectTransform)box.Find("Board")).sizeDelta=box.sizeDelta;
        var title=(RectTransform)box.Find("Title");title.sizeDelta=packages?new Vector2(780,65):new Vector2(430,48);title.anchoredPosition=new Vector2(0,packages?190:94);
        var message=(RectTransform)box.Find("Message");message.sizeDelta=packages?new Vector2(740,170):new Vector2(420,112);message.anchoredPosition=new Vector2(0,packages?70:10);
        var buttons=(RectTransform)box.Find("Actions");buttons.sizeDelta=packages?new Vector2(760,90):new Vector2(420,60);buttons.anchoredPosition=new Vector2(0,packages?-190:-96);
        box.Find("Packs").gameObject.SetActive(packages);
    }
    static void Clear(Transform parent){foreach(Transform child in parent){child.gameObject.SetActive(false);child.name="Retired "+child.GetInstanceID();Destroy(child.gameObject);}}
    public void HideModal(){if(modal!=null)modal.gameObject.SetActive(false);}
    void Notify(string message){toastMessage=message;toastUntil=Time.unscaledTime+3;SetText(toast,"Message",message);toast.gameObject.SetActive(true);toast.SetAsLastSibling();}
    void Update()
    {
        if(toast!=null&&toast.gameObject.activeSelf&&Time.unscaledTime>toastUntil)toast.gameObject.SetActive(false);
    }
}
