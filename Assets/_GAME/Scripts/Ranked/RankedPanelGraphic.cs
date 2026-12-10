using UnityEngine;
using UnityEngine.UI;

namespace TowerDefense.Ranked
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RankedPanelGraphic : MaskableGraphic
    {
        private Texture picture;
        private Vector2[] corners;
        private Color bottom;

        public RankedPanelGraphic() => useLegacyMeshGeneration = false;

        public override Texture mainTexture => picture != null ? picture : s_WhiteTexture;

        public void Configure(Vector2[] polygon, Texture texture, Color topTint, Color bottomTint)
        {
            corners = polygon;
            picture = texture;
            color = topTint;
            bottom = bottomTint;
            raycastTarget = false;
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (corners == null) return;

            Rect rect = GetPixelAdjustedRect();
            Vector2 uvScale = Vector2.one;
            if (picture != null && rect.width > 0 && rect.height > 0)
            {
                float aspect = rect.width / rect.height;
                float artAspect = (float)picture.width / picture.height;
                uvScale = new Vector2(Mathf.Min(1, aspect / artAspect), Mathf.Min(1, artAspect / aspect));
            }

            foreach (var corner in corners)
            {
                var vertex = new Vector3(rect.xMin + rect.width * corner.x, rect.yMin + rect.height * corner.y);
                mesh.AddVert(vertex, Color.Lerp(bottom, color, corner.y),
                    Vector2.one * .5f + Vector2.Scale(corner - Vector2.one * .5f, uvScale));
            }
            for (int i = 1; i < corners.Length - 1; i++) mesh.AddTriangle(0, i, i + 1);
        }
    }
}
