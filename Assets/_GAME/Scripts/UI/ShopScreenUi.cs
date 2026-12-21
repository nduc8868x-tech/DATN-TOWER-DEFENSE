using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class ShopScreenUi : MonoBehaviour
{
    [Serializable] sealed class CatalogRow { public string item_id,title,kind,rarity,equipment_slot,currency_id; public int price; }
    [Serializable] sealed class CatalogRows { public CatalogRow[] items; }
    public const string SceneName = "Shop";
    public static int EntryCategory;
    public static bool InventoryOnEntry;
    public static bool OpenTopupOnEntry;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetEntry(){EntryCategory=0;InventoryOnEntry=false;OpenTopupOnEntry=false;}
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
    bool inventoryMode;
    bool inventoryLoadFailed;
    readonly HashSet<string> demoItems = new HashSet<string>();
    readonly Dictionary<string,string> demoEquipment = new Dictionary<string,string>();
    Text emptyLabel;
    enum TopupPreview { None, Pending, Succeeded, Cancelled, Failed, Expired }
    static readonly (int price, int gems)[] TopupPacks =
    {
        (20000, 100), (50000, 250), (100000, 500), (200000, 1000), (500000, 2500)
    };
    TopupPreview topupPreview;
    TopupPreview simulatedPaymentResult;
    int selectedTopupPack = -1;
    bool showingTopupQr;
    float nextTopupCheck;
    const string TopupApi = "/functions/v1/vnpay-topup/";
    [Serializable] sealed class OnlineTopupRequest { public int amount_vnd; public string request_id; }
    [Serializable] sealed class OnlineTopupOrder
    {
        public string id, status, checkout_url, qr_bits, expires_at;
        public int amount_vnd, gems, qr_size;
    }
    string onlineTopupUser, onlineTopupRequestId;
    OnlineTopupOrder onlineTopupOrder;
    Texture2D onlineTopupQr;
    Text onlineTopupCountdown;
    DateTimeOffset onlineTopupExpiresAt;
    bool onlineTopupBusy, showingOnlineTopup;
    float nextOnlineTopupCheck;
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
        inventoryMode=InventoryOnEntry;InventoryOnEntry=false;
        Bind();ApplyArtSet();ApplyModeHeader();GuiAudio.Ensure();OpenCategory(InitialCategory(EntryCategory));EntryCategory=0;
        if(GuiNavigation.ReturnScene==CommandCampUi.SceneName)returnScene=CommandCampUi.SceneName;
        if(OpenTopupOnEntry){OpenTopupOnEntry=false;ShowTopup();}
        if(SupabaseAuthClient.HasSession)
        {
            Refresh();
            SupabaseGameDataClient.LoadCatalog((ok,json)=>
            {
                if(!this)return;
                if(ok)
                {
                    try
                    {
                        var rows=JsonUtility.FromJson<CatalogRows>("{\"items\":"+json+"}");
                        if(rows?.items!=null)foreach(var row in rows.items)
                        {
                            var item=catalog.Find(row.item_id);if(item==null)continue;
                            item.title=row.title;item.rarity=row.rarity;item.price=row.price;item.premium=row.currency_id=="gems";
                        }
                        OpenCategory(category);
                    }
                    catch(Exception e){Debug.LogWarning("Could not read cloud shop catalog: "+e.Message,this);}
                }
                else Debug.LogWarning("Could not load cloud shop catalog: "+json,this);
            });
            ShopProgress.RefreshCloud((ok,message)=>
            {
                if(!this)return;
                inventoryLoadFailed=!ok;
                if(ok)OpenCategory(InitialCategory(category));
                else {Refresh();Debug.LogWarning("Could not load cloud wallet: "+message,this);}
            });
        }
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
    void ApplyModeHeader()
    {
        if(!inventoryMode)return;
        var header=transform.Find("Shop Layout/Header").GetComponent<Image>();
        var inventoryHeader=Resources.Load<Sprite>("InventoryHeader");
        if(inventoryHeader!=null)header.sprite=inventoryHeader;
        else Debug.LogWarning("Inventory header sprite is missing.",this);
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
        var viewport=root.Find("Viewport");
        var empty=viewport.Find("Inventory Empty");
        if(empty==null)empty=T(viewport,"Inventory Empty","CHƯA CÓ VẬT PHẨM NÀO\nHãy vào Shop để mua.",new Vector2(630,110),Vector2.zero,26,Cream).transform;
        emptyLabel=empty.GetComponent<Text>();
        if(readingFont!=null){emptyLabel.font=readingFont;emptyLabel.fontStyle=FontStyle.Normal;}
        tabs=new Button[3];for(int i=0;i<3;i++){int n=i;tabs[i]=root.Find("Tab "+i).GetComponent<Button>();tabs[i].onClick.AddListener(()=>{GuiAudio.Click();OpenCategory(n);});}
        root.Find("Back").GetComponent<Button>().onClick.AddListener(Return);
        root.Find("Close").GetComponent<Button>().onClick.AddListener(Return);
        var topup=root.Find("Gems/Topup").GetComponent<Button>();StyleTopup(topup);topup.onClick.AddListener(()=>{GuiAudio.Click();ShowTopup();});
        detail.Find("Primary").GetComponent<Button>().onClick.AddListener(Act);
        detail.Find("Use").GetComponent<Button>().onClick.AddListener(()=>
        {
            if(selected==null)return;
            var item=selected;
            if(SupabaseAuthClient.HasSession)ShopProgress.UseOnline(item,(ok,message)=>{if(ok){OpenCategory(category);Notify("Đã dùng "+item.title+".");}else Notify(message);});
            else if(ShopProgress.Use(item)){OpenCategory(category);Notify("Đã dùng thử "+item.title+". Chưa áp dụng vào trận.");}
        });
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
        category=Mathf.Clamp(index,0,2);
        demoItems.Clear();
        visible=catalog.items.Where(x=>x.category==category&&(!inventoryMode||ShopProgress.Owned(x.id))).ToArray();
        if(inventoryMode&&visible.Length==0&&(!SupabaseAuthClient.HasSession||ShopProgress.CloudLoaded))
        {
            visible=catalog.items.Where(x=>x.category==category).Take(2).ToArray();
            foreach(var item in visible)demoItems.Add(item.id);
        }
        selected=visible.FirstOrDefault(x=>x.id==selected?.id)??visible.FirstOrDefault();
        int count=Math.Max(6,visible.Length);for(int i=content.childCount;i<count;i++)CreateCell(content,i);
        content.sizeDelta=new Vector2(768,Math.Max(620,((count+2)/3)*317));content.anchoredPosition=Vector2.zero;
        Refresh();
    }
    int InitialCategory(int preferred)
    {
        if(!inventoryMode)return preferred;
        if(catalog.items.Any(x=>x.category==preferred&&ShopProgress.Owned(x.id)))return preferred;
        for(int i=0;i<CategoryTitles.Length;i++)
            if(catalog.items.Any(x=>x.category==i&&ShopProgress.Owned(x.id)))return i;
        return preferred;
    }
    public void SelectItem(string id){var item=visible.FirstOrDefault(x=>x.id==id);if(item!=null){selected=item;Refresh();}}
    void Refresh()
    {
        crystals.text=SupabaseAuthClient.HasSession&&!ShopProgress.CloudLoaded?"…":ShopProgress.Crystals.ToString("N0");
        gems.text=SupabaseAuthClient.HasSession&&!ShopProgress.CloudLoaded?"…":ShopProgress.Gems.ToString("N0");
        if(emptyLabel!=null)
        {
            emptyLabel.gameObject.SetActive(inventoryMode&&visible.Length==0);
            if(inventoryMode&&visible.Length==0)emptyLabel.text=inventoryLoadFailed?"KHÔNG TẢI ĐƯỢC TÚI ĐỒ":SupabaseAuthClient.HasSession&&!ShopProgress.CloudLoaded?"ĐANG TẢI TÚI ĐỒ...":"CHƯA CÓ VẬT PHẨM NÀO\nHãy vào Shop để mua.";
        }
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
        SetText(detail,"Status",IsDemo(selected)?selected.rarity+" · MẪU XEM THỬ":selected.rarity+(selected.Consumable?" · TRONG KHO: "+ShopProgress.OwnedQuantity(selected.id):ShopProgress.Owned(selected.id)?" · ĐÃ SỞ HỮU":""));
        SetIcon(detail.Find("Preview").GetComponent<Image>(),selected.icon);SetPrice(detail.Find("Primary"),selected);
        detail.Find("Use").gameObject.SetActive(!inventoryMode&&selected.Consumable&&ShopProgress.OwnedQuantity(selected.id)>0);
    }
    void SetPrice(Transform button,ShopItem item)
    {
        bool demo=IsDemo(item);
        bool owned=!item.Consumable&&ShopProgress.Owned(item.id);
        string caption=inventoryMode?(item.Consumable?"DÙNG":demo?DemoEquipped(item)?"ĐANG DÙNG":"TRANG BỊ":ShopProgress.Equipped(item)?"ĐANG DÙNG":"TRANG BỊ"):owned?(ShopProgress.Equipped(item)?"ĐANG DÙNG":"TRANG BỊ"):item.price.ToString("N0");
        SetText(button,"Caption",caption);
        var currency=button.Find("Currency").GetComponent<Image>();currency.gameObject.SetActive(!inventoryMode&&!owned);currency.sprite=Currency(item.premium);
        var text=button.Find("Caption").GetComponent<Text>();text.rectTransform.anchoredPosition=inventoryMode||owned?Vector2.zero:new Vector2(16,0);text.rectTransform.sizeDelta=new Vector2(((RectTransform)button).sizeDelta.x-(inventoryMode||owned?24:64),((RectTransform)button).sizeDelta.y-10);
    }
    bool IsDemo(ShopItem item)=>item!=null&&demoItems.Contains(item.id);
    bool DemoEquipped(ShopItem item)=>!string.IsNullOrEmpty(item.equipmentSlot)&&demoEquipment.TryGetValue(item.equipmentSlot,out string id)&&id==item.id;
    static void SetText(Transform p,string path,string value)=>p.Find(path).GetComponent<Text>().text=value;
    Sprite Currency(bool premium)=>artSet!=null&&(premium?artSet.premiumCurrency:artSet.blueCurrency)!=null?(premium?artSet.premiumCurrency:artSet.blueCurrency):Art("shop/crystal_"+(premium?2:1));
    static void SetIcon(Image image,Sprite sprite){image.sprite=sprite;image.color=sprite!=null?Color.white:Color.clear;image.preserveAspect=true;}
    public void Act()
    {
        if(selected==null||ModalOpen)return;GuiAudio.Click();var item=selected;
        if(IsDemo(item))
        {
            if(!item.Consumable&&!string.IsNullOrEmpty(item.equipmentSlot))
            {
                demoEquipment[item.equipmentSlot]=item.id;
                Refresh();
            }
            Notify("Vật phẩm mẫu để xem thử, không lưu vào tài khoản.");
            return;
        }
        if(inventoryMode&&item.Consumable)
        {
            if(SupabaseAuthClient.HasSession)ShopProgress.UseOnline(item,(ok,message)=>{if(ok){OpenCategory(category);Notify("Đã dùng "+item.title+".");}else Notify(message);});
            else if(ShopProgress.Use(item)){OpenCategory(category);Notify("Đã dùng thử "+item.title+". Chưa áp dụng vào trận.");}
            return;
        }
        if(inventoryMode&&!ShopProgress.Owned(item.id)){OpenCategory(category);return;}
        if(!item.Consumable&&ShopProgress.Owned(item.id))
        {
            if(SupabaseAuthClient.HasSession)ShopProgress.EquipOnline(item,(ok,message)=>{if(ok){Refresh();Notify("Đã trang bị "+item.title);}else Notify(message);});
            else {ShopProgress.Equip(item);Refresh();Notify("Đã trang bị "+item.title);}
            return;
        }
        ShowModal("XÁC NHẬN MUA",item.title+"\nGiá "+item.price.ToString("N0")+" "+(item.premium?"kim cương":"tinh thể xanh"),new[]{"HỦY","XÁC NHẬN"},new UnityAction[]{HideModal,()=>{
            if(SupabaseAuthClient.HasSession)
            {
                ShopProgress.PurchaseOnline(item,(ok,error)=>
                {
                    if(ok){HideModal();Refresh();Notify("Mua thành công · "+item.title);}
                    else ShowModal("KHÔNG THỂ MUA",error,item.premium?new[]{"ĐÓNG","NẠP KIM CƯƠNG"}:new[]{"ĐÓNG"},item.premium?new UnityAction[]{HideModal,ShowTopup}:new UnityAction[]{HideModal});
                });
            }
            else if(ShopProgress.Purchase(item,out string error)){HideModal();Refresh();Notify("Mua thành công · "+item.title);}
            else ShowModal("KHÔNG THỂ MUA",error,item.premium?new[]{"ĐÓNG","NẠP KIM CƯƠNG"}:new[]{"ĐÓNG"},item.premium?new UnityAction[]{HideModal,ShowTopup}:new UnityAction[]{HideModal});
        }});
    }
    public void ShowTopup()
    {
        SupabaseAuthClient.Ensure();
        bool online = SupabaseAuthClient.IsConfigured;
        if (online && !SupabaseAuthClient.HasSession)
        {
            ShowModal("NẠP KIM CƯƠNG", "Hãy đăng nhập từ màn hình chính trước khi nạp kim cương.",
                new[] { "ĐÓNG" }, new UnityAction[] { HideModal });
            return;
        }
        if (!online && !allowTestTopup)
        {
            ShowModal("NẠP KIM CƯƠNG", "Thanh toán chưa được kết nối.", new[] { "ĐÓNG" }, new UnityAction[] { HideModal });
            return;
        }

        if (online)
        {
            ResetOnlineTopupForCurrentUser();
            if (onlineTopupOrder != null)
            {
                ShowOnlineTopupOrder();
                return;
            }

            string savedId = PlayerPrefs.GetString(OnlineTopupSaveKey(), "");
            if (Guid.TryParse(savedId, out _) || onlineTopupBusy)
            {
                ShowOnlineTopupWaiting("ĐANG KIỂM TRA ĐƠN NẠP", "Đang lấy trạng thái đơn từ máy chủ.");
                if (!onlineTopupBusy) RequestOnlineTopupStatus(savedId, true, true);
                return;
            }
        }
        else if (topupPreview != TopupPreview.None)
        {
            ShowTopupPreview();
            return;
        }

        ShowModal("CHỌN GÓI NẠP", online ? "VNPAY SANDBOX · MÔI TRƯỜNG KIỂM THỬ" : "VNPAY SANDBOX · BẢN THỬ GIAO DIỆN",
            new[] { "ĐÓNG", "TIẾP TỤC" }, new UnityAction[] { HideModal, ConfirmTopupPack }, true);
        var next = modal.Find("Box/Actions/Action 1").GetComponent<Button>();
        next.interactable = selectedTopupPack >= 0;
        var packs = modal.Find("Box/Packs");
        for (int i = 0; i < TopupPacks.Length; i++)
        {
            int index = i;
            var pack = TopupPacks[index];
            var position = i < 3 ? new Vector2((i - 1) * 230, 24) : new Vector2((i - 3.5f) * 230, -64);
            string selected = selectedTopupPack == index ? "ĐÃ CHỌN · " : "";
            var button = B(packs, "Pack " + pack.price, selected + TopupPrice(pack.price) + "\n" + TopupNumber(pack.gems) + " kim cương",
                new Vector2(216, 76), position, () =>
                {
                    if (selectedTopupPack != index) onlineTopupRequestId = null;
                    selectedTopupPack = index;
                    ShowTopup();
                });
            if (selectedTopupPack == index && artSet != null && artSet.selectedButton != null)
                button.image.sprite = artSet.selectedButton;
        }
    }

    static string TopupNumber(int value) => value.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
    static string TopupPrice(int value) => TopupNumber(value) + " đ";

    void ConfirmTopupPack()
    {
        if (selectedTopupPack < 0) return;
        var pack = TopupPacks[selectedTopupPack];
        var start = SupabaseAuthClient.IsConfigured ? (UnityAction)StartOnlineTopup : StartTopupPreview;
        ShowModal("XÁC NHẬN GÓI NẠP", "Nhận " + TopupNumber(pack.gems) + " kim cương\nSố tiền " + TopupPrice(pack.price) + "\nVNPAY Sandbox",
            new[] { "ĐỔI GÓI", "XÁC NHẬN THANH TOÁN" }, new UnityAction[] { ShowTopup, start });
    }

    string OnlineTopupSaveKey() => "DATN.VnpayPending." + onlineTopupUser;

    void ResetOnlineTopupForCurrentUser()
    {
        string user = SupabaseAuthClient.CurrentUserId;
        if (onlineTopupUser == user) return;
        onlineTopupUser = user;
        onlineTopupBusy = false;
        onlineTopupOrder = null;
        onlineTopupRequestId = null;
        ClearOnlineTopupQr();
    }

    void ShowOnlineTopupWaiting(string title, string message)
    {
        ShowModal(title, message, new[] { "ĐÓNG" }, new UnityAction[] { HideModal });
        showingOnlineTopup = true;
    }

    void StartOnlineTopup()
    {
        ResetOnlineTopupForCurrentUser();
        if (onlineTopupBusy || selectedTopupPack < 0 || !SupabaseAuthClient.HasSession || string.IsNullOrEmpty(onlineTopupUser)) return;
        onlineTopupRequestId ??= Guid.NewGuid().ToString();
        string requestId = onlineTopupRequestId;
        string user = onlineTopupUser;
        string body = JsonUtility.ToJson(new OnlineTopupRequest { amount_vnd = TopupPacks[selectedTopupPack].price, request_id = requestId });
        onlineTopupBusy = true;
        ShowOnlineTopupWaiting("ĐANG TẠO ĐƠN", "Đang chuẩn bị QR thanh toán VNPAY Sandbox.");
        SupabaseAuthClient.Ensure().ApiRequest(TopupApi + "create", "POST", body, (ok, response) =>
        {
            if (!this || onlineTopupUser != user || SupabaseAuthClient.CurrentUserId != user) return;
            onlineTopupBusy = false;
            if (ok && ReadOnlineTopup(response, out var order)) AcceptOnlineTopup(order);
            else if (ModalOpen && showingOnlineTopup)
                ShowModal("CHƯA TẠO ĐƯỢC ĐƠN", ok ? "Máy chủ trả về đơn không hợp lệ." : response,
                    new[] { "ĐỔI GÓI", "THỬ LẠI" }, new UnityAction[] { ShowTopup, StartOnlineTopup });
        });
    }

    void RequestOnlineTopupStatus(string id, bool includeQr, bool manual)
    {
        if (onlineTopupBusy || !SupabaseAuthClient.HasSession || SupabaseAuthClient.CurrentUserId != onlineTopupUser) return;
        string user = onlineTopupUser;
        onlineTopupBusy = true;
        nextOnlineTopupCheck = Time.unscaledTime + (onlineTopupOrder?.status == "expired" ? 15f : 4f);
        SupabaseAuthClient.Ensure().ApiRequest(TopupApi + "status?id=" + UnityEngine.Networking.UnityWebRequest.EscapeURL(id) + (includeQr ? "&qr=1" : ""),
            "GET", "", (ok, response) =>
        {
            if (!this || onlineTopupUser != user || SupabaseAuthClient.CurrentUserId != user) return;
            onlineTopupBusy = false;
            if (ok && ReadOnlineTopup(response, out var order) && order.id == id)
            {
                if (onlineTopupOrder == null || order.status != onlineTopupOrder.status || includeQr) AcceptOnlineTopup(order);
                else if (manual && ModalOpen && showingOnlineTopup)
                {
                    if (order.status == "pending") SetText(modal, "Box/Packs/Payment Status", "Chưa nhận xác nhận từ VNPAY");
                    else Notify("VNPAY chưa xác nhận thanh toán cho đơn này.");
                }
            }
            else if (ModalOpen && showingOnlineTopup)
            {
                if (onlineTopupOrder == null)
                    ShowModal("CHƯA KIỂM TRA ĐƯỢC ĐƠN", ok ? "Máy chủ trả về đơn không hợp lệ." : response,
                        new[] { "NẠP GÓI KHÁC", "THỬ LẠI" }, new UnityAction[] { ResetOnlineTopupOrder, ShowTopup });
                else if (manual)
                {
                    if (onlineTopupOrder.status == "pending") SetText(modal, "Box/Packs/Payment Status", "Chưa kết nối được. Hãy thử lại.");
                    else Notify("Chưa kết nối được. Hãy thử lại.");
                }
            }
        });
    }

    static bool ReadOnlineTopup(string json, out OnlineTopupOrder order)
    {
        try { order = JsonUtility.FromJson<OnlineTopupOrder>(json); }
        catch (ArgumentException) { order = null; }
        return order != null && Guid.TryParse(order.id, out _) && order.gems > 0 && order.amount_vnd > 0 && !string.IsNullOrEmpty(order.status);
    }

    void AcceptOnlineTopup(OnlineTopupOrder order)
    {
        onlineTopupOrder = order;
        if (order.status == "pending" || order.status == "expired") PlayerPrefs.SetString(OnlineTopupSaveKey(), order.id);
        else PlayerPrefs.DeleteKey(OnlineTopupSaveKey());
        PlayerPrefs.Save();

        if (order.status == "credited")
        {
            string owner = onlineTopupUser;
            ShopProgress.RefreshCloud((ok, _) =>
            {
                if (!this || SupabaseAuthClient.CurrentUserId != owner) return;
                Refresh();
                if (!ok) Notify("Thanh toán đã xác nhận. Chưa tải lại được số dư.");
            });
            if (!ModalOpen || !showingOnlineTopup) Notify("Đã nạp " + TopupNumber(order.gems) + " kim cương.");
        }
        if (ModalOpen && showingOnlineTopup) ShowOnlineTopupOrder();
    }

    void ShowOnlineTopupOrder()
    {
        var order = onlineTopupOrder;
        if (order.status == "pending")
        {
            ShowModal("NẠP KIM CƯƠNG", "", new[] { "ĐÓNG", "KIỂM TRA TRẠNG THÁI" },
                new UnityAction[] { HideModal, () => RequestOnlineTopupStatus(order.id, false, true) }, true);
            var packs = modal.Find("Box/Packs");
            if (onlineTopupQr == null) onlineTopupQr = MakeOnlineTopupQr(order);
            if (onlineTopupQr != null)
            {
                var qr = R(packs, "Payment QR", new Vector2(242, 242), new Vector2(-205, 29)).gameObject.AddComponent<RawImage>();
                qr.texture = onlineTopupQr;
                qr.raycastTarget = false;
            }
            T(packs, "Order Summary", TopupPrice(order.amount_vnd) + " · " + TopupNumber(order.gems) + " kim cương",
                new Vector2(410, 43), new Vector2(125, 107), 27, Cream);
            T(packs, "Payment Status", "Đang chờ thanh toán", new Vector2(400, 36), new Vector2(125, 66), 24, Cream);
            onlineTopupCountdown = T(packs, "Countdown", "", new Vector2(382, 32), new Vector2(125, 30), 22, Cream);
            DateTimeOffset.TryParse(order.expires_at, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal, out onlineTopupExpiresAt);
            UpdateOnlineTopupCountdown();
            B(packs, "Cancel Order", "HỦY ĐƠN", new Vector2(176, 49), new Vector2(25, -36), ConfirmOnlineTopupCancellation);
            if (onlineTopupQr != null)
                B(packs, "Save QR", "LƯU ẢNH QR", new Vector2(176, 49), new Vector2(217, -36), SaveOnlineTopupQr);
            showingOnlineTopup = true;
            nextOnlineTopupCheck = Time.unscaledTime + 1f;
            return;
        }

        ClearOnlineTopupQr();
        string title = order.status switch
        {
            "credited" => "THANH TOÁN THÀNH CÔNG",
            "cancelled" => "ĐÃ HỦY THANH TOÁN",
            "failed" => "THANH TOÁN THẤT BẠI",
            "expired" => "ĐƠN ĐÃ HẾT HẠN",
            _ => "ĐƠN CẦN ĐỐI SOÁT"
        };
        string message = order.status switch
        {
            "credited" => "Đã nhận " + TopupNumber(order.gems) + " kim cương\nVNPAY xác nhận " + TopupPrice(order.amount_vnd),
            "review" => "Mã đơn " + order.id,
            "expired" => "Nếu đã thanh toán, hãy kiểm tra lại trạng thái đơn.",
            _ => "Ví chưa được cộng kim cương cho đơn này."
        };
        if (order.status == "expired")
        {
            ShowModal(title, message, new[] { "ĐÓNG", "KIỂM TRA LẠI", "NẠP GÓI KHÁC" },
                new UnityAction[] { HideModal, () => RequestOnlineTopupStatus(order.id, false, true), ResetOnlineTopupOrder }, true);
            showingOnlineTopup = true;
        }
        else ShowModal(title, message, new[] { "ĐÓNG", "NẠP GÓI KHÁC" }, new UnityAction[] { HideModal, ResetOnlineTopupOrder });
    }

    void ResetOnlineTopupOrder()
    {
        if (onlineTopupBusy) return;
        PlayerPrefs.DeleteKey(OnlineTopupSaveKey());
        PlayerPrefs.Save();
        onlineTopupOrder = null;
        onlineTopupRequestId = null;
        selectedTopupPack = -1;
        ClearOnlineTopupQr();
        ShowTopup();
    }

    void ConfirmOnlineTopupCancellation()
    {
        if (onlineTopupOrder?.status != "pending") return;
        ShowModal("HỦY ĐƠN NẠP?", "Đơn này sẽ không mở được từ mã QR nữa.",
            new[] { "QUAY LẠI", "HỦY ĐƠN" }, new UnityAction[] { ShowOnlineTopupOrder, CancelOnlineTopup });
    }

    void CancelOnlineTopup()
    {
        if (onlineTopupBusy || onlineTopupOrder?.status != "pending") return;
        string id = onlineTopupOrder.id;
        string user = onlineTopupUser;
        onlineTopupBusy = true;
        ShowOnlineTopupWaiting("ĐANG HỦY ĐƠN", "Đang cập nhật trạng thái đơn.");
        SupabaseAuthClient.Ensure().ApiRequest(TopupApi + "cancel?id=" + id, "POST", "{}", (ok, response) =>
        {
            if (!this || onlineTopupUser != user || SupabaseAuthClient.CurrentUserId != user) return;
            onlineTopupBusy = false;
            if (ok && ReadOnlineTopup(response, out var order) && order.id == id) AcceptOnlineTopup(order);
            else if (ModalOpen && showingOnlineTopup)
                ShowModal("CHƯA HỦY ĐƯỢC ĐƠN", "Hãy kiểm tra trạng thái đơn rồi thử lại.",
                    new[] { "QUAY LẠI" }, new UnityAction[] { ShowOnlineTopupOrder });
        });
    }

    void UpdateOnlineTopupCountdown()
    {
        if (onlineTopupCountdown == null || onlineTopupExpiresAt == default) return;
        int seconds = Math.Max(0, (int)Math.Ceiling((onlineTopupExpiresAt - DateTimeOffset.UtcNow).TotalSeconds));
        string label = seconds == 0 ? "QR đã hết hạn" : $"QR còn hiệu lực {seconds / 60:00}:{seconds % 60:00}";
        if (onlineTopupCountdown.text != label) onlineTopupCountdown.text = label;
    }

    bool CanUseOnlineTopupQr()
    {
        if (onlineTopupExpiresAt == default || DateTimeOffset.UtcNow < onlineTopupExpiresAt) return true;
        Notify("QR đã hết hạn. Hãy tạo đơn mới.");
        RequestOnlineTopupStatus(onlineTopupOrder.id, false, true);
        return false;
    }

    void SaveOnlineTopupQr()
    {
        if (!CanUseOnlineTopupQr() || onlineTopupQr == null) return;
        try
        {
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            string directory = System.IO.Path.Combine(string.IsNullOrEmpty(pictures) ? Application.persistentDataPath : pictures, "DATN Tower Defense");
            System.IO.Directory.CreateDirectory(directory);
            string file = System.IO.Path.Combine(directory, "VNPAY-" + Guid.Parse(onlineTopupOrder.id).ToString("N") + ".png");
            System.IO.File.WriteAllBytes(file, onlineTopupQr.EncodeToPNG());
            Notify("Đã lưu ảnh QR vào thư mục DATN Tower Defense.");
            Application.OpenURL(new Uri(directory + System.IO.Path.DirectorySeparatorChar).AbsoluteUri);
        }
        catch (Exception error) when (error is System.IO.IOException || error is UnauthorizedAccessException)
        {
            Notify("Không lưu được ảnh QR. Hãy kiểm tra quyền ghi thư mục.");
        }
    }

    static Texture2D MakeOnlineTopupQr(OnlineTopupOrder order)
    {
        int size = order.qr_size;
        if (size < 21 || size > 177 || order.qr_bits?.Length != size * size) return null;
        const int margin = 4;
        const int pixelsPerModule = 6;
        int modulesPerSide = size + 2 * margin;
        int side = modulesPerSide * pixelsPerModule;
        var pixels = new Color32[side * side];
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            int row = modulesPerSide - 1 - y / pixelsPerModule - margin;
            int col = x / pixelsPerModule - margin;
            bool dark = row >= 0 && row < size && col >= 0 && col < size && order.qr_bits[row * size + col] == '1';
            pixels[y * side + x] = dark ? Color.black : Color.white;
        }
        var texture = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return texture;
    }

    void ClearOnlineTopupQr()
    {
        if (onlineTopupQr != null) Destroy(onlineTopupQr);
        onlineTopupQr = null;
    }

    void OnDestroy() => ClearOnlineTopupQr();

    void StartTopupPreview()
    {
        topupPreview = TopupPreview.Pending;
        simulatedPaymentResult = TopupPreview.Pending;
        ShowTopupPreview();
    }

    void ShowTopupPreview()
    {
        var pack = TopupPacks[selectedTopupPack];
        if (topupPreview == TopupPreview.Pending)
        {
            ShowModal("QUÉT QR THANH TOÁN", "", new[] { "ĐÓNG", "KIỂM TRA THANH TOÁN" },
                new UnityAction[] { HideModal, () => CheckTopupPreview(true) }, true);
            var packs = modal.Find("Box/Packs");
            var qrTexture = Resources.Load<Texture2D>("TopupPreviewQr");
            var qr = R(packs, "Payment QR", new Vector2(220, 220), new Vector2(-205, 33)).gameObject.AddComponent<RawImage>();
            qr.texture = qrTexture;
            qr.raycastTarget = false;
            qr.uvRect = new Rect((float)selectedTopupPack / TopupPacks.Length, 0, 1f / TopupPacks.Length, 1);
            T(packs, "QR Label", "QR THỬ · KHÔNG THU TIỀN", new Vector2(264, 32), new Vector2(-205, -98), 19, Cream);
            T(packs, "Order Summary", TopupPrice(pack.price) + " · " + TopupNumber(pack.gems) + " kim cương",
                new Vector2(410, 42), new Vector2(125, 120), 27, Cream);
            T(packs, "Payment Status", "Đang chờ xác nhận thanh toán", new Vector2(400, 36), new Vector2(125, 77), 24, Cream);
            T(packs, "Preview Controls", "Giả lập phản hồi VNPAY", new Vector2(400, 34), new Vector2(125, 27), 20, Cream);
            var buttonSize = new Vector2(178, 46);
            B(packs, "Success", "ĐÃ NẠP", buttonSize, new Vector2(29, -21), () => SimulateTopupResult(TopupPreview.Succeeded));
            B(packs, "Cancel", "HỦY", buttonSize, new Vector2(221, -21), () => SimulateTopupResult(TopupPreview.Cancelled));
            B(packs, "Fail", "THẤT BẠI", buttonSize, new Vector2(29, -74), () => SimulateTopupResult(TopupPreview.Failed));
            B(packs, "Expire", "HẾT HẠN", buttonSize, new Vector2(221, -74), () => SimulateTopupResult(TopupPreview.Expired));
            showingTopupQr = true;
            nextTopupCheck = Time.unscaledTime + 2f;
            return;
        }

        string result = topupPreview switch
        {
            TopupPreview.Succeeded => "THANH TOÁN THÀNH CÔNG",
            TopupPreview.Cancelled => "ĐÃ HỦY THANH TOÁN",
            TopupPreview.Failed => "THANH TOÁN THẤT BẠI",
            _ => "ĐƠN ĐÃ HẾT HẠN"
        };
        string message = topupPreview == TopupPreview.Succeeded
            ? TopupPrice(pack.price) + " đã được xác nhận (mô phỏng)\n+" + TopupNumber(pack.gems) + " kim cương thử"
            : "Số dư không đổi.\nBạn có thể bắt đầu lượt thử mới.";
        ShowModal(result, message, new[] { "ĐÓNG", "NẠP GÓI KHÁC" }, new UnityAction[] { HideModal, () =>
        {
            topupPreview = TopupPreview.None;
            selectedTopupPack = -1;
            ShowTopup();
        } });
    }

    void SimulateTopupResult(TopupPreview result)
    {
        if (simulatedPaymentResult != TopupPreview.Pending) return;
        simulatedPaymentResult = result;
        SetText(modal, "Box/Packs/Payment Status", "Đã nhận phản hồi thử, đang kiểm tra…");
    }

    void CheckTopupPreview(bool manual)
    {
        nextTopupCheck = Time.unscaledTime + 2f;
        if (simulatedPaymentResult == TopupPreview.Pending)
        {
            if (manual) SetText(modal, "Box/Packs/Payment Status", "Chưa nhận xác nhận thanh toán");
            return;
        }
        topupPreview = simulatedPaymentResult;
        ShowTopupPreview();
    }
    void ShowModal(string title,string message,string[] labels,UnityAction[] actions,bool packages=false)
    {
        onlineTopupCountdown = null;
        showingTopupQr = false;
        showingOnlineTopup = false;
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
        if (ModalOpen && showingOnlineTopup) UpdateOnlineTopupCountdown();
        if(toast!=null&&toast.gameObject.activeSelf&&Time.unscaledTime>toastUntil)toast.gameObject.SetActive(false);
        if (showingTopupQr && ModalOpen && Time.unscaledTime >= nextTopupCheck) CheckTopupPreview(false);
        if (!onlineTopupBusy && Time.unscaledTime >= nextOnlineTopupCheck &&
            (onlineTopupOrder?.status == "pending" || (showingOnlineTopup && ModalOpen && onlineTopupOrder?.status == "expired")))
            RequestOnlineTopupStatus(onlineTopupOrder.id, onlineTopupQr == null && !showingOnlineTopup, false);
    }
}
