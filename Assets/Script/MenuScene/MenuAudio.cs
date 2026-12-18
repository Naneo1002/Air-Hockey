using UnityEngine;

// Suara UI: hover, klik, kembali, konfirmasi, dan "tik" slider volume.
// Dipakai MenuButtonFx, MainMenu, SettingsMenu, dan layar hasil pertandingan.
// Ganti clip / volume di Inspector, atau jalankan Rift Hockey > Update UI Sounds untuk memasang set bawaan.
[RequireComponent(typeof(AudioSource))]
public class MenuAudio : MonoBehaviour
{
    public static MenuAudio Instance { get; private set; }

    [Header("Clip")]
    public AudioClip Hover;
    public AudioClip Click;
    public AudioClip Back;
    public AudioClip Confirm;
    [Tooltip("Bunyi saat slider volume digeser. Kosong = pakai clip Hover.")]
    public AudioClip Tick;

    [Header("Volume per suara")]
    [Range(0f, 1f)] public float HoverVolume = 0.55f;
    [Range(0f, 1f)] public float ClickVolume = 0.7f;
    [Range(0f, 1f)] public float BackVolume = 0.9f;
    [Range(0f, 1f)] public float ConfirmVolume = 0.85f;
    [Range(0f, 1f)] public float TickVolume = 0.45f;

    [Header("Variasi")]
    [Tooltip("Pitch acak +/- nilai ini supaya suara yang sama tidak terdengar monoton.")]
    [Range(0f, 0.2f)] public float PitchJitter = 0.05f;
    [Tooltip("Jeda minimum antar suara hover (detik), supaya tidak berondong saat mouse menyapu banyak tombol.")]
    [Range(0f, 0.3f)] public float HoverCooldown = 0.05f;

    // Beberapa AudioSource bergantian, supaya tiap suara bisa punya pitch sendiri dan suara yang
    // berdekatan tidak saling memotong.
    private const int VoiceCount = 4;
    private const float TickCooldown = 0.04f;
    private AudioSource[] voices;
    private int nextVoice;
    private float baseVolume = 1f;
    private float lastHover = -1f, lastTick = -1f;

    void Awake()
    {
        Instance = this;
        var main = GetComponent<AudioSource>();
        main.playOnAwake = false;
        main.ignoreListenerPause = true;
        baseVolume = main.volume;

        voices = new AudioSource[VoiceCount];
        voices[0] = main;
        for (int i = 1; i < VoiceCount; i++)
        {
            var v = gameObject.AddComponent<AudioSource>();
            v.playOnAwake = false;
            v.ignoreListenerPause = true;
            v.outputAudioMixerGroup = main.outputAudioMixerGroup;
            v.spatialBlend = main.spatialBlend;
            v.priority = main.priority;
            voices[i] = v;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void PlayHover()
    {
        var a = Instance;
        if (!a) return;
        float now = Time.unscaledTime;
        if (now - a.lastHover < a.HoverCooldown) return;
        a.lastHover = now;
        a.Play(a.Hover, a.HoverVolume, a.Jitter(1f));
    }

    public static void PlayClick()
    {
        var a = Instance;
        if (a) a.Play(a.Click, a.ClickVolume, a.Jitter(0.6f));
    }

    public static void PlayBack()
    {
        var a = Instance;
        if (a) a.Play(a.Back ? a.Back : a.Click, a.Back ? a.BackVolume : a.ClickVolume, a.Jitter(0.6f));
    }

    public static void PlayConfirm()
    {
        var a = Instance;
        if (a) a.Play(a.Confirm ? a.Confirm : a.Click, a.Confirm ? a.ConfirmVolume : a.ClickVolume, 1f);
    }

    // value01 = posisi slider (0-1): makin ke kanan, makin tinggi nadanya.
    public static void PlayTick(float value01)
    {
        var a = Instance;
        if (!a) return;
        float now = Time.unscaledTime;
        if (now - a.lastTick < TickCooldown) return;
        a.lastTick = now;
        a.Play(a.Tick ? a.Tick : a.Hover, a.TickVolume, 0.85f + 0.5f * Mathf.Clamp01(value01));
    }

    private float Jitter(float amount) => 1f + Random.Range(-PitchJitter, PitchJitter) * amount;

    private void Play(AudioClip clip, float volume, float pitch)
    {
        if (clip == null || voices == null) return;
        var v = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        v.Stop();
        v.clip = clip;
        v.volume = baseVolume * volume;
        v.pitch = pitch;
        v.Play();
    }
}
