using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TowerDefense.Ranked
{
    public abstract class RankedFrontUi : RankedUi
    {
        protected const float FadeDuration = .15f;
        protected static readonly Color Gold = new Color32(221, 182, 109, 255);
        protected static readonly Color Moss = new Color32(25, 48, 41, 255);
        private static readonly Vector2[] Rectangle = { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        private static readonly Vector2[] Pennant = { new Vector2(0, .12f), Vector2.up, Vector2.one, new Vector2(1, .12f), new Vector2(.5f, 0) };
        private static readonly Vector2[] Diamond = { new Vector2(0, .5f), new Vector2(.5f, 1), new Vector2(1, .5f), new Vector2(.5f, 0) };

        [SerializeField] protected Texture2D arena;
        [SerializeField] protected Texture2D flag;
        [SerializeField] protected Texture2D lockedFlag;
        [SerializeField] protected Texture2D seal;
        [SerializeField] protected Texture2D door;
        [SerializeField] protected Texture2D tree;
        [SerializeField] protected Texture2D boss;

        protected CanvasGroup Page { get; private set; }

        protected void Prepare()
        {
            GuiAudio.Ensure();
            LoadTheme();
            Page = gameObject.AddComponent<CanvasGroup>();
            Page.interactable = false;
            Page.blocksRaycasts = false;
        }

        protected IEnumerator FadeIn()
        {
            Page.interactable = false;
            Page.blocksRaycasts = false;
            Page.alpha = 0;
            float started = Time.unscaledTime;
            yield return null;
            while (Time.unscaledTime - started < FadeDuration)
            {
                Page.alpha = Mathf.Clamp01((Time.unscaledTime - started) / FadeDuration);
                yield return null;
            }

            Page.alpha = 1;
            EnableControls();
        }

        protected void EnableControls()
        {
            Page.interactable = true;
            Page.blocksRaycasts = true;
        }

        protected void Header(Transform parent, string title, string previous)
        {
            var back = TdGuiScreen.Button(parent, "Back", Theme.Get("levels/button_left"), new Vector2(60, 60), new Vector2(-718, 375));
            back.onClick.AddListener(() => { GuiAudio.Click(); GoBack(previous); });
            Caption(parent, "Screen Title", title, new Vector2(570, 64), new Vector2(-380, 375), 36, Cream, TextAnchor.MiddleLeft);
        }

        protected virtual void GoBack(string previous) =>
            GuiNavigation.Go(previous, showLoadingOverlay: previous == "MainMenu");

        protected InputField Input(Transform parent, string id, string hint, string value, Vector2 size, Vector2 at)
        {
            var field = Plate(parent, id, size, at, Ink);
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = field;
            input.textComponent = Caption(field.transform, "Entered", "", size - new Vector2(14, 4), Vector2.zero, 24, Cream);
            input.placeholder = Caption(field.transform, "Placeholder", hint, size - new Vector2(14, 4), Vector2.zero, 20, Gold);
            input.characterLimit = 20;
            input.SetTextWithoutNotify(value);
            return input;
        }

        protected static string PlayerName() => PlayerProgress.ActivePlayerName;

        protected static void Backdrop(Transform parent, Texture art, Color top, Color bottom)
        {
            var layer = FullRect(parent, "Arena Backdrop");
            Draw(layer, Rectangle, art, top, bottom);
        }

        protected static RectTransform FullRect(Transform parent, string name)
        {
            var rect = TdGuiScreen.Rect(parent, name, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        protected static void Draw(RectTransform rect, Vector2[] points, Texture art, Color top, Color bottom)
        {
            rect.gameObject.AddComponent<RankedPanelGraphic>().Configure(points, art, top, bottom);
        }

        protected static void Banner(Transform parent, Vector2 size, Vector2 at, Color fill, Color border)
        {
            Draw(TdGuiScreen.Rect(parent, "Pennant Border", size, at), Pennant, null, border, border);
            Draw(TdGuiScreen.Rect(parent, "Pennant", size - Vector2.one * 6, at), Pennant, null, fill, Color.Lerp(fill, Ink, .6f));
        }

        protected static void Crest(Transform parent, Texture art, float size, Vector2 at, Color border, Color? tint = null)
        {
            Draw(TdGuiScreen.Rect(parent, "Crest Border", Vector2.one * size, at), Diamond, null, border, border);
            Draw(TdGuiScreen.Rect(parent, "Crest", Vector2.one * (size - 7), at), Diamond, null, Moss, Ink);
            var image = Texture(parent, "Emblem", art, Vector2.one * (size * .51f), at);
            if (tint.HasValue) image.color = tint.Value;
            if (art != null)
                image.rectTransform.sizeDelta = new Vector2(size * .51f, size * .51f * art.height / art.width);
        }

        protected static void Art(Transform parent, string name, Texture art, float height, Vector2 at)
        {
            if (art != null) Texture(parent, name, art, new Vector2(height * art.width / art.height, height), at);
        }
    }
}
