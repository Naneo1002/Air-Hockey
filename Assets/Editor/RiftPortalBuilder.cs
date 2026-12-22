using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = RiftMenuBuilder;

// Memasang portal rift dan HUD hitung mundurnya di scene "main".
// Jalankan dari menu Unity: Rift Hockey > Build Rift Portals (atau Build All UI).
// Aman dijalankan berulang: objek "RiftPortals" dipakai ulang (angka di Inspector tidak di-reset),
// "RiftHUD" hasil build sebelumnya diganti.
public static class RiftPortalBuilder
{
    // Suara dari paket "Casual Game Sounds U6". Ganti di Inspector RiftPortals kalau kurang cocok.
    const string OpenSfx = "DM-CGS-45";
    const string TeleportSfx = "DM-CGS-32";

    [MenuItem("Rift Hockey/Build Rift Portals", false, 25)]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Build Rift Portals", "Keluar dari Play Mode dulu, lalu jalankan lagi.", "OK");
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
        EditorUtility.DisplayDialog("Build Rift Portals", result, "OK");
    }

    // Tidak menyimpan scene (dipakai juga oleh Build All UI).
    internal static string BuildInScene(Scene scene)
    {
        var puck = Object.FindFirstObjectByType<PuckScript>(FindObjectsInactive.Include);
        var player = Object.FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        var ai = Object.FindFirstObjectByType<AiScript>(FindObjectsInactive.Include);
        var score = Object.FindFirstObjectByType<ScoreScript>(FindObjectsInactive.Include);
        if (puck == null || player == null || ai == null)
            return "Rift: GAGAL, PuckScript, PlayerMovement atau AiScript tidak ditemukan di scene main.";

        var rift = Object.FindFirstObjectByType<RiftPortals>(FindObjectsInactive.Include);
        if (rift == null) rift = new GameObject("RiftPortals").AddComponent<RiftPortals>();
        rift.Puck = puck.GetComponent<Rigidbody2D>();
        rift.PlayerStriker = player.GetComponent<Rigidbody2D>();
        rift.AiStriker = ai.GetComponent<Rigidbody2D>();
        rift.Score = score;
        if (rift.Source == null) rift.Source = rift.gameObject.AddComponent<AudioSource>();
        rift.Source.playOnAwake = false;
        rift.Source.spatialBlend = 0f;
        if (rift.OpenSound == null) rift.OpenSound = B.Sfx(OpenSfx);
        if (rift.TeleportSound == null) rift.TeleportSound = B.Sfx(TeleportSfx);
        EditorUtility.SetDirty(rift);

        foreach (var existing in scene.GetRootGameObjects())
            if (existing.name == "RiftHUD") Object.DestroyImmediate(existing);

        // Sejajar SkillHUD (11), di bawah hitung mundur (15) dan layar hasil (20). Tidak ada yang bisa diklik.
        var canvasGo = B.NewCanvas("RiftHUD", 11);
        Object.DestroyImmediate(canvasGo.GetComponent<GraphicRaycaster>());
        Widget(canvasGo.transform, rift);

        string warn = "";
        if (score == null) warn += " ScoreScript tidak ditemukan: jadwal rift tidak diulang saat REMATCH.";
        if (rift.OpenSound == null || rift.TeleportSound == null) warn += " File suara rift tidak ditemukan.";
        return "Rift: portal dan hitung mundur (RiftHUD) dipasang." + warn;
    }

    // Tepi kiri, sejajar garis tengah arena: tidak memihak panel pemain maupun AI dan tidak menutupi meja.
    static void Widget(Transform parent, RiftPortals rift)
    {
        const float W = 400, H = 130;
        var left = new Vector2(0, 0.5f);
        var mid = new Vector2(0.5f, 0.5f);

        var bg = B.Img(B.New("RiftCountdown", parent), B.sPill, new Color(B.ChipBg.r, B.ChipBg.g, B.ChipBg.b, 0.92f), true);
        bg.pixelsPerUnitMultiplier = 40f / H;
        bg.raycastTarget = false;
        var rt = bg.rectTransform;
        B.Anchor(rt, left, left, mid, new Vector2(40 + W / 2, 0), new Vector2(W, H));
        var w = rt.gameObject.AddComponent<RiftWidget>();
        w.Rift = rift;
        w.OpenColor = B.Purple;
        w.WarningColor = B.Gold;

        var glow = B.Img(B.New("Glow", rt), B.sGlow, new Color(1f, 1f, 1f, 0f), false);
        B.Anchor(glow.rectTransform, left, left, mid, new Vector2(65, 0), new Vector2(230, 230));
        glow.raycastTarget = false;
        w.Glow = glow;

        var track = B.Img(B.New("RingTrack", rt), B.sCircle, new Color(0.05f, 0.08f, 0.18f), false);
        B.Anchor(track.rectTransform, left, left, mid, new Vector2(65, 0), new Vector2(118, 118));
        track.raycastTarget = false;
        var ring = B.Img(B.New("Ring", track.transform), B.sCircle, w.WaitColor, false);
        B.Stretch(ring.rectTransform);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.fillAmount = 0f;
        ring.raycastTarget = false;
        w.Ring = ring;

        var disc = B.Img(B.New("Disc", track.transform), B.sCircle, B.NavyDark, false);
        B.Anchor(disc.rectTransform, mid, mid, mid, Vector2.zero, new Vector2(94, 94));
        disc.raycastTarget = false;
        w.Seconds = B.Txt(B.Stretch(B.New("Seconds", disc.transform), 0, 3, 0, 0), "12", 54, Color.white);

        var title = B.New("Title", rt);
        B.Anchor(title, left, left, left, new Vector2(142, 18), new Vector2(236, 50));
        w.Title = B.Txt(title, "NEXT RIFT", 42, Color.white, true, TextAlignmentOptions.Left);
        B.AutoSize(w.Title, 26, 42);

        var state = B.New("State", rt);
        B.Anchor(state, left, left, left, new Vector2(142, -26), new Vector2(236, 34));
        w.State = B.Txt(state, "CHARGING", 26, B.TextSoft, false, TextAlignmentOptions.Left);
        B.AutoSize(w.State, 18, 26);
    }
}
