using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Panel komik di samping arena: potret karakter yang sedang dipakai, bergetar saat kena gol,
// dan mengucapkan satu kalimat di balon kata setiap ada gol.
public class CharacterPortrait : MonoBehaviour
{
    public CharacterSkill Skill;
    public ScoreScript Score;
    public bool IsPlayer;
    public Image Art;
    [Tooltip("Potret, urut sesuai CharacterId.")]
    public Sprite[] Arts;
    public RectTransform Bubble;
    public TMP_Text BubbleText;
    public float BubbleTime = 1.7f;

    // [karakter][0 = mencetak gol, 1 = kebobolan]
    static readonly string[][][] lines =
    {
        new[] { new[] { "Too slow!", "Shocking, right?", "Catch that!" }, new[] { "Lucky shot...", "Ugh! Recharging!", "Not again!" } },
        new[] { new[] { "You saw nothing.", "Boo.", "Your goal is haunted." }, new[] { "I will remember this.", "Impossible...", "Hssss!" } },
        new[] { new[] { "CRUSHED!", "Bow to iron!", "Stand down." }, new[] { "Only a scratch.", "The wall still stands!", "Grrr..." } },
    };

    private int shown = -1, lastOwn = -1, lastOther = -1;
    private float bubbleLeft, shake;
    private Vector2 basePos;
    private RectTransform rt;

    void Awake()
    {
        rt = (RectTransform)transform;
        basePos = rt.anchoredPosition;
        if (Bubble) Bubble.gameObject.SetActive(false);
    }

    void Update()
    {
        if (Skill && (int)Skill.Character != shown)
        {
            shown = (int)Skill.Character;
            if (Art && Arts != null && shown < Arts.Length) Art.sprite = Arts[shown];
        }
        if (Score)
        {
            int own = IsPlayer ? Score.PlayerHealth : Score.AiHealth, other = IsPlayer ? Score.AiHealth : Score.PlayerHealth;
            if (lastOwn >= 0 && own < lastOwn) { Say(1); shake = 1f; }
            else if (lastOther >= 0 && other < lastOther) Say(0);
            lastOwn = own;
            lastOther = other;
        }

        float dt = Time.unscaledDeltaTime;
        if (bubbleLeft > 0f)
        {
            bubbleLeft -= dt;
            float s = Mathf.Clamp01((BubbleTime - bubbleLeft) / 0.12f) * Mathf.Clamp01(bubbleLeft / 0.12f);
            Bubble.localScale = new Vector3(s, s, 1f);
            if (bubbleLeft <= 0f) Bubble.gameObject.SetActive(false);
        }
        if (shake > 0f)
        {
            shake = Mathf.Max(0f, shake - dt * 2.5f);
            float t = Time.unscaledTime;
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 70f), Mathf.Cos(t * 55f)) * 12f * shake;
            if (Art) Art.color = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), shake);
        }
    }

    private void Say(int mood)
    {
        if (!Bubble || !BubbleText || shown < 0 || shown >= lines.Length) return;
        var options = lines[shown][mood];
        BubbleText.text = options[Random.Range(0, options.Length)];
        bubbleLeft = BubbleTime;
        Bubble.localScale = Vector3.zero;
        Bubble.gameObject.SetActive(true);
    }
}
