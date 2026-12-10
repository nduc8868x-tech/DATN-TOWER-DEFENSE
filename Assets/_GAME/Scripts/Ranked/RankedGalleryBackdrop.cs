using UnityEngine;
using UnityEngine.UI;

namespace TowerDefense.Ranked
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RankedGalleryBackdrop : MaskableGraphic
    {
        private static readonly Color32[] Shadow =
        {
            new Color32(42, 24, 19, 255), new Color32(24, 37, 46, 255), new Color32(48, 28, 14, 255),
            new Color32(12, 45, 40, 255), new Color32(17, 31, 69, 255), new Color32(44, 17, 70, 255)
        };
        private static readonly Color32[] Light =
        {
            new Color32(173, 91, 44, 255), new Color32(141, 196, 223, 255), new Color32(251, 168, 53, 255),
            new Color32(92, 235, 195, 255), new Color32(92, 169, 255, 255), new Color32(213, 109, 255, 255)
        };
        private const int Columns = 40, Rows = 20;
        private Color shadow, glowTint, metal;
        private Color fromShadow, fromLight, fromMetal;
        private int tier;
        private float strength, fromStrength, transition = 1f;
        private bool initialized;

        public RankedGalleryBackdrop() => useLegacyMeshGeneration = false;

        internal void ShowTier(int index)
        {
            tier = index;
            float targetStrength = .4f + .12f * tier;
            if (!initialized)
            {
                shadow = Shadow[tier];
                glowTint = Light[tier];
                metal = RankedTiers.Colors[tier];
                strength = targetStrength;
                initialized = true;
                raycastTarget = false;
                SetVerticesDirty();
                return;
            }

            fromShadow = shadow;
            fromLight = glowTint;
            fromMetal = metal;
            fromStrength = strength;
            transition = 0f;
        }

        private void Update()
        {
            if (transition >= 1f) return;
            transition = Mathf.MoveTowards(transition, 1f, Time.unscaledDeltaTime / .24f);
            float blend = Mathf.SmoothStep(0f, 1f, transition);
            shadow = Color.Lerp(fromShadow, Shadow[tier], blend);
            glowTint = Color.Lerp(fromLight, Light[tier], blend);
            metal = Color.Lerp(fromMetal, RankedTiers.Colors[tier], blend);
            strength = Mathf.Lerp(fromStrength, .4f + .12f * tier, blend);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!initialized) return;
            Rect rect = GetPixelAdjustedRect();
            Vector2 origin = rect.center + Vector2.up * (rect.height * .11f);

            for (int row = 0; row <= Rows; row++)
            for (int col = 0; col <= Columns; col++)
            {
                float u = col / (float)Columns;
                float v = row / (float)Rows;
                var point = new Vector2(rect.xMin + u * rect.width, rect.yMin + v * rect.height);
                var delta = (point - origin) / rect.height;
                float distance = Vector2.Scale(delta, new Vector2(.66f, 1f)).sqrMagnitude;
                float glow = Mathf.Exp(-distance * 6f);
                float rays = Mathf.Pow(.5f + .5f * Mathf.Cos(Mathf.Atan2(delta.y, delta.x) * 14f), 6f);
                float illumination = glow * strength * (.50f + .17f * rays);
                var color = Color.Lerp(shadow, glowTint, illumination);
                mesh.AddVert(point, color, Vector2.zero);

                if (row == 0 || col == 0) continue;
                int index = row * (Columns + 1) + col;
                int lower = index - Columns - 1;
                mesh.AddTriangle(lower - 1, index - 1, index);
                mesh.AddTriangle(lower - 1, index, lower);
            }

            for (int ring = 0; ring < 3; ring++)
            {
                float radius = rect.height * (.28f + .04f * ring);
                AddHalo(mesh, origin, radius, WithAlpha(metal, strength * (.46f - .12f * ring)));
            }

            Color spark = Color.Lerp(metal, new Color32(255, 219, 151, 255), Mathf.InverseLerp(.64f, 1f, strength));
            for (int i = 0; i < 36; i++)
            {
                float alpha = Mathf.Clamp01((strength - .34f - i * .017f) * 2.5f);
                float x = Mathf.Repeat((i + 1) * .618034f, 1f);
                float y = Mathf.Repeat((i + 1) * .414214f, 1f);
                var at = new Vector2(rect.xMin + rect.width * (.085f + x * .83f),
                    rect.yMin + rect.height * (.13f + y * .76f));
                float size = 1.8f + (i % 5) * .72f;
                AddSpark(mesh, at, size, WithAlpha(spark, alpha));
            }
        }

        private static void AddHalo(VertexHelper mesh, Vector2 origin, float radius, Color tint)
        {
            const int segments = 64;
            int first = mesh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * (Mathf.PI * 2f / segments);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(origin + direction * radius, tint, Vector2.zero);
                mesh.AddVert(origin + direction * (radius + 1.3f), tint, Vector2.zero);
                if (i == 0) continue;
                int index = first + i * 2;
                mesh.AddTriangle(index - 2, index, index + 1);
                mesh.AddTriangle(index - 2, index + 1, index - 1);
            }
        }

        private static void AddSpark(VertexHelper mesh, Vector2 at, float size, Color tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(at + Vector2.down * size, tint, Vector2.zero);
            mesh.AddVert(at + Vector2.left * (size * .62f), tint, Vector2.zero);
            mesh.AddVert(at + Vector2.up * size, tint, Vector2.zero);
            mesh.AddVert(at + Vector2.right * (size * .62f), tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private static Color WithAlpha(Color tint, float alpha)
        {
            tint.a = alpha;
            return tint;
        }
    }
}
