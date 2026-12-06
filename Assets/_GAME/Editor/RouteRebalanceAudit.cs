using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
public static class RouteRebalanceAudit { public static string Capture() {
if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new Exception("Editor must be stopped and scene saved before read-only audit.");
string original=SceneManager.GetActiveScene().path;
var levels=new List<object>();
try {
for(int level=5;level<=9;level++) {
var sc=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level"+level.ToString("00")+".unity");
var points=UnityEngine.Object.FindObjectsByType<BuildPoint>(FindObjectsSortMode.None).OrderBy(x=>x.PointId).Select(p=>new {id=p.PointId,pos=p.transform.position,anchor=p.AnchorPosition}).ToArray();
var routes=new List<object>();
foreach(var route in UnityEngine.Object.FindObjectsByType<SplineContainer>(FindObjectsSortMode.None).OrderBy(x=>x.name)){
var samples=new List<Vector3>();for(int i=0;i<=2000;i++)samples.Add(route.EvaluatePosition(i/2000f));
float length=0;for(int i=1;i<samples.Count;i++)length+=Vector3.Distance(samples[i-1],samples[i]);
routes.Add(new {name=route.name,length,start=new[]{samples[0].x,samples[0].y},end=new[]{samples[2000].x,samples[2000].y},samples=samples.Select(v=>new[]{v.x,v.y,v.z}).ToArray(),knots=route.Spline.Count,closed=route.Spline.Closed});
}
levels.Add(new {level,points=points.Select(p=>new {p.id,pos=new[]{p.pos.x,p.pos.y,p.pos.z},anchor=new[]{p.anchor.x,p.anchor.y,p.anchor.z}}),routes});
}
} finally {EditorSceneManager.OpenScene(original);}
File.WriteAllText("Library/RouteRebalanceGeometry.json",Newtonsoft.Json.JsonConvert.SerializeObject(levels,Newtonsoft.Json.Formatting.Indented));
return "Geometry sampled for Level05â€“09; original scene restored; no scene written.";

}}