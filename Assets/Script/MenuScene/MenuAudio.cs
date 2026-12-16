using UnityEngine;

// Suara UI di menu. Ganti clip di Inspector kalau ingin suara lain.
[RequireComponent(typeof(AudioSource))]
public class MenuAudio : MonoBehaviour
{
    public static MenuAudio Instance { get; private set; }

    public AudioClip Hover;
    public AudioClip Click;
    public AudioClip Back;
    public AudioClip Confirm;
    [Range(0f, 1f)] public float HoverVolume = 0.35f;

    private AudioSource source;

    void Awake()
    {
        Instance = this;
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.ignoreListenerPause = true;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void PlayHover() { if (Instance) Instance.Play(Instance.Hover, Instance.HoverVolume); }
    public static void PlayClick() { if (Instance) Instance.Play(Instance.Click, 1f); }
    public static void PlayBack() { if (Instance) Instance.Play(Instance.Back ? Instance.Back : Instance.Click, 1f); }
    public static void PlayConfirm() { if (Instance) Instance.Play(Instance.Confirm ? Instance.Confirm : Instance.Click, 1f); }

    private void Play(AudioClip clip, float volume)
    {
        if (clip != null) source.PlayOneShot(clip, volume);
    }
}
