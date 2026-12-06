using UnityEngine;

// Presentation helper. No Update, collider, hit callback or gameplay registration.
public sealed class GroundShadow
{
    static Sprite circle;
    public SpriteRenderer Renderer {get;private set;}
    readonly float width,depth,opacity;
    public static Sprite Circle
    {
        get
        {
            if(circle!=null)return circle;
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Procedural soft disc",hideFlags=HideFlags.HideAndDontSave};
            var pixels=new Color[4096];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {float r=new Vector2((x+ .5f-32)/32f,(y+ .5f-32)/32f).magnitude;pixels[y*64+x]=new Color(1,1,1,Mathf.Clamp01((1-r)*7));}
            texture.SetPixels(pixels);texture.Apply();
            circle=Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f,64);circle.name="Soft disc";circle.hideFlags=HideFlags.HideAndDontSave;return circle;
        }
    }
    public GroundShadow(Transform parent,SpriteRenderer source,float width,float depth,float opacity=.28f)
    {
        this.width=width;this.depth=depth;this.opacity=opacity;
        var go=new GameObject("Ground Shadow");go.transform.SetParent(parent,false);
        Renderer=go.AddComponent<SpriteRenderer>();Renderer.sprite=Circle;
        Renderer.sharedMaterial=source.sharedMaterial;Renderer.sortingLayerID=source.sortingLayerID;
        // Ground plane: above map (z offset), below enemy bodies and flying projectiles.
        Renderer.sortingOrder=0;
    }
    public void Place(Vector3 ground,float altitude=0)
    {
        if(Renderer==null)return;
        ground.z-=.01f;Renderer.transform.position=ground;Renderer.transform.rotation=Quaternion.identity;
        float scale=Mathf.Lerp(1,.65f,Mathf.Clamp01(altitude/4));
        var parent=Renderer.transform.parent;Vector3 inherited=parent!=null?parent.lossyScale:Vector3.one;
        Renderer.transform.localScale=new Vector3(width*scale/Mathf.Max(.0001f,Mathf.Abs(inherited.x)),depth*scale/Mathf.Max(.0001f,Mathf.Abs(inherited.y)),1);
        Renderer.color=new Color(0,0,0,opacity*Mathf.Lerp(1,.55f,Mathf.Clamp01(altitude/4)));
    }
    public void Hide(){if(Renderer!=null)Renderer.enabled=false;}
}
