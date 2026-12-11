using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TowerDefense.Ranked;

[InitializeOnLoad]
public static class CampSocialSetup
{
    const string DirectoryPath="Assets/_GAME/Prefabs/UI/CommandCamp/";
    static Font font;
    static readonly Color Cream=new Color32(241,232,210,255),Muted=new Color32(196,200,185,255),Panel=new Color(35/255f,59/255f,50/255f,.58f);
    static CampSocialSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string request="Library/CampSocialSetup.request";
        const string repair="Library/CampSocialRepair.request";
        if(File.Exists(repair)&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            File.Delete(repair);
            foreach(string name in new[]{"CampFriendRow","CampSocial"})
            {
                string path=DirectoryPath+name+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
                try{foreach(var icon in root.GetComponentsInChildren<CampChatGlyph>(true))if(icon.GetComponent<CanvasRenderer>()==null)icon.gameObject.AddComponent<CanvasRenderer>();PrefabUtility.SaveAsPrefabAsset(root,path);}
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
        }
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);try{Install();File.WriteAllText("Library/CampSocialSetup-result.txt","PASS: social prefab installed; all existing unrelated components preserved exactly.");}
        catch(Exception e){File.WriteAllText("Library/CampSocialSetup-result.txt","FAIL: "+e);Debug.LogException(e);}
    }
    static void Install()
    {
        var scene=SceneManager.GetSceneByPath("Assets/_GAME/Scenes/CommandCamp.unity");
        if(!scene.IsValid()||!scene.isLoaded)scene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/CommandCamp.unity",OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var camp=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CommandCampUi>(true)).Single();
        var layout=camp.transform.Find("Camp Layout");
        if(layout.GetComponentInChildren<CampSocialUi>(true)!=null)throw new Exception("Social prefab already installed; edit its instance.");
        var preserved=new Dictionary<Component,string>();
        foreach(var c in layout.GetComponentsInChildren<Component>(true))
        {
            if(c==null)continue;var t=c.transform;bool excluded=false;
            while(t!=null&&t!=layout){if(t.parent==layout&&(t.name=="Welcome"||t.name.StartsWith("Friends ")))excluded=true;t=t.parent;}
            if(!excluded&&c.transform!=layout)preserved[c]=EditorJsonUtility.ToJson(c);
        }
        font=camp.font;var entries=ReadAvatars();
        var row=BuildRow();var rowPrefab=PrefabUtility.SaveAsPrefabAsset(row,DirectoryPath+"CampFriendRow.prefab");UnityEngine.Object.DestroyImmediate(row);
        var root=TdGuiScreen.Rect(null,"Camp Social",new Vector2(1600,900),Vector2.zero);
        var ui=root.gameObject.AddComponent<CampSocialUi>();ui.font=font;ui.friends=entries;ui.friendRowPrefab=rowPrefab;
        ui.compactFriends=B(root,"Friends Compact","",new Vector2(86,258),new Vector2(-730,142),new Color(35/255f,59/255f,50/255f,.26f));
        T(ui.compactFriends.transform,"Label","BẠN BÈ",new Vector2(84,24),new Vector2(0,108),17);
        ui.avatarButtons=new Button[0];
        for(int i=0;i<3;i++)Avatar(ui.compactFriends.transform,entries[i],new Vector2(53,53),new Vector2(0,65-i*65));
        T(ui.compactFriends.transform,"Count","3 / 8 ›",new Vector2(82,23),new Vector2(0,-108),16);
        ui.compactChat=B(root,"Chat Compact","",new Vector2(704,72),new Vector2(-400,-324),new Color(35/255f,59/255f,50/255f,.52f));
        Glyph(ui.compactChat.transform,new Vector2(34,30),new Vector2(-309,0));
        T(ui.compactChat.transform,"Channel","THẾ GIỚI",new Vector2(580,24),new Vector2(12,15),18,TextAnchor.MiddleLeft);
        ui.compactLine=T(ui.compactChat.transform,"Preview","Chạm để trò chuyện…",new Vector2(580,29),new Vector2(12,-12),23,TextAnchor.MiddleLeft);
        ui.outside=B(root,"Outside Dismiss","",new Vector2(1600,900),Vector2.zero,Color.clear);
        var fp=F(root,"Friends Expanded",new Vector2(448,462),new Vector2(-552,57),Panel);ui.friendsPanel=fp.gameObject;
        fp.GetComponent<Image>().raycastTarget=true;
        T(fp,"Title","BẠN BÈ",new Vector2(326,39),new Vector2(-25,196),29,TextAnchor.MiddleLeft);
        ui.friendClose=B(fp,"Close Friends","×",new Vector2(44,44),new Vector2(190,197),Color.clear);
        ui.friendCount=T(fp,"Count","3 / 8 trực tuyến",new Vector2(396,28),new Vector2(0,158),20,TextAnchor.MiddleLeft);
        ui.friendContent=Scroll(fp,"Friends",new Vector2(404,304),new Vector2(0,-15),out _);
        T(fp,"Sample Notice","Danh sách mẫu · chọn icon chat để nhắn riêng",new Vector2(404,29),new Vector2(0,-204),17,TextAnchor.MiddleLeft);
        var cp=F(root,"Chat Expanded",new Vector2(880,550),new Vector2(-312,-103),Panel);ui.chatPanel=cp.gameObject;
        cp.GetComponent<Image>().raycastTarget=true;
        ui.chatTitle=T(cp,"Title","THẾ GIỚI",new Vector2(754,40),new Vector2(-16,232),30,TextAnchor.MiddleLeft);
        ui.chatClose=B(cp,"Close Chat","×",new Vector2(46,46),new Vector2(397,232),Color.clear);
        ui.tabs=new Button[3];string[] tabNames={"Thế giới","Bạn bè","Tin riêng"};
        for(int i=0;i<3;i++)ui.tabs[i]=B(cp,"Channel "+i,tabNames[i],new Vector2(258,46),new Vector2((i-1)*268,170),new Color(21/255f,35/255f,28/255f,.28f));
        ui.messageContent=Scroll(cp,"Messages",new Vector2(800,270),new Vector2(0,-2),out var messageScroll);ui.messageScroll=messageScroll;ui.messagePage=messageScroll.gameObject;
        ui.chatFriendContent=Scroll(cp,"Chat Friends",new Vector2(800,346),new Vector2(0,-40),out var friendScroll);ui.friendsChatPage=friendScroll.gameObject;
        var input=F(cp,"Message Input",new Vector2(628,54),new Vector2(-86,-187),new Color(16/255f,32/255f,23/255f,.33f));
        input.GetComponent<Image>().raycastTarget=true;ui.messageInput=input.gameObject.AddComponent<InputField>();ui.messageInput.targetGraphic=input.GetComponent<Image>();
        ui.messageInput.textComponent=T(input,"Text","",new Vector2(600,49),Vector2.zero,24,TextAnchor.MiddleLeft);
        var hint=T(input,"Placeholder","Nhập tin nhắn…",new Vector2(600,49),Vector2.zero,23,TextAnchor.MiddleLeft);hint.color=Muted;ui.messageInput.placeholder=hint;ui.messageInput.characterLimit=180;
        ui.send=B(cp,"Send","GỬI THỬ",new Vector2(148,54),new Vector2(310,-187),new Color(.5f,.57f,.43f,.34f));
        ui.status=T(cp,"Status","Bản xem thử · chưa kết nối chat online",new Vector2(800,28),new Vector2(0,-244),17,TextAnchor.MiddleLeft);
        ui.friendsPanel.SetActive(false);ui.chatPanel.SetActive(false);ui.outside.gameObject.SetActive(false);
        var prefab=PrefabUtility.SaveAsPrefabAsset(root.gameObject,DirectoryPath+"CampSocial.prefab");UnityEngine.Object.DestroyImmediate(root.gameObject);
        PrefabUtility.InstantiatePrefab(prefab,layout);
        foreach(string name in new[]{"Welcome","Friends 0","Friends 1","Friends 2"})
        {var old=layout.Find(name);if(old!=null){old.gameObject.SetActive(false);PrefabUtility.RecordPrefabInstancePropertyModifications(old.gameObject);}}
        foreach(var pair in preserved)if(EditorJsonUtility.ToJson(pair.Key)!=pair.Value)throw new Exception("Unrelated component changed: "+pair.Key.name+" / "+pair.Key.GetType().Name);
        Directory.CreateDirectory("Docs/Validation");File.WriteAllText("Docs/Validation/camp-social-preservation.txt","PASS: "+preserved.Count+" existing unrelated components serialized identically before/after. Only Welcome and old Friends 0/1/2 hidden; new social prefab added.\n");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
    static CampSocialUi.Friend[] ReadAvatars()
    {
        var previous=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath("Assets/_GAME/Scenes/CommanderProfile.unity");bool opened=!scene.IsValid()||!scene.isLoaded;
        if(opened)scene=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/CommanderProfile.unity",OpenSceneMode.Additive);
        try
        {
            var view=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CommanderProfileUi>(true)).Single();
            var avatars=new SerializedObject(view).FindProperty("avatars");string[] names={"Ranger_07","Mage_21","StoneGuard","ForestKnight","ArrowMaster","Luna_09","IronShield","Scout_18"};
            var result=new CampSocialUi.Friend[8];
            for(int i=0;i<result.Length;i++)
            {var avatar=avatars.GetArrayElementAtIndex(i%avatars.arraySize);result[i]=new CampSocialUi.Friend{id="friend-"+i,displayName=names[i],online=i==0||i==1||i==3,avatar=(Texture2D)avatar.FindPropertyRelative("texture").objectReferenceValue,uv=avatar.FindPropertyRelative("uv").rectValue};}
            return result;
        }finally{if(opened)EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);}
    }
    static GameObject BuildRow()
    {
        var root=F(null,"Friend Row",new Vector2(392,88),Vector2.zero,Color.clear);
        var avatar=new GameObject("Avatar",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));avatar.transform.SetParent(root,false);
        var ar=(RectTransform)avatar.transform;ar.sizeDelta=new Vector2(58,58);ar.anchorMin=ar.anchorMax=new Vector2(0,.5f);ar.anchoredPosition=new Vector2(34,0);avatar.GetComponent<RawImage>().raycastTarget=false;
        var name=T(root,"Name","",new Vector2(220,34),new Vector2(-4,17),23,TextAnchor.MiddleLeft);name.rectTransform.anchorMin=name.rectTransform.anchorMax=new Vector2(0,.5f);name.rectTransform.anchoredPosition=new Vector2(185,17);
        var status=T(root,"Status","",new Vector2(220,29),new Vector2(0,-17),19,TextAnchor.MiddleLeft);status.rectTransform.anchorMin=status.rectTransform.anchorMax=new Vector2(0,.5f);status.rectTransform.anchoredPosition=new Vector2(185,-17);
        var chat=B(root,"Chat","",new Vector2(52,54),Vector2.zero,Color.clear);var cr=(RectTransform)chat.transform;cr.anchorMin=cr.anchorMax=new Vector2(1,.5f);cr.anchoredPosition=new Vector2(-32,0);Glyph(cr,new Vector2(30,26),Vector2.zero);
        return root.gameObject;
    }
    static RectTransform F(Transform p,string name,Vector2 size,Vector2 pos,Color color)
    {var r=TdGuiScreen.Rect(p,name,size,pos);var im=r.gameObject.AddComponent<Image>();im.color=color;im.raycastTarget=false;return r;}
    static Text T(Transform p,string name,string value,Vector2 size,Vector2 pos,int fontSize,TextAnchor alignment=TextAnchor.MiddleCenter)
    {var t=TdGuiScreen.Label(p,name,value,size,pos,fontSize);if(font!=null)t.font=font;t.color=Cream;t.alignment=alignment;t.supportRichText=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Max(14,fontSize-3);t.resizeTextMaxSize=fontSize;t.GetComponent<Outline>().enabled=false;return t;}
    static Button B(Transform p,string name,string value,Vector2 size,Vector2 pos,Color color)
    {var r=F(p,name,size,pos,color);var im=r.GetComponent<Image>();im.raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;var colors=b.colors;colors.highlightedColor=new Color(.8f,.9f,.72f,1);b.colors=colors;if(value!="")T(r,"Caption",value,size-new Vector2(10,4),Vector2.zero,23);return b;}
    static void Glyph(Transform parent,Vector2 size,Vector2 pos)
    {var r=TdGuiScreen.Rect(parent,"Chat Icon",size,pos);r.gameObject.AddComponent<CanvasRenderer>();var glyph=r.gameObject.AddComponent<CampChatGlyph>();glyph.color=Cream;glyph.raycastTarget=false;}
    static void Avatar(Transform p,CampSocialUi.Friend friend,Vector2 size,Vector2 pos)
    {var r=TdGuiScreen.Rect(p,"Avatar "+friend.id,size,pos);var raw=r.gameObject.AddComponent<RawImage>();raw.texture=friend.avatar;raw.uvRect=friend.uv;raw.raycastTarget=false;}
    static RectTransform Scroll(Transform parent,string name,Vector2 size,Vector2 pos,out ScrollRect scroll)
    {
        var r=F(parent,name,size,pos,new Color(16/255f,32/255f,23/255f,.12f));r.GetComponent<Image>().raycastTarget=true;r.gameObject.AddComponent<RectMask2D>();
        scroll=r.gameObject.AddComponent<ScrollRect>();scroll.viewport=r;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
        var content=TdGuiScreen.Rect(r,"Content",new Vector2(size.x,size.y),Vector2.zero);content.anchorMin=content.anchorMax=new Vector2(.5f,1);content.pivot=new Vector2(.5f,1);scroll.content=content;return content;
    }
}
