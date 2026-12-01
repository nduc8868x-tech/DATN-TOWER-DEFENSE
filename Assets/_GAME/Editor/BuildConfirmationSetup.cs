using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

public static class BuildConfirmationSetup
{
    const string Folder="Assets/_GAME/Prefabs/UI/Screens/";
    static readonly string[] Fields={"buy","buyRock","buyTower03","buyTower04","upgrade","sell"};
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Requested;}
    static void Requested()
    {
        if(!File.Exists("Library/BuildConfirmationSetup.request"))return;
        if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Requested;return;}
        try{File.Delete("Library/BuildConfirmationSetup.request");}catch(IOException){EditorApplication.delayCall+=Requested;return;}
        try{Install();File.WriteAllText("Library/BuildConfirmationSetup-result.txt","PASS: HUD_Level03 menu preserved and copied to HUD_Level01/02/04; 6 price labels/views per HUD; confirmation tick and info card references assigned");}
        catch(Exception e){File.WriteAllText("Library/BuildConfirmationSetup-result.txt",e.ToString());Debug.LogException(e);}
    }
    static T Ref<T>(LevelHUD hud,string field) where T:UnityEngine.Object=>new SerializedObject(hud).FindProperty(field).objectReferenceValue as T;
    static void Set( LevelHUD hud,string field,UnityEngine.Object value){var so=new SerializedObject(hud);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static BuildPurchaseButtonView AddButton(Button button)
    {
        var view=button.GetComponent<BuildPurchaseButtonView>()??button.gameObject.AddComponent<BuildPurchaseButtonView>();
        view.visualGroup=button.GetComponent<CanvasGroup>()??button.gameObject.AddComponent<CanvasGroup>();
        view.icon=button.transform.Find("Label")?.GetComponent<Graphic>();
        if(view.icon==null)throw new Exception("Missing icon "+button.name);
        if(view.priceText==null)
        {
            view.priceText=TdGuiScreen.Label(button.transform,"PriceText","0",new Vector2(63,27),new Vector2(0,-((RectTransform)button.transform).sizeDelta.y*.32f),24);
            var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Examples & Extras/Fonts/Bangers.ttf");if(font!=null)view.priceText.font=font;view.priceText.fontStyle=FontStyle.Italic;view.priceText.color=new Color(1,.86f,.15f);view.priceText.resizeTextForBestFit=true;view.priceText.resizeTextMinSize=15;view.priceText.resizeTextMaxSize=24;
        }
        if(view.confirmationTick==null)
        {
            var rect=TdGuiScreen.Rect(button.transform,"Confirm Tick",new Vector2(49,46),((RectTransform)view.icon.transform).anchoredPosition);
            var graphic=rect.gameObject.AddComponent<BuildConfirmationTick>();graphic.color=new Color(.5f,1,.03f);graphic.raycastTarget=false;view.confirmationTick=rect.gameObject;
        }
        view.SetSelected(false);return view;
    }
    static void AddPanel(LevelHUD hud,RectTransform menu)
    {
        var view=menu.GetComponent<BuildMenuSelectionView>()??menu.gameObject.AddComponent<BuildMenuSelectionView>();
        if(view.infoCard==null)
        {
            var card=TdGuiScreen.Picture(menu,"Tower Information",null,new Vector2(460,260),new Vector2(394,0));card.color=new Color(.035f,.045f,.018f,.94f);card.raycastTarget=true;view.infoCard=card.rectTransform;
            var outline=card.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.38f,.48f,.14f,.75f);outline.effectDistance=new Vector2(1,-1);
            view.titleText=TdGuiScreen.Label(card.transform,"Tower Title","THÁP CUNG",new Vector2(420,42),new Vector2(0,94),28);view.titleText.alignment=TextAnchor.MiddleLeft;view.titleText.fontStyle=FontStyle.Bold;view.titleText.color=new Color(.72f,1,.12f);
            view.descriptionText=TdGuiScreen.Label(card.transform,"Description","Chọn loại tháp để xem thông tin.",new Vector2(420,87),new Vector2(0,29),22);view.descriptionText.alignment=TextAnchor.UpperLeft;view.descriptionText.fontStyle=FontStyle.Italic;view.descriptionText.color=new Color(1,.97f,.8f);
            view.statsText=TdGuiScreen.Label(card.transform,"Combat Stats","",new Vector2(420,59),new Vector2(0,-54),20);view.statsText.alignment=TextAnchor.MiddleLeft;
            view.hintText=TdGuiScreen.Label(card.transform,"Confirmation Hint","Bấm dấu tick lần nữa để xây",new Vector2(420,28),new Vector2(0,-109),18);view.hintText.alignment=TextAnchor.MiddleLeft;view.hintText.color=new Color(.75f,.8f,.65f);
            view.descriptions=new[]{new BuildMenuSelectionView.Description{towerId="arrow",title="THÁP CUNG",body="Bắn tên từ xa vào một mục tiêu. Nhịp bắn nhanh, phù hợp diệt quái thường."},new BuildMenuSelectionView.Description{towerId="rock",title="THÁP ĐÁ",body="Phóng đá theo đường cong, gây sát thương vùng khi chạm đất."},new BuildMenuSelectionView.Description{towerId="magic",title="THÁP PHÉP",body="Bắn tia sét tấn công mục tiêu trong tầm."},new BuildMenuSelectionView.Description{towerId="barracks",title="NHÀ LÍNH",body="Triệu hồi lính chặn quái và chiến đấu cận chiến trên đường."}};
        }
        view.Hide();Set(hud,"buildSelection",view);
    }
    static void InitialPrices(LevelHUD hud,int n)
    {
        var catalog=AssetDatabase.LoadAssetAtPath<TowerCatalog>(n==1?"Assets/_GAME/Data/Towers/TowerCatalog.asset":"Assets/_GAME/Data/Levels/BG"+n+"/TowerCatalog_BG"+n+".asset");
        string[] ids={"arrow","rock","magic","barracks"};
        for(int i=0;i<Fields.Length;i++)
        {
            var button=Ref<Button>(hud,Fields[i]);var view=button.GetComponent<BuildPurchaseButtonView>();string text=i==5?"+0":"—";
            if(i<4&&catalog!=null&&catalog.TryGet(ids[i],out var data)&&data.TryGetLevel(1,out var stats,out _))text=stats.cost.ToString();view.priceText.text=text;
        }
    }
    [MenuItem("DATN/UI/Install Build Confirmation From HUD Level03")]
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode first");
        UnityEditor.SceneManagement.StageUtility.GoToMainStage();
        var source=PrefabUtility.LoadPrefabContents(Folder+"HUD_Level03.prefab");
        try
        {
            var sourceHud=source.GetComponent<LevelHUD>();var menu=Ref<RectTransform>(sourceHud,"buildMenu");
            foreach(string field in Fields)AddButton(Ref<Button>(sourceHud,field));AddPanel(sourceHud,menu);InitialPrices(sourceHud,3);PrefabUtility.SaveAsPrefabAsset(source,Folder+"HUD_Level03.prefab");
            foreach(int n in new[]{1,2,4})
            {
                string path=Folder+"HUD_Level0"+n+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var hud=root.GetComponent<LevelHUD>();var old=Ref<RectTransform>(hud,"buildMenu");var parent=old.parent;int sibling=old.GetSiblingIndex();
                    var clone=UnityEngine.Object.Instantiate(menu.gameObject,parent,false);clone.name=menu.name;clone.transform.SetSiblingIndex(sibling);
                    foreach(string field in Fields)
                    {
                        var src=Ref<Button>(sourceHud,field);string rel=AnimationUtility.CalculateTransformPath(src.transform,menu);Set(hud,field,clone.transform.Find(rel).GetComponent<Button>());
                    }
                    Set(hud,"buildMenu",clone.GetComponent<RectTransform>());Set(hud,"buildSelection",clone.GetComponent<BuildMenuSelectionView>());
                    UnityEngine.Object.DestroyImmediate(old.gameObject);clone.SetActive(false);InitialPrices(hud,n);PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            AssetDatabase.SaveAssets();
        }
        finally{PrefabUtility.UnloadPrefabContents(source);}
    }
}
