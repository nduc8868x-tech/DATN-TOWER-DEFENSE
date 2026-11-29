using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level02BuildPointSetup
{
    [MenuItem("DATN/Integration/Align Level02 BuildPoints With Level01")]
    public static void Align()
    {
        var target=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || target.name!="Level02")throw new InvalidOperationException("Open Level02 outside Play Mode.");
        var source=SceneManager.GetSceneByPath("Assets/_GAME/Scenes/Level01.unity");
        bool opened=!source.isLoaded;
        var lights=opened ? target.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>(true)).Where(l=>l.enabled && l.lightType==UnityEngine.Rendering.Universal.Light2D.LightType.Global).ToArray() : new UnityEngine.Rendering.Universal.Light2D[0];
        foreach(var light in lights)light.enabled=false;
        try
        {
            if(opened)source=EditorSceneManager.OpenScene("Assets/_GAME/Scenes/Level01.unity",OpenSceneMode.Additive);
            var template=source.GetRootGameObjects().First(r=>r.name=="BuildPoint_01").GetComponent<BuildPoint>();
            var sourceCircle=template.GetComponent<CircleCollider2D>();
            var sourceRenderer=template.GetComponent<SpriteRenderer>();
            var points=target.GetRootGameObjects().Select(r=>r.GetComponent<BuildPoint>()).Where(p=>p!=null).ToArray();
            if(points.Length!=4)throw new InvalidOperationException("Expected exactly four BG2 BuildPoints.");
            foreach(var point in points)
            {
                Undo.RegisterFullObjectHierarchyUndo(point.gameObject,"Align BG2 BuildPoint");
                if(PrefabUtility.IsPartOfPrefabInstance(point.gameObject))
                    PrefabUtility.UnpackPrefabInstance(point.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                int number;if(!int.TryParse(point.PointId.Replace("P",""),out number)||number<1||number>4)throw new InvalidOperationException("Unknown BG2 point ID "+point.PointId);
                point.name="BuildPoint_"+number.ToString("00");
                point.gameObject.layer=template.gameObject.layer;
                var so=new SerializedObject(point);
                var anchor=so.FindProperty("buildAnchor").objectReferenceValue as Transform;
                if(anchor==null || !anchor.IsChildOf(point.transform))throw new InvalidOperationException("Missing authored BuildAnchor.");
                anchor.name="BuildAnchor";
                var unused=point.transform.Find("Anchor");
                var menu=so.FindProperty("menuAnchor").objectReferenceValue;
                if(unused!=null && unused!=anchor && unused!=menu && unused!=point.rallyAnchor && unused.childCount==0 && unused.GetComponents<Component>().Length==1)
                    Undo.DestroyObjectImmediate(unused.gameObject);
                foreach(var collider in point.GetComponents<Collider2D>())if(!(collider is CircleCollider2D))Undo.DestroyObjectImmediate(collider);
                var circle=point.GetComponent<CircleCollider2D>();
                if(circle==null)circle=Undo.AddComponent<CircleCollider2D>(point.gameObject);
                circle.radius=sourceCircle.radius;circle.offset=sourceCircle.offset;circle.isTrigger=sourceCircle.isTrigger;
                circle.sharedMaterial=sourceCircle.sharedMaterial;circle.enabled=sourceCircle.enabled;
                var components=point.GetComponents<Component>();
                if(Array.IndexOf(components,circle)>Array.IndexOf(components,point))UnityEditorInternal.ComponentUtility.MoveComponentUp(circle);
                var renderer=point.GetComponent<SpriteRenderer>();
                renderer.sprite=sourceRenderer.sprite;renderer.sortingLayerID=sourceRenderer.sortingLayerID;renderer.sortingOrder=sourceRenderer.sortingOrder;
                renderer.sharedMaterial=sourceRenderer.sharedMaterial;renderer.drawMode=sourceRenderer.drawMode;
                var original=new SerializedObject(template);
                foreach(var field in new[]{"normalColor","selectedColor","occupiedColor"})so.FindProperty(field).colorValue=original.FindProperty(field).colorValue;
                so.FindProperty("visualRenderer").objectReferenceValue=renderer;so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(point);EditorUtility.SetDirty(circle);EditorUtility.SetDirty(renderer);
            }
            EditorSceneManager.MarkSceneDirty(target);
        }
        finally
        {
            if(opened && source.IsValid() && source.isLoaded)EditorSceneManager.CloseScene(source,true);
            foreach(var light in lights)if(light!=null)light.enabled=true;
            SceneManager.SetActiveScene(target);
        }
        EditorSceneManager.SaveScene(target);
    }
}
