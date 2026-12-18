using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Layar VICTORY / DEFEAT di akhir pertandingan.
// Builder mengarahkan UiManager.CanvasRestart ke objek ini, jadi layar ini muncul otomatis saat
// HP salah satu pihak habis (UiManager.ShowRestartCanvas). ScoreScript dan UiManager tidak diubah.
// Semua animasi memakai unscaled time karena UiManager menghentikan waktu (Time.timeScale = 0).
public class ResultScreen : MonoBehaviour
{
    [Header("Referensi gameplay")]
    public UiManager Ui;
    public ScoreScript Score;
    public AiScript Ai;
    public MatchClock Clock;

    [Header("Root")]
    public CanvasGroup Group;

    [Header("Judul")]
    public GameObject VictoryFx;   // sinar + glow + confetti (juga dipakai sebagai UiManager.WinTxt)
    public GameObject DefeatFx;    // vignette merah (juga dipakai sebagai UiManager.LoseTxt)
    public RectTransform Rays;
    public RectTransform Glow;
    public UiBurst Confetti;
    public TMP_Text Title;
    public Image Ribbon;
    public TMP_Text Subtitle;

    [Header("Kartu skor")]
    public RectTransform Card;
    public TMP_Text ScoreText;
    public RectTransform PlayerHearts;
    public RectTransform AiHearts;

    [Header("Statistik")]
    public RectTransform[] Chips;
    public TMP_Text TimeValue;
    public TMP_Text StreakLabel;
    public TMP_Text StreakValue;
    public TMP_Text RecordLabel;
    public TMP_Text RecordValue;
    public RectTransform Badge;
    public TMP_Text BadgeText;

    [Header("Tombol")]
    public Button MenuButton;
    public Button RematchButton;
    public Button NextButton;
    public TMP_Text NextLabel;
    public Vector2 MenuPos = new Vector2(-390f, -360f);
    public Vector2 RematchPos = new Vector2(0f, -360f);
    public Vector2 NextPos = new Vector2(430f, -360f);
    public Vector2 MenuPosNoNext = new Vector2(-210f, -360f);
    public Vector2 RematchPosNoNext = new Vector2(180f, -360f);

    [Header("Warna")]
    public Color VictoryColor = new Color(1f, 0.81f, 0.25f);
    public Color DefeatColor = new Color(0.91f, 0.35f, 0.29f);
    public Color VictoryRibbon = new Color(0.24f, 0.78f, 0.88f);
    public Color DefeatRibbon = new Color(0.23f, 0.28f, 0.4f);
    public Color PlayerColor = new Color(0.91f, 0.35f, 0.29f);
    public Color AiColor = new Color(0.24f, 0.59f, 1f);
    public Color EmptyHeart = new Color(0.16f, 0.22f, 0.36f);

    // ---- urutan animasi (detik) ----
    private const float IntroEnd = 1.8f;

    private readonly List<Image> playerHearts = new List<Image>();
    private readonly List<Image> aiHearts = new List<Image>();
    private CanvasGroup cardGroup, badgeGroup;
    private CanvasGroup[] chipGroups, buttonGroups;
    private Vector2 cardBase;
    private Vector2[] chipBase;
    private Button[] buttons;
    private Vector2[] buttonTargets;

    private bool won, showNext, showBadge, ready, initialized;
    private int playerHp, aiHp, playerGoals, aiGoals, shownA = -1, shownB = -1;
    private AiScript.Difficulty difficulty;
    private float idleStart;
    private Coroutine intro;

    void Awake() { Init(); }

    private void Init()
    {
        if (initialized) return;
        initialized = true;
        if (!Group) Group = GetComponent<CanvasGroup>();
        if (Card) { cardBase = Card.anchoredPosition; cardGroup = GroupOf(Card); }
        if (Badge) badgeGroup = GroupOf(Badge);

        int n = Chips != null ? Chips.Length : 0;
        chipGroups = new CanvasGroup[n];
        chipBase = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            if (!Chips[i]) continue;
            chipGroups[i] = GroupOf(Chips[i]);
            chipBase[i] = Chips[i].anchoredPosition;
        }

        buttons = new[] { MenuButton, RematchButton, NextButton };
        buttonGroups = new CanvasGroup[buttons.Length];
        buttonTargets = new Vector2[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i]) buttonGroups[i] = GroupOf(buttons[i].transform);
    }

    void OnEnable()
    {
        if (!Application.isPlaying) return;
        Init();

        int max = Score ? Score.StartingHealth : 5;
        int dmg = Score ? Mathf.Max(1, Score.DamagePerGoal) : 1;
        playerHp = Score ? Score.PlayerHealth : max;
        aiHp = Score ? Score.AiHealth : 0;
        won = playerHp > 0;
        playerGoals = Mathf.CeilToInt((max - aiHp) / (float)dmg);
        aiGoals = Mathf.CeilToInt((max - playerHp) / (float)dmg);
        difficulty = Ai ? Ai.CurrentDifficulty : GameSettings.Difficulty;
        string diffName = difficulty.ToString().ToUpperInvariant();

        var r = GameStats.Record(won, difficulty, Clock ? Clock.Elapsed : 0f);
        bool flawless = won && playerHp >= max;

        // Judul + pita
        if (VictoryFx) VictoryFx.SetActive(won);
        if (DefeatFx) DefeatFx.SetActive(!won);
        if (Title) { Title.text = won ? "VICTORY!" : "DEFEAT"; Title.color = won ? VictoryColor : DefeatColor; }
        if (Ribbon) Ribbon.color = won ? VictoryRibbon : DefeatRibbon;
        if (Subtitle)
        {
            if (flawless) Subtitle.text = "FLAWLESS! THE " + diffName + " AI NEVER SCORED";
            else if (won && difficulty == AiScript.Difficulty.Elite) Subtitle.text = "YOU CONQUERED THE ELITE AI!";
            else if (won) Subtitle.text = "YOU BEAT THE " + diffName + " AI!";
            else Subtitle.text = "THE " + diffName + " AI WINS THIS ROUND";
        }

        // Hati sisa HP
        BuildHearts(PlayerHearts, playerHearts, max, PlayerColor);
        BuildHearts(AiHearts, aiHearts, max, AiColor);
        shownA = shownB = -1;

        // Statistik
        if (TimeValue) TimeValue.text = GameStats.FormatTime(r.Time);
        if (StreakLabel) StreakLabel.text = won ? "WIN STREAK" : "BEST STREAK";
        if (StreakValue) StreakValue.text = (won ? r.Streak : r.BestStreak).ToString();
        if (RecordLabel) RecordLabel.text = "VS " + diffName;
        if (RecordValue) RecordValue.text = GameStats.FormatRecord(r.Wins, r.Losses);

        string badge = null;
        if (won && r.FirstClear) badge = "FIRST CLEAR!";
        else if (won && r.NewBestTime) badge = "NEW BEST TIME!";
        else if (flawless) badge = "PERFECT!";
        else if (!won && aiHp <= dmg) badge = "SO CLOSE!";
        showBadge = badge != null && Badge;
        if (Badge) Badge.gameObject.SetActive(showBadge);
        if (BadgeText && badge != null) BadgeText.text = badge;

        // Tombol: NEXT hanya muncul setelah menang dan masih ada AI yang lebih sulit
        showNext = won && difficulty != AiScript.Difficulty.Elite && NextButton;
        if (NextButton) NextButton.gameObject.SetActive(showNext);
        if (NextLabel && showNext) NextLabel.text = "NEXT: " + ((AiScript.Difficulty)((int)difficulty + 1)).ToString().ToUpperInvariant();
        buttonTargets[0] = showNext ? MenuPos : MenuPosNoNext;
        buttonTargets[1] = showNext ? RematchPos : RematchPosNoNext;
        buttonTargets[2] = NextPos;

        ready = false;
        if (Group) { Group.interactable = false; Group.blocksRaycasts = true; }
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        Pose(0f);
        intro = StartCoroutine(Intro());
    }

    void OnDisable()
    {
        if (intro != null) { StopCoroutine(intro); intro = null; }
        ready = false;
    }

    void Update()
    {
        if (!ready || !Title) return;
        // Judul bergerak pelan setelah animasi masuk selesai.
        float s = 1f + 0.025f * Mathf.Sin((Time.unscaledTime - idleStart) * 2.6f);
        Title.rectTransform.localScale = new Vector3(s, s, 1f);
    }

    // ---------- Dipanggil dari tombol ----------

    public void Rematch()
    {
        if (!ready || !Ui) return;
        ready = false;
        Ui.RestartGame();
    }

    public void NextDifficulty()
    {
        if (!ready || !Ui) return;
        ready = false;
        var next = (AiScript.Difficulty)Mathf.Min((int)difficulty + 1, (int)AiScript.Difficulty.Elite);
        GameSettings.Difficulty = next;
        GameSettings.Save();
        foreach (var ai in FindObjectsByType<AiScript>(FindObjectsSortMode.None)) ai.CurrentDifficulty = next;
        Ui.RestartGame();
    }

    public void BackToMenu()
    {
        if (!ready || !Ui) return;
        ready = false;
        Ui.BackToMenu();
    }

    // ---------- Animasi ----------

    private IEnumerator Intro()
    {
        float t = 0f;
        bool confetti = false;
        while (t < IntroEnd)
        {
            yield return null;
            t += Time.unscaledDeltaTime;
            // Klik / tombol apa saja melewati animasi.
            if (t > 0.3f && Input.anyKeyDown) t = IntroEnd;
            if (!confetti && won && t >= 0.15f && Confetti) { Confetti.Play(); confetti = true; }
            Pose(Mathf.Min(t, IntroEnd));
        }

        intro = null;
        ready = true;
        idleStart = Time.unscaledTime;
        if (Group) { Group.interactable = true; Group.blocksRaycasts = true; }
        Button first = showNext ? NextButton : RematchButton;
        if (first && EventSystem.current) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    // Seluruh tampilan dihitung dari waktu t, jadi animasi bisa dilompati kapan saja.
    private void Pose(float t)
    {
        if (Group) Group.alpha = Mathf.Clamp01(t / 0.2f);

        float p = Seg(t, 0.05f, 0.4f);
        if (Title)
        {
            float s = Mathf.LerpUnclamped(2.2f, 1f, EaseOutBack(p));
            Title.rectTransform.localScale = new Vector3(s, s, 1f);
            Title.alpha = Mathf.Clamp01(p * 3f);
        }

        p = EaseOutCubic(Seg(t, 0.1f, 0.6f));
        if (Rays) Rays.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, p);
        if (Glow) Glow.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, p);

        p = Seg(t, 0.35f, 0.3f);
        if (Ribbon) Ribbon.rectTransform.localScale = new Vector3(Mathf.Max(0.001f, EaseOutBack(p)), 1f, 1f);

        p = Seg(t, 0.5f, 0.35f);
        if (Card) Card.anchoredPosition = cardBase + new Vector2(0f, -70f * (1f - EaseOutCubic(p)));
        if (cardGroup) cardGroup.alpha = Mathf.Clamp01(p * 2f);

        p = Seg(t, 0.7f, 0.5f);
        int a = Mathf.RoundToInt(playerGoals * EaseOutCubic(p)), b = Mathf.RoundToInt(aiGoals * EaseOutCubic(p));
        if (ScoreText && (a != shownA || b != shownB)) { ScoreText.text = a + " : " + b; shownA = a; shownB = b; }

        PoseHearts(playerHearts, playerHp, PlayerColor, t);
        PoseHearts(aiHearts, aiHp, AiColor, t);

        if (Chips != null)
            for (int i = 0; i < Chips.Length; i++)
            {
                if (!Chips[i]) continue;
                p = Seg(t, 1.0f + i * 0.08f, 0.3f);
                Chips[i].anchoredPosition = chipBase[i] + new Vector2(0f, -40f * (1f - EaseOutCubic(p)));
                if (chipGroups[i]) chipGroups[i].alpha = Mathf.Clamp01(p * 2f);
            }

        for (int i = 0; i < buttons.Length; i++)
        {
            if (!buttons[i]) continue;
            p = Seg(t, 1.2f + i * 0.08f, 0.35f);
            ((RectTransform)buttons[i].transform).anchoredPosition = buttonTargets[i] + new Vector2(0f, -60f * (1f - EaseOutBack(p)));
            if (buttonGroups[i]) buttonGroups[i].alpha = Mathf.Clamp01(p * 2f);
        }

        if (showBadge)
        {
            p = Seg(t, 1.45f, 0.3f);
            float s = Mathf.LerpUnclamped(2.4f, 1f, EaseOutBack(p));
            Badge.localScale = new Vector3(s, s, 1f);
            if (badgeGroup) badgeGroup.alpha = Mathf.Clamp01(p * 4f);
        }
    }

    private void PoseHearts(List<Image> hearts, int health, Color full, float t)
    {
        for (int i = 0; i < hearts.Count; i++)
        {
            bool filled = i < health;
            float p = filled ? Seg(t, 0.75f + i * 0.07f, 0.3f) : 1f;
            hearts[i].color = filled && p > 0f ? full : EmptyHeart;
            float s = filled && p > 0f && p < 1f ? 1f + 0.45f * Mathf.Sin(p * Mathf.PI) : 1f;
            hearts[i].rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }

    // Satu hati template (anak pertama container) diperbanyak sesuai StartingHealth.
    private static void BuildHearts(RectTransform container, List<Image> list, int count, Color color)
    {
        list.Clear();
        if (!container || container.childCount == 0) return;
        var template = container.GetChild(0).GetComponent<Image>();
        if (!template) return;
        for (int i = container.childCount - 1; i >= 1; i--) Destroy(container.GetChild(i).gameObject);
        template.gameObject.SetActive(true);
        list.Add(template);
        count = Mathf.Clamp(count, 1, 10);
        for (int i = 1; i < count; i++)
        {
            var h = Instantiate(template, container);
            h.name = "Heart" + i;
            list.Add(h);
        }
        foreach (var h in list) h.color = color;
    }

    private static CanvasGroup GroupOf(Transform t)
    {
        var g = t.GetComponent<CanvasGroup>();
        return g ? g : t.gameObject.AddComponent<CanvasGroup>();
    }

    private static float Seg(float t, float start, float duration) => Mathf.Clamp01((t - start) / duration);
    private static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
