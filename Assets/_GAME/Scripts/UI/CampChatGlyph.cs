using UnityEngine;
using UnityEngine.UI;

// Simple speech icon, tinted to match the game's cream UI lettering.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CampChatGlyph : MaskableGraphic
{
    protected override void Awake(){if(GetComponent<CanvasRenderer>()==null)gameObject.AddComponent<CanvasRenderer>();base.Awake();}
    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();var r=GetPixelAdjustedRect();
        helper.AddVert(new Vector3(r.xMin,r.yMax*.85f),color,Vector2.zero);
        helper.AddVert(new Vector3(r.xMax,r.yMax*.85f),color,Vector2.zero);
        helper.AddVert(new Vector3(r.xMax,r.yMin*.45f),color,Vector2.zero);
        helper.AddVert(new Vector3(r.xMin,r.yMin*.45f),color,Vector2.zero);
        helper.AddTriangle(0,1,2);helper.AddTriangle(2,3,0);
        helper.AddVert(new Vector3(r.xMin+r.width*.22f,r.yMin*.45f),color,Vector2.zero);
        helper.AddVert(new Vector3(r.xMin+r.width*.22f,r.yMin),color,Vector2.zero);
        helper.AddVert(new Vector3(r.xMin+r.width*.48f,r.yMin*.45f),color,Vector2.zero);helper.AddTriangle(4,5,6);
    }
}
