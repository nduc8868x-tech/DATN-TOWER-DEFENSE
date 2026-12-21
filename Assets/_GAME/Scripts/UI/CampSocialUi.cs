using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class CampSocialUi : MonoBehaviour
{
    [Serializable] sealed class FriendRow { public string user_id,display_name,presence; public int avatar_id; }
    [Serializable] sealed class FriendRows { public FriendRow[] items; }
    [Serializable] sealed class MessageRow { public string message_id,sender_id,body,created_at; }
    [Serializable] sealed class MessageRows { public MessageRow[] items; }
    const string WorldConversationId = "00000000-0000-4000-8000-000000000002";
    [Serializable] public class Friend
    {public string id,displayName;public bool online;public Texture2D avatar;public Rect uv;}
    public Friend[] friends;
    public Button compactChat,compactFriends,outside,friendClose,chatClose,send;
    public Button[] avatarButtons,tabs;
    public GameObject friendsPanel,chatPanel,friendsChatPage,messagePage;
    public InputField search,messageInput;
    public Text compactLine,chatTitle,status,friendCount;
    public RectTransform friendContent,chatFriendContent,messageContent;
    public ScrollRect messageScroll;
    public GameObject friendRowPrefab;
    public Font font;
    string channel="world",recipient;
    Vector3 friendsScale,chatScale;
    Vector2 chatPosition;
    Coroutine opening;
    readonly Dictionary<string,List<string>> conversations=new Dictionary<string,List<string>>();
    readonly Dictionary<string,string> conversationIds=new Dictionary<string,string>();
    readonly Dictionary<string,List<string>> cloudConversations=new Dictionary<string,List<string>>();
    public bool FriendsOpen=>friendsPanel.activeSelf;
    public bool ChatOpen=>chatPanel.activeSelf;
    public string Recipient=>recipient;
    public string Channel=>channel;
    void Start()
    {
        friendsScale=friendsPanel.transform.localScale;chatScale=chatPanel.transform.localScale;
        chatPosition=((RectTransform)chatPanel.transform).anchoredPosition;
        var chatImage=chatPanel.GetComponent<Image>();
        chatImage.color=new Color(chatImage.color.r,chatImage.color.g,chatImage.color.b,.78f);
        var border=chatPanel.GetComponent<Outline>()??chatPanel.AddComponent<Outline>();
        border.effectColor=new Color(1f,.84f,.55f,.95f);border.effectDistance=new Vector2(3,-3);
        compactChat.onClick.AddListener(OpenChat);
        compactFriends.onClick.AddListener(OpenFriends);
        foreach(var button in avatarButtons)if(button!=null)button.onClick.AddListener(OpenFriends);
        outside.onClick.AddListener(Collapse);
        friendClose.onClick.AddListener(Collapse);chatClose.onClick.AddListener(Collapse);
        tabs[0].onClick.AddListener(()=>SelectChannel("world"));
        tabs[1].onClick.AddListener(()=>SelectChannel("friends"));
        tabs[2].onClick.AddListener(()=>SelectChannel("direct"));
        if(search!=null)search.onValueChanged.AddListener(_=>RenderFriends(friendContent,search.text));
        messageInput.onSubmit.AddListener(_=>SendDraft());send.onClick.AddListener(SendDraft);
        RenderFriends(friendContent,"");RenderFriends(chatFriendContent,"");
        int online=0;foreach(var friend in friends)if(friend.online)online++;
        friendCount.text=online+" / "+friends.Length+" trực tuyến";
        compactLine.font=GameTypography.Body;
        compactLine.resizeTextForBestFit=false;compactLine.fontSize=22;
        compactLine.verticalOverflow=VerticalWrapMode.Overflow;compactLine.horizontalOverflow=HorizontalWrapMode.Overflow;
        compactLine.text="Chạm để trò chuyện";
        SelectChannel("world");Collapse();
        if(SupabaseAuthClient.HasSession)LoadCloudFriends();
    }
    public void OpenFriends()
    {
        GuiAudio.Click();((RectTransform)chatPanel.transform).anchoredPosition=chatPosition;friendsPanel.SetActive(true);chatPanel.SetActive(false);outside.gameObject.SetActive(true);
        compactFriends.gameObject.SetActive(false);compactChat.gameObject.SetActive(true);
        outside.transform.SetAsLastSibling();compactChat.transform.SetAsLastSibling();friendsPanel.transform.SetAsLastSibling();
        RenderFriends(friendContent,search!=null?search.text:"");
        AnimateOpen(friendsPanel,friendsScale);
    }
    public void OpenChat()
    {GuiAudio.Click();friendsPanel.SetActive(false);chatPanel.SetActive(true);outside.gameObject.SetActive(true);compactFriends.gameObject.SetActive(true);compactChat.gameObject.SetActive(false);var friendRect=(RectTransform)compactFriends.transform;var chatRect=(RectTransform)chatPanel.transform;float scale=.75f;float left=friendRect.anchoredPosition.x-friendRect.rect.width*.5f;float top=friendRect.anchoredPosition.y-friendRect.rect.height*.5f-20;chatRect.anchoredPosition=new Vector2(left+chatRect.rect.width*scale*.5f,top-chatRect.rect.height*scale*.5f);outside.transform.SetAsLastSibling();compactFriends.transform.SetAsLastSibling();chatPanel.transform.SetAsLastSibling();RefreshChat();AnimateOpen(chatPanel,chatScale*scale);}
    public void Collapse()
    {if(opening!=null){StopCoroutine(opening);opening=null;}friendsPanel.transform.localScale=friendsScale;chatPanel.transform.localScale=chatScale;((RectTransform)chatPanel.transform).anchoredPosition=chatPosition;friendsPanel.SetActive(false);chatPanel.SetActive(false);outside.gameObject.SetActive(false);compactFriends.gameObject.SetActive(true);compactChat.gameObject.SetActive(true);}
    void AnimateOpen(GameObject panel,Vector3 scale)
    {if(opening!=null)StopCoroutine(opening);friendsPanel.transform.localScale=friendsScale;chatPanel.transform.localScale=chatScale;opening=StartCoroutine(Expand(panel.transform,scale));}
    IEnumerator Expand(Transform panel,Vector3 scale)
    {float elapsed=0;while(elapsed<.16f){elapsed+=Time.unscaledDeltaTime;panel.localScale=scale*Mathf.Lerp(.67f,1,Mathf.SmoothStep(0,1,elapsed/.16f));yield return null;}panel.localScale=scale;opening=null;}
    public void OpenDirect(string id)
    {
        var friend=Array.Find(friends,f=>f.id==id);if(friend==null)return;
        recipient=id;channel="direct";OpenChat();
        compactLine.text="[Tin riêng]  "+friend.displayName;
        messageInput.ActivateInputField();
        if(SupabaseAuthClient.HasSession)
        {
            status.text="Đang mở hội thoại...";
            SupabaseGameDataClient.OpenDirectConversation(id,(ok,result)=>
            {
                if(!ok){if(status)status.text=result;return;}
                conversationIds[Key]=result.Trim('"');RefreshChat();
            });
        }
    }

    void LoadCloudFriends()
    {
        SupabaseGameDataClient.LoadFriends((ok,json)=>
        {
            if(!this)return;
            if(!ok){if(status)status.text="Không tải được danh sách bạn bè: "+json;return;}
            try
            {
                var rows=JsonUtility.FromJson<FriendRows>("{\"items\":"+json+"}");
                var old=friends??Array.Empty<Friend>();
                var loaded=new List<Friend>();
                if(rows?.items!=null)foreach(var row in rows.items)
                {
                    var previous=Array.Find(old,f=>f.id==row.user_id);
                    var fallback=previous??(old.Length>0?old[0]:null);
                    loaded.Add(new Friend{id=row.user_id,displayName=row.display_name,online=row.presence=="online",avatar=fallback?.avatar,uv=fallback!=null?fallback.uv:new Rect(0,0,1,1)});
                }
                friends=loaded.ToArray();RenderFriends(friendContent,search!=null?search.text:"");RenderFriends(chatFriendContent,"");
                int online=0;foreach(var friend in friends)if(friend.online)online++;
                if(friendCount)friendCount.text=online+" / "+friends.Length+" trực tuyến";
                RefreshChat();
            }
            catch(Exception error){Debug.LogWarning("Could not parse cloud friends: "+error.Message,this);}
        });
    }
    public void SelectChannel(string value)
    {channel=value;RefreshChat();}
    void RefreshChat()
    {
        bool list=channel=="friends";friendsChatPage.SetActive(list);messagePage.SetActive(!list);
        messageInput.gameObject.SetActive(!list);send.gameObject.SetActive(!list);
        var friend=Array.Find(friends,f=>f.id==recipient);
        chatTitle.text=list?"BẠN BÈ":channel=="world"?"THẾ GIỚI":friend!=null?"NHẮN RIÊNG · "+friend.displayName:"TIN NHẮN RIÊNG";
        status.text=list?"Chọn icon chat cạnh người bạn muốn nhắn.":SupabaseAuthClient.HasSession?"Đang đồng bộ tin nhắn với tài khoản.":"Giao diện thử · tin nhắn chỉ hiển thị trên máy này";
        for(int i=0;i<tabs.Length;i++)
        {
            bool selected=i==(channel=="world"?0:list?1:2);
            tabs[i].GetComponent<Image>().color=selected?new Color(.65f,.72f,.54f,.25f):new Color(21/255f,35/255f,28/255f,.22f);
        }
        bool canSend=channel=="world"||(channel=="direct"&&friend!=null);
        if(SupabaseAuthClient.HasSession&&channel=="direct"&&!conversationIds.ContainsKey(Key))canSend=false;
        messageInput.interactable=send.interactable=canSend;
        if(!list)
        {
            if(SupabaseAuthClient.HasSession)
            {
                string key=Key;
                string id=channel=="world"?WorldConversationId:(conversationIds.TryGetValue(key,out var conversation)?conversation:"");
                if(!string.IsNullOrEmpty(id))
                {
                    status.text="Đang tải tin nhắn...";
                    SupabaseGameDataClient.GetMessages(id,60,(ok,json)=>
                    {
                        if(!this)return;
                        if(key!=Key)return;
                        if(!ok){status.text="Không tải được tin nhắn: "+json;RenderMessages();return;}
                        try
                        {
                            var rows=JsonUtility.FromJson<MessageRows>("{\"items\":"+json+"}");
                            var lines=new List<string>();
                            if(rows?.items!=null)for(int i=rows.items.Length-1;i>=0;i--)
                            {
                                var item=rows.items[i];string name=item.sender_id==SupabaseAuthClient.CurrentUserId?PlayerProgress.DisplayName:Array.Find(friends,f=>f.id==item.sender_id)?.displayName??"Người chơi";
                                lines.Add(name+": "+item.body);
                            }
                            cloudConversations[key]=lines;status.text="Tin nhắn đã đồng bộ.";RenderMessages();
                            SupabaseGameDataClient.MarkConversationRead(id);
                        }
                        catch(Exception error){status.text="Không đọc được tin nhắn.";Debug.LogWarning(error.Message,this);}
                    });
                }
                else RenderMessages();
            }
            else RenderMessages();
        }
    }
    string Key=>channel=="direct"?"direct:"+recipient:"world";
    void SendDraft()
    {
        if(!send.interactable)return;
        string body=messageInput.text.Trim();if(body.Length==0){status.text="Nhập nội dung trước khi gửi.";return;}
        if(SupabaseAuthClient.HasSession)
        {
            string key=Key;
            string id=channel=="world"?WorldConversationId:(conversationIds.TryGetValue(key,out var conversation)?conversation:"");
            if(string.IsNullOrEmpty(id)){status.text="Mở hội thoại trước khi gửi.";return;}
            messageInput.interactable=send.interactable=false;status.text="Đang gửi...";
            SupabaseGameDataClient.SendMessage(id,body,(ok,result)=>
            {
                if(!this)return;
                if(key!=Key)return;
                messageInput.interactable=send.interactable=true;
                if(!ok){status.text="Gửi thất bại: "+result;return;}
                messageInput.text="";status.text="Đã gửi";compactLine.text=(channel=="world"?"[Thế giới]  ":"[Tin riêng]  ")+body;RefreshChat();
            });
            return;
        }
        if(!conversations.TryGetValue(Key,out var messages)){messages=new List<string>();conversations[Key]=messages;}
        messages.Add(PlayerProgress.DisplayName+": "+body);if(messages.Count>100)messages.RemoveAt(0);
        messageInput.text="";RenderMessages();
        compactLine.text=(channel=="world"?"[Thế giới]  ":"[Tin riêng]  ")+body;
        status.text="Đã gửi thử · chưa kết nối máy chủ chat";
    }
    void RenderMessages()
    {
        Clear(messageContent);float y=12;
        bool has=SupabaseAuthClient.HasSession
            ? cloudConversations.TryGetValue(Key,out var messagesCloud)&&messagesCloud.Count>0
            : conversations.TryGetValue(Key,out var messagesLocal)&&messagesLocal.Count>0;
        if(has)
        {
            var displayMessages=SupabaseAuthClient.HasSession?cloudConversations[Key]:conversations[Key];
            foreach(var body in displayMessages)
            {
                var text=CreateText(messageContent,body,22);var rect=text.rectTransform;
                rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
                rect.sizeDelta=new Vector2(messageContent.rect.width-24,60);
                float height=Mathf.Max(36,text.preferredHeight+10);rect.sizeDelta=new Vector2(rect.sizeDelta.x,height);rect.anchoredPosition=new Vector2(12,-y);y+=height+8;
            }
        }
        else
        {
            var text=CreateText(messageContent,channel=="direct"&&recipient==null?"Mở tab Bạn bè, chọn icon chat để nhắn riêng.":"Chưa có tin nhắn. Bắt đầu cuộc trò chuyện nhé.",22);
            text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(0,1);text.rectTransform.pivot=new Vector2(0,1);
            text.rectTransform.sizeDelta=new Vector2(messageContent.rect.width-24,70);text.rectTransform.anchoredPosition=new Vector2(12,-12);y=90;
        }
        messageContent.sizeDelta=new Vector2(messageContent.sizeDelta.x,Mathf.Max(messageScroll.viewport.rect.height,y));
        Canvas.ForceUpdateCanvases();messageScroll.verticalNormalizedPosition=0;
    }
    void RenderFriends(RectTransform content,string filter)
    {
        Clear(content);int row=0;
        foreach(var friend in friends)
        {
            if(!string.IsNullOrWhiteSpace(filter)&&friend.displayName.IndexOf(filter,StringComparison.OrdinalIgnoreCase)<0)continue;
            var go=Instantiate(friendRowPrefab,content,false);go.name="Friend "+friend.id;go.SetActive(true);
            var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);
            rect.sizeDelta=new Vector2(content.rect.width-12,88);rect.anchoredPosition=new Vector2(0,-row*96-6);
            var avatar=go.transform.Find("Avatar").GetComponent<RawImage>();avatar.texture=friend.avatar;avatar.uvRect=friend.uv;
            go.transform.Find("Name").GetComponent<Text>().text=friend.displayName;
            var state=go.transform.Find("Status").GetComponent<Text>();state.text=friend.online?"● Trực tuyến":"● Ngoại tuyến";
            state.color=friend.online?new Color32(151,203,92,255):new Color32(181,170,145,255);
            string id=friend.id;var button=go.transform.Find("Chat").GetComponent<Button>();button.name="Chat";button.onClick.AddListener(()=>OpenDirect(id));row++;
        }
        if(row==0)
        {
            var text=CreateText(content,"Không tìm thấy bạn bè phù hợp.",22);text.rectTransform.sizeDelta=new Vector2(content.rect.width-24,60);text.rectTransform.anchoredPosition=new Vector2(0,-36);
        }
        content.sizeDelta=new Vector2(content.sizeDelta.x,Mathf.Max(96,row*96+12));
    }
    Text CreateText(Transform parent,string value,int size)
    {
        var text=TdGuiScreen.Label(parent,"Message",value,Vector2.zero,Vector2.zero,size);if(font!=null)text.font=font;
        text.alignment=TextAnchor.UpperLeft;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;text.supportRichText=false;
        text.color=new Color32(247,226,181,255);return text;
    }
    static void Clear(Transform parent)
    {foreach(Transform child in parent){child.gameObject.SetActive(false);Destroy(child.gameObject);}}
}
