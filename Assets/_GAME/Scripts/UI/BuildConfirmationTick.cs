using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class BuildConfirmationTick : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var r=rectTransform.rect;Vector2 a=new Vector2(r.xMin+r.width*.15f,r.yMin+r.height*.45f),b=new Vector2(r.xMin+r.width*.4f,r.yMin+r.height*.22f),c=new Vector2(r.xMin+r.width*.88f,r.yMin+r.height*.85f);
        float w=Mathf.Min(r.width,r.height);Segment(vh,a,b,w*.22f,new Color(.08f,.22f,.01f,1));Segment(vh,b,c,w*.22f,new Color(.08f,.22f,.01f,1));Segment(vh,a,b,w*.13f,color);Segment(vh,b,c,w*.13f,color);
    }
    static void Segment(VertexHelper vh,Vector2 a,Vector2 b,float width,Color tint)
    {
        Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;int i=vh.currentVertCount;
        vh.AddVert(a-n,tint,Vector2.zero);vh.AddVert(a+n,tint,Vector2.zero);vh.AddVert(b+n,tint,Vector2.zero);vh.AddVert(b-n,tint,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
    }
}
