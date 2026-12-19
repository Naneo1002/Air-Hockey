using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Hitung mundur di awal pertandingan: GET READY! -> 3 -> 2 -> 1 -> GO!
// - Selama hitung mundur puck dan AI ditahan, tapi striker pemain tetap bisa digerakkan
//   untuk bersiap (tidak bisa menyentuh puck sebelum GO).
// - Berjalan otomatis saat scene dimuat dan setiap REMATCH / NEXT (HP kembali penuh),
//   jadi ScoreScript, UiManager, PuckScript, AiScript dan PlayerMovement tidak perlu diubah.
// - Semua animasi memakai unscaled time.
// Disusun oleh Rift Hockey > Build Match Countdown (atau Build All UI).
[DefaultExecutionOrder(100)] // setelah Start() milik ScoreScript / AiScript / PlayerMovement
public class MatchCountdown : MonoBehaviour
{
    // true selama hitung mundur (dipakai MatchClock supaya waktu tunggu tidak dihitung).
    public static bool Active { get; private set; }

    [Header("Gameplay (diisi builder)")]
    public ScoreScript Score;
    public UiManager Ui;
    public AiScript Ai;
    public Rigidbody2D Puck;
    public PlayerMovement Player;

    [Header("Tampilan")]
    public CanvasGroup Group;
    public TMP_Text Number;
    public TMP_Text Subtitle;
    public Image Glow;
    public Image Dim;
    public string IntroText = "GET READY!";
    public Color IntroColor = Color.white;
    [Tooltip("Warna angka, urut dari angka terbesar (3, 2, 1).")]
    public Color[] NumberColors =
    {
        new Color(0.91f, 0.35f, 0.29f),
        new Color(1f, 0.62f, 0.25f),
        new Color(1f, 0.81f, 0.25f),
    };
    public string GoText = "GO!";
    public Color GoColor = new Color(0.36f, 0.82f, 0.48f);
    public float IntroSize = 100f;
    public float NumberSize = 230f;
    public float GoSize = 210f;
    [Range(0f, 0.6f)] public float DimAlpha = 0.3f;

    [Header("Waktu (detik)")]
    [Range(0, 5)] public int CountFrom = 3;
    public float IntroDuration = 0.9f;
    public float StepDuration = 0.8f;
    public float GoDuration = 0.7f;

    [Header("Suara")]
    public AudioSource Source;
    public AudioClip Beep;
    public AudioClip Go;
    [Range(0f, 1f)] public float BeepVolume = 0.6f;
    [Range(0.5f, 3f)] public float BeepPitch = 2f;
    [Range(0f, 1f)] public float GoVolume = 0.8f;

    [Header("Striker pemain")]
    [Tooltip("Striker pemain boleh bergerak selama hitung mundur, tapi tidak bisa menyentuh puck sebelum GO.")]
    public bool KeepStrikerOffPuck = true;

    private Canvas canvas;
    private bool running, frozen;
    private bool aiWasEnabled = true, puckWasSimulated = true;
    private int seg, lastTotal = -1;
    private float segT;

    private Rigidbody2D playerRb;
    private Camera cam;
    private Boundary bounds;
    private bool hasBounds;
    private float keepOut;

    private int SegmentCount => CountFrom + 2; // GET READY, angka-angka, GO

    void Awake()
    {
        canvas = GetComponent<Canvas>();
        if (Source)
        {
            Source.playOnAwake = false;
            Source.ignoreListenerPause = true;
        }
        Hide();
    }

    void Start()
    {
        if (Player)
        {
            playerRb = Player.GetComponent<Rigidbody2D>();
            Transform h = Player.BoundaryHolder;
            if (h && h.childCount >= 4)
            {
                bounds = new Boundary(h.GetChild(0).position.y, h.GetChild(1).position.y,
                                      h.GetChild(2).position.x, h.GetChild(3).position.x);
                hasBounds = true;
            }
        }
        cam = Camera.main;
        keepOut = Radius(Puck) + Radius(playerRb) + 0.05f;

        if (Score) lastTotal = Score.PlayerHealth + Score.AiHealth;
        Begin();
    }

    void OnDisable()
    {
        if (running || frozen) Finish();
    }

    // Mulai hitung mundur (otomatis saat scene dimuat dan saat REMATCH / NEXT).
    public void Begin()
    {
        if (!isActiveAndEnabled) return;
        running = true;
        Freeze(true);
        if (canvas) canvas.enabled = true;
        if (Group) Group.alpha = 1f;
        if (Subtitle)
        {
            var aiSkill = Ai ? Ai.GetComponent<CharacterSkill>() : null;
            Subtitle.text = !Ai ? "" : aiSkill
                ? "VS " + aiSkill.Info.Name + " - " + Ai.CurrentDifficulty.ToString().ToUpperInvariant() + " AI"
                : "VS " + Ai.CurrentDifficulty.ToString().ToUpperInvariant() + " AI";
        }
        segT = 0f;
        Enter(0);
        if (running) Pose(seg, 0f);
    }

    void Update()
    {
        // REMATCH / NEXT memanggil UiManager.RestartGame yang mengisi HP kembali penuh: pertandingan baru.
        if (Score)
        {
            int total = Score.PlayerHealth + Score.AiHealth;
            if (lastTotal >= 0 && total > lastTotal) Begin();
            lastTotal = total;
        }
        if (!running) return;

        // Pertandingan selesai di tengah hitung mundur (misalnya lewat menu tes): hentikan saja.
        if (Ui && Ui.CanvasRestart && Ui.CanvasRestart.activeInHierarchy)
        {
            Finish();
            return;
        }

        // Dibatasi supaya frame pertama setelah loading (bisa > 0,5 detik) tidak melompati angka.
        segT += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        while (running && segT >= Length(seg))
        {
            segT -= Length(seg);
            Enter(seg + 1);
        }
        if (running) Pose(seg, segT);
    }

    void FixedUpdate()
    {
        // Jalan setelah PlayerMovement (DefaultExecutionOrder 100): kalau striker akan masuk ke
        // area puck, tujuannya didorong ke tepi area itu. MovePosition terakhir yang dipakai.
        if (!frozen || !KeepStrikerOffPuck || !playerRb || !Puck || !cam || !hasBounds) return;
        Vector2 center = Puck.transform.position;
        Vector2 target = Clamp(cam.ScreenToWorldPoint(Input.mousePosition));
        Vector2 d = target - center;
        if (d.sqrMagnitude >= keepOut * keepOut) return;
        if (d.sqrMagnitude < 0.0001f) d = Vector2.down;
        playerRb.MovePosition(Clamp(center + d.normalized * keepOut));
    }

    // ---------- Alur ----------

    private float Length(int s)
    {
        if (s <= 0) return IntroDuration;
        return s <= CountFrom ? StepDuration : GoDuration;
    }

    private void Enter(int s)
    {
        seg = s;
        if (s >= SegmentCount)
        {
            Finish();
            return;
        }

        if (s == 0)
        {
            Show(IntroText, IntroColor, IntroSize);
        }
        else if (s <= CountFrom)
        {
            int n = CountFrom - s + 1;
            Show(n.ToString(), NumberColor(n), NumberSize);
            PlaySfx(Beep, BeepVolume, BeepPitch);
        }
        else
        {
            Show(GoText, GoColor, GoSize);
            Freeze(false); // pertandingan dimulai tepat saat GO! muncul
            PlaySfx(Go, GoVolume, 1f);
        }
    }

    private void Finish()
    {
        running = false;
        Freeze(false);
        Hide();
    }

    private void Hide()
    {
        if (Group) Group.alpha = 0f;
        if (canvas) canvas.enabled = false;
    }

    // Tahan puck dan AI. Striker pemain tidak ditahan.
    private void Freeze(bool on)
    {
        if (frozen == on) return;
        frozen = on;
        Active = on;
        if (Ai)
        {
            if (on) aiWasEnabled = Ai.enabled;
            Ai.enabled = !on && aiWasEnabled;
        }
        if (Puck)
        {
            if (on) puckWasSimulated = Puck.simulated;
            Puck.velocity = Vector2.zero;
            Puck.angularVelocity = 0f;
            Puck.simulated = !on && puckWasSimulated;
        }
    }

    // ---------- Tampilan ----------

    private Color NumberColor(int n)
    {
        if (NumberColors == null || NumberColors.Length == 0) return Color.white;
        int i = Mathf.Clamp(CountFrom - n, 0, NumberColors.Length - 1);
        return NumberColors[i];
    }

    private void Show(string text, Color color, float size)
    {
        if (Number)
        {
            Number.text = text;
            Number.color = color;
            Number.fontSize = size;
        }
        if (Glow) Glow.color = new Color(color.r, color.g, color.b, 0f);
    }

    private void Pose(int s, float t)
    {
        float len = Mathf.Max(0.01f, Length(s));
        bool intro = s == 0;
        bool go = s == SegmentCount - 1;
        float popIn = go ? 0.3f : 0.25f;
        float popOut = go ? 0.3f : 0.15f;
        float from = intro ? 0.6f : (go ? 2f : 1.8f);

        float scale = 1f, alpha = 1f;
        if (t < popIn)
        {
            float k = t / popIn;
            scale = Mathf.LerpUnclamped(from, 1f, EaseOutBack(k));
            alpha = k;
        }
        else if (t > len - popOut)
        {
            float k = Mathf.Clamp01((t - (len - popOut)) / popOut);
            scale = go ? 1f + 0.5f * k : 1f - 0.2f * k;
            alpha = 1f - k;
        }
        if (Number)
        {
            Number.rectTransform.localScale = new Vector3(scale, scale, 1f);
            Number.alpha = alpha;
        }

        float p = Mathf.Clamp01(t / len);
        if (Glow)
        {
            float g = 0.6f + (go ? 1.4f : 0.6f) * p;
            Glow.rectTransform.localScale = new Vector3(g, g, 1f);
            Color c = Glow.color;
            c.a = (intro ? 0.3f : 0.6f) * (1f - p);
            Glow.color = c;
        }

        float fadeIn = Mathf.Clamp01(t / 0.25f);
        if (Subtitle) Subtitle.alpha = go ? 1f - fadeIn : (intro ? fadeIn : 1f);
        if (Dim)
        {
            Color c = Dim.color;
            c.a = DimAlpha * (go ? 1f - fadeIn : (intro ? fadeIn : 1f));
            Dim.color = c;
        }
    }

    private void PlaySfx(AudioClip clip, float volume, float pitch)
    {
        if (!Source || !clip) return;
        Source.pitch = pitch;
        Source.PlayOneShot(clip, volume);
    }

    // ---------- Bantuan ----------

    private Vector2 Clamp(Vector2 p)
    {
        return new Vector2(Mathf.Clamp(p.x, bounds.Left, bounds.Right),
                           Mathf.Clamp(p.y, bounds.Down, bounds.Up));
    }

    private static float Radius(Rigidbody2D rb)
    {
        var c = rb ? rb.GetComponent<CircleCollider2D>() : null;
        if (!c) return 0.4f;
        Vector3 s = c.transform.lossyScale;
        return c.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y));
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
