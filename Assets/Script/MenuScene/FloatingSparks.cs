using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Partikel percikan energi (cyan vs merah) yang melayang naik di belakang menu.
// Murni UI (Image), jadi tidak butuh kamera / particle system khusus.
[RequireComponent(typeof(RectTransform))]
public class FloatingSparks : MonoBehaviour
{
    public Sprite SparkSprite;
    public int Count = 28;
    public Color[] Colors = { new Color(0.40f, 0.85f, 1f, 1f), new Color(1f, 0.45f, 0.35f, 1f), new Color(1f, 0.93f, 0.6f, 1f) };
    public Vector2 SizeRange = new Vector2(10f, 34f);
    public Vector2 SpeedRange = new Vector2(30f, 90f);
    public Vector2 LifeRange = new Vector2(4f, 9f);
    [Range(0f, 1f)] public float MaxAlpha = 0.75f;

    private class Spark
    {
        public RectTransform Rect;
        public Image Image;
        public float Age, Life, Speed, Phase, Drift, Spin;
        public Color Color;
    }

    private readonly List<Spark> sparks = new List<Spark>();
    private RectTransform area;

    void Start()
    {
        area = (RectTransform)transform;
        for (int i = 0; i < Count; i++)
        {
            var go = new GameObject("Spark", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var s = new Spark { Rect = (RectTransform)go.transform, Image = go.GetComponent<Image>() };
            s.Image.sprite = SparkSprite;
            s.Image.raycastTarget = false;
            Respawn(s, true);
            sparks.Add(s);
        }
    }

    private void Respawn(Spark s, bool randomAge)
    {
        Rect r = area.rect;
        float size = Random.Range(SizeRange.x, SizeRange.y);
        s.Rect.sizeDelta = new Vector2(size, size);
        s.Rect.anchoredPosition = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMin + r.height * 0.5f));
        s.Life = Random.Range(LifeRange.x, LifeRange.y);
        s.Age = randomAge ? Random.Range(0f, s.Life) : 0f;
        s.Speed = Random.Range(SpeedRange.x, SpeedRange.y);
        s.Phase = Random.Range(0f, 10f);
        s.Drift = Random.Range(10f, 40f);
        s.Spin = Random.Range(-90f, 90f);
        s.Color = Colors.Length > 0 ? Colors[Random.Range(0, Colors.Length)] : Color.white;
        if (randomAge) s.Rect.anchoredPosition += Vector2.up * s.Speed * s.Age;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        foreach (var s in sparks)
        {
            s.Age += dt;
            if (s.Age >= s.Life) { Respawn(s, false); continue; }
            float t = s.Age / s.Life;
            Vector2 p = s.Rect.anchoredPosition;
            p.y += s.Speed * dt;
            p.x += Mathf.Sin((Time.unscaledTime + s.Phase) * 1.3f) * s.Drift * dt;
            s.Rect.anchoredPosition = p;
            s.Rect.localRotation = Quaternion.Euler(0f, 0f, s.Spin * s.Age);
            float a = Mathf.Sin(t * Mathf.PI) * MaxAlpha;
            Color c = s.Color; c.a = a;
            s.Image.color = c;
        }
    }
}
