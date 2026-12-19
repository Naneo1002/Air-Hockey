using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Kartu karakter di layar SELECT CHARACTER. Satu baris untuk pemain, satu baris untuk AI
// (baris AI punya kartu RANDOM dengan Index = GameSettings.RandomCharacter).
public class CharacterCard : MonoBehaviour
{
    [Tooltip("true = kartu di baris AI.")]
    public bool ForAi;
    [Tooltip("0 = Volt, 1 = Phantom, 2 = Bastion, -1 = Random (hanya AI).")]
    public int Index;

    [Header("Visual")]
    public GameObject SelectedFrame;
    public Image Glow;
    public CanvasGroup Group;
    public RectTransform Icon;
    [Range(0f, 1f)] public float UnselectedAlpha = 0.68f;

    private bool isSelected;

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (SelectedFrame) SelectedFrame.SetActive(selected);
        if (Glow) Glow.gameObject.SetActive(selected);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (Group) Group.alpha = Mathf.MoveTowards(Group.alpha, isSelected ? 1f : UnselectedAlpha, dt * 4f);
        if (Glow && isSelected)
        {
            Color c = Glow.color;
            c.a = 0.45f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f);
            Glow.color = c;
        }
        if (Icon)
        {
            // Ikon kartu terpilih bergoyang pelan; kartu RANDOM berputar.
            float rot = Index < 0 ? (isSelected ? Time.unscaledTime * -90f : 0f) : (isSelected ? 6f * Mathf.Sin(Time.unscaledTime * 3f) : 0f);
            Icon.localRotation = Quaternion.Euler(0, 0, rot);
        }
    }
}
