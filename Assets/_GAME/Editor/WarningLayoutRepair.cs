using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class WarningLayoutRepair
{
 static void Backup(string p){string dest="Library/WarningLayoutRepairBackup/"+p;if(!File.Exists(dest)){Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(p,dest);}}
 public static string Run()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play Mode first");
  var stage=PrefabStageUtility.GetCurrentPrefabStage();if(stage!=null&&stage.scene.isDirty)throw new Exception("Unsaved prefab stage");if(stage!=null)StageUtility.GoToMainStage();
  var log=new List<string>();int changes=0,count=0;
  for(int i=1;i<=9;i++){
   string path="Assets/_GAME/Prefabs/UI/Screens/HUD_Level"+i.ToString("00")+".prefab";var root=PrefabUtility.LoadPrefabContents(path);bool changed=false;
   try{foreach(var w in root.GetComponentsInChildren<WaveEntryWarning>(true)){
    if(Quaternion.Angle(w.transform.localRotation,Quaternion.identity)<.001f)continue;
    Backup(path);var children=w.transform.Cast<Transform>().ToArray();var positions=children.Select(t=>t.position).ToArray();var rotations=children.Select(t=>t.rotation).ToArray();
    log.Add("PREFAB "+i+" "+w.name+": flatten parent rotation "+w.transform.localEulerAngles.z+"; preserve authored child world positions/directions");
    w.transform.localRotation=Quaternion.identity;for(int n=0;n<children.Length;n++){children[n].position=positions[n];children[n].rotation=rotations[n];}changed=true;changes++;
   }if(changed)PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
  }
  AssetDatabase.SaveAssets();
  var original=SceneManager.GetActiveScene();
  for(int i=1;i<=9;i++){
   string path="Assets/_GAME/Scenes/Level"+i.ToString("00")+".unity";var sc=SceneManager.GetSceneByPath(path);bool opened=!sc.IsValid()||!sc.isLoaded;if(opened)sc=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
   try{if(sc.isDirty)throw new Exception("Unsaved scene: "+path);bool changed=false;
    foreach(var w in sc.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<WaveEntryWarning>(true))){count++;var rt=(RectTransform)w.transform;Vector2 rootPos=rt.anchoredPosition;
     if(Quaternion.Angle(rt.localRotation,Quaternion.identity)>.001f){Backup(path);log.Add("SCENE "+i+" "+w.name+": parent rotation "+rt.localEulerAngles.z+" ->0");rt.localRotation=Quaternion.identity;PrefabUtility.RecordPrefabInstancePropertyModifications(rt);changed=true;}
     foreach(var child in w.GetComponentsInChildren<RectTransform>(true)){if(child==rt)continue;var source=PrefabUtility.GetCorrespondingObjectFromSource(child);if(source==null)continue;
      bool fixRotation=Quaternion.Angle(child.localRotation,source.localRotation)>.001f;bool fixPosition=child.name=="Arrow"&&Vector2.Distance(child.anchoredPosition,source.anchoredPosition)>.001f;
      if(!fixRotation&&!fixPosition)continue;Backup(path);log.Add("SCENE "+i+" "+w.name+"/"+child.name+": align child position/rotation to authored HUD prefab");child.localRotation=source.localRotation;if(fixPosition)child.anchoredPosition=source.anchoredPosition;PrefabUtility.RecordPrefabInstancePropertyModifications(child);changed=true;
     }
     if(Vector2.Distance(rt.anchoredPosition,rootPos)>.0001f)throw new Exception("Root placement changed");
     log.Add("PASS Level"+i+"/"+w.name+": rootZ="+rt.localEulerAngles.z+" rootPlacementPreserved="+rootPos);
    }
    if(changed){EditorSceneManager.MarkSceneDirty(sc);EditorSceneManager.SaveScene(sc);changes++;}
   }finally{if(opened)EditorSceneManager.CloseScene(sc,true);SceneManager.SetActiveScene(original);}
   File.WriteAllLines("Library/WarningLayoutRepair-progress.txt",log);
  }
  log.Add("COMPLETE: 9 scenes checked; warnings="+count+"; changed prefabs/scenes="+changes+"; root placements retained; no gameplay/data/script changes.");
  File.WriteAllLines("Library/WarningLayoutRepair-result.txt",log);return log.Last();
 }
}
