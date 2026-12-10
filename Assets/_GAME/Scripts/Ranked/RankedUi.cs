using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TowerDefense.Ranked
{
    public abstract class RankedUi : MonoBehaviour
    {
        private static readonly Vector2 Size = new Vector2(1600, 900);
        protected static readonly Color Ink = new Color32(26, 28, 26, 255);
        protected static readonly Color Cream = new Color32(255, 232, 180, 255);
        protected static readonly Color Teal = new Color32(126, 232, 201, 255);
        protected static readonly Color Red = new Color32(255, 153, 117, 255);
        protected static readonly Color Wood = new Color32(64, 42, 28, 255);
        protected TdGuiTheme Theme { get; private set; }
        protected void LoadTheme() => Theme = Resources.Load<TdGuiTheme>("TdGuiTheme");

        protected void SetBackdrop(float darkness)
        {
            LoadTheme();
            var image = TdGuiScreen.Picture(transform, "Forest", Theme.Get("menu/bg"), Size, Vector2.zero);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
            Plate(transform, "Shade", new Vector2(5000, 3000), Vector2.zero, new Color(.06f, .09f, .08f, darkness));
        }

        protected static Image Plate(Transform parent, string name, Vector2 size, Vector2 at, Color color)
        {
            var image = TdGuiScreen.Picture(parent, name, null, size, at);
            image.color = color;
            return image;
        }

        protected static Text Caption(Transform parent, string name, string value, Vector2 size, Vector2 at,
                                      int font, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var label = TdGuiScreen.Label(parent, name, value, size, at, font);
            label.color = color;
            label.alignment = align;
            label.fontStyle = FontStyle.Bold;
            return label;
        }

        protected Button Control(Transform parent, string id, string caption, Vector2 size, Vector2 at,
                                 UnityAction action, int font = 23)
        {
            var button = TdGuiScreen.Button(parent, id, Theme.Get("levels/btton_empty"), size, at);
            Caption(button.transform, "Caption", caption, size - new Vector2(12, 3), Vector2.zero, font, Cream);
            button.onClick.AddListener(() => { GuiAudio.Click(); action(); });
            return button;
        }

        protected static void SetCaption(Button button, string text) => button.GetComponentInChildren<Text>().text = text;

        protected static RawImage Texture(Transform parent, string name, Texture texture, Vector2 size, Vector2 at)
        {
            var rect = TdGuiScreen.Rect(parent, name, size, at);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        protected static void MoveButton(Button button, Vector2 at) => ((RectTransform)button.transform).anchoredPosition = at;

        protected void Heading(string title, string note)
        {
            TdGuiScreen.Picture(transform, "Title Sign", Theme.Get("levels/table"), new Vector2(570, 78), new Vector2(0, 378));
            Caption(transform, "Title", title, new Vector2(530, 68), new Vector2(0, 378), 41, Cream);
            Caption(transform, "Subtitle", note, new Vector2(840, 36), new Vector2(0, 314), 23, Cream);
        }
    }
}
