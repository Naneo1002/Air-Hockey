using UnityEngine;

// Gerak kamera pelan ala "Ken Burns" pada gambar background supaya menu terasa hidup.
public class MenuBackgroundFx : MonoBehaviour
{
    public float ZoomMin = 1.03f;
    public float ZoomMax = 1.09f;
    public float ZoomPeriod = 18f;
    public Vector2 PanAmount = new Vector2(18f, 10f);
    public float PanPeriod = 23f;

    private RectTransform rt;
    private Vector2 basePos;

    void Awake()
    {
        rt = (RectTransform)transform;
        basePos = rt.anchoredPosition;
    }

    void Update()
    {
        float t = Time.unscaledTime;
        float z = Mathf.Lerp(ZoomMin, ZoomMax, 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / ZoomPeriod));
        rt.localScale = new Vector3(z, z, 1f);
        float p = t * Mathf.PI * 2f / PanPeriod;
        rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(p) * PanAmount.x, Mathf.Sin(p * 0.7f) * PanAmount.y);
    }
}
