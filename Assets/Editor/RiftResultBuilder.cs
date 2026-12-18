using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = RiftMenuBuilder;

// Menyusun layar VICTORY / DEFEAT di scene "main".
// Jalankan dari menu Unity: Rift Hockey > Build All UI (atau Build Result Screen untuk layar ini saja).
// - CanvasRestart lama tidak dihapus: di-rename "OLD_CanvasRestart" dan dinonaktifkan.
// - UiManager.CanvasRestart / WinTxt / LoseTxt diarahkan ke layar baru, jadi UiManager dan ScoreScript tidak diubah.
// - Aman dijalankan berulang: "ResultUI" dan "MatchServices" hasil build sebelumnya akan diganti.
public static class RiftResultBuilder
{
    static readonly Color PlayerColor = B.Hex("E8594A");
    static readonly Color AiColor = B.Hex("3E96FF");

    [MenuItem("Rift Hockey/Build Result Screen", false, 22)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorUtility.DisplayDialog("Build Result Screen",
                "Scene 'main' akan dibuka dan layar VICTORY / DEFEAT disusun.\n\n" +
                "CanvasRestart lama tidak dihapus, hanya dinonaktifkan dengan nama OLD_CanvasRestart.\nLanjutkan?",
                "Build", "Batal"))
            return;

        B.PrepareAssets();
        var scene = EditorSceneManager.OpenScene(RiftHudBuilder.ScenePath, OpenSceneMode.Single);
        string result = BuildInScene(scene);
        if (result.Contains("GAGAL")) { EditorUtility.DisplayDialog("Build Result Screen", result, "OK"); return; }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Rift Hockey] " + result + "\nFont: " + B.FontStatus);
    }

    // Menyusun layar hasil di scene main yang sudah terbuka. Tidak menyimpan scene (dipakai juga oleh Build All UI).
    internal static string BuildInScene(Scene scene)
    {
        var ui = Object.FindFirstObjectByType<UiManager>(FindObjectsInactive.Include);
        var score = Object.FindFirstObjectByType<ScoreScript>(FindObjectsInactive.Include);
        var ai = Object.FindFirstObjectByType<AiScript>(FindObjectsInactive.Include);
        if (ui == null || score == null)
            return "Result Screen: GAGAL, UiManager atau ScoreScript tidak ditemukan di scene main.";

        foreach (var existing in scene.GetRootGameObjects())
            if (existing.name == "ResultUI" || existing.name == "MatchServices") Object.DestroyImmediate(existing);

        if (ui.CanvasRestart != null && ui.CanvasRestart.name != "ResultUI")
        {
            if (!ui.CanvasRestart.name.StartsWith("OLD_")) ui.CanvasRestart.name = "OLD_" + ui.CanvasRestart.name;
            ui.CanvasRestart.SetActive(false);
        }
        B.EnsureEventSystem();

        // Jam pertandingan + suara tombol (MenuButtonFx memakai MenuAudio).
        var services = new GameObject("MatchServices", typeof(AudioSource), typeof(MenuAudio), typeof(MatchClock));
        var clock = services.GetComponent<MatchClock>();
        clock.Score = score;
        var audio = services.GetComponent<MenuAudio>();
        audio.Hover = B.Sfx("DM-CGS-01"); audio.Click = B.Sfx("DM-CGS-44"); audio.Back = B.Sfx("DM-CGS-40"); audio.Confirm = B.Sfx("DM-CGS-17");
        services.GetComponent<AudioSource>().playOnAwake = false;

        // Canvas di atas HUD
        var canvasGo = B.NewCanvas("ResultUI", 20);
        var rs = canvasGo.AddComponent<ResultScreen>();
        rs.Ui = ui; rs.Score = score; rs.Ai = ai; rs.Clock = clock;
        rs.Group = canvasGo.AddComponent<CanvasGroup>();
        rs.PlayerColor = PlayerColor; rs.AiColor = AiColor;
        rs.VictoryColor = B.Gold; rs.DefeatColor = B.Red; rs.VictoryRibbon = B.Cyan; rs.DefeatRibbon = B.Hex("3A4766");
        Transform root = canvasGo.transform;

        var dim = B.Img(B.New("Dim", root), null, new Color(0.03f, 0.055f, 0.12f, 0.82f), false);
        B.Stretch(dim.rectTransform);
        dim.raycastTarget = true; // menahan klik ke meja di belakangnya

        // Efek kalah: vignette merah
        var defeat = B.Stretch(B.New("DefeatFx", root));
        var redVig = B.Img(B.New("RedVignette", defeat), B.sVignette, new Color(1f, 0.24f, 0.2f, 0.8f), false);
        B.Stretch(redVig.rectTransform);
        redVig.raycastTarget = false;

        // Efek menang: sinar berputar, glow, confetti
        var victory = B.Stretch(B.New("VictoryFx", root));
        var rays = B.Img(B.New("Rays", victory), B.sRays, new Color(B.Gold.r, B.Gold.g, B.Gold.b, 0.35f), false);
        Center(rays.rectTransform, new Vector2(0, 300), new Vector2(1400, 1400));
        rays.raycastTarget = false;
        rays.gameObject.AddComponent<UiSpin>();
        var glow = B.Img(B.New("Glow", victory), B.sGlow, new Color(B.Gold.r, B.Gold.g, B.Gold.b, 0.55f), false);
        Center(glow.rectTransform, new Vector2(0, 300), new Vector2(1000, 520));
        glow.raycastTarget = false;
        var confetti = B.Stretch(B.New("Confetti", victory));
        confetti.gameObject.AddComponent<Canvas>(); // canvas terpisah supaya confetti tidak membangun ulang seluruh UI
        rs.Confetti = confetti.gameObject.AddComponent<UiBurst>();
        rs.VictoryFx = victory.gameObject; rs.DefeatFx = defeat.gameObject;
        rs.Rays = rays.rectTransform; rs.Glow = glow.rectTransform;

        var content = B.Stretch(B.New("Content", root));

        // Judul + pita
        var title = B.New("Title", content);
        Center(title, new Vector2(0, 300), new Vector2(1400, 220));
        rs.Title = B.Txt(title, "VICTORY!", 170, B.Gold);
        rs.Title.enableWordWrapping = false;

        var ribbon = B.Img(B.New("Ribbon", content), B.sRibbon, B.Cyan, true);
        Center(ribbon.rectTransform, new Vector2(0, 170), new Vector2(860, 100));
        ribbon.pixelsPerUnitMultiplier = 1.28f; // tinggi sprite 128 px -> 100 px
        ribbon.raycastTarget = false;
        rs.Ribbon = ribbon;
        var sub = B.Stretch(B.New("Subtitle", ribbon.transform), 90, 26, 90, 6);
        rs.Subtitle = B.Txt(sub, "YOU BEAT THE TACTICAL AI!", 42, Color.white);
        B.AutoSize(rs.Subtitle, 26, 42);

        // Kartu skor: YOU vs AI
        var card = B.Img(B.New("Card", content), B.sPanel, Color.white, true);
        Center(card.rectTransform, new Vector2(0, -20), new Vector2(1200, 280));
        card.raycastTarget = false;
        rs.Card = card.rectTransform;
        rs.PlayerHearts = Side(card.rectTransform, "Player", -1, PlayerColor, B.PlayerRedPath, "YOU");
        rs.AiHearts = Side(card.rectTransform, "Ai", 1, AiColor, B.PlayerBluePath, "AI");

        var caption = B.New("GoalsCaption", card.rectTransform);
        Center(caption, new Vector2(0, 80), new Vector2(300, 40));
        B.Txt(caption, "GOALS", 30, B.TextSoft, false);
        var scoreRt = B.New("Score", card.rectTransform);
        Center(scoreRt, new Vector2(0, -10), new Vector2(360, 130));
        rs.ScoreText = B.Txt(scoreRt, "0 : 0", 110, B.Gold);
        rs.ScoreText.enableWordWrapping = false;

        // Statistik
        var chipSize = new Vector2(360, 70);
        var c0 = B.Chip(content, "TimeChip", "TIME", "00:00", chipSize, 28, 38, Color.white, out var timeValue);
        Center(c0, new Vector2(-380, -215), chipSize);
        var c1 = B.Chip(content, "StreakChip", "WIN STREAK", "0", chipSize, 28, 38, Color.white, out var streakValue);
        Center(c1, new Vector2(0, -215), chipSize);
        var c2 = B.Chip(content, "RecordChip", "VS TACTICAL", "0W - 0L", chipSize, 28, 38, Color.white, out var recordValue);
        Center(c2, new Vector2(380, -215), chipSize);
        rs.TimeValue = timeValue;
        rs.StreakValue = streakValue;
        rs.StreakLabel = c1.Find("Label").GetComponent<TMP_Text>();
        rs.RecordValue = recordValue;
        rs.RecordLabel = c2.Find("Label").GetComponent<TMP_Text>();
        rs.Chips = new[] { c0, c1, c2 };

        // Cap "NEW BEST TIME!" / "FIRST CLEAR!" di samping judul
        var badge = B.Img(B.New("Badge", content), B.sPill, B.Gold, true);
        Center(badge.rectTransform, new Vector2(560, 405), new Vector2(360, 64));
        badge.rectTransform.localRotation = Quaternion.Euler(0, 0, 8);
        badge.pixelsPerUnitMultiplier = 40f / 64f;
        badge.raycastTarget = false;
        rs.Badge = badge.rectTransform;
        rs.BadgeText = B.Txt(B.Stretch(B.New("Label", badge.transform), 10, 2, 10, 0), "NEW BEST TIME!", 34, B.Ink, false);
        B.AutoSize(rs.BadgeText, 22, 34);

        // Tombol
        var menuBtn = B.Btn(content, "MenuButton", "MAIN MENU", B.Navy, new Vector2(320, 100), 42, MenuButtonFx.ClickSound.Back);
        Center((RectTransform)menuBtn.transform, rs.MenuPos, new Vector2(320, 100));
        var rematch = B.Btn(content, "RematchButton", "REMATCH", B.Cyan, new Vector2(380, 116), 56, MenuButtonFx.ClickSound.Confirm);
        Center((RectTransform)rematch.transform, rs.RematchPos, new Vector2(380, 116));
        var next = B.Btn(content, "NextButton", "NEXT: ELITE", B.Gold, new Vector2(400, 116), 50, MenuButtonFx.ClickSound.Confirm);
        Center((RectTransform)next.transform, rs.NextPos, new Vector2(400, 116));
        rs.NextLabel = next.GetComponentInChildren<TMP_Text>();
        UnityEventTools.AddPersistentListener(menuBtn.onClick, rs.BackToMenu);
        UnityEventTools.AddPersistentListener(rematch.onClick, rs.Rematch);
        UnityEventTools.AddPersistentListener(next.onClick, rs.NextDifficulty);
        rs.MenuButton = menuBtn; rs.RematchButton = rematch; rs.NextButton = next;

        // Arahkan UiManager ke layar baru
        Undo.RecordObject(ui, "Build Result Screen");
        ui.CanvasRestart = canvasGo;
        ui.WinTxt = victory.gameObject;
        ui.LoseTxt = defeat.gameObject;
        EditorUtility.SetDirty(ui);
        EditorUtility.SetDirty(rs);

        canvasGo.SetActive(false); // muncul sendiri saat HP salah satu pihak habis
        return "Result Screen: OK";
    }

    // Satu sisi kartu skor: potret striker, nama, dan deretan hati. side = -1 kiri (pemain), 1 kanan (AI).
    static RectTransform Side(RectTransform card, string name, int side, Color color, string spritePath, string label)
    {
        var ring = B.Img(B.New(name + "Portrait", card), B.sCircle, color, false);
        Center(ring.rectTransform, new Vector2(510 * side, 0), new Vector2(150, 150));
        ring.raycastTarget = false;
        var face = B.Img(B.New("Striker", ring.transform), AssetDatabase.LoadAssetAtPath<Sprite>(spritePath), Color.white, false);
        Center(face.rectTransform, Vector2.zero, new Vector2(108, 108));
        face.preserveAspect = true;
        face.raycastTarget = false;

        // Nama dan hati rata ke arah tengah kartu: kiri untuk pemain, kanan untuk AI.
        var pivot = new Vector2(side < 0 ? 0f : 1f, 0.5f);
        var n = B.New(name + "Name", card);
        B.Anchor(n, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pivot, new Vector2(415 * side, 55), new Vector2(300, 70));
        B.Txt(n, label, 52, Color.white, true, side < 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);

        var row = B.New(name + "Hearts", card);
        B.Anchor(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pivot, new Vector2(415 * side, -35), new Vector2(330, 60));
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8;
        layout.childAlignment = side < 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        layout.reverseArrangement = side > 0; // hati pertama paling dekat ke potret
        layout.childControlWidth = false; layout.childControlHeight = false;
        layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;
        for (int i = 0; i < 5; i++) // 5 hati hanya untuk pratinjau; jumlah asli mengikuti ScoreScript.StartingHealth
        {
            var h = B.Img(B.New("Heart" + i, row), B.sHeart, color, false);
            h.rectTransform.sizeDelta = new Vector2(52, 52);
            h.preserveAspect = true;
            h.raycastTarget = false;
        }
        return row;
    }

    static void Center(RectTransform rt, Vector2 pos, Vector2 size) =>
        B.Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
}
