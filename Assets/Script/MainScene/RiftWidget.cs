using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD hitung mundur rift: detik sampai rift berikutnya, lalu sisa waktu selama rift terbuka.
// Disusun oleh Rift Hockey > Build Rift Portals (atau Build All UI).
public class RiftWidget : MonoBehaviour
{
    public RiftPortals Rift;

    [Header("Bagian UI")]
    public Image Ring;          // Image Filled Radial360
    public Image Glow;
    public TMP_Text Seconds;
    public TMP_Text Title;
    public TMP_Text State;

    [Header("Warna")]
    public Color WaitColor = new Color(0.33f, 0.42f, 0.6f);
    public Color WaitTextColor = new Color(0.79f, 0.85f, 0.95f);
    public Color WarningColor = new Color(1f, 0.81f, 0.25f);
    public Color OpenColor = new Color(0.61f, 0.42f, 1f);

    private int shownSeconds = -1;
    private int shownPhase = -1; // 0 = menunggu, 1 = peringatan, 2 = terbuka
    private float punch;

    void Update()
    {
        if (!Rift || Rift.PhaseDuration <= 0f) return;

        int phase = Rift.IsOpen ? 2 : Rift.IsWarning ? 1 : 0;
        int seconds = Mathf.CeilToInt(Rift.TimeLeft);
        if (phase != shownPhase)
        {
            shownPhase = phase;
            Color c = phase == 2 ? OpenColor : phase == 1 ? WarningColor : WaitColor;
            if (Ring) Ring.color = c;
            if (Title) Title.text = phase == 2 ? "RIFT OPEN" : "NEXT RIFT";
            if (State)
            {
                State.text = phase == 2 ? "SHOOT IN!" : phase == 1 ? "GET READY!" : "CHARGING";
                State.color = phase == 0 ? WaitTextColor : phase == 1 ? WarningColor : Color.Lerp(OpenColor, Color.white, 0.4f);
            }
            if (phase == 2) punch = 1f;
        }
        if (seconds != shownSeconds)
        {
            shownSeconds = seconds;
            if (Seconds) Seconds.text = seconds.ToString();
            if (phase == 1) punch = 0.7f; // berdenyut tiap detik menjelang terbuka
        }

        float k = Rift.TimeLeft / Rift.PhaseDuration;
        if (Ring) Ring.fillAmount = phase == 2 ? k : 1f - k;
        if (Glow)
        {
            Color g = phase == 2 ? OpenColor : WarningColor;
            g.a = phase == 0 ? 0f : 0.4f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
            Glow.color = g;
        }
        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 3f);
        float s = 1f + 0.15f * punch * punch;
        transform.localScale = new Vector3(s, s, 1f);
    }
}
