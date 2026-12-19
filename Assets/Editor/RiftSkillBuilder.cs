using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = RiftMenuBuilder;

// Memasang skill karakter di scene "main":
// - CharacterSkill pada striker pemain (PlayerMovement) dan striker AI (AiScript), saling terhubung.
// - "SkillHUD": indikator skill pemain (kiri bawah, di atas panel HP) dan AI (kanan atas, di bawah panel HP).
// Jalankan dari menu Unity: Rift Hockey > Build Character Skills (atau Build All UI).
// Aman dijalankan berulang: CharacterSkill yang sudah ada dipakai ulang (angka di Inspector tidak di-reset),
// "SkillHUD" hasil build sebelumnya diganti.
public static class RiftSkillBuilder
{
    static readonly Color PlayerColor = B.PlayerSide;
    static readonly Color AiColor = B.AiSide;

    // Suara dari paket "Casual Game Sounds U6". Ganti di Inspector CharacterSkill kalau kurang cocok.
    const string VoltSfx = "DM-CGS-28";
    const string PhantomSfx = "DM-CGS-32";
    const string BastionSfx = "DM-CGS-12";

    [MenuItem("Rift Hockey/Build Character Skills", false, 24)]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Build Character Skills", "Keluar dari Play Mode dulu, lalu jalankan lagi.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        B.PrepareAssets();
        var scene = EditorSceneManager.OpenScene(RiftHudBuilder.ScenePath, OpenSceneMode.Single);
        string result = BuildInScene(scene);
        if (!result.Contains("GAGAL"))
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log("[Rift Hockey] " + result);
        EditorUtility.DisplayDialog("Build Character Skills", result, "OK");
    }

    // Tidak menyimpan scene (dipakai juga oleh Build All UI).
    internal static string BuildInScene(Scene scene)
    {
        var player = Object.FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        var ai = Object.FindFirstObjectByType<AiScript>(FindObjectsInactive.Include);
        var score = Object.FindFirstObjectByType<ScoreScript>(FindObjectsInactive.Include);
        var puck = Object.FindFirstObjectByType<PuckScript>(FindObjectsInactive.Include);
        if (player == null || ai == null || puck == null)
            return "Skills: GAGAL, PlayerMovement, AiScript atau PuckScript tidak ditemukan di scene main.";

        var pSkill = Setup(player.gameObject, true, CharacterId.Volt);
        var aSkill = Setup(ai.gameObject, false, CharacterId.Bastion);
        Link(pSkill, aSkill, score, puck, null);
        Link(aSkill, pSkill, score, puck, ai);

        foreach (var existing in scene.GetRootGameObjects())
            if (existing.name == "SkillHUD") Object.DestroyImmediate(existing);

        // Di atas HUD (10), di bawah hitung mundur (15) dan layar hasil (20). Tidak ada yang bisa diklik.
        var canvasGo = B.NewCanvas("SkillHUD", 11);
        Object.DestroyImmediate(canvasGo.GetComponent<GraphicRaycaster>());
        Transform root = canvasGo.transform;
        Widget(root, "PlayerSkill", new Vector2(0, 0), new Vector2(40, 226), PlayerColor, pSkill, true);
        Widget(root, "AiSkill", new Vector2(1, 1), new Vector2(-40, -226), AiColor, aSkill, false);

        BuildSfx(scene, puck);
        LinkPortraits();

        string warn = "";
        if (score == null) warn += " ScoreScript tidak ditemukan: cooldown tidak di-reset saat REMATCH.";
        if (pSkill.VoltSound == null) warn += " File suara skill tidak ditemukan.";
        return "Skills: Volt/Phantom/Bastion dipasang di striker pemain dan AI (SHIFT), SkillHUD disusun." + warn;
    }

    // HUD disusun sebelum skill dipasang, jadi potret dihubungkan di sini.
    static void LinkPortraits()
    {
        foreach (var p in Object.FindObjectsByType<CharacterPortrait>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (var s in Object.FindObjectsByType<CharacterSkill>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (s.IsPlayer == p.IsPlayer) { p.Skill = s; EditorUtility.SetDirty(p); }
    }

    // Canvas "ComicSfx": tulisan POW! / KRAKOOM! di titik tumbukan dan saat skill dipakai. Di bawah HUD (10).
    static void BuildSfx(Scene scene, PuckScript puck)
    {
        foreach (var existing in scene.GetRootGameObjects())
            if (existing.name == "ComicSfx") Object.DestroyImmediate(existing);
        var go = B.NewCanvas("ComicSfx", 9);
        Object.DestroyImmediate(go.GetComponent<GraphicRaycaster>());
        var sfx = go.AddComponent<ComicSfx>();
        var item = B.New("Template", go.transform);
        var mid = new Vector2(0.5f, 0.5f);
        B.Anchor(item, mid, mid, mid, Vector2.zero, new Vector2(230, 170));
        item.gameObject.AddComponent<CanvasGroup>();
        var burst = B.Img(item, B.sBurst, Color.white, false);
        burst.raycastTarget = false;
        var t = B.Txt(B.Stretch(B.New("Text", item)), "POW!", 58, Color.white);
        t.enableWordWrapping = false;
        sfx.Template = item;
        item.gameObject.SetActive(false);
    }

    static CharacterSkill Setup(GameObject go, bool isPlayer, CharacterId defaultCharacter)
    {
        var skill = go.GetComponent<CharacterSkill>();
        if (skill == null)
        {
            skill = Undo.AddComponent<CharacterSkill>(go);
            skill.Character = defaultCharacter;
        }
        Undo.RecordObject(skill, "Build Character Skills");
        skill.IsPlayer = isPlayer;

        // AudioSource khusus skill (komponen terpisah supaya tidak mengganggu suara lain).
        if (skill.Source == null || skill.Source.gameObject != go)
        {
            var src = Undo.AddComponent<AudioSource>(go);
            skill.Source = src;
        }
        skill.Source.playOnAwake = false;
        skill.Source.spatialBlend = 0f;
        skill.VoltSound = B.Sfx(VoltSfx);
        skill.PhantomSound = B.Sfx(PhantomSfx);
        skill.BastionSound = B.Sfx(BastionSfx);
        EditorUtility.SetDirty(skill.Source);
        return skill;
    }

    static void Link(CharacterSkill skill, CharacterSkill opponent, ScoreScript score, PuckScript puck, AiScript ai)
    {
        skill.Opponent = opponent;
        skill.Score = score;
        skill.Puck = puck.GetComponent<Rigidbody2D>();
        skill.Ai = ai;
        EditorUtility.SetDirty(skill);
    }

    static SkillWidget Widget(Transform parent, string name, Vector2 corner, Vector2 offset, Color sideColor,
        CharacterSkill skill, bool isPlayer)
    {
        const float W = 500, H = 100;
        var bg = B.Img(B.New(name, parent), B.sPill, new Color(B.ChipBg.r, B.ChipBg.g, B.ChipBg.b, 0.92f), true);
        bg.pixelsPerUnitMultiplier = 40f / H;
        bg.raycastTarget = false;
        var rt = bg.rectTransform;
        B.Anchor(rt, corner, corner, new Vector2(0.5f, 0.5f), offset + new Vector2(corner.x > 0.5f ? -W / 2 : W / 2, corner.y > 0.5f ? -H / 2 : H / 2), new Vector2(W, H));
        var w = rt.gameObject.AddComponent<SkillWidget>();
        w.Skill = skill;

        var glow = B.Img(B.New("Glow", rt), B.sGlow, new Color(1f, 1f, 1f, 0.4f), false);
        B.Anchor(glow.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(50, 0), new Vector2(180, 180));
        glow.raycastTarget = false;
        w.Glow = glow;

        // Lingkaran luar = cincin cooldown (Filled Radial).
        var track = B.Img(B.New("RingTrack", rt), B.sCircle, B.Ink, false);
        B.Anchor(track.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(50, 0), new Vector2(92, 92));
        track.raycastTarget = false;
        var ring = B.Img(B.New("Ring", track.transform), B.sCircle, Color.white, false);
        B.Stretch(ring.rectTransform);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.fillClockwise = false;
        ring.fillAmount = 1f;
        ring.raycastTarget = false;
        w.Ring = ring;

        var disc = B.Img(B.New("Disc", track.transform), B.faces[0], Color.white, false);
        B.Anchor(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78, 78));
        disc.raycastTarget = false;
        w.Disc = disc;
        w.Faces = B.faces;
        w.CooldownColor = B.EmptyHeart;

        var nm = B.New("Name", rt);
        B.Anchor(nm, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(112, 14), new Vector2(210, 46));
        w.NameText = B.Txt(nm, "VOLT", 38, Color.white, true, TextAlignmentOptions.Left);
        B.AutoSize(w.NameText, 26, 38);

        var sk = B.New("SkillName", rt);
        B.Anchor(sk, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(112, -22), new Vector2(230, 28));
        w.SkillText = B.Txt(sk, "THUNDER STUN", 22, B.TextInk, false, TextAlignmentOptions.Left);
        B.AutoSize(w.SkillText, 16, 22);

        var st = B.New("State", rt);
        B.Anchor(st, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-28, isPlayer ? 14 : 0), new Vector2(150, 46));
        w.StateText = B.Txt(st, "READY", 36, B.Green, true, TextAlignmentOptions.Right);
        B.AutoSize(w.StateText, 24, 36);

        if (isPlayer)
        {
            var key = B.Img(B.New("KeyHint", rt), B.sPill, B.Red, true);
            B.Anchor(key.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-28, -24), new Vector2(96, 30));
            key.pixelsPerUnitMultiplier = 40f / 30f;
            key.raycastTarget = false;
            B.Txt(B.Stretch(B.New("Label", key.transform), 0, 1, 0, 0), "SHIFT", 22, Color.white, false);
            w.KeyHint = key.gameObject;
        }

        // Garis tipis warna sisi (merah pemain / biru AI) di tepi bawah.
        var line = B.Img(B.New("SideLine", rt), B.sPillFill, sideColor, true);
        B.Anchor(line.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 9), new Vector2(-120, 6));
        line.raycastTarget = false;
        return w;
    }
}
