using UnityEngine;
using TMPro;

// Menyimpan darah (HP) pemain dan AI. Sesuai GDD: gol mengurangi darah pihak
// yang kebobolan, dan pertandingan selesai saat darah salah satu pihak habis.
// Nilai baseline mengikuti Balancing Sheet tab "Match Rules".
public class ScoreScript : MonoBehaviour
{
    // Pihak yang mencetak gol.
    public enum Score
    {
        AiScore, PlayerScore
    }

    public TMP_Text AiScoreTxt, PlayerScoreTxt;
    public UiManager uiManager;

    [Header("Darah (Balancing Sheet: Match Rules)")]
    [Min(1)] public int StartingHealth = 5;
    [Min(1)] public int DamagePerGoal = 1;

    private int aiHealth, playerHealth;
    private bool matchOver;

    public int AiHealth => aiHealth;
    public int PlayerHealth => playerHealth;

    private void Start()
    {
        ResetScores();
    }

    // Dipanggil saat gol. whichScore = pihak yang mencetak gol,
    // jadi darah lawannya yang berkurang.
    public void Increment(Score whichScore)
    {
        if (matchOver) return;

        if (whichScore == Score.AiScore)
        {
            playerHealth = Mathf.Max(0, playerHealth - DamagePerGoal);
        }
        else
        {
            aiHealth = Mathf.Max(0, aiHealth - DamagePerGoal);
        }
        UpdateTexts();

        if (playerHealth <= 0)
        {
            matchOver = true;
            uiManager.ShowRestartCanvas(true);
        }
        else if (aiHealth <= 0)
        {
            matchOver = true;
            uiManager.ShowRestartCanvas(false);
        }
    }

    public void ResetScores()
    {
        aiHealth = playerHealth = StartingHealth;
        matchOver = false;
        UpdateTexts();
    }

    private void UpdateTexts()
    {
        AiScoreTxt.text = aiHealth.ToString();
        PlayerScoreTxt.text = playerHealth.ToString();
    }
}
