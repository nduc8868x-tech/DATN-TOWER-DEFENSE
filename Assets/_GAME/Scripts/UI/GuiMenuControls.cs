using UnityEngine;
using UnityEngine.UI;

public sealed class GuiMenuControls : MonoBehaviour
{
    [SerializeField] private Text playerLabel;
    private void OnEnable(){PlayerProgress.Changed+=Refresh;}
    private void Start(){GuiAudio.Ensure();if(PlayerProgress.Data.quality>=0)QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerProgress.Data.quality,0,QualitySettings.names.Length-1));if(gameObject.scene.name=="MainMenu"&&GetComponent<MainMenuAuthUi>()==null)gameObject.AddComponent<MainMenuAuthUi>();Refresh();}
    private void Refresh()
    {
        if (playerLabel == null) return;

        playerLabel.text = gameObject.scene.name=="MainMenu"&&!MainMenuAuthUi.IsLoggedIn ? "Đăng nhập" : PlayerProgress.DisplayName;
    }
    private void OnDisable(){PlayerProgress.Changed-=Refresh;}
}
