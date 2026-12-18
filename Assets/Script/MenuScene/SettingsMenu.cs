using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Panel SETTINGS: volume utama dan fullscreen. Nilai disimpan lewat GameSettings (PlayerPrefs).
public class SettingsMenu : MonoBehaviour
{
    public Slider VolumeSlider;
    public TMP_Text VolumeValue;
    public Toggle FullscreenToggle;

    private bool loading;

    void Awake()
    {
        if (VolumeSlider) VolumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        if (FullscreenToggle) FullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
    }

    void OnEnable() { Refresh(); }

    public void Refresh()
    {
        loading = true;
        if (VolumeSlider) VolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        if (FullscreenToggle) FullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
        UpdateLabel(GameSettings.MasterVolume);
        loading = false;
    }

    private void OnVolumeChanged(float v)
    {
        if (loading) return;
        GameSettings.MasterVolume = v;
        UpdateLabel(v);
    }

    private void OnFullscreenChanged(bool on)
    {
        if (loading) return;
        GameSettings.Fullscreen = on;
        MenuAudio.PlayClick();
    }

    private void UpdateLabel(float v)
    {
        if (VolumeValue) VolumeValue.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    void OnDisable() { GameSettings.Save(); }
}
