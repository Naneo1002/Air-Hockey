using UnityEngine;

// Tiga karakter Rift Hockey dan skill-nya. Skill diaktifkan pemain dengan tombol SHIFT.
// - Volt    : musuh terkena stun 1,5 detik (efek petir).            Cooldown 30 detik.
// - Phantom : puck tembus striker musuh selama 1,5 detik (kabut hitam). Cooldown 30 detik.
// - Bastion : striker jadi 2x lebih besar selama 5 detik (efek besi).  Cooldown 30 detik.
// Angka gameplay bisa diubah di Inspector komponen CharacterSkill; nilai di sini adalah default + teks UI.
public enum CharacterId { Volt = 0, Phantom = 1, Bastion = 2 }

public static class CharacterData
{
    public const int Count = 3;
    public const float DefaultCooldown = 30f;

    public struct Info
    {
        public string Name;
        public string SkillName;
        public string Description;
        public float Duration;
        public Color Color;
    }

    static readonly Info[] infos =
    {
        new Info
        {
            Name = "VOLT", SkillName = "THUNDER STUN",
            Description = "Strikes the enemy with lightning. They can't move for 1.5 s.",
            Duration = 1.5f, Color = new Color(1f, 0.81f, 0.25f),
        },
        new Info
        {
            Name = "PHANTOM", SkillName = "GHOST PUCK",
            Description = "Black mist swallows the puck. It passes through the enemy for 1.5 s.",
            Duration = 1.5f, Color = new Color(0.61f, 0.42f, 1f),
        },
        new Info
        {
            Name = "BASTION", SkillName = "IRON WALL",
            Description = "Turns your striker to iron and doubles its size for 5 s.",
            Duration = 5f, Color = new Color(0.62f, 0.72f, 0.82f),
        },
    };

    public static Info Get(CharacterId id) => infos[Mathf.Clamp((int)id, 0, Count - 1)];

    public static CharacterId Clamp(int index) => (CharacterId)Mathf.Clamp(index, 0, Count - 1);

    public static CharacterId RandomCharacter() => (CharacterId)Random.Range(0, Count);
}
