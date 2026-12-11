#if UNITY_EDITOR
using UnityEngine;

// Editor launcher context only. Normal game startup does not use this override.
public static class MenuPrototypeContext
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Configure()
    {
        if(!UnityEditor.SessionState.GetBool("DATN.MenuPrototype.Active",false))return;
        var scene=UnityEditor.SessionState.GetString("DATN.MenuPrototype.Start","MainMenu");
        GuiNavigation.MenuHome=scene=="MainMenu"?"MainMenu":CommandCampUi.SceneName;
        GuiNavigation.ReturnScene=GuiNavigation.MenuHome;
        GuiNavigation.CampaignReturnScene="ModeSelect";
        if(scene=="Difficulty")GuiNavigation.PendingLevel=CampaignMapProgress.SceneName;
    }
}
#endif
