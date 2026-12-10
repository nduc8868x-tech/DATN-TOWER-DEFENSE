using UnityEngine;
using UnityEngine.UI;

namespace TowerDefense.Ranked
{
    public sealed class RankedRouteGuide : MaskableGraphic
    {
        private int lane = -1;
        private bool preview;

        public void Show(int branch, bool dragging)
        {
            if (lane == branch && preview == dragging) return;
            lane = branch;
            preview = dragging;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (lane < 0) return;
            if (preview)
            {
                const int segments = 32;
                var previous = Point(RankedField.Fork);
                for (int i = 1; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    Vector2 next = Point(Mathf.Lerp(RankedField.Fork, .52f, t));
                    float glow = Mathf.Sin(Mathf.PI * t);
                    Segment(mesh, previous, next, 48, new Color(.60f, .88f, .43f, .22f * glow));
                    previous = next;
                }
            }

            for (int i = 0; i < 3; i++)
            {
                float progress = .249f + i * .017f;
                Vector2 at = Point(progress), tangent = (Point(progress + .01f) - at).normalized;
                var normal = new Vector2(-tangent.y, tangent.x);
                Vector2 tip = at + tangent * 5;
                var tint = new Color(.87f, 1f, .70f, .42f + i * .23f);
                Segment(mesh, at - tangent * 5 + normal * 7, tip, 3.8f, tint);
                Segment(mesh, tip, at - tangent * 5 - normal * 7, 3.8f, tint);
            }
        }

        private Vector2 Point(float progress)
        {
            var p = RankedField.Position(0, lane, progress);
            return new Vector2((p.x / RankedField.Width - .5f) * rectTransform.rect.width,
                (.5f - p.y / RankedField.Height) * rectTransform.rect.height);
        }

        private static void Segment(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 delta = b - a;
            Vector2 n = new Vector2(-delta.y, delta.x).normalized * (width * .5f);
            int index = mesh.currentVertCount;
            mesh.AddVert(a - n, color, Vector2.zero);
            mesh.AddVert(a + n, color, Vector2.zero);
            mesh.AddVert(b + n, color, Vector2.zero);
            mesh.AddVert(b - n, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
