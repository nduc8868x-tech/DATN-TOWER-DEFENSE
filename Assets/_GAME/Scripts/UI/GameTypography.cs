using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Shared typography only; never changes authored UI geometry, colours or alignment.</summary>
[ExecuteAlways, DisallowMultipleComponent]
public sealed class GameTypography : MonoBehaviour
{
    public enum Role { Display, Body, Number }
    public Role role;
    static Font display, body;
    static TMP_FontAsset displaySdf,bodySdf;
    Text label;
    TMP_Text tmp;
    TextMesh worldText;
    bool cached;
    Outline outline;
    public static Font Display => display != null ? display : display = Resources.Load<Font>("Typography/Display");
    public static Font Body => body != null ? body : body = Resources.Load<Font>("Typography/Body");
    public static Role Infer(Text text)
    {
        string n=text.name.ToLowerInvariant();
        if(n.Contains("value")||n.Contains("price")||n.Contains("count")||n.Contains("timer"))return Role.Number;
        if(n.Contains("subtitle")||n.Contains("hint")||n.Contains("note"))return Role.Body;
        if(n.Contains("title")||n.Contains("heading")||n.Contains("header"))return Role.Display;
        // Friend rows are buttons too, but their names/status are reading text.
        if(n.Contains("description")||n.Contains("message")||n.Contains("status")||n.Contains("name")||n.Contains("preview")||n.Contains("line")||n.Contains("content")||text.GetComponentInParent<InputField>()!=null)return Role.Body;
        return text.fontSize>=34||text.GetComponentInParent<Button>()!=null ? Role.Display : Role.Body;
    }
    public static void Attach(Text text)
    {
        var style=text.GetComponent<GameTypography>();
        if(style==null){style=text.gameObject.AddComponent<GameTypography>();style.role=Infer(text);}
        style.Apply();
    }
    void OnEnable(){Cache();}
    void LateUpdate(){Apply();}
    void Cache(){label=GetComponent<Text>();tmp=GetComponent<TMP_Text>();worldText=GetComponent<TextMesh>();outline=GetComponent<Outline>();cached=true;}
    public void Apply()
    {
        if(!cached)Cache();
        if(label!=null)
        {
            var font=role==Role.Display?Display:Body;
            if(font!=null&&label.font!=font)label.font=font;
            if(role==Role.Display&&!label.resizeTextForBestFit)
            {
                label.resizeTextMaxSize=label.fontSize;
                label.resizeTextMinSize=Mathf.Max(10,Mathf.FloorToInt(label.fontSize*.65f));
                label.resizeTextForBestFit=true;
            }
            var style=role==Role.Number?FontStyle.Bold:FontStyle.Normal;
            if(label.fontStyle!=style)label.fontStyle=style;
            if(outline!=null&&role!=Role.Display)
            {
                float stroke=role==Role.Number?.5f:.35f;
                var distance=new Vector2(stroke,-stroke);
                if(outline.effectDistance!=distance)outline.effectDistance=distance;
            }
        }
        if(tmp!=null)
        {
            var font=role==Role.Display?(displaySdf!=null?displaySdf:displaySdf=Resources.Load<TMP_FontAsset>("Typography/Display SDF")):(bodySdf!=null?bodySdf:bodySdf=Resources.Load<TMP_FontAsset>("Typography/Body SDF"));
            if(font!=null&&tmp.font!=font)tmp.font=font;
        }
        if(worldText!=null&&Body!=null&&worldText.font!=Body)
        {
            worldText.font=Body;
            var renderer=GetComponent<MeshRenderer>();if(renderer!=null)renderer.sharedMaterial=Body.material;
        }
    }
}
