using UnityEngine;
using UnityEngine.SceneManagement;

// Pengaturan global yang disimpan di PlayerPrefs dan dibawa antar-scene.
// - Volume & fullscreen diterapkan otomatis saat game dibuka.
// - Difficulty yang dipilih di Main Menu diterapkan ke AiScript saat scene pertandingan dimuat,
//   jadi main.unity dan AiScript.cs tidak perlu diubah.
public static class GameSettings
{
    private const string KeyVolume = "settings.masterVolume";
    private const string KeyFullscreen = "settings.fullscreen";
    private const string KeyDifficulty = "match.difficulty";

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(KeyVolume, 0.8f);
        set
        {
            float v = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyVolume, v);
            AudioListener.volume = v;
        }
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        set
        {
            PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0);
            Screen.fullScreen = value;
        }
    }

    public static AiScript.Difficulty Difficulty
    {
        get => (AiScript.Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(KeyDifficulty, (int)AiScript.Difficulty.Tactical), 0, 2);
        set => PlayerPrefs.SetInt(KeyDifficulty, (int)value);
    }

    // Diset true oleh Main Menu saat tombol START ditekan. Kalau scene main.unity
    // dijalankan langsung dari Editor, nilai difficulty di Inspector AiScript tetap dipakai.
    public static bool ApplyDifficultyOnNextLoad;

    public static void Save() => PlayerPrefs.Save();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        AudioListener.volume = MasterVolume;
#if !UNITY_EDITOR
        Screen.fullScreen = Fullscreen;
#endif
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AudioListener.volume = MasterVolume;
        if (!ApplyDifficultyOnNextLoad) return;
        if (mode == LoadSceneMode.Single) ApplyDifficultyOnNextLoad = false;
        foreach (AiScript ai in Object.FindObjectsByType<AiScript>(FindObjectsSortMode.None))
            ai.CurrentDifficulty = Difficulty;
    }
}
