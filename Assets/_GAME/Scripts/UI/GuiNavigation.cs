using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GuiNavigation : MonoBehaviour
{
    private static GuiNavigation instance;
    public static string PendingLevel="Level01";
    public static string ReturnScene="MainMenu";
    public static bool Loading=>instance!=null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){instance=null;PendingLevel="Level01";ReturnScene="MainMenu";}
    public static bool Go(string scene,TdGuiTheme theme=null)
    {
        if(theme==null)theme=Resources.Load<TdGuiTheme>("TdGuiTheme");
        if(Loading||string.IsNullOrWhiteSpace(scene)||!Application.CanStreamedLevelBeLoaded(scene))return false;
        var go=new GameObject("Scene Loading");DontDestroyOnLoad(go);instance=go.AddComponent<GuiNavigation>();instance.StartCoroutine(instance.Load(scene,theme));return true;
    }
    private IEnumerator Load(string scene,TdGuiTheme theme)
    {
        var library=UiPrefabLibrary.Load();
        if(library==null||library.loadingOverlay==null){Debug.LogError("Assign Loading Overlay in UiPrefabLibrary.");instance=null;Destroy(gameObject);yield break;}
        var root=Instantiate(library.loadingOverlay,transform,false);root.gameObject.SetActive(true);var fill=root.progress;fill.fillAmount=0;
        yield return null;
        var operation=SceneManager.LoadSceneAsync(scene);operation.allowSceneActivation=false;
        while(operation.progress<.9f){fill.fillAmount=Mathf.Clamp01(operation.progress/.9f);yield return null;}
        fill.fillAmount=1;yield return null;operation.allowSceneActivation=true;
        while(!operation.isDone)yield return null;
        instance=null;Destroy(gameObject);
    }
    private void OnDestroy(){if(instance==this)instance=null;}
}
