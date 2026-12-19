using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Kotak preview besar di layar SELECT CHARACTER (satu untuk Player, satu untuk AI).
// Menampilkan karakter yang sedang dipilih: ikon, nama, skill, deskripsi, dan cooldown.
// Index -1 = RANDOM (karakter diundi saat pertandingan dimulai).
public class CharacterPreview : MonoBehaviour
{
    public Image Disc;
    [Tooltip("Wajah karakter, urut sesuai CharacterId, terakhir = Random.")]
    public Sprite[] Faces;
    public TMP_Text Letter;
    public TMP_Text NameText;
    public TMP_Text SkillText;
    public TMP_Text DescriptionText;
    public TMP_Text CooldownText;
    public Image Glow;
    public Color RandomColor = new Color(0.61f, 0.42f, 1f);

    private int shown = int.MinValue;
    private float punch;
    private Color color = Color.white;
    private bool random;

    public void Show(int index)
    {
        if (index == shown) return;
        bool first = shown == int.MinValue;
        shown = index;
        random = index < 0;

        if (random)
        {
            color = RandomColor;
            Set(Letter, "?");
            Set(NameText, "RANDOM");
            Set(SkillText, "SURPRISE PICK");
            Set(DescriptionText, "Volt, Phantom or Bastion is picked at random when the match starts.");
            Set(CooldownText, "");
        }
        else
        {
            var info = CharacterData.Get(CharacterData.Clamp(index));
            color = info.Color;
            Set(Letter, info.Name.Substring(0, 1));
            Set(NameText, info.Name);
            Set(SkillText, info.SkillName);
            Set(DescriptionText, info.Description);
            Set(CooldownText, "COOLDOWN " + Mathf.RoundToInt(CharacterData.DefaultCooldown) + "s");
        }
        bool hasFaces = Faces != null && Faces.Length > CharacterData.Count;
        if (Disc && hasFaces) Disc.sprite = Faces[random ? CharacterData.Count : (int)CharacterData.Clamp(index)];
        if (Disc) Disc.color = hasFaces ? Color.white : color;
        if (Letter) Letter.color = color;
        if (SkillText) SkillText.color = color;
        if (!first) punch = 1f;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        punch = Mathf.MoveTowards(punch, 0f, dt * 4f);
        if (Disc)
        {
            float s = 1f + 0.2f * punch * punch;
            Disc.rectTransform.localScale = new Vector3(s, s, 1f);
            float rot = 5f * Mathf.Sin(Time.unscaledTime * 2.5f);
            Disc.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
        }
        if (Glow)
        {
            Color g = color;
            g.a = 0.35f + 0.2f * Mathf.Sin(Time.unscaledTime * 3f) + 0.3f * punch;
            Glow.color = g;
        }
    }

    private static void Set(TMP_Text t, string s)
    {
        if (t) t.text = s;
    }
}
