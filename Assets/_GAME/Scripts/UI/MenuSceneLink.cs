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
        loading = GuiNavigation.Go(targetScene, showLoadingOverlay: !skipLoadingOverlay);
        if (!loading) return;

        if (targetScene == "Difficulty" && !string.IsNullOrWhiteSpace(difficultyDestination))
        {
            GuiNavigation.PendingLevel = difficultyDestination;
            GuiNavigation.ReturnScene = gameObject.scene.name;
        }
        else if (targetScene == "Settings" || targetScene == "Help")
        {
            GuiNavigation.ReturnScene = gameObject.scene.name;
        }
        button.interactable = false;
    }
}
