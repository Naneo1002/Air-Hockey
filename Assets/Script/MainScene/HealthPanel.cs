using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Panel HP satu pihak (pemain atau AI): deretan hati, angka HP, nama, dan efek saat kena gol.
public class HealthPanel : MonoBehaviour
{
    [Header("Referensi")]
    public RectTransform HeartContainer;
    public Image HeartTemplate;
    public TMP_Text NameText;
    public TMP_Text SubText;
    public TMP_Text HealthText;   // dipakai juga oleh ScoreScript (AiScoreTxt / PlayerScoreTxt)
    public RectTransform ShakeTarget;
    public Image Flash;

    [Header("Warna")]
    public Color FullColor = Color.red;
    public Color EmptyColor = new Color(0.16f, 0.22f, 0.36f, 1f);

    private readonly List<Image> hearts = new List<Image>();
    private float[] pop;
    private int health = -1;
    private float shake, flash;
    private Vector2 shakeBase;
    private bool dirty = true;

    void Awake()
    {
        if (ShakeTarget) shakeBase = ShakeTarget.anchoredPosition;
    }

    public void Build(int maxHealth)
    {
        if (!HeartTemplate || !HeartContainer) return;
        hearts.Clear();
        // Sisakan template, hapus hati lain hasil build sebelumnya.
        for (int i = HeartContainer.childCount - 1; i >= 0; i--)
        {
            var child = HeartContainer.GetChild(i).gameObject;
            if (child != HeartTemplate.gameObject) Destroy(child);
        }
        HeartTemplate.gameObject.SetActive(true);
        hearts.Add(HeartTemplate);
        for (int i = 1; i < maxHealth; i++)
        {
            var h = Instantiate(HeartTemplate, HeartContainer);
            h.name = "Heart" + i;
            hearts.Add(h);
        }
        pop = new float[hearts.Count];
        health = -1;
        dirty = true;
    }

    // animate = true saat HP berkurang karena gol.
    public void SetHealth(int value, bool animate)
    {
        if (animate && value < health)
        {
            for (int i = Mathf.Max(0, value); i < Mathf.Min(health, hearts.Count); i++) pop[i] = 1f;
            shake = 1f;
            flash = 1f;
        }
        health = value;
        dirty = true;
        if (HealthText) HealthText.text = Mathf.Max(0, value).ToString();
    }

    void Update()
    {
        // Hanya tulis ke UI saat ada animasi; kalau diam, Canvas tidak perlu di-rebuild tiap frame.
        bool beating = health == 1;
        if (!dirty && !beating && shake <= 0f && flash <= 0f) return;
        bool animating = beating;
        if (pop != null) foreach (float v in pop) if (v > 0f) { animating = true; break; }
        dirty = animating;

        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        for (int i = 0; i < hearts.Count; i++)
        {
            bool full = i < health;
            float p = pop != null ? pop[i] : 0f;
            if (p > 0f) pop[i] = Mathf.Max(0f, p - dt * 2.5f);

            float scale = 1f + 0.5f * p * p;
            Color c = full ? FullColor : EmptyColor;
            if (p > 0f) c = Color.Lerp(c, Color.white, p);

            // HP tinggal 1: hati terakhir berdetak.
            if (full && health == 1) scale *= 1f + 0.12f * Mathf.Abs(Mathf.Sin(t * 5f));

            hearts[i].color = c;
            hearts[i].rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        if (ShakeTarget)
        {
            shake = Mathf.Max(0f, shake - dt * 3f);
            Vector2 offset = shake > 0f ? new Vector2(Mathf.Sin(t * 70f), Mathf.Cos(t * 55f)) * 14f * shake : Vector2.zero;
            ShakeTarget.anchoredPosition = shakeBase + offset;
        }

        if (Flash)
        {
            flash = Mathf.Max(0f, flash - dt * 3f);
            Color fc = FullColor; fc.a = 0.55f * flash;
            Flash.color = fc;
        }
    }
}
