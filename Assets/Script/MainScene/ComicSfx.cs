using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tulisan efek suara komik (POW!, CLANG!, KRAKOOM!) yang muncul sebentar di atas arena.
// Disusun oleh Rift Hockey > Build All UI (atau Build Character Skills). Tidak memengaruhi gameplay;
// kalau objek "ComicSfx" tidak ada di scene, pemanggilan diabaikan.
public class ComicSfx : MonoBehaviour
{
    public RectTransform Template;
    public string[] StrikerWords = { "POW!", "BAM!", "SMACK!", "WHAM!" };
    public string[] WallWords = { "TOK!", "CRACK!", "BONK!" };
    public Color HitColor = new Color(0.79f, 0.16f, 0.12f);
    public Color WallColor = new Color(0.95f, 0.73f, 0.12f);
    [Tooltip("Jeda minimum antar tulisan tumbukan (detik) supaya arena tidak penuh.")]
    public float HitCooldown = 0.45f;
    public float Life = 0.55f;
    public int PoolSize = 5;

    private class Item { public RectTransform Rt; public CanvasGroup Group; public Image Burst; public TMP_Text Text; public float Age = 999f, Size, Life; }

    private static ComicSfx instance;
    private Item[] items;
    private int next;
    private float nextHit;
    private Camera cam;
    private RectTransform canvasRect;

    void Awake()
    {
        instance = this;
        cam = Camera.main;
        canvasRect = (RectTransform)transform;
        items = new Item[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var rt = Instantiate(Template, transform);
            rt.name = "Sfx" + i;
            rt.gameObject.SetActive(false);
            items[i] = new Item { Rt = rt, Group = rt.GetComponent<CanvasGroup>(), Burst = rt.GetComponent<Image>(), Text = rt.GetComponentInChildren<TMP_Text>(true) };
        }
    }

    void OnDestroy() { if (instance == this) instance = null; }

    public static void Hit(Vector2 world, bool wall)
    {
        var s = instance;
        if (!s || Time.unscaledTime < s.nextHit) return;
        s.nextHit = Time.unscaledTime + s.HitCooldown;
        var words = wall ? s.WallWords : s.StrikerWords;
        if (words.Length == 0) return;
        s.Pop(words[Random.Range(0, words.Length)], world, wall ? s.WallColor : s.HitColor, wall ? 0.7f : 0.9f, s.Life);
    }

    public static void Skill(CharacterId id, Vector2 world)
    {
        if (!instance) return;
        string word = id == CharacterId.Volt ? "KRAKOOM!" : id == CharacterId.Phantom ? "FWOOSH!" : "CLANG!";
        instance.Pop(word, world, CharacterData.Get(id).Color, 1.6f, instance.Life * 1.8f);
    }

    private void Pop(string word, Vector2 world, Color color, float size, float life)
    {
        if (!cam) cam = Camera.main;
        if (!cam) return;
        var item = items[next];
        next = (next + 1) % items.Length;
        Vector2 view = cam.WorldToViewportPoint(world);
        Vector2 area = canvasRect.rect.size;
        item.Rt.anchoredPosition = new Vector2((view.x - 0.5f) * area.x, (view.y - 0.5f) * area.y) + new Vector2(Random.Range(-30f, 30f), 60f);
        item.Rt.localRotation = Quaternion.Euler(0, 0, Random.Range(-14f, 14f));
        item.Burst.color = color;
        item.Text.text = word;
        // Kata panjang dikecilkan supaya tetap di dalam ledakan.
        item.Text.fontSize = Mathf.Min(58f, 300f / Mathf.Max(1, word.Length));
        item.Size = size;
        item.Life = life;
        item.Age = 0f;
        item.Group.alpha = 0f;
        item.Rt.gameObject.SetActive(true);
        item.Rt.SetAsLastSibling();
    }

    void Update()
    {
        foreach (var it in items)
        {
            if (it.Age >= it.Life) continue;
            it.Age += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(it.Age / it.Life);
            float grow = Mathf.Clamp01(it.Age / 0.1f);
            float s = it.Size * (Mathf.Lerp(0.3f, 1.2f, grow) - 0.2f * Mathf.Clamp01((it.Age - 0.1f) / 0.08f));
            it.Rt.localScale = new Vector3(s, s, 1f);
            it.Group.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            if (k >= 1f) it.Rt.gameObject.SetActive(false);
        }
    }
}
