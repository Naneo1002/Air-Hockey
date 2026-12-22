using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PuckScript : MonoBehaviour
{

    public ScoreScript ScoreScriptInstance;
    public static bool WasGoal { get; private set; }
    [Header("Balancing Sheet: Puck & Collision")]
    [Tooltip("Kecepatan maksimum puck (unit/detik).")]
    public float MaxSpeed = 12f;
    [Tooltip("Kecepatan minimum puck saat sedang bergerak (unit/detik).")]
    public float MinSpeed = 3f;
    [Tooltip("Kecepatan minimum puck menjauhi dinding setelah memantul (unit/detik). Mencegah puck menempel dan meluncur di sepanjang dinding.")]
    public float MinWallBounceSpeed = 2.5f;
    [Tooltip("Bounciness dinding jika collider dinding tidak punya Physics Material 2D.")]
    public float DefaultWallBounciness = 0.85f;
    public AudioManager audioManager;
    private Rigidbody2D rb;
    private Vector2 lastVelocity;
    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        // Interpolasi visual saja (tidak mengubah fisika/pantulan): puck tampak halus di layar > 100 Hz.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        WasGoal = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!WasGoal)
        {
            if (other.CompareTag("AiGoal"))
            {
                ScoreScriptInstance.Increment(ScoreScript.Score.PlayerScore);
                WasGoal = true;
                audioManager.PlayGoal();
                StartCoroutine(ResetPuck(false));
            }
            else if (other.CompareTag("PlayerGoal"))
            {
                ScoreScriptInstance.Increment(ScoreScript.Score.AiScore);
                WasGoal = true;
                audioManager.PlayGoal();
                StartCoroutine(ResetPuck(true));
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        audioManager.PlayPuckCollision();
        if (IsWall(collision))
        {
            BounceOffWall(collision, true);
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        // Puck yang masih menyentuh dinding (misalnya ditekan striker ke dinding) didorong keluar.
        if (IsWall(collision))
        {
            BounceOffWall(collision, false);
        }
    }

    // Dinding = collider padat yang bukan striker pemain atau AI (termasuk bumper).
    private static bool IsWall(Collision2D collision)
    {
        GameObject other = collision.gameObject;
        return !collision.collider.isTrigger
            && !other.TryGetComponent<PlayerMovement>(out _)
            && !other.TryGetComponent<AiScript>(out _);
    }

    private void BounceOffWall(Collision2D collision, bool isFirstContact)
    {
        if (WasGoal || collision.contactCount == 0) return;

        ContactPoint2D contact = collision.GetContact(0);
        Vector2 normal = contact.normal;
        // Pastikan normal mengarah dari dinding ke puck.
        if (Vector2.Dot(normal, rb.position - contact.point) < 0f)
        {
            normal = -normal;
        }

        Vector2 velocity = rb.velocity;
        if (isFirstContact)
        {
            // Pantulan manual dari kecepatan sebelum tumbukan, karena Unity tidak memantulkan
            // tumbukan pelan (di bawah Velocity Threshold) sehingga puck meluncur di dinding.
            float incoming = Vector2.Dot(lastVelocity, normal);
            if (incoming < 0f)
            {
                PhysicsMaterial2D material = collision.collider.sharedMaterial;
                float bounciness = material != null ? material.bounciness : DefaultWallBounciness;
                Vector2 tangent = lastVelocity - incoming * normal;
                velocity = tangent + normal * (-incoming * bounciness);
            }
        }

        float outward = Vector2.Dot(velocity, normal);
        if (outward < MinWallBounceSpeed)
        {
            velocity += normal * (MinWallBounceSpeed - outward);
        }
        rb.velocity = Vector2.ClampMagnitude(velocity, MaxSpeed);
        lastVelocity = rb.velocity;
    }

    private IEnumerator ResetPuck(bool didAiScore)
    {
        yield return new WaitForSecondsRealtime(1);
        WasGoal = false;
        rb.velocity = rb.position = Vector2.zero;
        if (didAiScore)
        {
            rb.position = new Vector2(0, -1);
        } else
        {
            rb.position = new Vector2(0, 1);
        }
    }

    public void CenterPuck()
    {
        // Batalkan ResetPuck dari gol terakhir supaya tidak memindah puck lagi saat hitung mundur.
        StopAllCoroutines();
        WasGoal = false;
        rb.velocity = rb.position = Vector2.zero;
        // Transform ikut dipindah: rb.position baru dipakai ke Transform setelah langkah fisika,
        // padahal MatchCountdown langsung mematikan simulasi puck (simulated = false) saat REMATCH.
        // Begitu simulasi hidup lagi, Unity memakai posisi Transform, sehingga puck kembali ke
        // posisi lamanya (di dalam gawang).
        transform.position = new Vector3(0f, 0f, transform.position.z);
        lastVelocity = Vector2.zero;
    }

    private void FixedUpdate()
    {
        Vector2 velocity = Vector2.ClampMagnitude(rb.velocity, MaxSpeed);
        float speed = velocity.magnitude;
        // Puck yang diam setelah reset dibiarkan diam; puck yang sedang bergerak tidak boleh terlalu lambat.
        if (!WasGoal && speed > 0.01f && speed < MinSpeed)
        {
            velocity = velocity / speed * MinSpeed;
        }
        rb.velocity = velocity;
        lastVelocity = velocity;
    }
}
