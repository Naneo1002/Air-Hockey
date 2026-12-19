using UnityEngine;
using UnityEngine.SceneManagement;

// Pengaturan global yang disimpan di PlayerPrefs dan dibawa antar-scene.
// - Volume & fullscreen diterapkan otomatis saat game dibuka.
// - Difficulty dan karakter yang dipilih di Main Menu diterapkan ke AiScript saat scene pertandingan dimuat,
//   jadi main.unity dan AiScript.cs tidak perlu diubah.
public static class GameSettings
{
    private const string KeyVolume = "settings.masterVolume";
    private const string KeyFullscreen = "settings.fullscreen";
    private const string KeyDifficulty = "match.difficulty";
    private const string KeyPlayerCharacter = "match.playerCharacter";
    private const string KeyAiCharacter = "match.aiCharacter";

    // Nilai PlayerCharacter / AiCharacter untuk pilihan RANDOM: karakter AI diundi saat pertandingan dimuat.
    public const int RandomCharacter = -1;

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

    // 0-2 = karakter tertentu, RandomCharacter (-1) = diundi tiap kali scene pertandingan dimuat.
    public static int PlayerCharacter
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(KeyPlayerCharacter, (int)CharacterId.Volt), RandomCharacter, CharacterData.Count - 1);
        set => PlayerPrefs.SetInt(KeyPlayerCharacter, Mathf.Clamp(value, RandomCharacter, CharacterData.Count - 1));
    }

    // 0-2 = karakter tertentu, RandomCharacter (-1) = diundi tiap kali scene pertandingan dimuat.
    public static int AiCharacter
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(KeyAiCharacter, RandomCharacter), RandomCharacter, CharacterData.Count - 1);
        set => PlayerPrefs.SetInt(KeyAiCharacter, Mathf.Clamp(value, RandomCharacter, CharacterData.Count - 1));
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

        // Karakter pilihan menu. sceneLoaded berjalan sebelum Start(), jadi CharacterSkill memakai nilai ini.
        CharacterId playerCharacter = Resolve(PlayerCharacter);
        CharacterId aiCharacter = Resolve(AiCharacter);
        foreach (CharacterSkill skill in Object.FindObjectsByType<CharacterSkill>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            skill.Character = skill.IsPlayer ? playerCharacter : aiCharacter;
    }

    private static CharacterId Resolve(int pick)
    {
        return pick == RandomCharacter ? CharacterData.RandomCharacter() : CharacterData.Clamp(pick);
    }
}
