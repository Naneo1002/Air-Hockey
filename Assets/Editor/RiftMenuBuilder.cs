using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Menyusun ulang UI scene "Main Menu" secara otomatis.
// Jalankan dari menu Unity: Rift Hockey > Build Main Menu UI.
// - UI lama tidak dihapus: root Canvas lama di-rename jadi "OLD_..." dan dinonaktifkan.
// - Aman dijalankan berulang: "MenuCanvas" hasil build sebelumnya akan diganti.
public static class RiftMenuBuilder
{
    const string ScenePath = "Assets/Scenes/Main Menu.unity";
    const string ArtDir = "Assets/Art/UI/Menu/";
    const string SplashPath = "Assets/Art/UI/SplashScreen.jpg";
    const string PuckPath = "Assets/Art/Puck.png";
    const string FontTtfPath = "Assets/Fonts/LilitaOne-Regular.ttf";
    const string FontAssetPath = "Assets/Fonts/LilitaOne SDF.asset";
    const string FontMatPath = "Assets/Fonts/LilitaOne SDF - Outline.mat";
    const string SfxDir = "Assets/Casual Game Sounds U6/CasualGameSounds/";

    // Palet diambil dari splash art.
    internal static readonly Color Ink = Hex("0A1024");
    internal static readonly Color Cyan = Hex("3EC6E0");
    internal static readonly Color Red = Hex("E8594A");
    internal static readonly Color Navy = Hex("2E5296");
    internal static readonly Color NavyDark = Hex("162A52");
    internal static readonly Color Gold = Hex("FFCE40");
    internal static readonly Color Green = Hex("5BD17A");
    internal static readonly Color Purple = Hex("9B6BFF");
    internal static readonly Color TextSoft = Hex("C9D8F2");

    internal static Sprite sButton, sCard, sPanel, sPill, sPillFill, sBox, sCheck, sGlow, sSpark, sGradient, sVignette;
    internal static TMP_FontAsset font;
    internal static Material fontMat;

    [MenuItem("Rift Hockey/Build Main Menu UI")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorUtility.DisplayDialog("Build Main Menu UI",
                "Scene 'Main Menu' akan dibuka dan UI barunya disusun ulang.\n\n" +
                "UI lama tidak dihapus, hanya dinonaktifkan dan diberi nama OLD_.\nLanjutkan?",
                "Build", "Batal"))
            return;

        ImportSprites();
        LoadSprites();
        font = GetOrCreateFont();
        fontMat = GetOrCreateOutlineMaterial(font);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "MenuCanvas" || root.name == "MenuController") { Object.DestroyImmediate(root); continue; }
            if (root.name.StartsWith("OLD_")) continue;
            if (root.GetComponentInChildren<Canvas>(true) != null || root.GetComponentInChildren<MainMenu>(true) != null)
            {
                root.name = "OLD_" + root.name;
                root.SetActive(false);
            }
        }

        EnsureEventSystem();
        BuildUI();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Rift Hockey] Main Menu UI selesai dibuat. Tekan Play untuk mencoba.");
    }

    // ------------------------------------------------------------------ assets

    // Dipakai juga oleh RiftHudBuilder.
    internal static void PrepareAssets()
    {
        ImportSprites();
        LoadSprites();
        font = GetOrCreateFont();
        fontMat = GetOrCreateOutlineMaterial(font);
    }

    internal static void ImportSprites()
    {
        AssetDatabase.Refresh();
        var borders = new Dictionary<string, Vector4>
        {   // x=left, y=bottom, z=right, w=top
            { "ui_button", new Vector4(44, 52, 44, 44) },
            { "ui_card", new Vector4(50, 56, 50, 50) },
            { "ui_panel", new Vector4(62, 62, 62, 62) },
            { "ui_pill", new Vector4(20, 20, 20, 20) },
            { "ui_pill_fill", new Vector4(20, 20, 20, 20) },
            { "ui_box", new Vector4(22, 22, 22, 22) },
        };
        string[] names = { "ui_button", "ui_card", "ui_panel", "ui_pill", "ui_pill_fill", "ui_box", "ui_check", "ui_glow", "ui_spark", "ui_gradient", "ui_vignette", "ui_stripes", "ui_heart", "ui_circle" };
        foreach (var n in names)
        {
            string path = ArtDir + n + ".png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogWarning("[Rift Hockey] Sprite tidak ditemukan: " + path); continue; }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteBorder = borders.TryGetValue(n, out var b) ? b : Vector4.zero;
            s.spritePixelsPerUnit = 100;
            ti.SetTextureSettings(s);
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = n == "ui_stripes" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }

        // Pastikan splash bisa dipakai sebagai Sprite UI.
        var splash = AssetImporter.GetAtPath(SplashPath) as TextureImporter;
        if (splash != null && (splash.textureType != TextureImporterType.Sprite || splash.maxTextureSize < 2048))
        {
            splash.textureType = TextureImporterType.Sprite;
            splash.spriteImportMode = SpriteImportMode.Single;
            if (splash.maxTextureSize < 2048) splash.maxTextureSize = 2048;
            splash.SaveAndReimport();
        }
    }

    internal static void LoadSprites()
    {
        sButton = L("ui_button"); sCard = L("ui_card"); sPanel = L("ui_panel");
        sPill = L("ui_pill"); sPillFill = L("ui_pill_fill"); sBox = L("ui_box"); sCheck = L("ui_check");
        sGlow = L("ui_glow"); sSpark = L("ui_spark"); sGradient = L("ui_gradient"); sVignette = L("ui_vignette");
    }

    internal static Sprite LargestSprite(string path)
    {
        Sprite best = null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite sp && (best == null || sp.rect.width * sp.rect.height > best.rect.width * best.rect.height)) best = sp;
        return best;
    }

    internal static Sprite L(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + n + ".png");

    internal static TMP_FontAsset GetOrCreateFont()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing) return existing;

        var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtfPath);
        if (ttf == null)
        {
            Debug.LogWarning("[Rift Hockey] Font Lilita One tidak ditemukan, memakai font default TMP.");
            return TMP_Settings.defaultFontAsset;
        }

        try
        {
            var fa = TMP_FontAsset.CreateFontAsset(ttf, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            fa.name = "LilitaOne SDF";
            AssetDatabase.CreateAsset(fa, FontAssetPath);
            fa.atlasTextures[0].name = "LilitaOne SDF Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = "LilitaOne SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);

            string chars = "";
            for (char c = (char)32; c < 127; c++) chars += c;
            fa.TryAddCharacters(chars + "…•");
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(FontAssetPath);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Rift Hockey] Gagal membuat font asset, memakai font default TMP. " + e.Message);
            return TMP_Settings.defaultFontAsset;
        }
    }

    internal static Material GetOrCreateOutlineMaterial(TMP_FontAsset fa)
    {
        if (fa == null) return null;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(FontMatPath);
        bool isNew = mat == null;
        if (isNew) mat = new Material(fa.material) { name = "LilitaOne SDF - Outline" };
        var sdf = Shader.Find("TextMeshPro/Distance Field");
        if (sdf) mat.shader = sdf;
        mat.EnableKeyword("OUTLINE_ON");
        mat.SetTexture(ShaderUtilities.ID_MainTex, fa.atlasTexture);
        mat.SetColor(ShaderUtilities.ID_OutlineColor, Ink);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.18f);
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.02f, 0.04f, 0.1f, 0.85f));
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.7f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.3f);
        mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
        if (isNew) AssetDatabase.CreateAsset(mat, FontMatPath);
        else EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    internal static void EnsureEventSystem()
    {
        var es = Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
        if (es == null)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            es = go.GetComponent<EventSystem>();
        }
        // EventSystem lama mungkin berada di dalam root yang sudah dinonaktifkan.
        if (!es.gameObject.activeInHierarchy)
        {
            es.transform.SetParent(null);
            es.gameObject.SetActive(true);
        }
        if (es.GetComponent<BaseInputModule>() == null) es.gameObject.AddComponent<StandaloneInputModule>();
    }

    // ------------------------------------------------------------------ layout

    internal static void BuildUI()
    {
        // Controller + audio
        var controllerGo = new GameObject("MenuController", typeof(AudioSource), typeof(MenuAudio), typeof(MainMenu));
        var menu = controllerGo.GetComponent<MainMenu>();
        var audio = controllerGo.GetComponent<MenuAudio>();
        audio.Hover = Sfx("DM-CGS-01"); audio.Click = Sfx("DM-CGS-44"); audio.Back = Sfx("DM-CGS-40"); audio.Confirm = Sfx("DM-CGS-17");
        controllerGo.GetComponent<AudioSource>().playOnAwake = false;

        // Canvas
        var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.layer = 5;
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = false;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;

        // Background (gerak pelan) + overlay
        var bgRoot = Stretch(New("Background", root));
        bgRoot.gameObject.AddComponent<MenuBackgroundFx>();
        var bgImg = Img(New("Splash", bgRoot), LargestSprite(SplashPath), Color.white, false);
        bgImg.raycastTarget = false;
        var fitter = bgImg.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;

        var grad = Img(New("BottomShade", root), sGradient, Color.white, false);
        Anchor(grad.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 560));
        grad.raycastTarget = false;
        var vig = Img(New("Vignette", root), sVignette, Color.white, false);
        Stretch(vig.rectTransform); vig.raycastTarget = false;

        var sparks = Stretch(New("Sparks", root)).gameObject.AddComponent<FloatingSparks>();
        sparks.SparkSprite = sSpark;

        // ---------- TITLE ----------
        var title = MakeScreen("TitleScreen", root);
        var press = New("PressAnyKey", title.transform);
        Anchor(press, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1200, 90));
        press.gameObject.AddComponent<CanvasGroup>();
        press.gameObject.AddComponent<PulseAlpha>();
        Txt(press, "PRESS ANY KEY TO START", 58, Color.white);

        // ---------- MAIN ----------
        var main = MakeScreen("MainScreen", root);
        var play = Btn(main.transform, "PlayButton", "PLAY", Cyan, new Vector2(560, 140), 86, MenuButtonFx.ClickSound.Confirm);
        Anchor(play.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 270), new Vector2(560, 140));
        play.GetComponent<MenuButtonFx>().IdleBob = true;
        UnityEventTools.AddPersistentListener(play.onClick, menu.OpenDifficulty);

        var settings = Btn(main.transform, "SettingsButton", "SETTINGS", Navy, new Vector2(300, 96), 46, MenuButtonFx.ClickSound.Click);
        Anchor(settings.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(-140, 135), new Vector2(270, 96));
        UnityEventTools.AddPersistentListener(settings.onClick, menu.OpenSettings);

        var quit = Btn(main.transform, "QuitButton", "QUIT", Red, new Vector2(300, 96), 46, MenuButtonFx.ClickSound.Click);
        Anchor(quit.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(140, 135), new Vector2(270, 96));
        UnityEventTools.AddPersistentListener(quit.onClick, menu.OpenQuit);

        // ---------- DIFFICULTY ----------
        var diff = MakeScreen("DifficultyScreen", root);
        Dim(diff.transform, 0.72f);
        var dTitle = New("Title", diff.transform);
        Anchor(dTitle, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(1400, 110));
        Txt(dTitle, "SELECT DIFFICULTY", 92, Color.white);
        var dSub = New("Subtitle", diff.transform);
        Anchor(dSub, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -185), new Vector2(1400, 50));
        Txt(dSub, "Choose your AI opponent", 38, TextSoft, false);

        var cards = new List<DifficultyCard>();
        cards.Add(Card(diff.transform, menu, AiScript.Difficulty.Rookie, "ROOKIE", Green, 1, -480,
            "Slow reactions and loose aim. Perfect for learning the rink.", 0.60f, 0.25f, 0.60f));
        cards.Add(Card(diff.transform, menu, AiScript.Difficulty.Tactical, "TACTICAL", Gold, 2, 0,
            "Reads your shots and defends its goal. A fair fight.", 0.75f, 0.50f, 0.80f));
        cards.Add(Card(diff.transform, menu, AiScript.Difficulty.Elite, "ELITE", Red, 3, 480,
            "Lightning reflexes and near-perfect prediction. Good luck.", 0.90f, 0.70f, 0.95f));
        menu.Cards = cards.ToArray();

        var dBack = Btn(diff.transform, "BackButton", "BACK", Navy, new Vector2(260, 92), 44, MenuButtonFx.ClickSound.Back);
        Anchor(dBack.transform as RectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(210, 95), new Vector2(260, 92));
        UnityEventTools.AddPersistentListener(dBack.onClick, menu.OpenMain);

        var start = Btn(diff.transform, "StartButton", "START", Gold, new Vector2(420, 120), 70, MenuButtonFx.ClickSound.Confirm);
        Anchor(start.transform as RectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-290, 105), new Vector2(420, 120));
        start.GetComponent<MenuButtonFx>().IdleBob = true;
        UnityEventTools.AddPersistentListener(start.onClick, menu.StartMatch);
        menu.StartButton = start;

        // ---------- SETTINGS ----------
        var set = MakeScreen("SettingsScreen", root);
        Dim(set.transform, 0.6f);
        var panel = Panel(set.transform, new Vector2(960, 640));
        var sTitle = New("Title", panel);
        Anchor(sTitle, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -95), new Vector2(800, 100));
        Txt(sTitle, "SETTINGS", 84, Color.white);

        var settingsMenu = set.gameObject.AddComponent<SettingsMenu>();
        Label(panel, "MASTER VOLUME", new Vector2(-400, 60));
        settingsMenu.VolumeSlider = SliderUI(panel, new Vector2(150, 60), new Vector2(420, 44));
        var volVal = New("VolumeValue", panel);
        Anchor(volVal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(410, 60), new Vector2(120, 60));
        settingsMenu.VolumeValue = Txt(volVal, "80%", 44, Gold, false, TextAlignmentOptions.Right);

        Label(panel, "FULLSCREEN", new Vector2(-400, -50));
        settingsMenu.FullscreenToggle = ToggleUI(panel, new Vector2(-22, -50));

        var sBack = Btn(panel, "BackButton", "BACK", Cyan, new Vector2(300, 96), 46, MenuButtonFx.ClickSound.Back);
        Anchor(sBack.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 95), new Vector2(300, 96));
        UnityEventTools.AddPersistentListener(sBack.onClick, menu.OpenMain);

        // ---------- QUIT ----------
        var q = MakeScreen("QuitScreen", root);
        Dim(q.transform, 0.6f);
        var qPanel = Panel(q.transform, new Vector2(820, 440));
        var qTitle = New("Title", qPanel);
        Anchor(qTitle, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(700, 100));
        Txt(qTitle, "QUIT GAME?", 80, Color.white);
        var qSub = New("Message", qPanel);
        Anchor(qSub, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(680, 90));
        Txt(qSub, "Are you sure you want to leave the rink?", 36, TextSoft, false);
        var no = Btn(qPanel, "NoButton", "NO", Navy, new Vector2(260, 96), 50, MenuButtonFx.ClickSound.Back);
        Anchor(no.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(-150, 95), new Vector2(260, 96));
        UnityEventTools.AddPersistentListener(no.onClick, menu.OpenMain);
        var yes = Btn(qPanel, "YesButton", "YES", Red, new Vector2(260, 96), 50, MenuButtonFx.ClickSound.Click);
        Anchor(yes.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(150, 95), new Vector2(260, 96));
        UnityEventTools.AddPersistentListener(yes.onClick, menu.QuitGame);

        // ---------- LOADING ----------
        var load = MakeScreen("LoadingScreen", root);
        var lbg = Img(New("Backdrop", load.transform), null, Hex("070D1E"), false);
        Stretch(lbg.rectTransform);
        var lTitle = New("Title", load.transform);
        Anchor(lTitle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1000, 110));
        Txt(lTitle, "LOADING", 96, Color.white);

        var track = Img(New("ProgressBar", load.transform), sPill, NavyDark, true);
        Anchor(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(900, 44));
        var fillArea = Stretch(New("FillArea", track.transform), 8, 8, 8, 8);
        var fill = Img(New("Fill", fillArea), sPillFill, Cyan, true);
        fill.pixelsPerUnitMultiplier = 1.4f;
        fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1);
        fill.rectTransform.offsetMin = Vector2.zero; fill.rectTransform.offsetMax = Vector2.zero;
        menu.LoadingFill = fill.rectTransform;
        var pct = New("Percent", load.transform);
        Anchor(pct, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -85), new Vector2(300, 60));
        menu.LoadingPercent = Txt(pct, "0%", 44, Gold, false);
        var tip = New("Tip", load.transform);
        Anchor(tip, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(1400, 90));
        menu.LoadingTip = Txt(tip, "TIP:", 36, TextSoft, false);

        // ---------- Version + Fader ----------
        var ver = New("Version", root);
        Anchor(ver, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 24), new Vector2(300, 44));
        menu.VersionText = Txt(ver, "v1.0", 30, TextSoft, false, TextAlignmentOptions.BottomRight);

        var faderImg = Img(New("Fader", root), null, Color.black, false);
        Stretch(faderImg.rectTransform);
        faderImg.raycastTarget = false;
        var fader = faderImg.gameObject.AddComponent<CanvasGroup>();
        fader.alpha = 0f; fader.blocksRaycasts = false; fader.interactable = false;

        // ---------- Wiring ----------
        menu.TitleScreen = title; menu.MainScreen = main; menu.DifficultyScreen = diff;
        menu.SettingsScreen = set; menu.QuitScreen = q; menu.LoadingScreen = load; menu.Fader = fader;
        menu.MainFirst = play; menu.SettingsFirst = settingsMenu.VolumeSlider; menu.QuitFirst = no;

        // Saat di Editor, tampilkan layar utama supaya mudah dilihat; script akan mengatur ulang saat Play.
        foreach (var g in new[] { title, diff, set, q, load }) g.gameObject.SetActive(false);

        EditorUtility.SetDirty(menu);
        Selection.activeGameObject = controllerGo;
    }

    // ------------------------------------------------------------------ helpers

    internal static DifficultyCard Card(Transform parent, MainMenu menu, AiScript.Difficulty d, string name, Color color, int level, float x,
        string desc, float speed, float reaction, float accuracy)
    {
        var rt = New(name + "Card", parent);
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -10), new Vector2(430, 560));
        var card = rt.gameObject.AddComponent<DifficultyCard>();
        card.Difficulty = d; card.Speed = speed; card.Reaction = reaction; card.Accuracy = accuracy;
        card.Group = rt.gameObject.AddComponent<CanvasGroup>();

        var glow = Img(New("Glow", rt), sGlow, new Color(color.r, color.g, color.b, 0.6f), false);
        Anchor(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 900));
        glow.raycastTarget = false;
        card.Glow = glow;

        var frame = Img(New("SelectedFrame", rt), sCard, Gold, true);
        Stretch(frame.rectTransform, -14, -14, -14, -14);
        frame.raycastTarget = false;
        card.SelectedFrame = frame.gameObject;

        var body = Img(New("Body", rt), sCard, NavyDark, true);
        Stretch(body.rectTransform);

        var header = Img(New("Header", body.transform), sCard, color, true);
        Anchor(header.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(-32, 120));
        header.raycastTarget = false;
        Txt(Stretch(New("Label", header.transform), 0, 8, 0, 0), name, 66, Color.white);

        // Indikator tingkat kesulitan (1-3 pil)
        for (int i = 0; i < 3; i++)
        {
            var pip = Img(New("Pip" + i, body.transform), sPill, i < level ? color : new Color(0.2f, 0.28f, 0.45f), true);
            Anchor(pip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 74, -178), new Vector2(62, 28));
            pip.pixelsPerUnitMultiplier = 1.5f;
            pip.raycastTarget = false;
        }

        var dtx = New("Description", body.transform);
        Anchor(dtx, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -212), new Vector2(370, 120));
        Txt(dtx, desc, 30, TextSoft, false, TextAlignmentOptions.Top);

        card.SpeedFill = StatBar(body.transform, "SPEED", -350, color);
        card.ReactionFill = StatBar(body.transform, "REACTION", -415, color);
        card.AccuracyFill = StatBar(body.transform, "ACCURACY", -480, color);

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = body;
        btn.colors = Colors();
        var fx = rt.gameObject.AddComponent<MenuButtonFx>();
        fx.HoverScale = 1.04f;
        UnityEventTools.AddIntPersistentListener(btn.onClick, menu.SelectDifficulty, (int)d);
        card.SetSelected(false);
        return card;
    }

    internal static RectTransform StatBar(Transform parent, string label, float y, Color color)
    {
        var l = New(label + "Label", parent);
        Anchor(l, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-95, y), new Vector2(170, 40));
        Txt(l, label, 26, Color.white, false, TextAlignmentOptions.Left);
        var track = Img(New(label + "Bar", parent), sPill, new Color(0.08f, 0.13f, 0.27f), true);
        Anchor(track.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(95, y), new Vector2(190, 26));
        track.pixelsPerUnitMultiplier = 1.6f;
        track.raycastTarget = false;
        var area = Stretch(New("FillArea", track.transform), 5, 5, 5, 5);
        var fill = Img(New("Fill", area), sPillFill, color, true);
        fill.pixelsPerUnitMultiplier = 2.5f;
        fill.raycastTarget = false;
        fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0.5f, 1);
        fill.rectTransform.offsetMin = Vector2.zero; fill.rectTransform.offsetMax = Vector2.zero;
        return fill.rectTransform;
    }

    internal static Slider SliderUI(Transform parent, Vector2 pos, Vector2 size)
    {
        var rt = New("VolumeSlider", parent);
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        var bg = Img(New("Background", rt), sPill, new Color(0.06f, 0.1f, 0.22f), true);
        Stretch(bg.rectTransform, 0, 6, 0, 6);
        bg.pixelsPerUnitMultiplier = 1.4f;
        var fillArea = Stretch(New("Fill Area", rt), 10, 13, 22, 13);
        var fill = Img(New("Fill", fillArea), sPillFill, Cyan, true);
        fill.pixelsPerUnitMultiplier = 2.4f;
        Stretch(fill.rectTransform);
        var handleArea = Stretch(New("Handle Slide Area", rt), 22, 0, 22, 0);
        var handle = Img(New("Handle", handleArea), AssetDatabase.LoadAssetAtPath<Sprite>(PuckPath) ?? sBox, Color.white, false);
        handle.rectTransform.sizeDelta = new Vector2(60, 0);
        handle.preserveAspect = true;

        var s = rt.gameObject.AddComponent<Slider>();
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0; s.maxValue = 1; s.value = 0.8f;
        s.colors = Colors();
        var fx = rt.gameObject.AddComponent<MenuButtonFx>();
        fx.HoverScale = 1.03f; fx.PressScale = 1f; fx.Sound = MenuButtonFx.ClickSound.None;
        return s;
    }

    internal static Toggle ToggleUI(Transform parent, Vector2 pos)
    {
        var rt = New("FullscreenToggle", parent);
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(76, 76));
        var box = Img(New("Box", rt), sBox, Color.white, true);
        Stretch(box.rectTransform);
        var check = Img(New("Check", box.transform), sCheck, Cyan, false);
        Stretch(check.rectTransform, 4, 4, 4, 4);
        var t = rt.gameObject.AddComponent<Toggle>();
        t.targetGraphic = box;
        t.graphic = check;
        t.isOn = true;
        t.colors = Colors();
        var fx = rt.gameObject.AddComponent<MenuButtonFx>();
        fx.Sound = MenuButtonFx.ClickSound.None;
        return t;
    }

    internal static void Label(Transform parent, string text, Vector2 pos)
    {
        var rt = New(text.Replace(" ", "") + "Label", parent);
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), pos, new Vector2(360, 60));
        Txt(rt, text, 42, Color.white, true, TextAlignmentOptions.Left);
    }

    internal static RectTransform Panel(Transform parent, Vector2 size)
    {
        var p = Img(New("Panel", parent), sPanel, Color.white, true);
        Anchor(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return p.rectTransform;
    }

    internal static void Dim(Transform parent, float alpha)
    {
        var d = Img(New("Dim", parent), null, new Color(0.02f, 0.04f, 0.1f, alpha), false);
        Stretch(d.rectTransform);
        d.raycastTarget = true; // menahan klik ke layar di belakangnya
    }

    internal static CanvasGroup MakeScreen(string name, Transform parent)
    {
        var rt = Stretch(New(name, parent));
        return rt.gameObject.AddComponent<CanvasGroup>();
    }

    internal static Button Btn(Transform parent, string name, string label, Color color, Vector2 size, float fontSize, MenuButtonFx.ClickSound sound)
    {
        var img = Img(New(name, parent), sButton, color, true);
        img.rectTransform.sizeDelta = size;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.colors = Colors();
        var labelRt = Stretch(New("Label", img.transform), 0, 10, 0, 0); // naik sedikit karena ada "bibir" bawah tombol
        Txt(labelRt, label, fontSize, Color.white);
        var fx = img.gameObject.AddComponent<MenuButtonFx>();
        fx.Sound = sound;
        return b;
    }

    internal static ColorBlock Colors()
    {
        var c = ColorBlock.defaultColorBlock;
        c.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        c.highlightedColor = Color.white;
        c.selectedColor = Color.white;
        c.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        c.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        c.fadeDuration = 0.08f;
        return c;
    }

    internal static TextMeshProUGUI Txt(RectTransform rt, string text, float size, Color color, bool outline = true,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        if (font) t.font = font;
        if (outline && fontMat) t.fontSharedMaterial = fontMat;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        t.characterSpacing = outline ? 2f : 0f;
        return t;
    }

    internal static Image Img(RectTransform rt, Sprite sprite, Color color, bool sliced)
    {
        var i = rt.gameObject.AddComponent<Image>();
        i.sprite = sprite;
        i.color = color;
        i.type = sliced && sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        return i;
    }

    internal static RectTransform New(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    internal static RectTransform Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    internal static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot;
        rt.sizeDelta = size; rt.anchoredPosition = pos;
    }

    internal static AudioClip Sfx(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + n + ".wav");

    internal static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
}
