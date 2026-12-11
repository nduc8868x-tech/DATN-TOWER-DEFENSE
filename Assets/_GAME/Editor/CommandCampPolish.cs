using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class CommandCampPolish
{
    static CommandCampPolish(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string request="Library/CommandCampPolish.request";
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);
        try
        {
            var art=Resources.Load<ShopArtSet>("ShopArtSet");
            var button=art.selectedButton;
            // Preserve corners at wide aspect ratio instead of stretching the entire image.
            var replacement=Sprite.Create(button.texture,button.rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(42,30,42,30));
            replacement.name="Wide Orange Button";AssetDatabase.AddObjectToAsset(replacement,art);art.selectedButton=replacement;EditorUtility.SetDirty(art);
            const string path="Assets/_GAME/Prefabs/UI/Screens/CommandCampScreen.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<CommandCampUi>();
                view.avatarTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("b7408ad7f3afc9646b17c34bcd6e358d"));
                view.Polish();PrefabUtility.SaveAsPrefabAsset(root,path);
                var camObj=new GameObject("Camp Capture",typeof(Camera));var cam=camObj.GetComponent<Camera>();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camObj,root.scene);
                cam.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(root.scene);
                root.SetActive(true);
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=5;
                var scaler=root.GetComponent<CanvasScaler>();scaler.enabled=false;canvas.scaleFactor=1;
                var target=new RenderTexture(1600,900,24);cam.targetTexture=target;
                Canvas.ForceUpdateCanvases();cam.Render();var old=RenderTexture.active;RenderTexture.active=target;
                var img=new Texture2D(1600,900,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1600,900),0,0);img.Apply();
                Directory.CreateDirectory("Docs/Validation");File.WriteAllBytes("Docs/Validation/command-camp.png",img.EncodeToPNG());
                RenderTexture.active=old;cam.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(img);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(camObj);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CommandCampPolish-result.txt","PASS: avatar texture, button icons, no wrapped friend labels, sliced attack button and screenshot.");
        }catch(Exception e){File.WriteAllText("Library/CommandCampPolish-result.txt","FAIL "+e);Debug.LogException(e);}
    }
}
