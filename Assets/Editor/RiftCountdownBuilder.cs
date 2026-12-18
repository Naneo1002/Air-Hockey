using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = RiftMenuBuilder;

// Menyusun hitung mundur GET READY! -> 3 -> 2 -> 1 -> GO! di scene "main".
// Jalankan dari menu Unity: Rift Hockey > Build Match Countdown (atau Build All UI).
// - Hanya menambah objek "CountdownUI"; HUD, layar hasil, dan script gameplay tidak diubah.
// - Aman dijalankan berulang: "CountdownUI" hasil build sebelumnya akan diganti.
public static class RiftCountdownBuilder
{
    [MenuItem("Rift Hockey/Build Match Countdown", false, 23)]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Build Match Countdown", "Keluar dari Play Mode dulu, lalu jalankan lagi.", "OK");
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
        EditorUtility.DisplayDialog("Build Match Countdown", result, "OK");
    }

    // Menyusun hitung mundur di scene main yang sudah terbuka. Tidak menyimpan scene (dipakai juga oleh Build All UI).
    internal static string BuildInScene(Scene scene)
    {
        var score = Object.FindFirstObjectByType<ScoreScript>(FindObjectsInactive.Include);
        var puck = Object.FindFirstObjectByType<PuckScript>(FindObjectsInactive.Include);
        var ui = Object.FindFirstObjectByType<UiManager>(FindObjectsInactive.Include);
        var ai = Object.FindFirstObjectByType<AiScript>(FindObjectsInactive.Include);
        var player = Object.FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        if (score == null || puck == null)
            return "Countdown: GAGAL, ScoreScript atau PuckScript tidak ditemukan di scene main.";

        foreach (var existing in scene.GetRootGameObjects())
            if (existing.name == "CountdownUI") Object.DestroyImmediate(existing);

        // Di atas HUD (10), di bawah layar hasil (20). Tidak ada yang bisa diklik.
        var canvasGo = B.NewCanvas("CountdownUI", 15);
        Object.DestroyImmediate(canvasGo.GetComponent<GraphicRaycaster>());
        var group = canvasGo.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        Transform root = canvasGo.transform;

        var dim = B.Img(B.New("Dim", root), null, new Color(B.Ink.r, B.Ink.g, B.Ink.b, 0f), false);
        B.Stretch(dim.rectTransform);
        dim.raycastTarget = false;

        // Di atas garis tengah (area AI), supaya puck dan striker pemain tetap terlihat saat bersiap.
        var center = B.New("Center", root);
        var mid = new Vector2(0.5f, 0.5f);
        B.Anchor(center, mid, mid, mid, new Vector2(0, 200), new Vector2(1100, 420));

        var glow = B.Img(B.New("Glow", center), B.sGlow, new Color(1f, 1f, 1f, 0f), false);
        B.Anchor(glow.rectTransform, mid, mid, mid, Vector2.zero, new Vector2(560, 560));
        glow.raycastTarget = false;

        var numberRt = B.New("Number", center);
        B.Anchor(numberRt, mid, mid, mid, Vector2.zero, new Vector2(1100, 320));
        var number = B.Txt(numberRt, "3", 230, B.Red);
        number.enableWordWrapping = false;

        var subRt = B.New("Subtitle", center);
        B.Anchor(subRt, mid, mid, mid, new Vector2(0, -125), new Vector2(1000, 70));
        var subtitle = B.Txt(subRt, "VS TACTICAL AI", 44, Color.white);
        B.AutoSize(subtitle, 28, 44);

        var source = canvasGo.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;

        var cd = canvasGo.AddComponent<MatchCountdown>();
        cd.Score = score;
        cd.Ui = ui;
        cd.Ai = ai;
        cd.Puck = puck.GetComponent<Rigidbody2D>();
        cd.Player = player;
        cd.Group = group;
        cd.Number = number;
        cd.Subtitle = subtitle;
        cd.Glow = glow;
        cd.Dim = dim;
        cd.NumberColors = new[] { B.Red, B.Hex("FF9F40"), B.Gold };
        cd.GoColor = B.Green;
        cd.Source = source;
        // Paket "Casual Game Sounds U6": 03 = bip pendek (dinaikkan 1 oktaf), 27 = denting dua nada untuk GO!
        cd.Beep = B.Sfx("DM-CGS-03");
        cd.Go = B.Sfx("DM-CGS-27");
        EditorUtility.SetDirty(cd);

        string warn = "";
        if (ai == null) warn += " AiScript tidak ditemukan, AI tidak ditahan.";
        if (player == null) warn += " PlayerMovement tidak ditemukan.";
        if (cd.Beep == null || cd.Go == null) warn += " File suara DM-CGS-03 / DM-CGS-27 tidak ditemukan.";
        return "Countdown: CountdownUI disusun (GET READY, 3, 2, 1, GO!)." + warn;
    }
}
