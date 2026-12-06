using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class CombatPolishSetup
{
 const string Folder="Assets/_GAME/Prefabs/UI/Screens/";
 static void Set(UnityEngine.Object target,string field,UnityEngine.Object value){var s=new SerializedObject(target);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
 static void Backup(string path){string dest="Library/CombatPolishBackup/"+path;if(!File.Exists(dest)){Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(path,dest);}}
 public static string RefinePresentation()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play Mode first");int count=0;
  foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_GAME/Prefabs"})){
   string path=AssetDatabase.GUIDToAssetPath(guid);var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab.GetComponent<EnemyCombatPresentation>()==null)continue;
   Backup(path);var root=PrefabUtility.LoadPrefabContents(path);try{
    var body=root.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(x=>x.enabled&&x.sprite!=null&&!x.name.Contains("Health")&&!x.name.Contains("HP"));if(body==null)continue;
    var view=root.GetComponent<EnemyCombatPresentation>();Set(view,"body",body);var so=new SerializedObject(view);string n=root.name.ToLowerInvariant();
    int style=n.Contains("crystal")||n.Contains("golem")||n.Contains("bg2_boss")||n.Contains("bg6_boss")||n.Contains("bg7_boss")||n.Contains("bg8_boss")?1:n.Contains("guardian")||n.Contains("bg9_boss")?2:0;
    so.FindProperty("hitStyle").enumValueIndex=style;so.FindProperty("shadowWidth").floatValue=Mathf.Clamp(body.bounds.size.x*.7f,.3f,1.8f);so.FindProperty("shadowDepth").floatValue=Mathf.Clamp(body.bounds.size.x*.18f,.1f,.35f);so.FindProperty("shadowOffset").vector2Value=new Vector2(0,body.bounds.min.y-root.transform.position.y+.04f);so.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,path);count++;
   }finally{PrefabUtility.UnloadPrefabContents(root);}
  }AssetDatabase.SaveAssets();return "Visible body + feet shadows refined: "+count;
 }
 public static string Install()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play Mode first");
  var art=Resources.Load<TdGuiTheme>("TdGuiTheme");
  string popupPath=Folder+"RestartConfirmationOverlay.prefab";
  if(!File.Exists(popupPath)){
   var root=TdGuiScreen.Rect(null,"RestartConfirmationOverlay",Vector2.zero,Vector2.zero);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
   var shade=root.gameObject.AddComponent<Image>();shade.color=new Color(0,0,0,.7f);shade.raycastTarget=true;
   var board=TdGuiScreen.Picture(root,"Board",art.Get("settings/table"),new Vector2(740,420),Vector2.zero);
   TdGuiScreen.Label(board.transform,"Title","CHƠI LẠI?",new Vector2(600,70),new Vector2(0,120),42);
   TdGuiScreen.Label(board.transform,"Message","Tiến trình của trận hiện tại sẽ được đặt lại.\nBạn có muốn chơi lại không?",new Vector2(620,130),new Vector2(0,20),27);
   var confirm=TdGuiScreen.Button(board.transform,"ConfirmRestart",art.Get("difficulty/button_empty_2"),new Vector2(245,85),new Vector2(-145,-115),"Chơi lại");
   var cancel=TdGuiScreen.Button(board.transform,"CancelRestart",art.Get("difficulty/button_empty_2"),new Vector2(245,85),new Vector2(145,-115),"Tiếp tục");
   var view=root.gameObject.AddComponent<RestartConfirmationView>();Set(view,"confirmButton",confirm);Set(view,"cancelButton",cancel);
   root.gameObject.SetActive(false);PrefabUtility.SaveAsPrefabAsset(root.gameObject,popupPath);UnityEngine.Object.DestroyImmediate(root.gameObject);
  }
  var popup=AssetDatabase.LoadAssetAtPath<GameObject>(popupPath).GetComponent<RestartConfirmationView>();
  var library=Resources.Load<UiPrefabLibrary>("UiPrefabLibrary");Backup(AssetDatabase.GetAssetPath(library));library.restartConfirmation=popup;EditorUtility.SetDirty(library);
  int hudCount=0;
  for(int i=1;i<=9;i++){
   string path=Folder+"HUD_Level"+i.ToString("00")+".prefab";Backup(path);var root=PrefabUtility.LoadPrefabContents(path);
   try{var hud=root.GetComponentInChildren<LevelHUD>(true);var gui=hud.GetComponent<GameGuiCoordinator>();
    var view=root.GetComponentInChildren<RestartConfirmationView>(true);if(view==null)view=((GameObject)PrefabUtility.InstantiatePrefab(popup.gameObject,hud.transform)).GetComponent<RestartConfirmationView>();view.Hide();Set(gui,"restartConfirmation",view);
    var hs=new SerializedObject(hud);var rally=hs.FindProperty("rallyButton").objectReferenceValue as Button;
    if(rally==null){var menu=(RectTransform)hs.FindProperty("buildMenu").objectReferenceValue;rally=TdGuiScreen.Button(menu,"RallyButton",art.Get("difficulty/button_empty_2"),new Vector2(105,65),Vector2.zero,"TẬP KẾT");rally.GetComponentInChildren<Text>().fontSize=18;rally.gameObject.SetActive(false);Set(hud,"rallyButton",rally);}
    PrefabUtility.SaveAsPrefabAsset(root,path);hudCount++;
   }finally{PrefabUtility.UnloadPrefabContents(root);}
  }
  var arrows=new HashSet<string>();var rocks=new HashSet<string>();
  foreach(var guid in AssetDatabase.FindAssets("t:TowerData",new[]{"Assets/_GAME"})){
   var data=AssetDatabase.LoadAssetAtPath<TowerData>(AssetDatabase.GUIDToAssetPath(guid));for(int i=1;i<=data.LevelCount;i++){TowerLevelStats stats;string error;if(!data.TryGetLevel(i,out stats,out error)||stats.projectilePrefab==null)continue;var path=AssetDatabase.GetAssetPath(stats.projectilePrefab);if(data.towerId=="arrow")arrows.Add(path);if(stats.projectilePrefab.GetComponent<Projectile_Rock>()!=null)rocks.Add(path);}
  }
  int converted=0;
  foreach(var path in arrows){Backup(path);var root=PrefabUtility.LoadPrefabContents(path);try{var old=root.GetComponent<Projectile>();if(old!=null&&old.GetType()==typeof(Projectile)){var s=new SerializedObject(old);float lifetime=s.FindProperty("lifetime").floatValue,hit=s.FindProperty("hitRadius").floatValue;UnityEngine.Object.DestroyImmediate(old);var p=root.AddComponent<ArrowProjectile>();s=new SerializedObject(p);s.FindProperty("lifetime").floatValue=lifetime;s.FindProperty("hitRadius").floatValue=hit;s.ApplyModifiedPropertiesWithoutUndo();converted++;PrefabUtility.SaveAsPrefabAsset(root,path);}}finally{PrefabUtility.UnloadPrefabContents(root);}}
  foreach(var path in rocks){Backup(path);var root=PrefabUtility.LoadPrefabContents(path);try{var s=new SerializedObject(root.GetComponent<Projectile_Rock>());s.FindProperty("arcHeight").floatValue=2.25f;s.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}}
  var enemies=new HashSet<string>();foreach(var guid in AssetDatabase.FindAssets("t:EnemyData",new[]{"Assets/_GAME"})){var d=AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(guid));if(d.prefab!=null)enemies.Add(AssetDatabase.GetAssetPath(d.prefab));}
  int count=0;foreach(var path in enemies){Backup(path);var root=PrefabUtility.LoadPrefabContents(path);try{if(root.GetComponent<Enemy>()==null)continue;var sr=root.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(x=>x.enabled&&x.sprite!=null&&!x.name.Contains("Health")&&!x.name.Contains("HP"));if(sr==null)continue;var view=root.GetComponent<EnemyCombatPresentation>()??root.AddComponent<EnemyCombatPresentation>();Set(view,"body",sr);var s=new SerializedObject(view);string n=root.name.ToLowerInvariant();int style=n.Contains("crystal")||n.Contains("golem")||n.Contains("bone")||n.Contains("ice")||n.Contains("tree")?1:n.Contains("guardian")||n.Contains("lava")?2:0;s.FindProperty("hitStyle").enumValueIndex=style;s.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,path);count++;}finally{PrefabUtility.UnloadPrefabContents(root);}}
  AssetDatabase.SaveAssets();return "Installed: HUDs="+hudCount+", arrow prefabs="+arrows.Count+" (converted="+converted+"), rocks="+rocks.Count+", enemies="+count;
 }
}
