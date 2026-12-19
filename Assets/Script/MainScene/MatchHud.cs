using System.Collections;
using TMPro;
using UnityEngine;

// HUD pertandingan: membaca HP dari ScoreScript lalu memperbarui panel HP dan banner "GOAL!".
// ScoreScript tidak perlu diubah; teks angkanya diarahkan ke HealthPanel.HealthText oleh builder.
public class MatchHud : MonoBehaviour
{
    public ScoreScript Score;
    public AiScript Ai;
    public HealthPanel PlayerPanel;
    public HealthPanel AiPanel;

    [Header("Banner gol")]
    public CanvasGroup GoalBanner;
    public UnityEngine.UI.Image GoalBurst;
    public TMP_Text GoalTitle;
    public TMP_Text GoalSubtitle;
    public Color PlayerColor = new Color(0.91f, 0.35f, 0.29f);
    public Color AiColor = new Color(0.24f, 0.59f, 1f);

    private int lastPlayer = -1, lastAi = -1;
    private Coroutine bannerRoutine;
    private AiScript.Difficulty shownDifficulty = (AiScript.Difficulty)(-1);

    void Start()
    {
        int max = Score ? Score.StartingHealth : 5;
        if (PlayerPanel) PlayerPanel.Build(max);
        if (AiPanel) AiPanel.Build(max);
        HideBanner();
    }

    void OnEnable() { HideBanner(); }

    void Update()
    {
        if (!Score) return;

        // Teks kesulitan hanya diperbarui saat berubah (sebelumnya membuat 2 string baru tiap frame).
        if (AiPanel && AiPanel.SubText && Ai && Ai.CurrentDifficulty != shownDifficulty)
        {
            shownDifficulty = Ai.CurrentDifficulty;
            AiPanel.SubText.text = shownDifficulty.ToString().ToUpperInvariant();
        }

        int p = Score.PlayerHealth, a = Score.AiHealth;
        if (p != lastPlayer)
        {
            bool hit = lastPlayer >= 0 && p < lastPlayer;
            if (PlayerPanel) PlayerPanel.SetHealth(p, hit);
            if (hit) ShowBanner("GOAL!", "AI SCORED", AiColor);
            lastPlayer = p;
        }
        if (a != lastAi)
        {
            bool hit = lastAi >= 0 && a < lastAi;
            if (AiPanel) AiPanel.SetHealth(a, hit);
            if (hit) ShowBanner("GOAL!", "YOU SCORED!", PlayerColor);
            lastAi = a;
        }
    }

    private void ShowBanner(string title, string sub, Color color)
    {
        if (!GoalBanner || !isActiveAndEnabled) return;
        if (GoalTitle) GoalTitle.text = title;
        if (GoalBurst) GoalBurst.color = color;
        if (GoalSubtitle) { GoalSubtitle.text = sub; GoalSubtitle.color = Color.white; }
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(Banner());
    }

    private IEnumerator Banner()
    {
        Transform t = GoalBanner.transform;
        GoalBanner.gameObject.SetActive(true);
        float time = 0f;
        while (time < 0.25f)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / 0.25f);
            GoalBanner.alpha = k;
            float s = Mathf.LerpUnclamped(0.5f, 1f, EaseOutBack(k));
            t.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        time = 0f;
        while (time < 0.9f) { time += Time.unscaledDeltaTime; yield return null; }
        time = 0f;
        while (time < 0.3f)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / 0.3f);
            GoalBanner.alpha = 1f - k;
            float s = 1f + 0.15f * k;
            t.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        HideBanner();
    }

    private void HideBanner()
    {
        if (!GoalBanner) return;
        GoalBanner.alpha = 0f;
        GoalBanner.transform.localScale = Vector3.one;
        GoalBanner.gameObject.SetActive(false);
        bannerRoutine = null;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
