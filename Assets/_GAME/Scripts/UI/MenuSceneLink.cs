using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent, RequireComponent(typeof(Button))]
public sealed class MenuSceneLink : MonoBehaviour
{
    [SerializeField] private string targetScene = "Levels";
    [SerializeField] private string difficultyDestination;
    [SerializeField] private bool skipLoadingOverlay;
    private Button button;
    private bool loading;
    private void Awake() => button = GetComponent<Button>();
    private void OnEnable() { if (button == null) button = GetComponent<Button>(); button.onClick.AddListener(Open); }
    private void OnDisable() { if (button != null) button.onClick.RemoveListener(Open); }
    private void Open()
    {
        if (loading) return;
        string origin=gameObject.scene.name;
        if (origin == "MainMenu" && targetScene == "ModeSelect" && !MainMenuAuthUi.IsLoggedIn)
        {
            var auth = GetComponentInParent<MainMenuAuthUi>();
            if (auth != null) auth.ShowLogin();
            else Debug.LogError("MainMenu Play: authentication UI is missing.", this);
            return;
        }
        string destination=targetScene;
        // The main menu Play button enters the camp; Attack opens the mode picker.
        if(origin=="MainMenu"&&targetScene=="ModeSelect")destination=CommandCampUi.SceneName;
        if(origin=="MainMenu")GuiNavigation.MenuHome="MainMenu";
        if(targetScene=="MainMenu"&&(origin=="News"||origin=="AboutUs"))
            destination=GuiNavigation.ReturnScene!=origin?GuiNavigation.ReturnScene:GuiNavigation.MenuHome;
        loading = GuiNavigation.Go(destination, showLoadingOverlay: !skipLoadingOverlay);
        if (!loading) return;

        if (targetScene == "Difficulty" && !string.IsNullOrWhiteSpace(difficultyDestination))
        {
            GuiNavigation.PendingLevel = difficultyDestination;
            GuiNavigation.ReturnScene = gameObject.scene.name;
            if(difficultyDestination==CampaignMapProgress.SceneName)GuiNavigation.CampaignReturnScene=origin;
        }
        else if (targetScene == "Settings" || targetScene == "Help" || targetScene == "News" || targetScene == "AboutUs" || targetScene == "Shop" || targetScene == "CommanderProfile")
        {
            GuiNavigation.ReturnScene = gameObject.scene.name;
        }
        button.interactable = false;
    }
}
