using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class MenuPrototypeWindow : EditorWindow
{
    static readonly string[] Scenes={"MainMenu","CommandCamp","CommanderProfile","Shop","ModeSelect","Difficulty","CampaignMap","CampaignStageDetails","RankedOverview","RankedLeaderboard","RankedLobby","Settings","News","Help","AboutUs","Levels"};
    static readonly string[] Titles={"Menu chính → Doanh trại","Doanh trại chỉ huy","Hồ sơ chỉ huy","Shop","Chọn chế độ","Chọn độ khó","Bản đồ chiến dịch","Chi tiết màn chơi","Tổng quan đấu hạng","Bảng xếp hạng","Sảnh đấu hạng","Cài đặt","Tin tức","Hướng dẫn","Giới thiệu","Chọn màn kiểu cũ"};
    Vector2 scroll;
    [MenuItem("DATN/Prototype/Menu scenes")]
    public static void Open(){GetWindow<MenuPrototypeWindow>("Menu Prototype").minSize=new Vector2(390,450);}
    void OnGUI()
    {
        EditorGUILayout.LabelField("PROTOTYPE CÁC MÀN MENU",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Chạy scene thật bằng asset hiện có. Stop để trở lại scene đang chỉnh. Hồ sơ và Shop dùng dữ liệu local hiện tại; thao tác mua/đổi tên vẫn được lưu như game.",MessageType.Info);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling))
        {
            if(GUILayout.Button("CHẠY TOÀN LUỒNG TỪ MENU CHÍNH",GUILayout.Height(38)))StartAt("MainMenu");
            scroll=EditorGUILayout.BeginScrollView(scroll);
            for(int i=0;i<Scenes.Length;i++)
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(Titles[i]);
                    if(GUILayout.Button("Chạy thử",GUILayout.Width(80)))StartAt(Scenes[i]);
                }
            }
            EditorGUILayout.EndScrollView();
        }
        if(EditorApplication.isPlaying&&GUILayout.Button("DỪNG PROTOTYPE",GUILayout.Height(30)))EditorApplication.isPlaying=false;
    }
    public static void StartAt(string scene)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
        var asset=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_GAME/Scenes/"+scene+".unity");
        if(asset==null)throw new Exception("Missing scene "+scene);
        SessionState.SetString("DATN.MenuPrototype.PreviousStart",EditorSceneManager.playModeStartScene!=null?AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene):"");
        SessionState.SetString("DATN.MenuPrototype.Start",scene);
        SessionState.SetBool("DATN.MenuPrototype.Active",true);
        EditorSceneManager.playModeStartScene=asset;EditorApplication.isPlaying=true;
    }
    [InitializeOnLoadMethod]
    static void Register(){EditorApplication.playModeStateChanged+=Restore;}
    static void Restore(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool("DATN.MenuPrototype.Active",false))return;
        var path=SessionState.GetString("DATN.MenuPrototype.PreviousStart","");
        EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(path)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        SessionState.SetBool("DATN.MenuPrototype.Active",false);
    }
}
