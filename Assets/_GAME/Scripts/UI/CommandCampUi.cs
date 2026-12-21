using UnityEngine;
using UnityEngine.UI;

public sealed class CommandCampUi : MonoBehaviour
{
    public const string SceneName="CommandCamp";
    public Sprite background;
    public TdGuiTheme theme;
    public ShopArtSet art;
    public Font font;
    public Texture2D avatarTexture;
    Transform modal;
    Text nameLabel,crystals,gems;
    string section;
    public void Polish()
    {
        var root=transform.Find("Camp Layout");if(root==null)return;
        var avatar=root.Find("Avatar").GetComponent<Image>();avatar.color=Color.clear;
        var face=root.Find("Avatar Face");
        if(face==null)face=TdGuiScreen.Rect(root,"Avatar Face",new Vector2(86,86),new Vector2(-712,366));
        var raw=face.GetComponent<RawImage>();if(raw==null)raw=face.gameObject.AddComponent<RawImage>();
        raw.texture=avatarTexture;raw.uvRect=new Rect(.09009009f,.35987261f,.49249249f,.52229299f);raw.raycastTarget=false;raw.color=avatarTexture!=null?Color.white:Color.clear;
        ((RectTransform)face).sizeDelta=new Vector2(86,86);
        var title=root.Find("Title").GetComponent<Text>();title.fontSize=58;title.resizeTextMaxSize=58;title.color=new Color32(255,209,65,255);
        for(int i=0;i<3;i++)
        {
            var b=root.Find("Friends "+i).GetComponent<Button>();b.image.sprite=art.previewFrame;
            b.transform.Find("Caption").GetComponent<Text>().text="";
            Icon(b.transform,art.enemySkinIcons!=null&&art.enemySkinIcons.Length>i?art.enemySkinIcons[i]:art.skinIcons[i],Vector2.zero,new Vector2(52,52));
        }
        IconLabel(root,"Inventory",theme.Get("shop/crystal_3"));
        IconLabel(root,"Towers",art.skinIcons[0]);
        IconLabel(root,"Monsters",art.enemySkinIcons[0]);
        IconLabel(root,"Quests",theme.Get("menu/icon_news")??theme.Get("upgrade/ico_3"));
        IconLabel(root,"News",theme.Get("upgrade/ico_3"));
        IconLabel(root,"Shop",theme.Get("shop/crystal_3"));
        IconLabel(root,"Events",theme.Get("interface_game/star"));
        var attack=root.Find("Attack").GetComponent<Button>();
        attack.image.sprite=art.selectedButton;
        attack.image.type=Image.Type.Sliced;
        attack.image.pixelsPerUnitMultiplier=1;
        ((RectTransform)attack.transform).sizeDelta=new Vector2(540,108);
        var attackText=attack.transform.Find("Caption").GetComponent<Text>();attackText.fontSize=50;attackText.resizeTextMaxSize=50;
        var mail=root.Find("Mail").GetComponent<Button>();
        mail.transform.Find("Caption").GetComponent<Text>().text="";
        Icon(mail.transform,theme.Get("upgrade/ico_3"),Vector2.zero,new Vector2(45,45));
    }
    void IconLabel(Transform root,string name,Sprite sprite)
    {
        var b=root.Find(name);var r=(RectTransform)b;
        Icon(b,sprite,new Vector2(-r.sizeDelta.x*.31f,0),new Vector2(43,43));
        var label=b.Find("Caption").GetComponent<Text>();label.rectTransform.sizeDelta=new Vector2(r.sizeDelta.x-68,r.sizeDelta.y-14);label.rectTransform.anchoredPosition=new Vector2(22,0);label.fontSize=32;label.resizeTextMaxSize=32;
    }
    static void Icon(Transform parent,Sprite sprite,Vector2 at,Vector2 size)
    {
        var node=parent.Find("Icon");var im=node!=null?node.GetComponent<Image>():TdGuiScreen.Picture(parent,"Icon",sprite,size,at);
        im.sprite=sprite;im.color=sprite!=null?Color.white:Color.clear;im.preserveAspect=true;im.raycastTarget=false;im.rectTransform.anchoredPosition=at;im.rectTransform.sizeDelta=size;
    }
    public void Build()
    {
        if(transform.Find("Camp Layout")!=null)return;
        var root=TdGuiScreen.Rect(transform,"Camp Layout",new Vector2(1600,900),Vector2.zero);
        TdGuiScreen.Picture(root,"Background",background,new Vector2(1600,900),Vector2.zero);
        Label(root,"Title","TOWER DEFENSE",new Vector2(440,72),new Vector2(0,378),48);
        Button(root,"Profile","",new Vector2(324,100),new Vector2(-596,366));
        var portrait=TdGuiScreen.Picture(root,"Avatar",theme.Get("menu/icon_about_us"),new Vector2(85,85),new Vector2(-712,366));portrait.preserveAspect=true;
        Label(root,"Player Name",PlayerProgress.DisplayName,new Vector2(218,65),new Vector2(-546,366),32);
        Wallet(root,"Crystals",new Vector2(305,366),false);Wallet(root,"Gems",new Vector2(510,366),true);
        Button(root,"Mail","THƯ",new Vector2(75,75),new Vector2(653,366));
        var settings=Button(root,"Settings","",new Vector2(75,75),new Vector2(739,366));
        settings.image.sprite=theme.Get("menu/button_settings");
        for(int i=0;i<3;i++)Button(root,"Friends "+i,"BẠN BÈ",new Vector2(80,73),new Vector2(-730,228-i*87));
        Button(root,"News","TIN TỨC",new Vector2(277,88),new Vector2(626,235));
        Button(root,"Shop","SHOP",new Vector2(210,66),new Vector2(660,140));
        Button(root,"Events","SỰ KIỆN",new Vector2(210,66),new Vector2(660,60));
        Label(root,"Welcome","Chào mừng chỉ huy!",new Vector2(330,45),new Vector2(-602,-282),26);
        string[] names={"Inventory","Towers","Monsters","Quests"};
        string[] labels={"TÚI ĐỒ","THÁP","QUÁI","NHIỆM VỤ"};
        for(int i=0;i<4;i++)Button(root,names[i],labels[i],new Vector2(203,76),new Vector2(-666+i*226,-375));
        Button(root,"Attack","TẤN CÔNG",new Vector2(540,108),new Vector2(500,-365),true);
        var shade=TdGuiScreen.Picture(root,"Modal",null,new Vector2(1600,900),Vector2.zero);shade.color=new Color(0,0,0,.75f);shade.raycastTarget=true;
        var box=TdGuiScreen.Rect(shade.transform,"Box",new Vector2(500,300),Vector2.zero);
        TdGuiScreen.Picture(box,"Board",art.board,new Vector2(500,300),Vector2.zero);
        Label(box,"Title","",new Vector2(430,50),new Vector2(0,92),32);
        Label(box,"Message","",new Vector2(420,110),new Vector2(0,5),23);
        Button(box,"Confirm","MỞ",new Vector2(190,56),new Vector2(-102,-94));
        Button(box,"Close","ĐÓNG",new Vector2(190,56),new Vector2(102,-94));
        shade.gameObject.SetActive(false);
    }
    Text Label(Transform p,string name,string text,Vector2 size,Vector2 at,int fontSize)
    {
        var t=TdGuiScreen.Label(p,name,text,size,at,fontSize);
        if(font!=null)t.font=font;
        t.resizeTextForBestFit=true;t.resizeTextMinSize=14;t.resizeTextMaxSize=fontSize;
        t.color=new Color32(255,235,191,255);return t;
    }
    Button Button(Transform p,string name,string label,Vector2 size,Vector2 at,bool active=false)
    {
        var b=TdGuiScreen.Button(p,name,active?art.selectedButton:art.button,size,at);
        Label(b.transform,"Caption",label,size-new Vector2(24,12),Vector2.zero,active?56:30);
        return b;
    }
    void Wallet(Transform p,string name,Vector2 at,bool premium)
    {
        var r=TdGuiScreen.Rect(p,name,new Vector2(190,60),at);
        TdGuiScreen.Picture(r,"Frame",art.counter,new Vector2(190,60),Vector2.zero);
        var im=TdGuiScreen.Picture(r,"Icon",premium?art.premiumCurrency:art.blueCurrency,new Vector2(30,30),new Vector2(-66,0));im.preserveAspect=true;
        Label(r,"Value",premium?"480":"1,250",new Vector2(premium?95:125,50),new Vector2(premium?-1:10,0),31);
        if(premium)
        {
            var plus=TdGuiScreen.Button(r,"Topup",null,new Vector2(36,48),new Vector2(72,0));
            plus.image.color=Color.clear;
            var label=Label(plus.transform,"Caption","+",new Vector2(36,48),Vector2.zero,37);
            plus.targetGraphic=label;
        }
    }
    void Start()
    {
        // Layout is authored in the scene/prefab. Only bind behavior at runtime;
        // reapplying Polish here would overwrite Inspector edits on Play.
        GuiAudio.Ensure();
        GuiNavigation.MenuHome=SceneName;
        var root=transform.Find("Camp Layout");
        if(root==null){Debug.LogError("CommandCampUi: missing Camp Layout.",this);return;}
        modal=root.Find("Modal");
        // The avatar-only layout deliberately omits the separate name plate.
        nameLabel=FindText(root,"Player Name");
        crystals=FindText(root,"Crystals/Value");gems=FindText(root,"Gems/Value");
        Link(root,"Attack",()=>Go("ModeSelect"));
        Link(root,root.Find("Profile Button")!=null?"Profile Button":"Profile",()=>Go("CommanderProfile"));Link(root,"Shop",()=>Go("Shop"));Link(root,"News",()=>Go("News"));
        Link(root,"Settings",()=>Go("Settings"));
        Link(root,"Mail",()=>Show("HỘP THƯ","Bạn chưa có thư mới."));
        Link(root,"Events",()=>Show("SỰ KIỆN","Chưa có sự kiện đang diễn ra."),true);
        if(root.GetComponentInChildren<CampSocialUi>(true)==null)
            for(int i=0;i<3;i++)Link(root,"Friends "+i,()=>Show("BẠN BÈ","Chưa có bạn bè trực tuyến."));
        Link(root,"Inventory",()=>OpenShop("inventory"));
        Link(root,"Towers",()=>OpenShop("towers"),true);
        Link(root,"Monsters",()=>OpenShop("monsters"),true);
        Link(root,"Quests",()=>Show("NHIỆM VỤ","Hoàn thành chiến dịch và tham gia đấu hạng."));
        Link(root,"Gems/Topup",()=>OpenShop("topup"));
        Link(modal,"Box/Close",()=>modal.gameObject.SetActive(false));
        Link(modal,"Box/Confirm",()=>{if(!string.IsNullOrEmpty(section))Go("Shop");});
        Refresh();
        if(SupabaseAuthClient.HasSession)ShopProgress.RefreshCloud((ok,_)=>{if(ok&&this)Refresh();});
    }
    void Link(Transform root,string name,UnityEngine.Events.UnityAction action,bool optional=false)
    {
        var target=root!=null?root.Find(name):null;
        var button=target!=null?target.GetComponent<Button>():null;
        if(button==null){if(!optional)Debug.LogWarning("CommandCampUi: missing button "+name,this);return;}
        button.onClick.AddListener(()=>{GuiAudio.Click();action();});
    }
    static Text FindText(Transform root,string path)
    {var target=root.Find(path);return target!=null?target.GetComponent<Text>():null;}
    void Refresh()
    {
        if(nameLabel!=null)nameLabel.text=PlayerProgress.DisplayName;
        if(crystals!=null)crystals.text=ShopProgress.Crystals.ToString("N0");
        if(gems!=null)gems.text=ShopProgress.Gems.ToString("N0");
    }
    void Show(string title,string message,string target=null)
    {
        if(modal==null){Debug.LogWarning("CommandCampUi: missing Modal.",this);return;}
        section=target;modal.gameObject.SetActive(true);modal.SetAsLastSibling();
        modal.Find("Box/Title").GetComponent<Text>().text=title;modal.Find("Box/Message").GetComponent<Text>().text=message;
        modal.Find("Box/Confirm").gameObject.SetActive(target!=null);
    }
    void Go(string scene)
    {
        GuiNavigation.ReturnScene=SceneName;
        if(scene=="Shop")
        {
            ShopScreenUi.EntryCategory=section=="towers"?1:section=="items"||section=="inventory"?2:0;
            ShopScreenUi.InventoryOnEntry=section=="inventory";
            ShopScreenUi.OpenTopupOnEntry=section=="topup";
        }
        GuiNavigation.Go(scene);
    }
    void OpenShop(string target){section=target;Go("Shop");}
}
