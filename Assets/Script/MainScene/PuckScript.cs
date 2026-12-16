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
    public AudioManager audioManager;
    private Rigidbody2D rb;
    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        WasGoal = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!WasGoal)
        {
            if (other.tag == "AiGoal")
            {
                ScoreScriptInstance.Increment(ScoreScript.Score.PlayerScore);
                WasGoal = true;
                audioManager.PlayGoal();
                StartCoroutine(ResetPuck(false));
            }
            else if (other.tag == "PlayerGoal")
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
        rb.velocity = rb.position = Vector2.zero;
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
    }
}
