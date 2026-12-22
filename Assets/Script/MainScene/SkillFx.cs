using System.Collections.Generic;
using UnityEngine;

// Efek visual skill karakter, dibuat lewat kode (tanpa prefab / aset tambahan):
// - LightningBolt : petir bercabang dari Volt ke lawan + kilatan.
// - StunArcs      : percikan listrik di sekitar striker yang terkena stun.
// - FogFx         : kabut hitam yang menyelimuti puck (Phantom).
// - IronFx        : striker berubah warna besi, cincin baja, dan serpihan logam (Bastion).
public static class SkillFx
{
    private static Material spriteMat;
    private static Texture2D softTex, ringTex;
    private static Sprite softSprite, ringSprite;

    // Shader bawaan yang selalu ikut di build. URP menggambar pass tanpa LightMode sebagai unlit.
    public static Material SpriteMaterial
    {
        get
        {
            if (!spriteMat)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (!sh) sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                spriteMat = new Material(sh) { name = "SkillFx Sprite" };
            }
            return spriteMat;
        }
    }

    public static Texture2D SoftTexture
    {
        get
        {
            if (!softTex) softTex = MakeRadial(64, d => Mathf.Pow(Mathf.Clamp01(1f - d), 2f));
            return softTex;
        }
    }

    public static Sprite SoftSprite
    {
        get
        {
            if (!softSprite) softSprite = Sprite.Create(SoftTexture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
            return softSprite;
        }
    }

    public static Sprite RingSprite
    {
        get
        {
            if (!ringSprite)
            {
                // Cincin tebal dengan tepi lembut. Ukuran 1 unit dunia = 128 px.
                ringTex = MakeRadial(128, d =>
                {
                    float a = Mathf.Clamp01((d - 0.78f) / 0.05f) * Mathf.Clamp01((0.98f - d) / 0.04f);
                    return a;
                });
                ringSprite = Sprite.Create(ringTex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 128f);
            }
            return ringSprite;
        }
    }

    // Material untuk SpriteRenderer, satu per tekstur. Kalau beberapa sprite dengan tekstur berbeda
    // memakai SpriteMaterial yang sama, URP menggambar semuanya dengan tekstur sprite yang pertama.
    private static readonly Dictionary<Texture, Material> spriteMats = new Dictionary<Texture, Material>();
    public static Material MaterialFor(Sprite sprite)
    {
        if (!spriteMats.TryGetValue(sprite.texture, out Material m) || !m)
        {
            m = new Material(SpriteMaterial) { name = "SkillFx " + sprite.texture.name, mainTexture = sprite.texture };
            spriteMats[sprite.texture] = m;
        }
        return m;
    }

    // Material partikel dengan tekstur bulat lembut.
    public static Material ParticleMaterial(Texture tex)
    {
        var m = new Material(SpriteMaterial) { name = "SkillFx Particle" };
        m.mainTexture = tex;
        return m;
    }

    private static Texture2D MakeRadial(int size, System.Func<float, float> alpha)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[size * size];
        float h = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - h) * (x - h) + (y - h) * (y - h)) / h;
                px[y * size + x] = new Color(1f, 1f, 1f, alpha(d));
            }
        t.SetPixels32(px);
        t.Apply(false, true);
        return t;
    }

    // Jari-jari dunia sebuah sprite (setengah lebar terbesar).
    public static float RadiusOf(SpriteRenderer r)
    {
        if (!r) return 0.5f;
        Vector3 e = r.bounds.extents;
        return Mathf.Max(0.1f, Mathf.Max(e.x, e.y));
    }

    public static LineRenderer NewLine(Transform parent, string name, Color color, float width, int layer, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = SpriteMaterial;
        lr.useWorldSpace = true;
        lr.startColor = lr.endColor = color;
        lr.startWidth = lr.endWidth = width;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 1;
        lr.sortingLayerID = layer;
        lr.sortingOrder = order;
        lr.textureMode = LineTextureMode.Stretch;
        lr.alignment = LineAlignment.View;
        return lr;
    }

    // Garis zig-zag acak dari a ke b.
    public static void Jagged(LineRenderer lr, Vector3 a, Vector3 b, int segments, float jitter)
    {
        lr.positionCount = segments + 1;
        Vector3 dir = b - a;
        Vector3 n = new Vector3(-dir.y, dir.x, 0f).normalized;
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float off = (i == 0 || i == segments) ? 0f : Random.Range(-jitter, jitter) * Mathf.Sin(t * Mathf.PI);
            Vector3 p = a + dir * t + n * off;
            p.z = -0.1f;
            lr.SetPosition(i, p);
        }
    }

    public static ParticleSystem NewParticles(Transform parent, string name, int layer, int order, Texture tex)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = ParticleMaterial(tex);
        r.sortingLayerID = layer;
        r.sortingOrder = order;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        var main = ps.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.gravityModifier = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        return ps;
    }
}

// ---------------------------------------------------------------- Volt

public class LightningBolt : MonoBehaviour
{
    Transform from, to;
    LineRenderer glow, core, branch;
    SpriteRenderer flash;
    Color color;
    float time, nextJitter;
    const float Life = 0.45f;

    public static void Spawn(Transform from, Transform to, Color color, (int layer, int order) sorting)
    {
        var go = new GameObject("VoltLightning");
        var b = go.AddComponent<LightningBolt>();
        b.from = from; b.to = to; b.color = color;
        int order = sorting.order + 5;
        b.glow = SkillFx.NewLine(go.transform, "Glow", new Color(color.r, color.g, color.b, 0.55f), 0.32f, sorting.layer, order);
        b.core = SkillFx.NewLine(go.transform, "Core", Color.white, 0.09f, sorting.layer, order + 1);
        b.branch = SkillFx.NewLine(go.transform, "Branch", new Color(1f, 1f, 0.85f, 0.9f), 0.06f, sorting.layer, order + 1);

        var f = new GameObject("Flash");
        f.transform.SetParent(go.transform, false);
        b.flash = f.AddComponent<SpriteRenderer>();
        b.flash.sprite = SkillFx.SoftSprite;
        b.flash.sharedMaterial = SkillFx.MaterialFor(b.flash.sprite);
        b.flash.color = new Color(color.r, color.g, color.b, 0.9f);
        b.flash.sortingLayerID = sorting.layer;
        b.flash.sortingOrder = order - 1;
        b.Redraw();
    }

    void Update()
    {
        time += Time.unscaledDeltaTime;
        if (time >= Life || !from || !to) { Destroy(gameObject); return; }
        if (time >= nextJitter) Redraw();

        float k = time / Life;
        float a = 1f - k * k;
        glow.startColor = glow.endColor = new Color(color.r, color.g, color.b, 0.55f * a);
        core.startColor = core.endColor = new Color(1f, 1f, 1f, a);
        branch.startColor = branch.endColor = new Color(1f, 1f, 0.85f, 0.9f * a);
        flash.transform.position = to.position;
        float s = 1.2f + 2.5f * k;
        flash.transform.localScale = new Vector3(s, s, 1f);
        flash.color = new Color(color.r, color.g, color.b, 0.9f * (1f - k));
    }

    void Redraw()
    {
        nextJitter = time + 0.04f;
        Vector3 a = from.position, b = to.position;
        float len = Vector3.Distance(a, b);
        int seg = Mathf.Clamp(Mathf.RoundToInt(len * 3f), 6, 24);
        SkillFx.Jagged(core, a, b, seg, 0.35f);
        glow.positionCount = core.positionCount;
        for (int i = 0; i < core.positionCount; i++) glow.SetPosition(i, core.GetPosition(i));
        // Cabang kecil dari titik acak di tengah petir.
        int idx = Random.Range(seg / 3, seg * 2 / 3 + 1);
        Vector3 start = core.GetPosition(Mathf.Clamp(idx, 0, core.positionCount - 1));
        Vector3 dir = Quaternion.Euler(0, 0, Random.Range(-60f, 60f)) * (b - a).normalized;
        SkillFx.Jagged(branch, start, start + dir * len * 0.3f, 5, 0.2f);
    }
}

public class StunArcs : MonoBehaviour
{
    SpriteRenderer target;
    LineRenderer[] arcs;
    Color color, baseColor;
    float radius, nextJitter;
    bool stopping;

    // baseColor = warna asli striker (bukan warna yang sedang diubah efek lain).
    public static StunArcs Attach(SpriteRenderer target, Color color, Color baseColor)
    {
        var go = new GameObject("StunArcs");
        go.transform.SetParent(target.transform, false);
        var s = go.AddComponent<StunArcs>();
        s.target = target;
        s.color = color;
        s.baseColor = baseColor;
        s.radius = SkillFx.RadiusOf(target);
        s.arcs = new LineRenderer[3];
        for (int i = 0; i < s.arcs.Length; i++)
            s.arcs[i] = SkillFx.NewLine(go.transform, "Arc" + i, color, 0.06f, target.sortingLayerID, target.sortingOrder + 3);
        return s;
    }

    public void Stop()
    {
        if (stopping) return;
        stopping = true;
        // Kalau efek besi masih aktif, biarkan IronFx yang mengatur warna.
        if (target && !target.GetComponentInChildren<IronFx>()) target.color = baseColor;
        Destroy(gameObject);
    }

    void Update()
    {
        if (!target) { Destroy(gameObject); return; }
        // Striker berkedip kuning-putih.
        float flick = Mathf.PingPong(Time.unscaledTime * 12f, 1f);
        target.color = Color.Lerp(baseColor, new Color(1f, 0.95f, 0.55f, baseColor.a), 0.35f + 0.35f * flick);

        if (Time.unscaledTime < nextJitter) return;
        nextJitter = Time.unscaledTime + 0.06f;
        Vector3 c = target.bounds.center;
        float r = SkillFx.RadiusOf(target);
        foreach (var lr in arcs)
        {
            float a0 = Random.Range(0f, Mathf.PI * 2f);
            float a1 = a0 + Random.Range(0.6f, 1.4f);
            Vector3 p0 = c + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0)) * r * Random.Range(0.8f, 1.25f);
            Vector3 p1 = c + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1)) * r * Random.Range(0.8f, 1.25f);
            SkillFx.Jagged(lr, p0, p1, 5, r * 0.25f);
            Color col = Random.value < 0.5f ? Color.white : color;
            lr.startColor = lr.endColor = col;
        }
    }
}

// ---------------------------------------------------------------- Phantom

public class FogFx : MonoBehaviour
{
    SpriteRenderer puck;
    ParticleSystem fog, burst;
    Color baseColor;
    internal bool stopping;

    public static FogFx Attach(SpriteRenderer puck)
    {
        // Kalau kabut lain masih menempel (kedua pihak memakai Phantom), pakai warna asli yang dia simpan.
        FogFx other = null;
        foreach (var o in puck.GetComponentsInChildren<FogFx>()) if (!o.stopping) other = o;
        var go = new GameObject("PhantomFog");
        go.transform.SetParent(puck.transform, false);
        var f = go.AddComponent<FogFx>();
        f.puck = puck;
        f.baseColor = other && other != f ? other.baseColor : puck.color;
        float r = SkillFx.RadiusOf(puck);
        // Skala hierarchy diabaikan supaya ukuran kabut mengikuti ukuran dunia puck.
        go.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, puck.transform.lossyScale.x),
                                              1f / Mathf.Max(0.0001f, puck.transform.lossyScale.y), 1f);

        // Kabut yang terus keluar dari puck (tertinggal di belakang saat puck melaju).
        f.fog = SkillFx.NewParticles(go.transform, "Fog", puck.sortingLayerID, puck.sortingOrder + 1, SkillFx.SoftTexture);
        var main = f.fog.main;
        main.duration = 1f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(r * 2.2f, r * 3.6f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.02f, 0.01f, 0.04f, 0.85f), new Color(0.22f, 0.1f, 0.32f, 0.75f));
        main.maxParticles = 200;
        var em = f.fog.emission;
        em.rateOverTime = 70f;
        var shape = f.fog.shape;
        shape.radius = r * 0.7f;
        var col = f.fog.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(FadeInOut());
        var size = f.fog.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.5f));
        f.fog.Play();

        // Ledakan kabut saat skill dipakai.
        f.burst = SkillFx.NewParticles(go.transform, "Burst", puck.sortingLayerID, puck.sortingOrder + 2, SkillFx.SoftTexture);
        var bm = f.burst.main;
        bm.duration = 0.2f;
        bm.loop = false;
        bm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
        bm.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        bm.startSize = new ParticleSystem.MinMaxCurve(r * 1.5f, r * 3f);
        bm.startColor = new ParticleSystem.MinMaxGradient(new Color(0f, 0f, 0f, 0.9f), new Color(0.3f, 0.15f, 0.45f, 0.8f));
        var be = f.burst.emission;
        be.rateOverTime = 0f;
        be.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
        var bc = f.burst.colorOverLifetime;
        bc.enabled = true;
        bc.color = new ParticleSystem.MinMaxGradient(FadeInOut());
        f.burst.Play();
        return f;
    }

    static Gradient FadeInOut()
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    public void Stop()
    {
        if (stopping) return;
        stopping = true;
        bool otherActive = false;
        if (puck) foreach (var o in puck.GetComponentsInChildren<FogFx>()) if (o != this && !o.stopping) otherActive = true;
        if (puck && !otherActive) puck.color = baseColor;
        if (fog) fog.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        // Lepas dari puck supaya sisa kabut memudar di tempat, lalu hapus.
        transform.SetParent(null, true);
        Destroy(gameObject, 1.2f);
    }

    void Update()
    {
        if (stopping || !puck) return;
        // Puck menjadi gelap dan setengah transparan seperti hantu.
        float wob = 0.5f + 0.1f * Mathf.Sin(Time.unscaledTime * 18f);
        puck.color = new Color(baseColor.r * 0.3f, baseColor.g * 0.22f, baseColor.b * 0.4f, baseColor.a * wob);
    }
}

// ---------------------------------------------------------------- Bastion

public class IronFx : MonoBehaviour
{
    SpriteRenderer target;
    SpriteRenderer ring;
    ParticleSystem shards;
    Color baseColor, steel;
    float time;
    bool stopping;
    static readonly Color Steel = new Color(0.68f, 0.74f, 0.82f);

    public static IronFx Attach(SpriteRenderer target, Color color, Color baseColor)
    {
        var go = new GameObject("IronFx");
        go.transform.SetParent(target.transform, false);
        var f = go.AddComponent<IronFx>();
        f.target = target;
        f.baseColor = baseColor;
        f.steel = color;

        // Cincin baja mengikuti ukuran striker (ikut membesar karena anak dari striker).
        var r = new GameObject("SteelRing");
        r.transform.SetParent(go.transform, false);
        f.ring = r.AddComponent<SpriteRenderer>();
        f.ring.sprite = SkillFx.RingSprite;
        f.ring.sharedMaterial = SkillFx.MaterialFor(f.ring.sprite);
        f.ring.sortingLayerID = target.sortingLayerID;
        f.ring.sortingOrder = target.sortingOrder + 1;
        Vector2 local = target.sprite ? (Vector2)target.sprite.bounds.size : Vector2.one;
        float d = Mathf.Max(local.x, local.y) * 1.12f;
        r.transform.localScale = new Vector3(d, d, 1f);
        f.ringSize = d;

        // Serpihan logam berhamburan saat skill dipakai.
        float rad = SkillFx.RadiusOf(target);
        f.shards = SkillFx.NewParticles(target.transform.parent ? target.transform.parent : null, "IronShards",
            target.sortingLayerID, target.sortingOrder + 2, Texture2D.whiteTexture);
        f.shards.transform.position = target.bounds.center;
        var m = f.shards.main;
        m.duration = 0.2f;
        m.loop = false;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
        m.startSize = new ParticleSystem.MinMaxCurve(rad * 0.12f, rad * 0.3f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.5f, 0.58f), new Color(0.92f, 0.95f, 1f));
        m.scalingMode = ParticleSystemScalingMode.Shape;
        var sh = f.shards.shape;
        sh.radius = rad;
        var em = f.shards.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });
        var rot = f.shards.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
        var limit = f.shards.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.dampen = 0.15f;
        limit.limit = 0.5f;
        f.shards.Play();
        Object.Destroy(f.shards.gameObject, 1.2f);
        return f;
    }

    public void Stop()
    {
        if (stopping) return;
        stopping = true;
        if (target) target.color = baseColor;
        Destroy(gameObject);
    }

    void Update()
    {
        if (!target) { Destroy(gameObject); return; }
        if (target.GetComponentInChildren<StunArcs>()) { UpdateRing(); return; } // stun sedang mengatur warna
        time += Time.unscaledDeltaTime;
        // Warna besi dengan kilau logam yang menyapu.
        float shine = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 4f)), 6f);
        Color metal = Color.Lerp(Steel, steel, 0.25f);
        Color c = Color.Lerp(baseColor * 0.35f + metal * 0.65f, Color.white, 0.45f * shine);
        c.a = baseColor.a;
        target.color = c;
        UpdateRing();
    }

    void UpdateRing()
    {
        float shine = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 4f)), 6f);
        float pop = time < 0.25f ? 1f + 0.35f * (1f - time / 0.25f) : 1f;
        ring.transform.localRotation = Quaternion.Euler(0, 0, time * 40f);
        ring.transform.localScale = new Vector3(ringSize * pop, ringSize * pop, 1f);
        ring.color = Color.Lerp(new Color(0.55f, 0.6f, 0.7f, 0.95f), Color.white, shine);
    }

    float ringSize = 1f;
}
