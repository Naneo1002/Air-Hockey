using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pengendali Main Menu: Title -> Main -> (Select Character -> Select Difficulty | How to Play | Settings | Quit) -> Loading -> pertandingan.
// ESC = kembali (di layar utama: buka konfirmasi keluar). Klik kanan = kembali dari sub-menu. Semua animasi memakai unscaled time.
public class MainMenu : MonoBehaviour
{
    public enum MenuScreen { Title, Main, Difficulty, Settings, Quit, Loading, HowToPlay, Character }

    [Header("Layar (CanvasGroup)")]
    public CanvasGroup TitleScreen;
    public CanvasGroup MainScreen;
    public CanvasGroup DifficultyScreen;
    public CanvasGroup SettingsScreen;
    public CanvasGroup QuitScreen;
    public CanvasGroup LoadingScreen;
    public CanvasGroup HowToPlayScreen;
    public CanvasGroup CharacterScreen;
    public CanvasGroup Fader;

    [Header("Pilihan awal untuk keyboard / gamepad")]
    public Selectable MainFirst;
    public Selectable SettingsFirst;
    public Selectable QuitFirst;
    public Selectable HowToPlayFirst;

    [Header("Character")]
    public CharacterCard[] PlayerCharacterCards;
    public CharacterCard[] AiCharacterCards;
    public Button CharacterNextButton;
    public CharacterPreview PlayerPreview;
    public CharacterPreview AiPreview;

    [Header("Difficulty")]
    public DifficultyCard[] Cards;
    public Button StartButton;

    [Header("Loading")]
    public RectTransform LoadingFill;
    public TMP_Text LoadingPercent;
    public TMP_Text LoadingTip;
    [TextArea] public string[] Tips =
    {
        "Every goal you concede costs 1 HP. Lose all 5 and the match is over.",
        "Your striker has no speed limit. Swing the mouse fast for a power shot.",
        "Press SHIFT to use your character's skill. Every skill has a 30 second cooldown.",
        "Volt's lightning freezes the enemy striker for 1.5 seconds. Shoot while they can't move!",
        "Phantom's black mist lets the puck pass straight through the enemy striker.",
        "Bastion doubles in size for 5 seconds. Perfect for guarding your goal.",
        "Elite AI reacts in under 0.2 seconds. Use the walls to fake it out.",
        "A puck that bounces off the wall keeps most of its speed. Bank shots are deadly.",
        "Won a match? Press NEXT on the result screen to face a tougher AI right away.",
    };

    [Header("Lainnya")]
    public TMP_Text VersionText;
    [Tooltip("Rekor menang-kalah total di layar utama (GameStats).")]
    public TMP_Text RecordText;
    public int GameSceneIndex = 1;
    public bool SkipTitleScreen = false;

    private static bool titleSeen; // kembali dari pertandingan langsung ke layar utama
    private MenuScreen current;
    private bool busy;
    private AiScript.Difficulty selectedDifficulty;
    private int selectedPlayerCharacter;
    private int selectedAiCharacter;

    void Start()
    {
        Time.timeScale = 1f;
        if (VersionText) VersionText.text = "v" + Application.version;
        if (RecordText) RecordText.text = GameStats.FormatRecord(GameStats.TotalWins, GameStats.TotalLosses);

        foreach (var g in new[] { TitleScreen, MainScreen, DifficultyScreen, SettingsScreen, QuitScreen, LoadingScreen, HowToPlayScreen, CharacterScreen })
            SetVisible(g, false);

        selectedDifficulty = GameSettings.Difficulty;
        RefreshCards();
        selectedPlayerCharacter = GameSettings.PlayerCharacter;
        selectedAiCharacter = GameSettings.AiCharacter;
        RefreshCharacterCards();

        current = (SkipTitleScreen || titleSeen) ? MenuScreen.Main : MenuScreen.Title;
        titleSeen = true;
        SetVisible(Get(current), true);
        SelectFirst(current);

        if (Fader)
        {
            Fader.alpha = 1f;
            Fader.blocksRaycasts = false;
            StartCoroutine(Fade(Fader, 1f, 0f, 0.6f));
        }
    }

    void Update()
    {
        if (busy) return;

        if (current == MenuScreen.Title)
        {
            if (Input.anyKeyDown) { MenuAudio.PlayConfirm(); Show(MenuScreen.Main); }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape)) Back();
        else if (Input.GetMouseButtonDown(1) && current != MenuScreen.Main) Back();

        // Kalau mouse diklik di area kosong, jaga agar tetap ada tombol terpilih untuk keyboard.
        if (EventSystem.current && EventSystem.current.currentSelectedGameObject == null &&
            (Input.GetAxisRaw("Horizontal") != 0f || Input.GetAxisRaw("Vertical") != 0f))
            SelectFirst(current);
    }

    // ---------- Dipanggil dari tombol ----------

    // Tetap ada agar tombol Play di UI lama masih jalan: kalau layar difficulty belum dibuat
    // (builder belum dijalankan), langsung masuk ke pertandingan.
    public void PlayGame()
    {
        if (CharacterScreen != null) { Show(MenuScreen.Character); return; }
        if (DifficultyScreen == null) { SceneManager.LoadSceneAsync(GameSceneIndex); return; }
        Show(MenuScreen.Difficulty);
    }
    public void OpenCharacterSelect() => Show(CharacterScreen != null ? MenuScreen.Character : MenuScreen.Difficulty);
    public void OpenDifficulty() => Show(MenuScreen.Difficulty);
    public void OpenSettings() => Show(MenuScreen.Settings);
    public void OpenHowToPlay() => Show(MenuScreen.HowToPlay);
    public void OpenQuit() => Show(MenuScreen.Quit);
    public void OpenMain() => Show(MenuScreen.Main);

    public void Back()
    {
        switch (current)
        {
            case MenuScreen.Main: MenuAudio.PlayBack(); Show(MenuScreen.Quit); break;
            case MenuScreen.Difficulty:
                MenuAudio.PlayBack();
                Show(CharacterScreen != null ? MenuScreen.Character : MenuScreen.Main);
                break;
            case MenuScreen.Character:
            case MenuScreen.Settings:
            case MenuScreen.HowToPlay:
            case MenuScreen.Quit: MenuAudio.PlayBack(); Show(MenuScreen.Main); break;
        }
    }

    public void SelectDifficulty(int index)
    {
        selectedDifficulty = (AiScript.Difficulty)Mathf.Clamp(index, 0, 2);
        RefreshCards();
    }

    // index -1 (GameSettings.RandomCharacter) = RANDOM.
    public void SelectPlayerCharacter(int index)
    {
        selectedPlayerCharacter = Mathf.Clamp(index, GameSettings.RandomCharacter, CharacterData.Count - 1);
        RefreshCharacterCards();
    }

    // index -1 (GameSettings.RandomCharacter) = RANDOM.
    public void SelectAiCharacter(int index)
    {
        selectedAiCharacter = Mathf.Clamp(index, GameSettings.RandomCharacter, CharacterData.Count - 1);
        RefreshCharacterCards();
    }

    public void StartMatch()
    {
        if (busy) return;
        GameSettings.PlayerCharacter = selectedPlayerCharacter;
        GameSettings.AiCharacter = selectedAiCharacter;
        GameSettings.Difficulty = selectedDifficulty;
        GameSettings.ApplyDifficultyOnNextLoad = true;
        GameSettings.Save();
        StartCoroutine(LoadGame());
    }

    public void QuitGame()
    {
        GameSettings.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Internal ----------

    private void RefreshCards()
    {
        if (Cards == null) return;
        foreach (var c in Cards)
            if (c) c.SetSelected(c.Difficulty == selectedDifficulty);
    }

    private void RefreshCharacterCards()
    {
        if (PlayerCharacterCards != null)
            foreach (var c in PlayerCharacterCards)
                if (c) c.SetSelected(c.Index == selectedPlayerCharacter);
        if (AiCharacterCards != null)
            foreach (var c in AiCharacterCards)
                if (c) c.SetSelected(c.Index == selectedAiCharacter);
        if (PlayerPreview) PlayerPreview.Show(selectedPlayerCharacter);
        if (AiPreview) AiPreview.Show(selectedAiCharacter);
    }

    private CanvasGroup Get(MenuScreen s)
    {
        switch (s)
        {
            case MenuScreen.Title: return TitleScreen;
            case MenuScreen.Main: return MainScreen;
            case MenuScreen.Difficulty: return DifficultyScreen;
            case MenuScreen.Settings: return SettingsScreen;
            case MenuScreen.Quit: return QuitScreen;
            case MenuScreen.HowToPlay: return HowToPlayScreen;
            case MenuScreen.Character: return CharacterScreen;
            default: return LoadingScreen;
        }
    }

    private void SelectFirst(MenuScreen s)
    {
        if (!EventSystem.current) return;
        Selectable first = null;
        switch (s)
        {
            case MenuScreen.Main: first = MainFirst; break;
            case MenuScreen.Settings: first = SettingsFirst; break;
            case MenuScreen.Quit: first = QuitFirst; break;
            case MenuScreen.HowToPlay: first = HowToPlayFirst; break;
            case MenuScreen.Character:
                if (PlayerCharacterCards != null)
                    foreach (var c in PlayerCharacterCards)
                        if (c && c.Index == selectedPlayerCharacter) first = c.GetComponent<Selectable>();
                if (!first) first = CharacterNextButton;
                break;
            case MenuScreen.Difficulty:
                if (Cards != null)
                    foreach (var c in Cards)
                        if (c && c.Difficulty == selectedDifficulty) first = c.GetComponent<Selectable>();
                if (!first) first = StartButton;
                break;
        }
        EventSystem.current.SetSelectedGameObject(first ? first.gameObject : null);
    }

    private void Show(MenuScreen next)
    {
        if (busy || next == current) return;
        StartCoroutine(Switch(next));
    }

    private IEnumerator Switch(MenuScreen next)
    {
        busy = true;
        CanvasGroup from = Get(current), to = Get(next);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);

        if (from)
        {
            from.interactable = false;
            yield return Pop(from, false, 0.12f);
            SetVisible(from, false);
        }

        current = next;
        if (to)
        {
            to.gameObject.SetActive(true);
            yield return Pop(to, true, 0.28f);
            SetVisible(to, true);
        }
        SelectFirst(next);
        busy = false;
    }

    private IEnumerator LoadGame()
    {
        busy = true;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        if (LoadingTip && Tips != null && Tips.Length > 0) LoadingTip.text = "TIP: " + Tips[Random.Range(0, Tips.Length)];
        SetFill(0f);

        CanvasGroup from = Get(current);
        if (from) from.interactable = false;
        if (Fader) yield return Fade(Fader, 0f, 1f, 0.25f);
        if (from) SetVisible(from, false);
        current = MenuScreen.Loading;
        SetVisible(LoadingScreen, true);
        if (Fader) yield return Fade(Fader, 1f, 0f, 0.25f);

        AsyncOperation op = SceneManager.LoadSceneAsync(GameSceneIndex);
        op.allowSceneActivation = false;
        float shown = 0f, elapsed = 0f;
        while (shown < 0.999f)
        {
            elapsed += Time.unscaledDeltaTime;
            float target = Mathf.Clamp01(op.progress / 0.9f);
            // Minimal ~0.8 detik supaya layar loading tidak hanya berkedip.
            target = Mathf.Min(target, elapsed / 0.8f);
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 2.5f);
            SetFill(shown);
            yield return null;
        }

        if (Fader) yield return Fade(Fader, 0f, 1f, 0.3f);
        op.allowSceneActivation = true;
    }

    private void SetFill(float v)
    {
        if (LoadingFill) { Vector2 m = LoadingFill.anchorMax; m.x = v; LoadingFill.anchorMax = m; }
        if (LoadingPercent) LoadingPercent.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    private static void SetVisible(CanvasGroup g, bool visible)
    {
        if (!g) return;
        g.gameObject.SetActive(visible);
        g.alpha = visible ? 1f : 0f;
        g.interactable = visible;
        g.blocksRaycasts = visible;
        g.transform.localScale = Vector3.one;
    }

    // Muncul: fade + sedikit "membal" (ease-out-back). Hilang: fade + mengecil.
    private static IEnumerator Pop(CanvasGroup g, bool show, float duration)
    {
        g.blocksRaycasts = show;
        g.interactable = false;
        Transform t = g.transform;
        float time = 0f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(time / duration);
            if (show)
            {
                g.alpha = p;
                float s = 0.92f + 0.08f * EaseOutBack(p);
                t.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                g.alpha = 1f - p;
                float s = 1f - 0.04f * p;
                t.localScale = new Vector3(s, s, 1f);
            }
            yield return null;
        }
    }

    private static IEnumerator Fade(CanvasGroup g, float a, float b, float duration)
    {
        g.gameObject.SetActive(true);
        float time = 0f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            g.alpha = Mathf.Lerp(a, b, Mathf.Clamp01(time / duration));
            yield return null;
        }
        g.alpha = b;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
