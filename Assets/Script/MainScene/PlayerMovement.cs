using UnityEngine;

// Striker pemain selalu mengikuti mouse (tanpa perlu klik), tanpa batas kecepatan,
// dan hanya dibatasi pada setengah arena pemain (Balancing Sheet tab "Player Striker").
//
// Catatan feel:
// - Anti tembus: striker kinematic yang bergerak sangat cepat (flick) bisa melompati atau
//   masuk ke dalam puck dalam satu langkah fisika. Karena itu lintasan striker di-sweep
//   terhadap puck setiap langkah: kalau akan kena, striker berhenti tepat di permukaan puck
//   dan puck langsung diberi pantulan dari kecepatan striker. Striker tidak pernah masuk ke puck.
// - Tanpa titik mati di batas area: posisi striker dihitung dari gerakan mouse (delta),
//   bukan posisi absolut. Jadi saat cursor melewati garis tengah lalu ditarik balik,
//   striker langsung ikut bergerak, tidak menunggu cursor kembali ke dalam area dulu.
//   Selisih kecil dengan posisi cursor asli dikoreksi pelan-pelan selama mouse bergerak.
// - Rigidbody memakai interpolasi supaya gerak striker halus walau refresh rate monitor
//   (mis. 144 Hz) tidak sama dengan laju fisika (120 Hz). Cursor OS disembunyikan saat main.
[DefaultExecutionOrder(-50)] // jalan sebelum PuckScript.FixedUpdate supaya kecepatan puck dicatat benar
public class PlayerMovement : MonoBehaviour
{
    Rigidbody2D rb;
    Camera mainCamera;
    Vector2 startingPosition;
    public Transform BoundaryHolder;
    Boundary playerBoundary;

    [Tooltip("Sembunyikan cursor OS dan kunci di dalam jendela selama pertandingan berjalan.")]
    public bool HideCursorWhilePlaying = true;
    bool cursorHidden;

    [Header("Kontak dengan puck")]
    [Tooltip("Puck. Kosongkan untuk dicari otomatis.")]
    public Rigidbody2D Puck;
    [Tooltip("Pantulan puck saat dipukul striker (0 = mati, 1 = memantul penuh). Kosong/-1 = pakai Physics Material striker.")]
    public float HitBounciness = -1f;
    [Tooltip("Seberapa cepat selisih striker dan cursor asli dikoreksi (bagian dari jarak gerak mouse).")]
    [Range(0f, 1f)] public float CursorResync = 0.3f;

    Vector2 pointer;      // posisi target striker (sudah dibatasi area pemain)
    Vector2 lastMouse;
    float strikerRadius, puckRadius, puckMaxSpeed = 12f;

    const float Skin = 0.01f; // striker berhenti sedikit menempel agar kontak fisika tetap terbaca

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        mainCamera = Camera.main;
        startingPosition = rb.position;

        playerBoundary = new Boundary(
            BoundaryHolder.GetChild(0).position.y,
            BoundaryHolder.GetChild(1).position.y,
            BoundaryHolder.GetChild(2).position.x,
            BoundaryHolder.GetChild(3).position.x);

        strikerRadius = WorldRadius(GetComponent<CircleCollider2D>(), 0.42f);
        if (HitBounciness < 0f)
        {
            var col = GetComponent<Collider2D>();
            HitBounciness = col && col.sharedMaterial ? col.sharedMaterial.bounciness : 0.5f;
        }

        if (!Puck)
        {
            var puckScript = FindFirstObjectByType<PuckScript>();
            if (puckScript) Puck = puckScript.GetComponent<Rigidbody2D>();
        }
        if (Puck)
        {
            puckRadius = WorldRadius(Puck.GetComponent<CircleCollider2D>(), 0.34f);
            var ps = Puck.GetComponent<PuckScript>();
            if (ps) puckMaxSpeed = ps.MaxSpeed;
        }

        ResetPointer(startingPosition);
    }

    static float WorldRadius(CircleCollider2D c, float fallback)
    {
        if (!c) return fallback;
        Vector3 s = c.transform.lossyScale;
        return c.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y));
    }

    void Update()
    {
        // Saat layar hasil muncul, UiManager memasang Time.timeScale = 0: cursor dimunculkan lagi.
        SetCursorHidden(HideCursorWhilePlaying && Time.timeScale > 0f && Application.isFocused);
    }

    void FixedUpdate()
    {
        if (Application.isFocused) UpdatePointer();

        Vector2 from = rb.position;
        Vector2 to = Puck ? Clamp(ResolvePuckContact(from, pointer, Time.fixedDeltaTime)) : pointer;
        rb.MovePosition(to);
    }

    Vector2 MouseWorld()
    {
        return mainCamera.ScreenToWorldPoint(Input.mousePosition);
    }

    void UpdatePointer()
    {
        Vector2 mouse = MouseWorld();
        Vector2 delta = mouse - lastMouse;
        lastMouse = mouse;

        pointer += delta;
        // Koreksi pelan ke posisi cursor asli, hanya saat cursor ada di dalam area pemain.
        if (Inside(mouse)) pointer = Vector2.MoveTowards(pointer, mouse, delta.magnitude * CursorResync);
        pointer = Clamp(pointer);
    }

    bool Inside(Vector2 p)
    {
        return p.x >= playerBoundary.Left && p.x <= playerBoundary.Right
            && p.y >= playerBoundary.Down && p.y <= playerBoundary.Up;
    }

    Vector2 Clamp(Vector2 p)
    {
        return new Vector2(
            Mathf.Clamp(p.x, playerBoundary.Left, playerBoundary.Right),
            Mathf.Clamp(p.y, playerBoundary.Down, playerBoundary.Up));
    }

    // Menghitung posisi akhir striker langkah ini tanpa menembus puck.
    // Dihitung dalam kerangka puck (puck dianggap diam, striker bergerak relatif terhadapnya).
    Vector2 ResolvePuckContact(Vector2 from, Vector2 target, float dt)
    {
        if (PuckScript.WasGoal) return target;

        float reach = strikerRadius + puckRadius - Skin;
        Vector2 move = target - from;
        Vector2 puckVel = Puck.velocity;

        if (!SweepHit(from - Puck.position, move - puckVel * dt, reach, out float t, out Vector2 normal))
            return target;

        // Pukulan: kecepatan striker (relatif ke puck) searah normal dipantulkan ke puck.
        // Massa striker dianggap tak terhingga, seperti meja air hockey sungguhan.
        Vector2 strikerVel = move / dt;
        float approach = Vector2.Dot(strikerVel - puckVel, normal);
        if (approach > 0f)
        {
            puckVel += normal * (approach * (1f + HitBounciness));
            puckVel = Vector2.ClampMagnitude(puckVel, puckMaxSpeed);
            Puck.velocity = puckVel;
            Puck.WakeUp();
        }

        // Puck kini menjauh. Kalau striker masih lebih cepat dari puck (flick sangat cepat),
        // striker berhenti di permukaan puck dan mendorongnya, tidak menembus.
        if (!SweepHit(from - Puck.position, move - puckVel * dt, reach, out t, out normal))
            return target;

        Vector2 relMove = move - puckVel * dt;
        if (t <= 0f)
        {
            // Sudah menempel: buang komponen gerak yang masuk ke puck, sisanya meluncur di permukaan.
            Vector2 n = -normal; // dari puck ke striker
            float inward = Vector2.Dot(relMove, n);
            if (inward < 0f) relMove -= n * inward;
            return from + relMove + puckVel * dt;
        }
        return from + move * t; // berhenti tepat saat menyentuh puck
    }

    // Lingkaran titik p0 bergerak sejauh d; apakah menyentuh lingkaran radius r di titik asal?
    // normal = arah dari striker ke puck saat kontak.
    static bool SweepHit(Vector2 p0, Vector2 d, float r, out float t, out Vector2 normal)
    {
        t = 0f;
        normal = Vector2.zero;
        float c = p0.sqrMagnitude - r * r;
        if (c <= 0f)
        {
            // Sudah bersentuhan / tumpang tindih: kena hanya jika bergerak mendekat.
            if (Vector2.Dot(p0, d) >= 0f) return false;
            normal = p0.sqrMagnitude > 1e-8f ? -p0.normalized : Vector2.up;
            return true;
        }
        float a = d.sqrMagnitude;
        if (a < 1e-10f) return false;
        float b = Vector2.Dot(p0, d);
        if (b >= 0f) return false; // menjauh
        float disc = b * b - a * c;
        if (disc < 0f) return false;
        t = (-b - Mathf.Sqrt(disc)) / a;
        if (t > 1f) return false;
        normal = -(p0 + d * t).normalized;
        return true;
    }

    void SetCursorHidden(bool hidden)
    {
        if (hidden == cursorHidden) return;
        cursorHidden = hidden;
        Cursor.visible = !hidden;
        Cursor.lockState = hidden ? CursorLockMode.Confined : CursorLockMode.None;
        // Saat cursor kembali dipakai di game, mulai lagi dari posisi cursor sekarang tanpa lompatan.
        if (hidden && mainCamera) lastMouse = MouseWorld();
    }

    void ResetPointer(Vector2 position)
    {
        pointer = position;
        if (mainCamera) lastMouse = MouseWorld();
    }

    void OnDisable()
    {
        // Kembalikan cursor saat pindah ke menu / scene ditutup.
        SetCursorHidden(false);
    }

    public void ResetPosition()
    {
        rb.position = startingPosition;
        ResetPointer(startingPosition);
    }
}
