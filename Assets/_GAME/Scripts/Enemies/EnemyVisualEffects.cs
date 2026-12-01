using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyVisualEffects : MonoBehaviour
{
    private sealed class BloodDrop
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector2 Velocity;
        public Color Color;
        public float Age, Lifetime;
    }

    private static Sprite softBlob;
    private readonly List<BloodDrop> bloodDrops = new List<BloodDrop>();
    private SpriteRenderer body;
    private SpriteRenderer shadow;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        if (body == null) body = GetComponentInChildren<SpriteRenderer>();
        CreateShadow();
    }

    private void LateUpdate()
    {
        if (body == null || shadow == null || body.sprite == null) return;

        Bounds bounds = body.bounds;
        float width = Mathf.Max(0.16f, bounds.size.x * 1.1f);
        float height = Mathf.Max(0.055f, bounds.size.y * 0.11f);
        Vector3 rootScale = transform.lossyScale;
        float scaleX = Mathf.Max(0.0001f, Mathf.Abs(rootScale.x));
        float scaleY = Mathf.Max(0.0001f, Mathf.Abs(rootScale.y));
        shadow.transform.position = new Vector3(
            bounds.center.x,
            bounds.min.y + height * 0.35f,
            transform.position.z);
        shadow.transform.localScale = new Vector3(
            width / (softBlob.bounds.size.x * scaleX),
            height / (softBlob.bounds.size.y * scaleY),
            1f);
    }

    public void PlayHit()
    {
        if (!Application.isPlaying) return;
        if (body == null) body = GetComponent<SpriteRenderer>();

        Vector3 center = body != null ? body.bounds.center : transform.position;
        int count = Random.Range(4, 7);
        int layerId = body != null ? body.sortingLayerID : 0;
        int order = body != null ? body.sortingOrder + 2 : 2;
        Material material = body != null ? body.sharedMaterial : null;
        for (int i = 0; i < count; i++)
        {
            GameObject dropObject = new GameObject("Blood Drop");
            dropObject.layer = gameObject.layer;
            dropObject.transform.SetParent(transform, true);
            dropObject.transform.position = center + (Vector3)(Random.insideUnitCircle * 0.035f);

            SpriteRenderer renderer = dropObject.AddComponent<SpriteRenderer>();
            renderer.sprite = GetSoftBlob();
            renderer.sharedMaterial = material;
            renderer.sortingLayerID = layerId;
            renderer.sortingOrder = order;
            Color color = i % 3 == 0
                ? new Color(0.48f, 0.015f, 0.018f, 0.95f)
                : new Color(0.78f, 0.025f, 0.035f, 0.95f);
            renderer.color = color;

            float worldWidth = Random.Range(0.045f, 0.085f);
            float worldHeight = worldWidth * Random.Range(0.45f, 0.7f);
            Vector3 rootScale = transform.lossyScale;
            dropObject.transform.localScale = new Vector3(
                worldWidth / (GetSoftBlob().bounds.size.x * Mathf.Max(0.0001f, Mathf.Abs(rootScale.x))),
                worldHeight / (GetSoftBlob().bounds.size.y * Mathf.Max(0.0001f, Mathf.Abs(rootScale.y))),
                1f);

            Vector2 direction = Random.insideUnitCircle.normalized;
            direction.y = Mathf.Abs(direction.y) + 0.25f;
            bloodDrops.Add(new BloodDrop
            {
                Transform = dropObject.transform,
                Renderer = renderer,
                Velocity = direction.normalized * Random.Range(0.65f, 1.35f),
                Color = color,
                Lifetime = Random.Range(0.28f, 0.45f)
            });
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f) return;

        for (int i = bloodDrops.Count - 1; i >= 0; i--)
        {
            BloodDrop drop = bloodDrops[i];
            if (drop.Transform == null || drop.Renderer == null)
            {
                bloodDrops.RemoveAt(i);
                continue;
            }

            drop.Age += deltaTime;
            if (drop.Age >= drop.Lifetime)
            {
                Destroy(drop.Transform.gameObject);
                bloodDrops.RemoveAt(i);
                continue;
            }

            drop.Velocity += Vector2.down * (2.4f * deltaTime);
            drop.Transform.position += (Vector3)(drop.Velocity * deltaTime);
            Color color = drop.Color;
            color.a *= 1f - Mathf.Clamp01(drop.Age / drop.Lifetime);
            drop.Renderer.color = color;
        }
    }

    private void CreateShadow()
    {
        if (body == null) return;

        GameObject shadowObject = new GameObject("Ground Shadow");
        shadowObject.layer = gameObject.layer;
        shadowObject.transform.SetParent(transform, false);
        shadow = shadowObject.AddComponent<SpriteRenderer>();
        shadow.sprite = GetSoftBlob();
        shadow.sharedMaterial = body.sharedMaterial;
        shadow.sortingLayerID = body.sortingLayerID;
        shadow.sortingOrder = body.sortingOrder - 1;
        shadow.color = new Color(0.025f, 0.02f, 0.015f, 0.52f);
    }

    private static Sprite GetSoftBlob()
    {
        if (softBlob != null) return softBlob;

        const int width = 64, height = 32;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "Runtime Soft Ellipse",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float nx = ((x + 0.5f) / width) * 2f - 1f;
            float ny = ((y + 0.5f) / height) * 2f - 1f;
            float radius = Mathf.Sqrt(nx * nx + ny * ny);
            float alpha = 1f - Mathf.SmoothStep(0.55f, 1f, radius);
            pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        softBlob = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 64f);
        softBlob.name = "Runtime Soft Ellipse";
        softBlob.hideFlags = HideFlags.HideAndDontSave;
        return softBlob;
    }
}
