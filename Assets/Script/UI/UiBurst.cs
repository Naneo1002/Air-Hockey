using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Confetti sederhana berbasis Image UI: ditembakkan dari dua sudut bawah lalu jatuh pelan.
// Memakai unscaled time, jadi tetap jalan walau Time.timeScale = 0 (layar hasil pertandingan).
[RequireComponent(typeof(RectTransform))]
public class UiBurst : MonoBehaviour
{
    public int CountPerCannon = 40;
    public Color[] Colors =
    {
        new Color(1f, 0.81f, 0.25f), new Color(0.24f, 0.78f, 0.88f), new Color(0.91f, 0.35f, 0.29f),
        Color.white, new Color(0.36f, 0.82f, 0.48f),
    };
    public Vector2 SizeRange = new Vector2(12f, 26f);
    public Vector2 SpeedRange = new Vector2(1600f, 2400f);
    [Tooltip("Sudut tembakan (derajat dari horizontal) untuk meriam kiri. Meriam kanan dicerminkan.")]
    public Vector2 AngleRange = new Vector2(58f, 82f);
    public float Gravity = 1300f;
    public float Drag = 0.8f;
    public float MaxFallSpeed = 260f;
    public Vector2 LifeRange = new Vector2(2.6f, 3.6f);

    private class Piece
    {
        public RectTransform Rect;
        public Image Image;
        public Vector2 Velocity;
        public float Age, Life, Spin, Flip, Phase;
        public Color Color;
    }

    private readonly List<Piece> pieces = new List<Piece>();
    private bool playing;

    void OnDisable()
    {
        playing = false;
        foreach (var p in pieces) if (p.Rect) p.Rect.gameObject.SetActive(false);
    }

    public void Play()
    {
        Rect area = ((RectTransform)transform).rect;
        EnsurePool(CountPerCannon * 2);
        for (int i = 0; i < pieces.Count; i++)
        {
            var p = pieces[i];
            bool left = i % 2 == 0;
            float angle = Random.Range(AngleRange.x, AngleRange.y) * Mathf.Deg2Rad;
            float speed = Random.Range(SpeedRange.x, SpeedRange.y);
            p.Velocity = new Vector2(Mathf.Cos(angle) * (left ? 1f : -1f), Mathf.Sin(angle)) * speed;
            p.Rect.anchoredPosition = new Vector2(left ? area.xMin : area.xMax, area.yMin) + new Vector2(Random.Range(-20f, 20f), Random.Range(-40f, 0f));
            float size = Random.Range(SizeRange.x, SizeRange.y);
            p.Rect.sizeDelta = new Vector2(size, size * Random.Range(0.45f, 0.7f));
            p.Rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            p.Age = 0f;
            p.Life = Random.Range(LifeRange.x, LifeRange.y);
            p.Spin = Random.Range(-540f, 540f);
            p.Flip = Random.Range(6f, 14f);
            p.Phase = Random.Range(0f, 6.28f);
            p.Color = Colors.Length > 0 ? Colors[Random.Range(0, Colors.Length)] : Color.white;
            p.Image.color = p.Color;
            p.Rect.gameObject.SetActive(true);
        }
        playing = true;
    }

    private void EnsurePool(int count)
    {
        while (pieces.Count < count)
        {
            var go = new GameObject("Confetti", typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var p = new Piece { Rect = (RectTransform)go.transform, Image = go.GetComponent<Image>() };
            p.Image.raycastTarget = false;
            p.Rect.anchorMin = p.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            go.SetActive(false);
            pieces.Add(p);
        }
    }

    void Update()
    {
        if (!playing) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        bool any = false;
        foreach (var p in pieces)
        {
            if (!p.Rect.gameObject.activeSelf) continue;
            p.Age += dt;
            if (p.Age >= p.Life) { p.Rect.gameObject.SetActive(false); continue; }
            any = true;

            p.Velocity.y -= Gravity * dt;
            p.Velocity *= Mathf.Exp(-Drag * dt);
            if (p.Velocity.y < -MaxFallSpeed) p.Velocity.y = -MaxFallSpeed;

            Vector2 pos = p.Rect.anchoredPosition + p.Velocity * dt;
            pos.x += Mathf.Sin(p.Age * 4f + p.Phase) * 60f * dt; // melayang ke kiri-kanan saat jatuh
            p.Rect.anchoredPosition = pos;
            p.Rect.Rotate(0f, 0f, p.Spin * dt);
            p.Rect.localScale = new Vector3(Mathf.Cos(p.Age * p.Flip + p.Phase), 1f, 1f); // efek kertas berputar

            Color c = p.Color;
            c.a = Mathf.Clamp01((p.Life - p.Age) / 0.6f);
            p.Image.color = c;
        }
        if (!any) playing = false;
    }
}
