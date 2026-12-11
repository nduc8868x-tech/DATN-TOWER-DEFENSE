using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GuiNavigation : MonoBehaviour
{
    private static GuiNavigation instance;
    public static string PendingLevel="Level01";
    public static string ReturnScene="MainMenu";
    public static string MenuHome="MainMenu";
    public static string CampaignReturnScene="ModeSelect";
    public static bool Loading=>instance!=null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){instance=null;PendingLevel="Level01";ReturnScene="MainMenu";MenuHome="MainMenu";CampaignReturnScene="ModeSelect";}
    public static bool Go(string scene,TdGuiTheme theme=null, bool useCampaignGate=false, bool showLoadingOverlay=true)
    {
        if(Loading||string.IsNullOrWhiteSpace(scene)||!Application.CanStreamedLevelBeLoaded(scene))return false;
        if(scene=="MainMenu"||scene==CommandCampUi.SceneName)MenuHome=scene;
        var go=new GameObject("Scene Loading");DontDestroyOnLoad(go);instance=go.AddComponent<GuiNavigation>();instance.StartCoroutine(instance.Load(scene,useCampaignGate,showLoadingOverlay));return true;
    }
    private IEnumerator Load(string scene, bool useCampaignGate, bool showLoadingOverlay)
    {
        var library = UiPrefabLibrary.Load();
        var gatePrefab = useCampaignGate && library != null ? library.campaignGate : null;
        CampaignGateView gate = null;
        Image fill = null;
        if (gatePrefab != null)
        {
            gate = Instantiate(gatePrefab, transform, false);
            yield return gate.Close();
        }
        else if (showLoadingOverlay)
        {
            if (library == null || library.loadingOverlay == null)
            {
                Debug.LogError("Assign Loading Overlay in UiPrefabLibrary.");
                instance = null;
                Destroy(gameObject);
                yield break;
            }
            var overlay = Instantiate(library.loadingOverlay, transform, false);
            overlay.gameObject.SetActive(true);
            fill = overlay.progress;
            fill.fillAmount = 0f;
            yield return null;
        }

        float earliestReveal = Time.unscaledTime + (gate != null ? .23f : 0f);
        var operation = SceneManager.LoadSceneAsync(scene);
        operation.allowSceneActivation = false;
        while (operation.progress < .9f)
        {
            if (fill != null) fill.fillAmount = Mathf.Clamp01(operation.progress / .9f);
            yield return null;
        }
        if (fill != null) fill.fillAmount = 1f;
        yield return null;
        operation.allowSceneActivation = true;
        while (!operation.isDone) yield return null;

        if (gate != null)
        {
            yield return null;
            while (Time.unscaledTime < earliestReveal) yield return null;
            yield return gate.Open();
        }

        instance = null;
        Destroy(gameObject);
    }
    private void OnDestroy(){if(instance==this)instance=null;}
}
