using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Indikator skill di HUD (satu untuk pemain, satu untuk AI): nama karakter, nama skill,
// cincin cooldown, dan status READY / detik tersisa / ACTIVE / STUNNED.
// Disusun oleh Rift Hockey > Build All UI (atau Build Character Skills).
public class SkillWidget : MonoBehaviour
{
    public CharacterSkill Skill;

    [Header("Bagian UI")]
    public Image Ring;          // Image Filled Radial360
    public Image Disc;
    public TMP_Text Initial;
    [Tooltip("Wajah karakter, urut sesuai CharacterId.")]
    public Sprite[] Faces;
    public TMP_Text NameText;
    public TMP_Text SkillText;
    public TMP_Text StateText;
    public GameObject KeyHint;  // pil "SHIFT", hanya untuk pemain
    public Image Glow;

    [Header("Warna")]
    public Color CooldownColor = new Color(0.33f, 0.42f, 0.6f);
    public Color ReadyTextColor = new Color(0.36f, 0.82f, 0.48f);
    public Color CooldownTextColor = new Color(0.79f, 0.85f, 0.95f);
    public Color StunTextColor = new Color(1f, 0.81f, 0.25f);

    private int shownCharacter = -1;
    private int lastUse;
    private float punch;
    private bool wasReady;
    private string lastState;

    private bool HasFace => Faces != null && shownCharacter >= 0 && shownCharacter < Faces.Length && Faces[shownCharacter];

    void Start()
    {
        if (Skill) lastUse = Skill.UseCount;
    }

    void Update()
    {
        if (!Skill) return;

        if ((int)Skill.Character != shownCharacter)
        {
            shownCharacter = (int)Skill.Character;
            var info = Skill.Info;
            if (NameText) NameText.text = info.Name;
            if (SkillText) SkillText.text = info.SkillName;
            if (Disc && HasFace) Disc.sprite = Faces[shownCharacter];
            if (Initial) { Initial.text = info.Name.Substring(0, 1); Initial.color = info.Color; }
        }
        Color c = Skill.Info.Color;

        float fill;
        Color ringColor;
        string state;
        Color stateColor;
        if (Skill.IsStunned)
        {
            fill = Skill.IsActive ? Skill.ActiveLeft / Mathf.Max(0.01f, Skill.ActiveDuration) : 1f - Skill.CooldownLeft / Mathf.Max(0.01f, Skill.Cooldown);
            ringColor = CooldownColor;
            state = "STUNNED";
            stateColor = StunTextColor;
        }
        else if (Skill.IsActive)
        {
            fill = Skill.ActiveLeft / Mathf.Max(0.01f, Skill.ActiveDuration);
            ringColor = Color.white;
            state = "ACTIVE";
            stateColor = c;
        }
        else if (!Skill.IsReady)
        {
            fill = 1f - Skill.CooldownLeft / Mathf.Max(0.01f, Skill.Cooldown);
            ringColor = CooldownColor;
            state = Mathf.CeilToInt(Skill.CooldownLeft) + "s";
            stateColor = CooldownTextColor;
        }
        else
        {
            fill = 1f;
            ringColor = c;
            state = "READY";
            stateColor = ReadyTextColor;
        }

        if (Ring) { Ring.fillAmount = fill; Ring.color = ringColor; }
        if (StateText)
        {
            if (state != lastState) { StateText.text = state; lastState = state; }
            StateText.color = stateColor;
        }
        bool ready = Skill.IsReady && !Skill.IsStunned;
        if (KeyHint) KeyHint.SetActive(Skill.IsPlayer && ready);
        if (Glow)
        {
            Glow.gameObject.SetActive(ready || Skill.IsActive);
            Color g = c;
            g.a = Skill.IsActive ? 0.7f : 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f);
            Glow.color = g;
        }
        if (Disc) Disc.color = HasFace ? (ready || Skill.IsActive ? Color.white : new Color(0.55f, 0.55f, 0.55f)) : Color.Lerp(new Color(0.09f, 0.16f, 0.32f), c, Skill.IsActive ? 0.45f : 0f);

        // Pop kecil saat skill siap lagi atau saat dipakai.
        if (ready && !wasReady) punch = 0.6f;
        wasReady = ready;
        if (Skill.UseCount != lastUse) { lastUse = Skill.UseCount; punch = 1f; }
        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 3f);
        float s = 1f + 0.18f * punch * punch;
        transform.localScale = new Vector3(s, s, 1f);
    }
}
