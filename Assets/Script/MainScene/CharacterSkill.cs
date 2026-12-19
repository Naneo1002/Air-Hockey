using System.Collections.Generic;
using UnityEngine;

// Skill karakter untuk satu striker (pemain atau AI). Dipasang oleh Rift Hockey > Build All UI
// (atau Build Character Skills) pada striker merah (pemain) dan biru (AI).
// - Pemain: tekan SHIFT (kiri atau kanan) saat skill READY.
// - AI: memakai skill sendiri saat situasinya pas, dengan jeda acak sesuai difficulty.
// - Karakter dipilih di Main Menu (GameSettings); kalau scene main dijalankan langsung dari Editor,
//   nilai Character di Inspector yang dipakai.
// - Cooldown hanya berjalan saat pertandingan berjalan (bukan saat hitung mundur / layar hasil).
// - REMATCH / NEXT (HP terisi penuh lagi) me-reset cooldown dan efek yang masih aktif.
public class CharacterSkill : MonoBehaviour
{
    [Header("Karakter")]
    public CharacterId Character = CharacterId.Volt;
    [Tooltip("true = striker pemain (SHIFT), false = striker AI.")]
    public bool IsPlayer = true;

    [Header("Referensi (diisi builder)")]
    public CharacterSkill Opponent;
    public Rigidbody2D Puck;
    public ScoreScript Score;
    public AiScript Ai;
    public AudioSource Source;

    [Header("Angka skill (detik)")]
    public float Cooldown = CharacterData.DefaultCooldown;
    [Tooltip("Cooldown saat pertandingan dimulai. 0 = skill langsung siap.")]
    public float StartCooldown = 0f;
    public float StunDuration = 1.5f;
    public float GhostDuration = 1.5f;
    public float GrowDuration = 5f;
    public float GrowScale = 2f;

    [Header("Tombol pemain")]
    public KeyCode Key = KeyCode.LeftShift;
    public KeyCode AltKey = KeyCode.RightShift;

    [Header("AI: jeda acak setelah skill siap (detik)")]
    public Vector2 RookieDelay = new Vector2(6f, 10f);
    public Vector2 TacticalDelay = new Vector2(3f, 6f);
    public Vector2 EliteDelay = new Vector2(1f, 3f);

    [Header("Suara")]
    public AudioClip VoltSound;
    public AudioClip PhantomSound;
    public AudioClip BastionSound;
    [Range(0f, 1f)] public float SoundVolume = 0.9f;

    // ---------- Status untuk HUD ----------
    public float CooldownLeft { get; private set; }
    public float ActiveLeft { get; private set; }
    public float StunLeft { get; private set; }
    public bool IsReady => CooldownLeft <= 0f && ActiveLeft <= 0f;
    public bool IsActive => ActiveLeft > 0f;
    public bool IsStunned => StunLeft > 0f;
    public float ActiveDuration => DurationOf(Character);
    public CharacterData.Info Info => CharacterData.Get(Character);
    // Naik setiap kali skill dipakai (HUD memakainya untuk animasi).
    public int UseCount { get; private set; }

    private Rigidbody2D rb;
    private SpriteRenderer sprite;
    private Vector3 baseScale;
    private Color baseColor = Color.white;
    private float scaleK; // 0 = normal, 1 = membesar penuh
    private int lastHealthTotal = -1;
    private float aiWait = -1f;
    private bool ghostOn;
    private readonly List<Collider2D> ghostIgnored = new List<Collider2D>();

    private StunArcs stunFx;
    private FogFx fogFx;
    private IronFx ironFx;

    private float DurationOf(CharacterId id)
    {
        switch (id)
        {
            case CharacterId.Volt: return StunDuration;
            case CharacterId.Phantom: return GhostDuration;
            default: return GrowDuration;
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite) baseColor = sprite.color;
        baseScale = transform.localScale;
        if (!Ai && !IsPlayer) Ai = GetComponent<AiScript>();
        if (Source)
        {
            Source.playOnAwake = false;
            Source.spatialBlend = 0f;
        }
    }

    void Start()
    {
        ResetSkill();
        if (Score) lastHealthTotal = Score.PlayerHealth + Score.AiHealth;
    }

    void OnDisable()
    {
        EndEffect();
        ClearStun();
    }

    // Kembali ke kondisi awal pertandingan.
    public void ResetSkill()
    {
        EndEffect();
        ClearStun();
        CooldownLeft = Mathf.Max(0f, StartCooldown);
        aiWait = -1f;
        scaleK = 0f;
        ApplyScale();
    }

    void Update()
    {
        // REMATCH / NEXT: HP terisi penuh lagi -> pertandingan baru.
        if (Score)
        {
            int total = Score.PlayerHealth + Score.AiHealth;
            if (lastHealthTotal >= 0 && total > lastHealthTotal) ResetSkill();
            lastHealthTotal = total;
        }

        // Animasi ukuran Bastion tetap halus (pakai unscaled supaya tidak macet saat layar hasil).
        float targetK = Character == CharacterId.Bastion && IsActive ? 1f : 0f;
        if (!Mathf.Approximately(scaleK, targetK))
        {
            scaleK = Mathf.MoveTowards(scaleK, targetK, Time.unscaledDeltaTime / (targetK > scaleK ? 0.18f : 0.3f));
            ApplyScale();
        }

        if (Time.timeScale <= 0f || MatchCountdown.Active) return;
        float dt = Time.deltaTime;

        if (StunLeft > 0f)
        {
            StunLeft = Mathf.Max(0f, StunLeft - dt);
            if (StunLeft <= 0f) ClearStun();
        }
        if (ActiveLeft > 0f)
        {
            ActiveLeft = Mathf.Max(0f, ActiveLeft - dt);
            if (ActiveLeft <= 0f) EndEffect();
        }
        else if (CooldownLeft > 0f)
        {
            CooldownLeft = Mathf.Max(0f, CooldownLeft - dt);
        }

        if (IsPlayer)
        {
            if (Input.GetKeyDown(Key) || Input.GetKeyDown(AltKey)) TryActivate();
        }
        else
        {
            AiThink(dt);
        }
    }

    // ---------- Aktivasi ----------

    public bool CanActivate =>
        IsReady && !IsStunned && isActiveAndEnabled && Time.timeScale > 0f && !MatchCountdown.Active && !PuckScript.WasGoal;

    public bool TryActivate()
    {
        if (!CanActivate) return false;

        switch (Character)
        {
            case CharacterId.Volt:
                if (!Opponent) return false;
                Opponent.Stun(StunDuration);
                LightningBolt.Spawn(transform, Opponent.transform, Info.Color, SortingOf(sprite));
                PlaySfx(VoltSound, 1f);
                break;

            case CharacterId.Phantom:
                if (!Puck) return false;
                StartGhost();
                PlaySfx(PhantomSound, 0.8f);
                break;

            case CharacterId.Bastion:
                if (sprite) ironFx = IronFx.Attach(sprite, Info.Color, baseColor);
                PlaySfx(BastionSound, 0.7f);
                break;
        }

        ComicSfx.Skill(Character, Character == CharacterId.Volt ? Opponent.transform.position : Character == CharacterId.Phantom ? (Vector3)Puck.position : transform.position);
        ActiveLeft = DurationOf(Character);
        CooldownLeft = Cooldown;
        aiWait = -1f;
        UseCount++;
        return true;
    }

    // Dipanggil skill Volt milik lawan.
    public void Stun(float duration)
    {
        StunLeft = Mathf.Max(StunLeft, duration);
        if (rb) { rb.velocity = Vector2.zero; rb.angularVelocity = 0f; }
        if (!stunFx && sprite) stunFx = StunArcs.Attach(sprite, CharacterData.Get(CharacterId.Volt).Color, baseColor);
    }

    private void ClearStun()
    {
        StunLeft = 0f;
        if (stunFx) { stunFx.Stop(); stunFx = null; }
    }

    private void EndEffect()
    {
        ActiveLeft = 0f;
        if (ghostOn) StopGhost();
        if (ironFx) { ironFx.Stop(); ironFx = null; }
    }

    // ---------- Phantom: puck tembus striker lawan ----------

    private void StartGhost()
    {
        if (ghostOn) StopGhost();
        ghostOn = true;
        var puckCols = Puck.GetComponents<Collider2D>();
        if (Opponent)
            foreach (var oc in Opponent.GetComponents<Collider2D>())
            {
                if (!oc || oc.isTrigger) continue;
                foreach (var pc in puckCols)
                    if (pc && !pc.isTrigger) Physics2D.IgnoreCollision(pc, oc, true);
                ghostIgnored.Add(oc);
            }
        var puckSprite = Puck.GetComponentInChildren<SpriteRenderer>();
        if (puckSprite) fogFx = FogFx.Attach(puckSprite);
    }

    private void StopGhost()
    {
        ghostOn = false;
        if (Puck)
        {
            var puckCols = Puck.GetComponents<Collider2D>();
            foreach (var oc in ghostIgnored)
                if (oc)
                    foreach (var pc in puckCols)
                        if (pc && !pc.isTrigger) Physics2D.IgnoreCollision(pc, oc, false);
        }
        ghostIgnored.Clear();
        if (fogFx) { fogFx.Stop(); fogFx = null; }
    }

    // ---------- Bastion: ukuran ----------

    private void ApplyScale()
    {
        float k = 1f - Mathf.Pow(1f - scaleK, 3f);
        transform.localScale = baseScale * Mathf.Lerp(1f, GrowScale, k);
    }

    // ---------- AI ----------

    private void AiThink(float dt)
    {
        if (!IsReady || IsStunned || !Puck) { aiWait = -1f; return; }
        if (aiWait < 0f)
        {
            Vector2 range = TacticalDelay;
            if (Ai && Ai.CurrentDifficulty == AiScript.Difficulty.Rookie) range = RookieDelay;
            else if (Ai && Ai.CurrentDifficulty == AiScript.Difficulty.Elite) range = EliteDelay;
            aiWait = Random.Range(range.x, range.y);
        }
        if (aiWait > 0f) { aiWait -= dt; return; }
        if (AiShouldUse()) TryActivate();
    }

    // Arah "maju" striker ini: pemain menyerang ke atas (+Y), AI ke bawah (-Y).
    private bool AiShouldUse()
    {
        float fwd = IsPlayer ? 1f : -1f;
        Vector2 p = Puck.position, v = Puck.velocity;
        Vector2 me = rb ? rb.position : (Vector2)transform.position;
        float towardEnemy = v.y * fwd;   // > 0: puck menuju gawang lawan
        float depth = p.y * fwd;         // < 0: puck di sisi sendiri

        switch (Character)
        {
            case CharacterId.Volt:
                // Puck dekat di sisi sendiri: bekukan lawan lalu tembak.
                return depth < 0f && Vector2.Distance(p, me) < 2.5f;
            case CharacterId.Phantom:
                // Baru saja memukul puck ke arah gawang lawan: buat puck tembus pertahanan.
                return towardEnemy > 3.5f && depth < 1f;
            default:
                // Puck meluncur cepat ke gawang sendiri: perbesar striker untuk menahan.
                return towardEnemy < -3.5f && depth < 1.5f;
        }
    }

    // ---------- Bantuan ----------

    private void PlaySfx(AudioClip clip, float pitch)
    {
        if (!Source || !clip) return;
        Source.pitch = pitch;
        Source.PlayOneShot(clip, SoundVolume);
    }

    internal static (int layer, int order) SortingOf(SpriteRenderer r) =>
        r ? (r.sortingLayerID, r.sortingOrder) : (0, 0);
}
