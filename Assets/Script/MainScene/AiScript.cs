using UnityEngine;

// AI striker dengan profil kesulitan dari Balancing Sheet tab "AI Profiles".
// Catatan: FSM DEFEND_INTERCEPT / ATTACK penuh belum dibuat; perilaku masih dua cabang
// (bertahan saat puck di sisi pemain, mengejar saat puck di area AI).
public class AiScript : MonoBehaviour
{
    public enum Difficulty { Rookie, Tactical, Elite }

    [System.Serializable]
    public struct DifficultyProfile
    {
        [Tooltip("Kecepatan gerak (unit/detik).")] public float MoveSpeed;
        [Tooltip("Jeda sebelum AI merespons posisi puck yang baru (detik).")] public float ReactionTime;
        [Tooltip("Akurasi prediksi 0-1. Error posisi X = ±(1 - akurasi) × MaxAimError.")]
        [Range(0f, 1f)] public float PredictionAccuracy;
    }

    [Header("Profil kesulitan (Balancing Sheet: AI Profiles)")]
    public Difficulty CurrentDifficulty = Difficulty.Tactical;
    public DifficultyProfile Rookie = new DifficultyProfile { MoveSpeed = 6f, ReactionTime = 0.45f, PredictionAccuracy = 0.60f };
    public DifficultyProfile Tactical = new DifficultyProfile { MoveSpeed = 7.5f, ReactionTime = 0.30f, PredictionAccuracy = 0.80f };
    public DifficultyProfile Elite = new DifficultyProfile { MoveSpeed = 9f, ReactionTime = 0.18f, PredictionAccuracy = 0.95f };
    [Tooltip("Error posisi X maksimum saat akurasi 0 (unit).")]
    public float MaxAimError = 2.5f;

    private Rigidbody2D rb;
    private Vector2 startingPosition;
    public Rigidbody2D Puck;
    public Transform PlayerBoundaryHolder;
    private Boundary playerBoundary;
    public Transform PuckBoundaryHolder;
    private Boundary puckBoundary;
    private Vector2 targetPosition;
    private float reactionTimer;
    private float aimErrorX;
    private bool wasPuckInAiArea;
    private CharacterSkill skill; // terkena stun Volt -> AI diam

    public DifficultyProfile ActiveProfile
    {
        get
        {
            switch (CurrentDifficulty)
            {
                case Difficulty.Rookie: return Rookie;
                case Difficulty.Elite: return Elite;
                default: return Tactical;
            }
        }
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        // Fisika jalan 100 Hz (PerformanceSettings); interpolasi membuat gerak AI halus di monitor 120/144 Hz.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        skill = GetComponent<CharacterSkill>();
        startingPosition = rb.position;
        targetPosition = startingPosition;

        playerBoundary = new Boundary(
            PlayerBoundaryHolder.GetChild(0).position.y,
            PlayerBoundaryHolder.GetChild(1).position.y,
            PlayerBoundaryHolder.GetChild(2).position.x,
            PlayerBoundaryHolder.GetChild(3).position.x);

        puckBoundary = new Boundary(
            PuckBoundaryHolder.GetChild(0).position.y,
            PuckBoundaryHolder.GetChild(1).position.y,
            PuckBoundaryHolder.GetChild(2).position.x,
            PuckBoundaryHolder.GetChild(3).position.x);
    }

    private void FixedUpdate()
    {
        if (PuckScript.WasGoal) return;
        if (skill && skill.IsStunned) return;

        DifficultyProfile profile = ActiveProfile;
        bool puckInAiArea = Puck.position.y >= puckBoundary.Down;

        // Saat puck berpindah sisi, AI menunggu sesuai waktu reaksi lalu memilih error bidikan baru.
        if (puckInAiArea != wasPuckInAiArea)
        {
            wasPuckInAiArea = puckInAiArea;
            reactionTimer = profile.ReactionTime;
            aimErrorX = Random.Range(-1f, 1f) * (1f - profile.PredictionAccuracy) * MaxAimError;
        }

        if (reactionTimer > 0f)
        {
            reactionTimer -= Time.fixedDeltaTime;
        }
        else if (!puckInAiArea)
        {
            // Bertahan: jaga garis gawang, ikuti posisi X puck.
            targetPosition = new Vector2(
                Mathf.Clamp(Puck.position.x + aimErrorX, playerBoundary.Left, playerBoundary.Right),
                startingPosition.y);
        }
        else
        {
            // Menyerang: kejar puck di area AI.
            targetPosition = new Vector2(
                Mathf.Clamp(Puck.position.x + aimErrorX, playerBoundary.Left, playerBoundary.Right),
                Mathf.Clamp(Puck.position.y, playerBoundary.Down, playerBoundary.Up));
        }

        rb.MovePosition(Vector2.MoveTowards(rb.position, targetPosition, profile.MoveSpeed * Time.fixedDeltaTime));
    }

    public void ResetPosition()
    {
        rb.position = startingPosition;
        targetPosition = startingPosition;
        reactionTimer = 0f;
    }
}
