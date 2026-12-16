using UnityEngine;

// Membuat CanvasGroup berkedip pelan (dipakai untuk teks "PRESS ANY KEY").
[RequireComponent(typeof(CanvasGroup))]
public class PulseAlpha : MonoBehaviour
{
    public float Min = 0.35f;
    public float Max = 1f;
    public float Speed = 2.4f;
    public float ScaleAmount = 0.03f;

    private CanvasGroup group;

    void Awake() { group = GetComponent<CanvasGroup>(); }

    void Update()
    {
        float s = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Speed);
        group.alpha = Mathf.Lerp(Min, Max, s);
        float k = 1f + ScaleAmount * s;
        transform.localScale = new Vector3(k, k, 1f);
    }
}
