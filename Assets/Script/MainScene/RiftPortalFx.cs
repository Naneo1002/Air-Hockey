using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Tampilan satu portal rift: retakan di lantai arena, dibuat lewat kode tanpa aset tambahan.
// - Peringatan: garis-garis retak merambat keluar dari titik portal.
// - Terbuka: lantai di tengahnya pecah menjadi lubang bergerigi yang menyala dari dalam.
// Puck masuk lewat bagian tengah lubang (RiftPortals.CaptureRadius); ujung lancip dan garis retak hanya hiasan.
// Bentuknya selalu sama (tidak acak), dan portal AI diputar 180 derajat supaya simetris.
// Diatur oleh RiftPortals.
public class RiftPortalFx : MonoBehaviour
{
    private const float Depth = 0.5f;
    // Lebar tekstur dalam satuan radius portal (-2..2), supaya cabang retakan muat.
    private const float Span = 4f;
    private const int TexSize = 192;

    private static Sprite crackLine, crackEdge, holeFill, holeEdge;

    private SpriteRenderer glow, edge, line, rim, hole, energy;
    private Color color, rimColor;
    private float radius, target, shown, pulse;

    public static RiftPortalFx Create(Transform parent, string name, float radius, Color color, Color rim, bool rotated)
    {
        if (!crackLine) BuildSprites();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if (rotated) go.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
        var fx = go.AddComponent<RiftPortalFx>();
        fx.radius = radius;
        fx.color = color;
        fx.rimColor = rim;
        // Satu grup dengan urutan 0 seperti puck, tapi sedikit lebih jauh dari kamera (Depth):
        // di atas lantai, di bawah puck dan striker.
        go.AddComponent<SortingGroup>().sortingOrder = 0;
        fx.glow = fx.Layer("Glow", SkillFx.SoftSprite, 0);
        fx.edge = fx.Layer("CrackEdge", crackEdge, 1);
        fx.line = fx.Layer("CrackLine", crackLine, 2);
        fx.rim = fx.Layer("HoleEdge", holeEdge, 3);
        fx.hole = fx.Layer("Hole", holeFill, 4);
        fx.energy = fx.Layer("Energy", SkillFx.SoftSprite, 5);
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
        Apply();
    }

    private void Apply()
    {
        bool visible = shown > 0.001f;
        glow.enabled = edge.enabled = line.enabled = rim.enabled = hole.enabled = energy.enabled = visible;
        if (!visible) return;

        float crack = Mathf.Clamp01(shown / 0.45f);           // retakan merambat selama peringatan
        float open = Mathf.InverseLerp(0.45f, 1f, shown);     // lubang pecah saat terbuka
        float flicker = 0.85f + 0.15f * Mathf.Sin(Time.time * 9f) * Mathf.Sin(Time.time * 5.3f);
        float full = radius * Span;
        float crackSize = full * (Mathf.Lerp(0.45f, 0.85f, crack) + 0.15f * open + 0.12f * pulse);
        float holeSize = full * open * (1f + 0.15f * pulse);

        Set(glow, radius * 4.5f, color, (0.25f * crack + 0.45f * open) * flicker);
        Set(edge, crackSize, Color.Lerp(color, rimColor, open), Mathf.Clamp01(crack * 2f) * flicker);
        Set(line, crackSize, new Color(0.08f, 0.03f, 0.2f), Mathf.Clamp01(crack * 2f));
        Set(rim, holeSize, Color.Lerp(rimColor, Color.white, 0.7f * pulse), open);
        Set(hole, holeSize, new Color(0.07f, 0.02f, 0.18f), open);
        Set(energy, radius * (1.7f + 0.8f * pulse) * open, Color.Lerp(color, Color.white, pulse), 0.75f * open * flicker);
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

    // ---------- Bentuk retakan (satuan: radius portal) ----------

    private struct Segment { public Vector2 A, B; public float WidthA, WidthB; }

    private static void BuildSprites()
    {
        Vector2[] outline = HoleOutline();
        List<Segment> cracks = CrackSegments();
        var line = new Color32[TexSize * TexSize];
        var lineGlow = new Color32[TexSize * TexSize];
        var fill = new Color32[TexSize * TexSize];
        var fillGlow = new Color32[TexSize * TexSize];
        float pixel = Span / TexSize;
        for (int y = 0; y < TexSize; y++)
            for (int x = 0; x < TexSize; x++)
            {
                var p = new Vector2((x + 0.5f) * pixel - Span / 2f, (y + 0.5f) * pixel - Span / 2f);
                if (p.sqrMagnitude > Span * Span / 4f) continue; // di luar jangkauan retakan
                int i = y * TexSize + x;
                float c = CrackDistance(p, cracks), h = HoleDistance(p, outline);
                line[i] = White(0.5f - c / pixel);
                lineGlow[i] = White(1f - c / 0.09f);
                fill[i] = White(0.5f - h / pixel);
                fillGlow[i] = White(1f - (h - 0.05f) / 0.05f);
            }
        crackLine = ToSprite(line);
        crackEdge = ToSprite(lineGlow);
        holeFill = ToSprite(fill);
        holeEdge = ToSprite(fillGlow);
    }

    private static Color32 White(float alpha) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));

    private static Vector2 Polar(float degrees, float r) =>
        new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * r;

    // Celah memanjang yang miring, tepinya patah-patah dan meruncing di kedua ujung.
    private static Vector2[] HoleOutline()
    {
        return new[]
        {
            new Vector2(0.52f, 1.28f), new Vector2(0.2f, 0.86f), new Vector2(0.24f, 0.66f), new Vector2(-0.24f, 0.5f),
            new Vector2(-0.2f, 0.3f), new Vector2(-0.68f, 0.1f), new Vector2(-0.46f, -0.14f), new Vector2(-0.6f, -0.42f),
            new Vector2(-0.3f, -0.6f), new Vector2(-0.36f, -0.88f), new Vector2(-0.56f, -1.3f),
            new Vector2(-0.12f, -0.94f), new Vector2(-0.08f, -0.68f), new Vector2(0.3f, -0.52f), new Vector2(0.26f, -0.28f),
            new Vector2(0.66f, -0.1f), new Vector2(0.48f, 0.16f), new Vector2(0.62f, 0.44f), new Vector2(0.42f, 0.64f),
            new Vector2(0.5f, 0.9f),
        };
    }

    // Retakan panjang di kedua ujung celah, retakan pendek dari sudut-sudut sampingnya.
    private static List<Segment> CrackSegments()
    {
        var s = new List<Segment>();
        Crack(s, 67, 1.95f, 6f, true);
        Crack(s, 247, 1.95f, 6f, true);
        Crack(s, 172, 1.35f, -10f, false);
        Crack(s, 215, 1.2f, 9f, false);
        Crack(s, 118, 1.15f, 11f, false);
        Crack(s, 352, 1.3f, -9f, false);
        Crack(s, 34, 1.25f, 10f, false);
        Crack(s, 300, 1.1f, -11f, false);
        return s;
    }

    private static void Crack(List<Segment> list, float angle, float length, float bend, bool branch)
    {
        const int Steps = 4;
        Vector2 from = Vector2.zero;
        for (int i = 1; i <= Steps; i++)
        {
            float side = i == Steps ? 0.4f : i % 2 == 0 ? -1f : 1f;
            Vector2 to = Polar(angle + bend * side, length * i / Steps);
            list.Add(new Segment { A = from, B = to, WidthA = Width(i - 1), WidthB = Width(i) });
            if (branch && i == 3)
            {
                Vector2 tip = from + (Vector2)(Quaternion.Euler(0f, 0f, bend * 4f) * (to - from)) * 1.1f;
                list.Add(new Segment { A = from, B = tip, WidthA = 0.035f, WidthB = 0f });
            }
            from = to;
        }
        float Width(int i) => 0.075f * (1f - i / (float)Steps);
    }

    // Jarak ke tepi retakan terdekat (negatif = di dalam garis retak).
    private static float CrackDistance(Vector2 p, List<Segment> cracks)
    {
        float best = float.MaxValue;
        foreach (var s in cracks)
        {
            Vector2 d = s.B - s.A;
            float t = Mathf.Clamp01(Vector2.Dot(p - s.A, d) / d.sqrMagnitude);
            best = Mathf.Min(best, (p - s.A - d * t).magnitude - Mathf.Lerp(s.WidthA, s.WidthB, t));
        }
        return best;
    }

    // Jarak ke tepi lubang (negatif = di dalam lubang).
    private static float HoleDistance(Vector2 p, Vector2[] poly)
    {
        float best = float.MaxValue;
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            Vector2 a = poly[j], b = poly[i], d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            best = Mathf.Min(best, (p - a - d * t).sqrMagnitude);
            if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
        }
        return inside ? -Mathf.Sqrt(best) : Mathf.Sqrt(best);
    }

    // Sprite selebar 1 unit dunia.
    private static Sprite ToSprite(Color32[] pixels)
    {
        var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, TexSize, TexSize), new Vector2(0.5f, 0.5f), TexSize, 0, SpriteMeshType.FullRect);
    }
}
