using UnityEngine;

[CreateAssetMenu(menuName="Tower Defense/UI Prefab Library")]
public sealed class UiPrefabLibrary : ScriptableObject
{
    public TdGuiScreen settingsOverlay,helpOverlay;
    public ResultOverlayView victoryOverlay,defeatOverlay;
    public GameplayLinksView gameplayLinks;
    public LoadingOverlayView loadingOverlay;
    public CampaignGateView campaignGate;
    public RestartConfirmationView restartConfirmation;
    public static UiPrefabLibrary Load()=>Resources.Load<UiPrefabLibrary>("UiPrefabLibrary");
}
