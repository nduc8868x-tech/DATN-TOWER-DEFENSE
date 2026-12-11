using System;
using System.IO;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class MenuPrototypeAcceptance
{
    const string Key="DATN.MenuAcceptance";
    const string Report="Docs/Validation/menu-prototype-tests.txt";
    struct Step
    {
        public string scene,selector,destination;
        public Step(string s,string b,string d){scene=s;selector=b;destination=d;}
    }
    static readonly Step[] Steps={
        new Step("MainMenu","link:Settings","Settings"),new Step("Settings","Close","MainMenu"),
        new Step("MainMenu","link:Help","Help"),new Step("Help","Close","MainMenu"),
        new Step("MainMenu","link:AboutUs","AboutUs"),new Step("AboutUs","link:MainMenu","MainMenu"),
        new Step("MainMenu","link:News","News"),new Step("News","link:Difficulty","Difficulty"),new Step("Difficulty","Close","News"),new Step("News","link:MainMenu","MainMenu"),
        new Step("MainMenu","link:CommanderProfile","CommanderProfile"),new Step("CommanderProfile","Quay lại","MainMenu"),
        new Step("MainMenu","link:Shop","Shop"),new Step("Shop","Close","MainMenu"),
        new Step("MainMenu","link:ModeSelect","CommandCamp"),
        new Step("CommandCamp","Profile Button","CommanderProfile"),
        new Step("CommanderProfile","Lịch sử đấu","CommanderProfile"),
        new Step("CommanderProfile","Phó bản","CommanderProfile"),
        new Step("CommanderProfile","Tổng quan","CommanderProfile"),
        new Step("CommanderProfile","Quay lại","CommandCamp"),
        new Step("CommandCamp","Shop","Shop"),
        new Step("Shop","Tab 1","Shop"),new Step("Shop","Tab 2","Shop"),new Step("Shop","Tab 0","Shop"),
        new Step("Shop","Back","CommandCamp"),
        new Step("CommandCamp","Inventory","Shop"),new Step("Shop","Back","CommandCamp"),
        new Step("CommandCamp","News","News"),new Step("News","link:MainMenu","CommandCamp"),
        new Step("CommandCamp","Settings","Settings"),new Step("Settings","Close","CommandCamp"),
        new Step("CommandCamp","Attack","ModeSelect"),new Step("ModeSelect","Back","CommandCamp"),
        new Step("CommandCamp","Attack","ModeSelect"),
        new Step("ModeSelect","text:CHƠI PHÓ BẢN","Difficulty"),
        new Step("Difficulty","Hard","Difficulty"),new Step("Difficulty","Easy","Difficulty"),new Step("Difficulty","Normal","Difficulty"),
        new Step("Difficulty","Close","ModeSelect"),
        new Step("ModeSelect","text:CHƠI PHÓ BẢN","Difficulty"),new Step("Difficulty","Confirm","CampaignMap"),
        new Step("CampaignMap","stage:0","CampaignStageDetails"),
        new Step("CampaignStageDetails","method:ReturnToMap","CampaignMap"),
        new Step("CampaignMap","mapback","ModeSelect"),
        new Step("ModeSelect","text:VÀO SẢNH ĐẤU HẠNG","RankedOverview"),
        new Step("RankedOverview","Enter Ranked Room","RankedLobby"),new Step("RankedLobby","Back","RankedOverview"),
        new Step("RankedOverview","go:RankedLeaderboard","RankedLeaderboard"),new Step("RankedLeaderboard","Back","RankedOverview"),
        new Step("RankedOverview","Back","ModeSelect"),new Step("ModeSelect","Back","CommandCamp"),
        new Step("CommandCamp","go:Help","Help"),new Step("Help","Close","CommandCamp"),
        new Step("CommandCamp","go:AboutUs","AboutUs"),new Step("AboutUs","link:MainMenu","CommandCamp"),
        new Step("CommandCamp","go:Levels","Levels"),new Step("Levels","levelback","CommandCamp")
    };
    static double next,deadline;
    static IEnumerator audit;
    static bool deep;
    static MenuPrototypeAcceptance(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;Application.logMessageReceived+=Log;}
    static void Log(string message,string trace,LogType type)
    {if(SessionState.GetBool(Key,false)&&(type==LogType.Error||type==LogType.Exception))SessionState.SetString(Key+".error",message+"\n"+trace);}
    static void State(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool(Key+".restore",false))return;
        RestorePrefs(PlayerProgress.SaveKey);RestorePrefs(ShopProgress.SaveKey);RestorePrefs("RankedLocal.LastName");
        QualitySettings.SetQualityLevel(SessionState.GetInt(Key+".quality",QualitySettings.GetQualityLevel()));
        Application.runInBackground=SessionState.GetBool(Key+".background",Application.runInBackground);
        SessionState.SetBool(Key+".restore",false);File.AppendAllText(Report,"Restored local player/shop/name saves after test.\n");
    }
    static void Backup(string key)
    {SessionState.SetBool(Key+key+".exists",PlayerPrefs.HasKey(key));SessionState.SetString(Key+key,PlayerPrefs.GetString(key,""));}
    static void RestorePrefs(string key)
    {if(SessionState.GetBool(Key+key+".exists",false))PlayerPrefs.SetString(key,SessionState.GetString(Key+key,""));else PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        const string request="Library/MenuPrototypeAcceptance.request";
        if(File.Exists("Library/MenuButtonAudit.request")&&!EditorApplication.isPlayingOrWillChangePlaymode)
        {File.Delete("Library/MenuButtonAudit.request");SessionState.SetBool(Key+".deep",true);File.WriteAllText(request,"");}
        if(File.Exists(request)&&!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            File.Delete(request);Directory.CreateDirectory("Docs/Validation");File.WriteAllText(Report,"Unity menu prototype navigation acceptance\n");
            deep=SessionState.GetBool(Key+".deep",false);if(deep)MenuButtonAudit.Reset();
            foreach(var scene in UnityEditor.EditorBuildSettings.scenes)SessionState.SetBool(Key+".audited."+Path.GetFileNameWithoutExtension(scene.path),false);
            SessionState.SetInt(Key+".quality",QualitySettings.GetQualityLevel());SessionState.SetBool(Key+".background",Application.runInBackground);
            Backup(PlayerProgress.SaveKey);Backup(ShopProgress.SaveKey);Backup("RankedLocal.LastName");
            SessionState.SetBool(Key,true);SessionState.SetBool(Key+".restore",true);SessionState.SetInt(Key+".index",0);SessionState.SetString(Key+".error","");SessionState.SetString(Key+".expected","");
            MenuPrototypeWindow.StartAt("MainMenu");next=EditorApplication.timeSinceStartup+4;return;
        }
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||GuiNavigation.Loading)return;
        double now=EditorApplication.timeSinceStartup;if(now<next)return;
        try
        {
            deep=SessionState.GetBool(Key+".deep",false);
            if(audit!=null){if(audit.MoveNext())return;audit=null;next=now+.2;return;}
            var error=SessionState.GetString(Key+".error","");if(error!="")throw new Exception(error);
            var scene=SceneManager.GetActiveScene().name;
            if(scene=="MainMenu"&&Time.timeSinceLevelLoad<4)return;
            var expected=SessionState.GetString(Key+".expected","");
            if(expected!=""&&scene!=expected)
            {if(now>deadline)throw new Exception("Expected "+expected+", got "+scene);return;}
            int index=SessionState.GetInt(Key+".index",0);
            if(index==0&&Time.timeSinceLevelLoad<4)return;
            if(index==Steps.Length)
            {
                File.AppendAllText(Report,"PASS: "+Steps.Length+" actions and expected scenes verified. No gameplay launched, no matchmaking requested.\n");
                File.WriteAllText("Library/MenuPrototypeAcceptance-result.txt","PASS: "+Steps.Length+" actions");
                SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;return;
            }
            var step=Steps[index];if(scene!=step.scene)throw new Exception("Step "+index+": expected source "+step.scene+", got "+scene);
            if(deep&&!SessionState.GetBool(Key+".audited."+scene,false))
            {SessionState.SetBool(Key+".audited."+scene,true);audit=MenuButtonAudit.Probe(scene);return;}
            Act(step.selector);
            File.AppendAllText(Report,(index+1)+". "+scene+" / "+step.selector+" -> "+step.destination+"\n");
            SessionState.SetInt(Key+".index",index+1);SessionState.SetString(Key+".expected",step.destination);next=now+(step.destination=="ModeSelect"?2:1);deadline=now+20;
        }
        catch(Exception e)
        {
            audit=null;if(deep)MenuButtonAudit.Note("FAIL "+e);
            File.AppendAllText(Report,"FAIL: "+e+"\n");File.WriteAllText("Library/MenuPrototypeAcceptance-result.txt","FAIL: "+e);
            SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;
        }
    }
    static void Act(string selector)
    {
        if(selector.StartsWith("go:")){GuiNavigation.ReturnScene=CommandCampUi.SceneName;if(!GuiNavigation.Go(selector.Substring(3)))throw new Exception("Direct scene launcher failed");return;}
        if(selector=="method:ReturnToMap"){UnityEngine.Object.FindFirstObjectByType<CampaignStageDetails>().ReturnToMap();return;}
        var buttons=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(b=>b.gameObject.scene==SceneManager.GetActiveScene()).ToArray();
        Button button=null;
        if(selector.StartsWith("link:"))
            button=buttons.FirstOrDefault(b=>{var link=b.GetComponent<MenuSceneLink>();return link!=null&&new SerializedObject(link).FindProperty("targetScene").stringValue==selector.Substring(5);});
        else if(selector.StartsWith("text:"))button=buttons.FirstOrDefault(b=>b.GetComponentsInChildren<Text>().Any(t=>t.text==selector.Substring(5)));
        else if(selector=="mapback"||selector.StartsWith("stage:"))
        {
            var so=new SerializedObject(UnityEngine.Object.FindFirstObjectByType<CampaignMapProgress>());
            var prop=selector=="mapback"?so.FindProperty("mainMenuButton"):so.FindProperty("ratings").GetArrayElementAtIndex(0).FindPropertyRelative("button");
            button=(Button)prop.objectReferenceValue;
        }
        else if(selector=="levelback")button=(Button)new SerializedObject(UnityEngine.Object.FindFirstObjectByType<LevelsMenu>()).FindProperty("close").objectReferenceValue;
        else button=buttons.FirstOrDefault(b=>b.name==selector);
        if(button==null&&deep&&selector.StartsWith("link:"))
        {
            string destination=selector.Substring(5);
            var inactive=UnityEngine.Object.FindObjectsByType<MenuSceneLink>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(l=>l.gameObject.scene==SceneManager.GetActiveScene()&&new SerializedObject(l).FindProperty("targetScene").stringValue==destination);
            if(inactive!=null&&!inactive.gameObject.activeInHierarchy)
            {
                MenuButtonAudit.Note("SKIP intentionally inactive menu link "+inactive.name+"; open its existing scene separately for audit.");
                GuiNavigation.ReturnScene=SceneManager.GetActiveScene().name;
                if(destination=="Difficulty")GuiNavigation.PendingLevel=CampaignMapProgress.SceneName;
                if(!GuiNavigation.Go(destination))throw new Exception("Could not launch inactive link destination");return;
            }
        }
        if(button==null||!button.IsInteractable())throw new Exception("Missing or blocked button: "+selector);
        if(deep)MenuButtonAudit.Press(button);else button.onClick.Invoke();
    }
}
