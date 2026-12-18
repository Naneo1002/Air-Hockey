using UnityEngine;

// Pengaturan performa & latensi global, dipasang otomatis sebelum scene pertama dimuat
// (tidak perlu ditaruh di scene).
// - VSync dimatikan: VSync menahan 1-3 frame sebelum tampil, sumber utama input lag mouse.
//   Sebagai gantinya frame rate dibatasi ke refresh rate monitor agar GPU tidak bekerja 100%.
// - Fisika 2D dijalankan 100x per detik (default Unity 50x): striker pemain, AI dan puck
//   diperbarui tiap 10 ms, bukan 20 ms, dan tumbukan puck cepat lebih akurat.
public static class PerformanceSettings
{
    public const float PhysicsHz = 100f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        QualitySettings.vSyncCount = 0;
        QualitySettings.maxQueuedFrames = 1; // kurangi antrean frame CPU->GPU (lebih sedikit lag)

        int refresh = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
        Application.targetFrameRate = Mathf.Clamp(refresh > 0 ? refresh : 60, 60, 240);

        Time.fixedDeltaTime = 1f / PhysicsHz;
        // Jika satu frame tersendat, jangan kejar ketinggalan fisika terlalu banyak (cegah spiral lag).
        Time.maximumDeltaTime = 0.1f;
    }
}
