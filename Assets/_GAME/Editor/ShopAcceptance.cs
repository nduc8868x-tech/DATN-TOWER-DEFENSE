using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ShopAcceptance
{
    static IEnumerator routine;
    static string report="";
    static int errors;
    static bool previousBackground;
    static ShopAcceptance(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;}
    static void State(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("ShopAcceptance.Active",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){routine=Run();Application.logMessageReceived+=Log;}
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            Restore();routine=null;SessionState.SetBool("ShopAcceptance.Active",false);
            File.WriteAllText("Library/ShopAcceptance-result.txt",SessionState.GetString("ShopAcceptance.Report",report));
            if(SessionState.GetBool("ShopAcceptance.OpenAfter",false))
            {
                SessionState.SetBool("ShopAcceptance.OpenAfter",false);
                EditorApplication.delayCall+=ShopSetup.OpenForEditing;
            }
        }
    }
    static void Log(string text,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception){errors++;report+="ERROR "+text+"\n";}}
    static void Restore()
    {
        if(SessionState.GetBool("ShopAcceptance.HadSave",false))PlayerPrefs.SetString(ShopProgress.SaveKey,SessionState.GetString("ShopAcceptance.Backup",""));
        else PlayerPrefs.DeleteKey(ShopProgress.SaveKey);
        PlayerPrefs.Save();ShopProgress.Reload();
    }
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists("Library/ShopAcceptance.request")&&!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            File.Delete("Library/ShopAcceptance.request");
            // Opening additively preserves the user's existing scene and all authored overrides.
            var scene=SceneManager.GetSceneByName("Shop");
            if(!scene.IsValid())scene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Shop.unity",OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            SessionState.SetBool("ShopAcceptance.HadSave",PlayerPrefs.HasKey(ShopProgress.SaveKey));
            SessionState.SetString("ShopAcceptance.Backup",PlayerPrefs.GetString(ShopProgress.SaveKey,""));
            SessionState.SetBool("ShopAcceptance.Active",true);EditorApplication.isPlaying=true;return;
        }
        if(routine==null||!EditorApplication.isPlaying)return;
        try{if(routine.MoveNext())return;Check(errors==0,"runtime errors = "+errors);Finish();}
        catch(Exception e){report+="FAIL "+e+"\n";Finish();}
    }
    static void Finish(){SessionState.SetString("ShopAcceptance.Report",report);routine=null;Restore();Application.runInBackground=previousBackground;Application.logMessageReceived-=Log;EditorApplication.isPlaying=false;}
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);report+="PASS "+label+"\n";}
    static void Press(Transform root,string path)
    {
        var button=root.Find(path)?.GetComponent<Button>();Check(button!=null&&button.gameObject.activeInHierarchy,"button "+path);
        ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
    }
    static IEnumerator Run()
    {
        previousBackground=Application.runInBackground;Application.runInBackground=true;
        yield return null;yield return null;
        var view=UnityEngine.Object.FindFirstObjectByType<ShopScreenUi>();Check(view!=null,"Shop loaded");
        foreach(var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))if(c.transform!=view.transform)c.gameObject.SetActive(false);
        var root=view.transform.Find("Shop Layout");
        var topupButton=root.Find("Gems/Topup").GetComponent<Button>();
        ShopScreenUi.StyleTopup(topupButton);ShopScreenUi.StyleTopup(topupButton);
        Check(topupButton.targetGraphic is Text,"plus uses text highlight");
        Check(topupButton.GetComponent<Image>().sprite==null&&topupButton.GetComponent<Image>().color.a==0,"plus has no frame");
        Press(root,"Gems/Topup");Check(view.ModalOpen,"frameless plus opens topup");view.HideModal();
        Check(view.catalog.items.Where(x=>x.category==0).All(x=>x.id.StartsWith("enemy-skin-")&&x.equipmentSlot.StartsWith("enemy-appearance-")),"first tab contains enemy skins only");
        for(int i=0;i<3;i++)Check(root.Find("Tab "+i+"/Caption").GetComponent<Text>().text==ShopScreenUi.CategoryTitles[i],"category title "+i);
        PlayerPrefs.SetString(ShopProgress.SaveKey,JsonUtility.ToJson(new ShopProgress.Save{crystals=50000,gems=50000}));ShopProgress.Reload();view.OpenCategory(0);
        Directory.CreateDirectory("Docs/Validation");
        for(int tab=0;tab<3;tab++)
        {
            Press(root,"Tab "+tab);Check(view.Category==tab,"category "+tab);
            var items=view.catalog.items.Where(x=>x.category==tab).ToArray();
            Canvas.ForceUpdateCanvases();
            var viewport=(RectTransform)root.Find("Viewport");
            foreach(Transform child in root.Find("Viewport/Content"))
            {
                if(!child.gameObject.activeSelf)continue;
                var corners=new Vector3[4];((RectTransform)child).GetWorldCorners(corners);
                foreach(var corner in corners){var local=viewport.InverseTransformPoint(corner);Check(local.y>=viewport.rect.yMin-2&&local.y<=viewport.rect.yMax+2,"card inside viewport "+child.name);}
            }
            for(int i=0;i<items.Length;i++)
            {
                var item=items[i];Press(root,"Viewport/Content/Card "+i);Check(view.SelectedId==item.id,"select "+item.id);
                int before=item.premium?ShopProgress.Data.gems:ShopProgress.Data.crystals;
                Press(root,"Viewport/Content/Card "+i+"/Buy");Check(view.ModalOpen,"purchase confirmation "+item.id);
                Press(root,"Modal/Box/Actions/Action 0");Check(ShopProgress.Quantity(item.id)==0,"cancel "+item.id);
                Press(root,"Detail/Primary");Press(root,"Modal/Box/Actions/Action 1");
                Check(ShopProgress.Quantity(item.id)==1,"own "+item.id);
                Check((item.premium?ShopProgress.Data.gems:ShopProgress.Data.crystals)==before-item.price,"correct currency "+item.id);
                if(!item.Consumable){Press(root,"Detail/Primary");Check(ShopProgress.Equipped(item),"equip "+item.id);Press(root,"Detail/Primary");Check(ShopProgress.Quantity(item.id)==1,"no duplicate "+item.id);}
                else {Press(root,"Detail/Use");Check(ShopProgress.Quantity(item.id)==0,"use "+item.id);}
                ShopProgress.Reload();Check((item.premium?ShopProgress.Data.gems:ShopProgress.Data.crystals)==before-item.price,"persist "+item.id);
                yield return null;
            }
            view.SelectItem(items[0].id);yield return null;
            Capture(view,"Docs/Validation/shop-unity-tab-"+tab+".png");
        }
        // A fresh unaffordable item must leave both wallet and inventory intact.
        PlayerPrefs.SetString(ShopProgress.SaveKey,JsonUtility.ToJson(new ShopProgress.Save{crystals=0,gems=0}));ShopProgress.Reload();view.OpenCategory(1);
        Press(root,"Detail/Primary");Press(root,"Modal/Box/Actions/Action 1");
        Check(view.ModalOpen&&ShopProgress.Data.gems==0&&ShopProgress.Quantity("forest")==0,"insufficient balance");
        Press(root,"Modal/Box/Actions/Action 1");
        int gemsBeforePreview = ShopProgress.Data.gems;
        foreach (int price in new[] { 20000, 50000, 100000, 200000, 500000 })
            Check(root.Find("Modal/Box/Packs/Pack " + price)?.GetComponent<Button>() != null, "topup pack " + price);
        Check(!root.Find("Modal/Box/Actions/Action 1").GetComponent<Button>().interactable,"must select a pack before continuing");
        Press(root,"Modal/Box/Actions/Action 0");
        Press(root,"Gems/Topup");
        Check(root.Find("Modal/Box/Title").GetComponent<Text>().text=="CHỌN GÓI NẠP","view packs and close without starting an order");
        foreach (var testCase in new[]
        {
            (price: 20000, tile: 0, button: "Cancel", title: "ĐÃ HỦY THANH TOÁN"),
            (price: 50000, tile: 1, button: "Fail", title: "THANH TOÁN THẤT BẠI"),
            (price: 100000, tile: 2, button: "Expire", title: "ĐƠN ĐÃ HẾT HẠN"),
            (price: 500000, tile: 4, button: "Success", title: "THANH TOÁN THÀNH CÔNG")
        })
        {
            Press(root,"Modal/Box/Packs/Pack "+testCase.price);
            Press(root,"Modal/Box/Actions/Action 1");
            Check(root.Find("Modal/Box/Title").GetComponent<Text>().text=="XÁC NHẬN GÓI NẠP","pack confirmation before generating QR");
            Check(root.Find("Modal/Box/Packs/Payment QR")==null,"no QR before confirmation");
            Press(root,"Modal/Box/Actions/Action 0");
            Check(root.Find("Modal/Box/Title").GetComponent<Text>().text=="CHỌN GÓI NẠP","can change pack before payment");
            Press(root,"Modal/Box/Actions/Action 1");
            Press(root,"Modal/Box/Actions/Action 1");
            var qr = root.Find("Modal/Box/Packs/Payment QR").GetComponent<RawImage>();
            Check(qr.texture != null && Mathf.Approximately(qr.uvRect.x,testCase.tile/5f),"QR matches selected pack");
            Press(root,"Modal/Box/Actions/Action 0");
            Press(root,"Gems/Topup");
            Press(root,"Modal/Box/Actions/Action 1");
            Check(root.Find("Modal/Box/Packs/Payment Status").GetComponent<Text>().text=="Chưa nhận xác nhận thanh toán","closing and checking keep the unpaid preview pending");
            Press(root,"Modal/Box/Packs/"+testCase.button);
            Check(root.Find("Modal/Box/Title").GetComponent<Text>().text=="QUÉT QR THANH TOÁN","simulated response still needs a status check");
            Press(root,"Modal/Box/Actions/Action 1");
            Check(root.Find("Modal/Box/Title").GetComponent<Text>().text==testCase.title,"topup preview "+testCase.button);
            if (testCase.button=="Success") Check(root.Find("Modal/Box/Message").GetComponent<Text>().text.Contains("+2.500"),"success uses confirmed pack gem count");
            Check(ShopProgress.Data.gems==gemsBeforePreview,"topup preview leaves the wallet unchanged");
            Press(root,"Modal/Box/Actions/Action 1");
            yield return null;
        }
        view.ShowTopup();yield return null;Capture(view,"Docs/Validation/shop-unity-topup.png");view.HideModal();
        Check(!ShopProgress.AddTestGems(-10),"reject negative topup");
        Check(Application.CanStreamedLevelBeLoaded("Shop")&&Application.CanStreamedLevelBeLoaded("MainMenu"),"navigation scenes registered");
        PlayerPrefs.SetString(ShopProgress.SaveKey,JsonUtility.ToJson(new ShopProgress.Save()));ShopProgress.Reload();
        view.OpenCategory(1);view.SelectItem("fire");root.Find("Toast").gameObject.SetActive(false);yield return null;Capture(view,"Docs/Validation/shop-unity-final.png");
        // Invoke both real navigation controls, waiting until their async scene load completes.
        Press(root,"Back");
        while(GuiNavigation.Loading)yield return null;
        Check(SceneManager.GetActiveScene().name=="MainMenu","back to MainMenu");
        var link=UnityEngine.Object.FindObjectsByType<MenuSceneLink>(FindObjectsSortMode.None).FirstOrDefault(x=>x.name=="Shop");
        Check(link!=null,"MainMenu Shop button");
        ExecuteEvents.Execute(link.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
        while(GuiNavigation.Loading)yield return null;
        yield return null;view=UnityEngine.Object.FindFirstObjectByType<ShopScreenUi>();Check(view!=null,"MainMenu opens Shop");
        Press(view.transform.Find("Shop Layout"),"Close");
        while(GuiNavigation.Loading)yield return null;
        Check(SceneManager.GetActiveScene().name=="MainMenu","close to MainMenu");
        report+="COMPLETE: 18 items, 3 tabs, buy/cancel/equip/use/reload, insufficient funds, Sandbox top-up preview, real back/open/close navigation. Shop save restored.\n";
    }
    static void Capture(ShopScreenUi view,string path)
    {
        var canvas=view.GetComponent<Canvas>();var camera=Camera.main;
        var scaler=view.GetComponent<CanvasScaler>();bool scalerEnabled=scaler.enabled;float scale=canvas.scaleFactor;
        var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
        var rt=new RenderTexture(1600,900,24);var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=5;camera.targetTexture=rt;scaler.enabled=false;canvas.scaleFactor=1;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
        finally{canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;camera.targetTexture=oldTarget;canvas.scaleFactor=scale;scaler.enabled=scalerEnabled;RenderTexture.active=oldActive;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(image);}
    }
}
