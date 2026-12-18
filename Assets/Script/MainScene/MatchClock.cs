using UnityEngine;

// Menghitung lama pertandingan untuk layar hasil (TIME / best time).
// Memakai Time.deltaTime, jadi otomatis berhenti saat pertandingan selesai (Time.timeScale = 0).
// Reset sendiri saat HP kembali penuh (REMATCH / NEXT), jadi ScoreScript tidak perlu diubah.
public class MatchClock : MonoBehaviour
{
    public ScoreScript Score;

    public float Elapsed { get; private set; }

    private int lastTotal = -1;

    void Update()
    {
        if (Score)
        {
            int total = Score.PlayerHealth + Score.AiHealth;
            if (lastTotal >= 0 && total > lastTotal) Elapsed = 0f; // HP naik = pertandingan baru
            lastTotal = total;
        }
        Elapsed += Time.deltaTime;
    }
}
