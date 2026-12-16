using UnityEngine;

// Animasi masuk (geser + fade) setiap kali objek diaktifkan. Memakai unscaled time.
// Hanya mengubah posisi dan alpha, jadi aman dipasang bersama MenuButtonFx (yang mengubah scale).
// Jangan dipasang pada objek yang posisinya diatur Layout Group.
[RequireComponent(typeof(RectTransform))]
public class UiEntrance : MonoBehaviour
{
    [Tooltip("Posisi awal relatif terhadap posisi akhir (piksel).")]
    public Vector2 From = new Vector2(0f, -60f);
    public float Delay = 0f;
    public float Duration = 0.35f;
    public bool Overshoot = true;
    public bool Fade = true;

    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 basePos;
    private bool hasBase;
    private float time;

    void Awake()
    {
        rect = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
        if (Fade && !group) group = gameObject.AddComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        if (!hasBase) { basePos = rect.anchoredPosition; hasBase = true; }
        time = -Delay;
        Apply(0f);
    }

    void OnDisable()
    {
        if (hasBase) rect.anchoredPosition = basePos;
        if (group && Fade) group.alpha = 1f;
    }

    void Update()
    {
        if (time >= Duration) return;
        time += Time.unscaledDeltaTime;
        Apply(Mathf.Clamp01(time / Duration));
    }

    private void Apply(float p)
    {
        float k = Overshoot ? EaseOutBack(p) : 1f - Mathf.Pow(1f - p, 3f);
        rect.anchoredPosition = basePos + From * (1f - k);
        if (group && Fade) group.alpha = Mathf.Clamp01(p * 1.8f);
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
