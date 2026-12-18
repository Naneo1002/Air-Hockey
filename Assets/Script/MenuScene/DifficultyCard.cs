using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Kartu pilihan lawan AI (Rookie / Tactical / Elite) di layar SELECT DIFFICULTY.
// Nilai bar hanya untuk tampilan; angka gameplay sebenarnya ada di AiScript (Balancing Sheet).
public class DifficultyCard : MonoBehaviour
{
    public AiScript.Difficulty Difficulty;

    [Header("Visual")]
    public GameObject SelectedFrame;
    public Image Glow;
    public CanvasGroup Group;
    [Range(0f, 1f)] public float UnselectedAlpha = 0.72f;

    [Header("Stat bar (0-1, hanya tampilan)")]
    public RectTransform SpeedFill;
    public RectTransform ReactionFill;
    public RectTransform AccuracyFill;
    [Range(0f, 1f)] public float Speed = 0.5f;
    [Range(0f, 1f)] public float Reaction = 0.5f;
    [Range(0f, 1f)] public float Accuracy = 0.5f;

    [Header("Rekor (GameStats)")]
    public TMP_Text RecordText;
    public GameObject ClearedBadge;

    private bool isSelected;
    private float shown; // animasi isi bar

    void OnEnable()
    {
        shown = 0f;
        RefreshRecord();
    }

    public void RefreshRecord()
    {
        int wins = GameStats.Wins(Difficulty), losses = GameStats.Losses(Difficulty);
        if (RecordText)
        {
            if (wins + losses == 0) RecordText.text = "NOT PLAYED YET";
            else
            {
                string best = GameStats.BestTime(Difficulty) > 0f ? "   BEST " + GameStats.FormatTime(GameStats.BestTime(Difficulty)) : "";
                RecordText.text = GameStats.FormatRecord(wins, losses) + best;
            }
        }
        if (ClearedBadge) ClearedBadge.SetActive(wins > 0);
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (SelectedFrame) SelectedFrame.SetActive(selected);
        if (Glow) Glow.gameObject.SetActive(selected);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        shown = Mathf.MoveTowards(shown, 1f, dt * 2.2f);
        float k = 1f - Mathf.Pow(1f - shown, 3f);
        SetFill(SpeedFill, Speed * k);
        SetFill(ReactionFill, Reaction * k);
        SetFill(AccuracyFill, Accuracy * k);

        if (Group) Group.alpha = Mathf.MoveTowards(Group.alpha, isSelected ? 1f : UnselectedAlpha, dt * 4f);
        if (Glow && isSelected)
        {
            Color c = Glow.color;
            c.a = 0.45f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f);
            Glow.color = c;
        }
    }

    private static void SetFill(RectTransform fill, float v)
    {
        if (!fill) return;
        Vector2 max = fill.anchorMax;
        max.x = Mathf.Clamp01(v);
        fill.anchorMax = max;
    }
}
