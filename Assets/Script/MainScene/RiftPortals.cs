using System;
using UnityEngine;

// Rift: sepasang portal yang saling terhubung. Puck yang masuk ke satu portal keluar dari portal
// satunya dengan arah yang sama. Dipasang oleh Rift Hockey > Build Rift Portals (atau Build All UI).
//
// Keseimbangan:
// - Selalu satu portal di area pemain dan satu di area AI. Portal AI adalah cerminan titik tengah
//   arena dari portal pemain (x, y) -> (-x, -y), jadi kedua pihak melihat posisi yang sama persis
//   dari sisi masing-masing.
// - Tidak ada unsur acak: jadwal tetap dan posisi bergiliran sesuai urutan PlayerSideSlots.
// - Posisi sudah terlihat sejak WarningTime detik sebelum portal terbuka.
//
// Waktu rift berhenti selama hitung mundur, jeda setelah gol, dan layar hasil.
// REMATCH / NEXT (HP terisi penuh lagi) mengulang jadwal dari awal.
[DefaultExecutionOrder(-60)] // sebelum PlayerMovement (-50) dan PuckScript (0): keduanya melihat posisi puck yang baru
public class RiftPortals : MonoBehaviour
{
    [Header("Referensi (diisi builder)")]
    public Rigidbody2D Puck;
    public ScoreScript Score;
    public Rigidbody2D PlayerStriker;
    public Rigidbody2D AiStriker;
    public AudioSource Source;

    [Header("Jadwal (detik)")]
    [Tooltip("Waktu dari GO! sampai rift pertama.")]
    public float FirstDelay = 12f;
    [Tooltip("Waktu dari rift tertutup sampai rift berikutnya.")]
    public float Interval = 15f;
    [Tooltip("Lama rift terbuka.")]
    public float OpenDuration = 8f;
    [Tooltip("Posisi rift ditampilkan sekian detik sebelum terbuka.")]
    public float WarningTime = 3f;

    [Header("Posisi")]
    [Tooltip("Posisi portal di area pemain (y negatif), dipakai bergiliran. Portal AI otomatis dicerminkan.")]
    public Vector2[] PlayerSideSlots = { new Vector2(-1.3f, -1.9f), new Vector2(1.3f, -1.9f) };
    [Tooltip("Batas posisi titik tengah puck saat keluar dari portal (setengah lebar, setengah tinggi).")]
    public Vector2 ExitHalfArea = new Vector2(2.1f, 4f);

    [Header("Teleport")]
    [Tooltip("Jari-jari portal (unit).")]
    public float Radius = 0.55f;
    [Tooltip("Puck masuk saat titik tengahnya sedekat ini dengan pusat portal.")]
    public float CaptureRadius = 0.35f;
    [Tooltip("Jeda minimum sebelum puck bisa masuk portal lagi (detik).")]
    public float ReentryDelay = 0.4f;
    [Tooltip("Kecepatan maksimum puck saat keluar, supaya kedua pihak sempat bereaksi.")]
    public float MaxExitSpeed = 9f;

    [Header("Tampilan & suara")]
    public Color RiftColor = new Color(0.61f, 0.42f, 1f);
    public Color RimColor = new Color(0.24f, 0.78f, 0.88f);
    public AudioClip OpenSound;
    public AudioClip TeleportSound;
    [Range(0f, 1f)] public float SoundVolume = 0.8f;

    // ---------- Status (dipakai HUD) ----------
    public bool IsOpen { get; private set; }
    // Terbuka: sisa waktu terbuka. Tertutup: sisa waktu sampai rift berikutnya.
    public float TimeLeft { get; private set; }
    public float PhaseDuration { get; private set; }
    public bool IsWarning => !IsOpen && TimeLeft <= WarningTime;
    public Vector2 PlayerSidePosition { get; private set; }
    public Vector2 AiSidePosition => -PlayerSidePosition;
    public event Action Teleported;

    private RiftPortalFx playerFx, aiFx;
    private int slot;
    private bool armed;          // false: puck harus keluar dari kedua portal dulu
    private float reentryLeft;
    private float puckRadius;
    private int lastHealthTotal = -1;

    void Start()
    {
        puckRadius = WorldRadius(Puck);
        playerFx = RiftPortalFx.Create(transform, "RiftPlayerSide", Radius, RiftColor, RimColor, false);
        aiFx = RiftPortalFx.Create(transform, "RiftAiSide", Radius, RiftColor, RimColor, true);
        if (Score) lastHealthTotal = Score.PlayerHealth + Score.AiHealth;
        ResetRift();
    }

    // Kembali ke jadwal awal pertandingan.
    public void ResetRift()
    {
        slot = 0;
        Close(FirstDelay);
    }

    void Update()
    {
        // REMATCH / NEXT: HP terisi penuh lagi -> pertandingan baru.
        if (!Score) return;
        int total = Score.PlayerHealth + Score.AiHealth;
        if (lastHealthTotal >= 0 && total > lastHealthTotal) ResetRift();
        lastHealthTotal = total;
    }

    void FixedUpdate()
    {
        if (!Puck || MatchCountdown.Active || PuckScript.WasGoal) return;
        float dt = Time.fixedDeltaTime;

        TimeLeft = Mathf.Max(0f, TimeLeft - dt);
        if (TimeLeft <= 0f)
        {
            if (IsOpen)
            {
                slot++;
                Close(Interval);
            }
            else Open();
        }

        if (IsOpen)
        {
            ShowFx(1f);
            TryTeleport(dt);
        }
        else if (IsWarning) ShowFx(0.45f * (1f - TimeLeft / Mathf.Max(0.01f, WarningTime)));
        else ShowFx(0f);
    }

    private void Close(float wait)
    {
        IsOpen = false;
        TimeLeft = PhaseDuration = Mathf.Max(0.1f, wait);
        Vector2 p = PlayerSideSlots != null && PlayerSideSlots.Length > 0
            ? PlayerSideSlots[slot % PlayerSideSlots.Length]
            : new Vector2(-1.3f, -1.9f);
        PlayerSidePosition = new Vector2(p.x, -Mathf.Abs(p.y));
        ShowFx(0f);
    }

    private void Open()
    {
        IsOpen = true;
        TimeLeft = PhaseDuration = Mathf.Max(0.1f, OpenDuration);
        // Puck yang kebetulan berada di titik portal saat terbuka tidak langsung ikut terlempar.
        armed = false;
        reentryLeft = 0f;
        PlaySfx(OpenSound, 1f);
    }

    // Kekuatan 0 = tidak terlihat, 1 = terbuka penuh.
    private void ShowFx(float strength)
    {
        if (playerFx) playerFx.Show(PlayerSidePosition, strength);
        if (aiFx) aiFx.Show(AiSidePosition, strength);
    }

    // ---------- Teleport ----------

    private void TryTeleport(float dt)
    {
        reentryLeft -= dt;
        Vector2 pos = Puck.position;
        float toPlayerSide = Vector2.Distance(pos, PlayerSidePosition);
        float toAiSide = Vector2.Distance(pos, AiSidePosition);
        float nearest = Mathf.Min(toPlayerSide, toAiSide);

        if (!armed)
        {
            if (reentryLeft <= 0f && nearest > Radius) armed = true;
            return;
        }
        if (nearest > CaptureRadius) return;

        bool fromPlayerSide = toPlayerSide < toAiSide;
        Vector2 entry = fromPlayerSide ? PlayerSidePosition : AiSidePosition;
        Vector2 exit = -entry;
        Vector2 velocity = Vector2.ClampMagnitude(Puck.velocity, MaxExitSpeed);
        Rigidbody2D striker = fromPlayerSide ? AiStriker : PlayerStriker;
        exit = AvoidStriker(exit, striker, ref velocity);

        Puck.position = exit;
        // Transform ikut dipindah supaya interpolasi tidak menggambar puck meluncur antar portal.
        Puck.transform.position = new Vector3(exit.x, exit.y, Puck.transform.position.z);
        Puck.velocity = velocity;
        armed = false;
        reentryLeft = ReentryDelay;

        var from = fromPlayerSide ? playerFx : aiFx;
        var to = fromPlayerSide ? aiFx : playerFx;
        if (from && to)
        {
            from.Pulse();
            to.Pulse();
            LightningBolt.Spawn(from.transform, to.transform, RiftColor, (0, 0));
        }
        PlaySfx(TeleportSound, 1f);
        Teleported?.Invoke();
    }

    // Kalau striker sedang menutupi portal keluar, puck muncul di tepi striker (bukan di dalamnya)
    // dan memantul darinya, seperti tembakan yang ditahan.
    private Vector2 AvoidStriker(Vector2 exit, Rigidbody2D striker, ref Vector2 velocity)
    {
        if (!striker || IsGhost(striker)) return exit;
        Vector2 center = striker.position;
        float reach = WorldRadius(striker) + puckRadius + 0.02f;
        Vector2 away = exit - center;
        if (away.sqrMagnitude >= reach * reach) return exit;

        Vector2 preferred = away.sqrMagnitude > 0.0001f ? away.normalized
            : velocity.sqrMagnitude > 0.0001f ? -velocity.normalized
            : new Vector2(0f, -Mathf.Sign(exit.y));

        // Coba arah terdekat dulu, lalu melebar ke dua sisi sampai ketemu tempat di dalam arena.
        Vector2 normal = preferred;
        for (int i = 0; i <= 24; i++)
        {
            float angle = (i + 1) / 2 * 15f * (i % 2 == 0 ? 1f : -1f);
            Vector2 n = Quaternion.Euler(0f, 0f, angle) * preferred;
            Vector2 p = center + n * reach;
            if (Mathf.Abs(p.x) > ExitHalfArea.x || Mathf.Abs(p.y) > ExitHalfArea.y) continue;
            normal = n;
            break;
        }

        float inward = Vector2.Dot(velocity, normal);
        if (inward < 0f) velocity -= 2f * inward * normal;
        return center + normal * reach;
    }

    // Phantom: puck sedang tembus striker ini, jadi striker tidak menghalangi portal.
    private bool IsGhost(Rigidbody2D striker)
    {
        return Puck.TryGetComponent(out Collider2D puckCol)
            && striker.TryGetComponent(out Collider2D strikerCol)
            && Physics2D.GetIgnoreCollision(puckCol, strikerCol);
    }

    // Dihitung setiap kali dipakai karena Bastion memperbesar striker.
    private static float WorldRadius(Rigidbody2D rb)
    {
        if (!rb || !rb.TryGetComponent(out CircleCollider2D c)) return 0.4f;
        Vector3 s = c.transform.lossyScale;
        return c.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y));
    }

    private void PlaySfx(AudioClip clip, float pitch)
    {
        if (!Source || !clip) return;
        Source.pitch = pitch;
        Source.PlayOneShot(clip, SoundVolume);
    }

    // Pratinjau semua posisi portal di Scene view.
    void OnDrawGizmosSelected()
    {
        if (PlayerSideSlots == null) return;
        Gizmos.color = RiftColor;
        foreach (var s in PlayerSideSlots)
        {
            var p = new Vector3(s.x, -Mathf.Abs(s.y));
            Gizmos.DrawWireSphere(p, Radius);
            Gizmos.DrawWireSphere(-p, Radius);
        }
    }
}
