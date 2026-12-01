using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class BuildConfirmationSmoke
{
    static int phase;static double since;static BuildPoint point;static int stagedGold;
    static readonly string[] Ids={"arrow","rock","magic","barracks"};
    static readonly string[] Fields={"buy","buyRock","buyTower03","buyTower04"};
    static BuildConfirmationSmoke(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Log(string s){SessionState.SetString("BuildConfirm.Report",SessionState.GetString("BuildConfirm.Report","")+"\n"+s);}
    static UnityEngine.Object Ref(UnityEngine.Object o,string f)=>new SerializedObject(o).FindProperty(f).objectReferenceValue;
    static Button Buy(LevelHUD h,int i)=>(Button)Ref(h,Fields[i]);
    static void Click(Button b){if(b==null)throw new Exception("Missing button");ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);}
    static BuildMenuSelectionView View(LevelHUD h)=>(BuildMenuSelectionView)Ref(h,"buildSelection");
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Begin()
    {
        StageUtility.GoToMainStage();var scene=SceneManager.GetActiveScene();if(scene.isDirty&&!EditorSceneManager.SaveScene(scene))throw new Exception("Cannot preserve original scene");
        SessionState.SetString("BuildConfirm.Return",scene.path);SessionState.SetString("BuildConfirm.Profile",PlayerPrefs.GetString(PlayerProgress.SaveKey,""));SessionState.SetBool("BuildConfirm.HadProfile",PlayerPrefs.HasKey(PlayerProgress.SaveKey));SessionState.SetBool("BuildConfirm.Background",Application.runInBackground);SessionState.SetString("BuildConfirm.Report","");SessionState.SetInt("BuildConfirm.Scene",1);SessionState.SetBool("BuildConfirm.Running",true);SessionState.SetBool("BuildConfirm.Failed",false);Open();
    }
    static void Open(){EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level0"+SessionState.GetInt("BuildConfirm.Scene",1)+".unity");EditorApplication.isPlaying=true;}
    static void RestoreProfile()
    {if(SessionState.GetBool("BuildConfirm.HadProfile",false))PlayerPrefs.SetString(PlayerProgress.SaveKey,SessionState.GetString("BuildConfirm.Profile",""));else PlayerPrefs.DeleteKey(PlayerProgress.SaveKey);PlayerPrefs.Save();PlayerProgress.Reload();Application.runInBackground=SessionState.GetBool("BuildConfirm.Background",false);}
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("BuildConfirm.Running",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){phase=1;since=EditorApplication.timeSinceStartup;Application.runInBackground=true;}
        if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=AfterStop;
    }
    static void AfterStop()
    {
        int n=SessionState.GetInt("BuildConfirm.Scene",1);if(n<4&&!SessionState.GetBool("BuildConfirm.Failed",false)){SessionState.SetInt("BuildConfirm.Scene",n+1);Open();return;}
        RestoreProfile();SessionState.SetBool("BuildConfirm.Running",false);var path=SessionState.GetString("BuildConfirm.Return","");if(path.Length>0)EditorSceneManager.OpenScene(path);File.WriteAllText("Library/BuildConfirmationSmoke-result.txt",SessionState.GetString("BuildConfirm.Report",""));
    }
    static void Next(int n){phase=n;since=EditorApplication.timeSinceStartup;}
    static void BoundsCheck(LevelHUD h)
    {
        var card=View(h).infoCard;var canvas=(RectTransform)card.GetComponentInParent<Canvas>().rootCanvas.transform;var corners=new Vector3[4];card.GetWorldCorners(corners);
        foreach(var p in corners){var q=canvas.InverseTransformPoint(p);Require(q.x>=canvas.rect.xMin-1&&q.x<=canvas.rect.xMax+1&&q.y>=canvas.rect.yMin-1&&q.y<=canvas.rect.yMax+1,"Tooltip outside canvas");}
    }
    static void Tick()
    {
        try
        {
            if(File.Exists("Library/BuildConfirmationSmoke.request")&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&File.Exists("Library/BuildConfirmationSetup-result.txt")&&File.ReadAllText("Library/BuildConfirmationSetup-result.txt").StartsWith("PASS"))
            {try{File.Delete("Library/BuildConfirmationSmoke.request");}catch(IOException){return;}Begin();return;}
            if(phase==0||!EditorApplication.isPlaying||EditorApplication.isPaused||EditorApplication.timeSinceStartup-since<(phase==3?2:.35))return;
            var h=UnityEngine.Object.FindFirstObjectByType<LevelHUD>();var econ=h.flow.Economy;int n=SessionState.GetInt("BuildConfirm.Scene",1);var points=UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None).OrderBy(x=>x.transform.position.x).ThenBy(x=>x.transform.position.y).ToArray();point=points.FirstOrDefault(x=>x.PointId=="P1")??points.First();
            h.builds.TryGetBuildCost("arrow",out int cost);
            if(phase==1)
            {
                h.Restart();econ.TrySpend(econ.CurrentGold);h.input.SelectPoint(point);
                for(int i=0;i<4;i++){var b=Buy(h,i);Require(!b.interactable&&b.GetComponent<BuildPurchaseButtonView>().visualGroup.alpha<.5f,"Unaffordable child icon not faded");if(h.builds.TryGetBuildCost(Ids[i],out int p))Require(b.GetComponent<BuildPurchaseButtonView>().priceText.text==p.ToString(),"Wrong price label");}
                Click(h.buy);Require(!point.IsOccupied&&!h.HasPendingPurchase&&econ.CurrentGold==0,"Disabled purchase accepted");
                econ.AddGold(cost);Require(h.buy.interactable&&h.buy.GetComponent<BuildPurchaseButtonView>().visualGroup.alpha==1,"Icon did not recover with gold");Click(h.buy);
                Require(!point.IsOccupied&&econ.CurrentGold==cost&&h.PendingTowerId=="arrow","First click spent gold/built tower");Require(h.buy.GetComponent<BuildPurchaseButtonView>().confirmationTick.activeSelf&&View(h).infoCard.gameObject.activeSelf,"Tick/description missing");
                Log("Level0"+n+": 0gold all child icons faded/blocked, real prices shown, gold recovery PASS; first click tick/info without spend PASS");Next(2);
            }
            else if(phase==2)
            {
                BoundsCheck(h);Require(h.GetComponent<LevelFeedback>().RangeVisible,"Pending arrow range not visible");
                Click(h.pause);Require(!h.HasPendingPurchase,"Pause retained pending purchase");var pause=h.GetComponentInChildren<PauseOverlayView>(true);Click((Button)Ref(pause,"resumeButton"));
                h.input.SelectPoint(point);Click(h.buy);h.input.SelectPoint(points.First(x=>x!=point));Require(!h.HasPendingPurchase,"Point switch retained pending");
                Click(h.buy);h.input.ClearSelection();Require(!h.HasPendingPurchase,"Outside deselection retained pending");
                h.input.SelectPoint(point);Click(h.buy);h.Restart();Require(!h.HasPendingPurchase&&!point.IsOccupied,"Restart retained pending");
                econ.AddGold(1000);h.input.SelectPoint(point);stagedGold=econ.CurrentGold;Click(h.buy);
                for(int i=1;i<4;i++)if(h.builds.IsUnlocked(Ids[i])&&h.builds.TryGetBuildCost(Ids[i],out _)){Click(Buy(h,i));Require(h.PendingTowerId==Ids[i]&&!point.IsOccupied&&econ.CurrentGold==stagedGold,"Switch choice built/spent");break;}
                if(h.PendingTowerId!="arrow")Click(h.buy);Log("Level0"+n+": cancel on Pause/point change/deselect/Restart PASS; choice switching keeps gold unchanged");Next(3);
            }
            else if(phase==3)
            {
                BoundsCheck(h);Click(h.buy);Click(h.buy);Click(h.buy);
                Require(point.IsOccupied&&point.CurrentTowerId=="arrow"&&point.CurrentLevel==1&&econ.CurrentGold==stagedGold-cost,"Confirmation not exactly one purchase");Require(!h.HasPendingPurchase&&!View(h).infoCard.gameObject.activeSelf,"Pending UI survived confirmed purchase");
                h.input.SelectPoint(point);h.builds.TryGetUpgradeCost("arrow",2,out int upgrade);int before=econ.CurrentGold;Click(h.upgrade);Require(point.CurrentLevel==2&&econ.CurrentGold==before-upgrade,"Upgrade regression");
                h.input.SelectPoint(point);int invested=point.TotalInvested;before=econ.CurrentGold;Click(h.sell);Require(!point.IsOccupied&&econ.CurrentGold==before+BuildManager.CalculateSellRefund(invested),"Sell regression");
                Log("Level0"+n+": confirm/spam creates exactly1 tower/debits once; upgrade/sell regression PASS");Next(4);
            }
            else if(phase==4)
            {
                h.Restart();h.input.SelectPoint(point);Click(h.buy);econ.TrySpend(econ.CurrentGold);Require(!h.buy.interactable&&h.buy.GetComponent<BuildPurchaseButtonView>().visualGroup.alpha<.5f,"Pending unaffordable tick not disabled");Click(h.buy);Require(!point.IsOccupied,"Stale confirmation built without funds");econ.AddGold(cost);Click(h.buy);Require(point.IsOccupied&&econ.CurrentGold==0,"Re-funded confirmation incorrect");
                h.Restart();h.input.SelectPoint(point);Click(h.buy);h.enabled=false;Require(!h.HasPendingPurchase,"HUD disable retained pending");h.enabled=true;h.input.SelectPoint(point);beforeEnableGold=econ.CurrentGold;Click(h.buy);Require(!point.IsOccupied&&econ.CurrentGold==beforeEnableGold,"Duplicate listener on re-enable");Click(h.buy);Require(point.IsOccupied&&econ.CurrentGold==beforeEnableGold-cost,"Re-enable confirm failed");
                Log("Level0"+n+": gold loss between clicks blocked, re-fund works; HUD re-enable no duplicate callbacks PASS");Next(5);
            }
            else if(phase==5)
            {
                for(int i=0;i<4;i++)
                {
                    h.Restart();econ.AddGold(1000);h.input.SelectPoint(point);if(!h.builds.IsUnlocked(Ids[i])||!h.builds.TryGetBuildCost(Ids[i],out int price))continue;
                    int before=econ.CurrentGold;Click(Buy(h,i));Require(!point.IsOccupied&&h.PendingTowerId==Ids[i]&&econ.CurrentGold==before,"Type first click failed");Click(Buy(h,i));Require(point.IsOccupied&&point.CurrentTowerId==Ids[i]&&econ.CurrentGold==before-price,"Type confirmation failed "+Ids[i]);
                }
                foreach(var p in points){h.Restart();h.input.SelectPoint(p);Click(h.buy);BoundsCheck(h);}
                h.Restart();h.input.SelectPoint(point);Click(h.buy);h.flow.Session.ForceDefeat();Require(!h.HasPendingPurchase,"Defeat retained pending");Click(h.buy);Require(!point.IsOccupied&&Time.timeScale==0,"Defeat escaped through buy");
                h.Restart();h.input.SelectPoint(point);Click(h.buy);h.flow.Session.MarkVictory();Require(!h.HasPendingPurchase,"Victory retained pending");Click(h.buy);Require(!point.IsOccupied&&Time.timeScale==0,"Victory escaped through buy");
                Log("Level0"+n+": all unlocked tower types confirm viaUI; all build-point tooltips clamped; Victory/Defeat cancel pending PASS");h.Restart();phase=0;RestoreProfile();EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){Log("FAIL "+e);phase=0;SessionState.SetBool("BuildConfirm.Failed",true);if(EditorApplication.isPlaying){RestoreProfile();EditorApplication.isPlaying=false;}else if(SessionState.GetBool("BuildConfirm.Running",false))AfterStop();else File.WriteAllText("Library/BuildConfirmationSmoke-result.txt",e.ToString());Debug.LogException(e);}
    }
    static int beforeEnableGold;
}
