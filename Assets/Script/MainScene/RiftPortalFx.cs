using UnityEngine;
using UnityEngine.Rendering;

// Tampilan satu portal rift (pusaran, cincin, dan cahaya), dibuat lewat kode tanpa aset tambahan.
// Diatur oleh RiftPortals.
public class RiftPortalFx : MonoBehaviour
{
    private const float Depth = 0.5f;
    private static Sprite swirlSprite;

    private SpriteRenderer glow, hole, swirl, ring;
    private Color color, rim;
    private float radius, target, shown, pulse;

    public static RiftPortalFx Create(Transform parent, string name, float radius, Color color, Color rim)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var fx = go.AddComponent<RiftPortalFx>();
        fx.radius = radius;
        fx.color = color;
        fx.rim = rim;
        // Satu grup dengan urutan 0 seperti puck, tapi sedikit lebih jauh dari kamera (Depth):
        // di atas lantai, di bawah puck dan striker.
        go.AddComponent<SortingGroup>().sortingOrder = 0;
        fx.glow = fx.Layer("Glow", SkillFx.SoftSprite, 0);
        fx.hole = fx.Layer("Hole", SkillFx.SoftSprite, 1);
        fx.swirl = fx.Layer("Swirl", SwirlSprite, 2);
        fx.ring = fx.Layer("Ring", SkillFx.RingSprite, 3);
        fx.Apply();
        return fx;
    }

    // strength 0 = tersembunyi, < 1 = tanda peringatan, 1 = terbuka penuh.
    public void Show(Vector2 position, float strength)
    {
        // Selama masih memudar, portal tetap di posisi lamanya.
        if (strength > 0f || shown <= 0f) transform.position = new Vector3(position.x, position.y, Depth);
        target = strength;
    }

    public void Pulse() { pulse = 1f; }

    void Update()
    {
        shown = Mathf.MoveTowards(shown, target, Time.deltaTime * 4f);
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 3f);
        swirl.transform.Rotate(0f, 0f, -220f * Time.deltaTime);
        Apply();
    }

    private void Apply()
    {
        bool visible = shown > 0.001f;
        glow.enabled = hole.enabled = swirl.enabled = ring.enabled = visible;
        if (!visible) return;

        // Cincin memakai ukuran penuh sejak peringatan supaya letak portal langsung jelas.
        float body = Mathf.InverseLerp(0.45f, 1f, shown);
        float d = radius * 2f * (1f + 0.25f * pulse);
        float beat = 1f + 0.04f * Mathf.Sin(Time.time * 6f);
        Set(ring, d * beat, rim, Mathf.Clamp01(0.35f + shown));
        Set(swirl, d * 0.95f * Mathf.Lerp(0.3f, 1f, body), Color.Lerp(color, Color.white, 0.25f + 0.5f * pulse), body);
        Set(hole, d * 1.8f * body, new Color(0.05f, 0.02f, 0.14f), body);
        Set(glow, d * 2.2f * beat, color, 0.7f * shown);
    }

    private static void Set(SpriteRenderer r, float size, Color c, float alpha)
    {
        r.transform.localScale = new Vector3(size, size, 1f);
        r.color = new Color(c.r, c.g, c.b, alpha);
    }

    private SpriteRenderer Layer(string name, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = order;
        r.sharedMaterial = SkillFx.MaterialFor(sprite);
        return r;
    }

    // Pusaran spiral tiga lengan, 1 unit dunia.
    private static Sprite SwirlSprite
    {
        get
        {
            if (swirlSprite) return swirlSprite;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            const float h = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - h) / h, dy = (y - h) / h;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float arm = 0.5f + 0.5f * Mathf.Cos(3f * (Mathf.Atan2(dy, dx) + d * 4f));
                    float a = Mathf.SmoothStep(0f, 1f, arm) * Mathf.Clamp01(d * 3f) * Mathf.Clamp01((1f - d) * 5f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            swirlSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            return swirlSprite;
        }
    }
}
