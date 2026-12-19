using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = RiftMenuBuilder;

// Menyusun HUD pertandingan di scene "main".
// Jalankan dari menu Unity: Rift Hockey > Build All UI (atau Build Match HUD untuk HUD saja).
// - CanvasGame lama tidak dihapus: di-rename "OLD_CanvasGame" dan dinonaktifkan.
// - ScoreScript.AiScoreTxt / PlayerScoreTxt dan UiManager.CanvasGame diarahkan ke HUD baru,
//   jadi script gameplay tidak perlu diubah.
// - Aman dijalankan berulang: "MatchHUD" hasil build sebelumnya akan diganti.
public static class RiftHudBuilder
{
    internal const string ScenePath = "Assets/Scenes/main.unity";
    const string PlayerSpritePath = B.PlayerRedPath;
    const string AiSpritePath = B.PlayerBluePath;

    static readonly Color PlayerColor = B.PlayerSide;
    static readonly Color AiColor = B.AiSide;

    [MenuItem("Rift Hockey/Build Match HUD", false, 21)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorUtility.DisplayDialog("Build Match HUD",
                "Scene 'main' akan dibuka dan HUD barunya disusun.\n\n" +
                "CanvasGame lama tidak dihapus, hanya dinonaktifkan dengan nama OLD_CanvasGame.\nLanjutkan?",
                "Build", "Batal"))
            return;

        B.PrepareAssets();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string result = BuildInScene(scene);
        if (result.Contains("GAGAL")) { EditorUtility.DisplayDialog("Build Match HUD", result, "OK"); return; }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Rift Hockey] " + result + "\nFont: " + B.FontStatus);
    }

    // Menyusun HUD di scene main yang sudah terbuka. Tidak menyimpan scene (dipakai juga oleh Build All UI).
    internal static string BuildInScene(Scene scene)
    {
        var score = Object.FindFirstObjectByType<ScoreScript>(FindObjectsInactive.Include);
        var ui = Object.FindFirstObjectByType<UiManager>(FindObjectsInactive.Include);
        var ai = Object.FindFirstObjectByType<AiScript>(FindObjectsInactive.Include);
        if (score == null || ui == null)
            return "Match HUD: GAGAL, ScoreScript atau UiManager tidak ditemukan di scene main.";

        foreach (var existing in scene.GetRootGameObjects())
            if (existing.name == "MatchHUD") Object.DestroyImmediate(existing);

        if (ui.CanvasGame != null && ui.CanvasGame.name != "MatchHUD")
        {
            if (!ui.CanvasGame.name.StartsWith("OLD_")) ui.CanvasGame.name = "OLD_" + ui.CanvasGame.name;
            ui.CanvasGame.SetActive(false);
        }

        // Canvas
        var canvasGo = B.NewCanvas("MatchHUD", 10);
        var root = canvasGo.transform;

        var hud = canvasGo.AddComponent<MatchHud>();
        hud.Score = score;
        hud.Ai = ai;
        hud.PlayerColor = PlayerColor;
        hud.AiColor = AiColor;

        // Latar di luar arena jadi tinta gelap supaya panel komik menonjol.
        var cam = Object.FindFirstObjectByType<Camera>();
        if (cam != null) { cam.backgroundColor = B.Hex("1C1D21"); EditorUtility.SetDirty(cam); }

        B.PageFrame(root);
        // Panel potret karakter di kiri (pemain) dan kanan (AI).
        Portrait(root, "PlayerPortrait", new Vector2(0, 0), new Vector2(56, 348), 1.5f, score, true);
        Portrait(root, "AiPortrait", new Vector2(1, 1), new Vector2(-56, -348), 1.5f, score, false);

        // AI di atas meja -> panel kanan atas. Pemain di bawah -> panel kiri bawah.
        hud.AiPanel = Panel(root, "AiPanel", new Vector2(1, 1), new Vector2(-40, -40), AiColor,
            AssetDatabase.LoadAssetAtPath<Sprite>(AiSpritePath), "AI", "TACTICAL", true);
        hud.PlayerPanel = Panel(root, "PlayerPanel", new Vector2(0, 0), new Vector2(40, 40), PlayerColor,
            AssetDatabase.LoadAssetAtPath<Sprite>(PlayerSpritePath), "YOU", "PLAYER", false);

        // Banner GOAL! di tengah layar
        var banner = B.New("GoalBanner", root);
        B.Anchor(banner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 260));
        hud.GoalBanner = banner.gameObject.AddComponent<CanvasGroup>();
        hud.GoalBanner.blocksRaycasts = false;
        hud.GoalBanner.interactable = false;
        var boom = B.Img(B.New("Burst", banner), B.sBurst, B.Red, false);
        B.Anchor(boom.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1000, 560));
        boom.raycastTarget = false;
        hud.GoalBurst = boom;
        var title = B.New("Title", banner);
        B.Anchor(title, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 170));
        hud.GoalTitle = B.Txt(title, "GOAL!", 160, B.Gold);
        var sub = B.New("Subtitle", banner);
        B.Anchor(sub, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 80));
        hud.GoalSubtitle = B.Txt(sub, "YOU SCORED!", 60, Color.white);
        banner.gameObject.SetActive(false);

        // Arahkan script lama ke HUD baru
        Undo.RecordObject(score, "Build Match HUD");
        score.AiScoreTxt = hud.AiPanel.HealthText;
        score.PlayerScoreTxt = hud.PlayerPanel.HealthText;
        EditorUtility.SetDirty(score);
        Undo.RecordObject(ui, "Build Match HUD");
        ui.CanvasGame = canvasGo;
        EditorUtility.SetDirty(ui);

        Selection.activeGameObject = canvasGo;
        return "Match HUD: OK";
    }

    // Panel komik berisi potret karakter + balon kata saat gol. Karakter mengikuti CharacterSkill saat Play.
    static void Portrait(Transform parent, string name, Vector2 corner, Vector2 offset, float tilt, ScoreScript score, bool isPlayer)
    {
        var frame = B.Img(B.New(name, parent), B.sPanel, Color.white, true);
        B.Anchor(frame.rectTransform, corner, corner, corner, offset, new Vector2(440, 545));
        frame.raycastTarget = false;
        frame.rectTransform.localRotation = Quaternion.Euler(0, 0, tilt);
        var art = B.Img(B.New("Art", frame.transform), B.portraits[isPlayer ? 0 : 2], Color.white, false);
        B.Stretch(art.rectTransform, 24, 32, 30, 24);
        art.raycastTarget = false;

        var bubble = B.Img(B.New("Bubble", frame.transform), B.sBubble, Color.white, true);
        B.Anchor(bubble.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(40, -60), new Vector2(350, 170));
        bubble.raycastTarget = false;
        var text = B.Txt(B.Stretch(B.New("Text", bubble.transform), 22, 52, 22, 14), "...", 34, B.TextInk, false);
        B.AutoSize(text, 20, 34);
        text.enableWordWrapping = true;

        var p = frame.gameObject.AddComponent<CharacterPortrait>();
        p.Score = score;
        p.IsPlayer = isPlayer;
        p.Art = art;
        p.Arts = B.portraits;
        p.Bubble = bubble.rectTransform;
        p.BubbleText = text;
        foreach (var s in Object.FindObjectsByType<CharacterSkill>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (s.IsPlayer == isPlayer) p.Skill = s;
        bubble.gameObject.SetActive(false);
    }

    static HealthPanel Panel(Transform parent, string name, Vector2 corner, Vector2 offset, Color color, Sprite portrait,
        string label, string subLabel, bool portraitOnRight)
    {
        const float W = 500, H = 170;
        var img = B.Img(B.New(name, parent), B.sPanel, Color.white, true);
        var rt = img.rectTransform;
        B.Anchor(rt, corner, corner, corner, offset, new Vector2(W, H));
        img.raycastTarget = false;
        var panel = rt.gameObject.AddComponent<HealthPanel>();
        panel.ShakeTarget = rt;
        panel.FullColor = color;
        panel.EmptyColor = B.EmptyHeart;

        // Kilatan warna saat kena gol
        var flash = B.Img(B.New("Flash", rt), B.sPanel, new Color(color.r, color.g, color.b, 0f), true);
        B.Stretch(flash.rectTransform);
        flash.raycastTarget = false;
        panel.Flash = flash;

        // Potret striker dalam lingkaran
        float px = portraitOnRight ? W - 95 : 95;
        var ring = B.Img(B.New("Portrait", rt), B.L("ui_circle"), color, false);
        B.Anchor(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(px, 0), new Vector2(136, 136));
        ring.raycastTarget = false;
        var face = B.Img(B.New("Striker", ring.transform), portrait, Color.white, false);
        B.Anchor(face.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100));
        face.preserveAspect = true;
        face.raycastTarget = false;

        // Area info (nama, sub-label, angka HP, hati)
        float left = portraitOnRight ? 30 : 185;
        float right = portraitOnRight ? 185 : 30;
        var info = B.Stretch(B.New("Info", rt), left, 14, right, 14);

        var n = B.New("Name", info);
        B.Anchor(n, new Vector2(0, 1), new Vector2(0.6f, 1), new Vector2(0, 1), new Vector2(0, -4), new Vector2(0, 56));
        panel.NameText = B.Txt(n, label, 46, Color.white, true, TextAlignmentOptions.Left);

        var s = B.New("Sub", info);
        B.Anchor(s, new Vector2(0, 1), new Vector2(0.7f, 1), new Vector2(0, 1), new Vector2(0, -56), new Vector2(0, 30));
        panel.SubText = B.Txt(s, subLabel, 24, B.TextInk, false, TextAlignmentOptions.Left);

        var num = B.New("HP", info);
        B.Anchor(num, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -2), new Vector2(80, 64));
        panel.HealthText = B.Txt(num, "5", 56, B.Gold, true, TextAlignmentOptions.Right);
        var hpLabel = B.New("HPLabel", info);
        B.Anchor(hpLabel, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-50, -14), new Vector2(60, 40));
        B.Txt(hpLabel, "HP", 24, B.TextInk, false, TextAlignmentOptions.Right);

        // Deretan hati: satu template, sisanya dibuat saat Play sesuai ScoreScript.StartingHealth
        var row = B.New("Hearts", info);
        B.Anchor(row, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 2), new Vector2(0, 54));
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 6;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = false; layout.childControlHeight = false;
        layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;
        panel.HeartContainer = row;

        Image template = null;
        for (int i = 0; i < 5; i++) // 5 hati hanya untuk pratinjau di Editor
        {
            var h = B.Img(B.New("Heart" + i, row), B.L("ui_heart"), color, false);
            h.rectTransform.sizeDelta = new Vector2(50, 50);
            h.preserveAspect = true;
            h.raycastTarget = false;
            if (i == 0) template = h;
        }
        panel.HeartTemplate = template;
        return panel;
    }
}
