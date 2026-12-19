using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Menyusun ulang UI scene "Main Menu" secara otomatis.
// Jalankan dari menu Unity: Rift Hockey > Build All UI (atau Build Main Menu UI untuk scene ini saja).
// - UI lama tidak dihapus: root Canvas lama di-rename jadi "OLD_..." dan dinonaktifkan.
// - Aman dijalankan berulang: "MenuCanvas" hasil build sebelumnya akan diganti.
public static class RiftMenuBuilder
{
    internal const string ScenePath = "Assets/Scenes/Main Menu.unity";
    const string ArtDir = "Assets/Art/UI/Menu/";
    const string SplashPath = "Assets/Art/UI/SplashScreenComic.jpg";
    internal const string PuckPath = "Assets/Art/Puck.png";
    internal const string PlayerRedPath = "Assets/Art/PlayerRed.png";
    internal const string PlayerBluePath = "Assets/Art/PlayerBlue.png";
    const string FontTtfPath = "Assets/Fonts/LilitaOne-Regular.ttf";
    const string FontAssetPath = "Assets/Fonts/LilitaOne SDF.asset";
    const string FontMatPath = "Assets/Fonts/LilitaOne SDF - Outline.mat";
    const string SfxDir = "Assets/Casual Game Sounds U6/CasualGameSounds/";

    // Pengaturan atlas font (SDF). Padding besar supaya outline tebal tetap rapi.
    const int FontSamplingSize = 90;
    const int FontPadding = 14;
    const int FontAtlasSize = 2048;

    // Palet komik: tinta hitam, kertas krem, merah darah, kuning narasi, biru kusam.
    internal static readonly Color Ink = Hex("0B0A0C");
    internal static readonly Color Cyan = Hex("2F9DB8");
    internal static readonly Color Red = Hex("C92A1E");
    internal static readonly Color Navy = Hex("4A6373");
    internal static readonly Color NavyDark = Hex("26292E");
    internal static readonly Color Gold = Hex("F2B91F");
    internal static readonly Color Green = Hex("7FB04A");
    internal static readonly Color Purple = Hex("7E5BC2");
    internal static readonly Color TextSoft = Hex("F2E8D0");   // teks di atas latar gelap
    internal static readonly Color TextInk = Hex("1A1613");    // teks di atas kertas
    internal static readonly Color Paper = Hex("F2E8D0");
    internal static readonly Color PlayerSide = Hex("D5301F");
    internal static readonly Color AiSide = Hex("2F8FB3");
    internal static readonly Color EmptyHeart = Hex("8A8172");
    internal static readonly Color ChipBg = Hex("F7DE8B");

    internal static Sprite sButton, sCard, sPanel, sPill, sPillFill, sBox, sCheck, sGlow, sSpark, sGradient, sVignette,
        sHeart, sCircle, sRays, sRibbon, sBurst, sBubble, sFrame, sFocus;
    // Potret karakter, urut sesuai CharacterId (Volt, Phantom, Bastion) lalu Random.
    internal static Sprite[] faces, portraits;
    const string CharDir = "Assets/Art/Characters/";
    static readonly string[] CharFiles = { "volt", "phantom", "bastion", "random" };
    internal static TMP_FontAsset font;
    internal static Material fontMat;
    internal static string FontStatus = "-";

    [MenuItem("Rift Hockey/Build Main Menu UI", false, 20)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorUtility.DisplayDialog("Build Main Menu UI",
                "Scene 'Main Menu' akan dibuka dan UI barunya disusun ulang.\n\n" +
                "UI lama tidak dihapus, hanya dinonaktifkan dan diberi nama OLD_.\nLanjutkan?",
                "Build", "Batal"))
            return;

        PrepareAssets();
        string result = BuildScene();
        Debug.Log("[Rift Hockey] " + result + "\nFont: " + FontStatus);
    }

    // Membuka scene Main Menu, menyusun UI, lalu menyimpan scene. Tanpa dialog (dipakai juga oleh Build All UI).
    internal static string BuildScene()
    {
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
        return "Main Menu: OK";
    }

    // ------------------------------------------------------------------ assets

    // Dipakai juga oleh RiftHudBuilder dan RiftResultBuilder.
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
            { "ui_button", new Vector4(48, 52, 100, 40) },
            { "ui_card", new Vector4(40, 56, 70, 40) },
            { "ui_panel", new Vector4(50, 62, 62, 50) },
            { "ui_pill", new Vector4(20, 20, 20, 20) },
            { "ui_pill_fill", new Vector4(20, 20, 20, 20) },
            { "ui_box", new Vector4(22, 22, 22, 22) },
            { "ui_ribbon", new Vector4(140, 32, 140, 24) },
            { "ui_bubble", new Vector4(100, 60, 32, 32) },
            { "ui_frame", new Vector4(32, 32, 32, 32) },
        };
        string[] names =
        {
            "ui_button", "ui_card", "ui_panel", "ui_pill", "ui_pill_fill", "ui_box", "ui_check", "ui_glow", "ui_spark",
            "ui_gradient", "ui_vignette", "ui_stripes", "ui_heart", "ui_circle", "ui_rays", "ui_ribbon",
            "ui_burst", "ui_bubble", "ui_frame", "ui_focus",
        };
        var paths = new List<string>();
        foreach (var n in names) paths.Add(ArtDir + n + ".png");
        foreach (var c in CharFiles) { paths.Add(CharDir + "char_" + c + ".png"); paths.Add(CharDir + "face_" + c + ".png"); }
        foreach (var path in paths)
        {
            string n = System.IO.Path.GetFileNameWithoutExtension(path);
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
        sHeart = L("ui_heart"); sCircle = L("ui_circle"); sRays = L("ui_rays"); sRibbon = L("ui_ribbon");
        sBurst = L("ui_burst"); sBubble = L("ui_bubble"); sFrame = L("ui_frame"); sFocus = L("ui_focus");
        faces = Array.ConvertAll(CharFiles, c => AssetDatabase.LoadAssetAtPath<Sprite>(CharDir + "face_" + c + ".png"));
        portraits = Array.ConvertAll(CharFiles, c => AssetDatabase.LoadAssetAtPath<Sprite>(CharDir + "char_" + c + ".png"));
    }

    internal static Sprite LargestSprite(string path)
    {
        Sprite best = null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite sp && (best == null || sp.rect.width * sp.rect.height > best.rect.width * best.rect.height)) best = sp;
        return best;
    }

    internal static Sprite L(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + n + ".png");

    // ------------------------------------------------------------------ font

    internal static TMP_FontAsset GetOrCreateFont()
    {
        // 1. Hasil build sebelumnya.
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (IsUsable(existing)) { FontStatus = "Lilita One (sudah ada)"; return existing; }

        // 2. Font asset Lilita yang dibuat manual lewat Window > TextMeshPro > Font Asset Creator.
        foreach (var guid in AssetDatabase.FindAssets("Lilita t:TMP_FontAsset"))
        {
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (IsUsable(fa)) { FontStatus = "Lilita One (" + fa.name + ")"; return fa; }
        }

        // 3. Buat baru dari LilitaOne-Regular.ttf.
        var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtfPath);
        if (ttf == null)
        {
            Debug.LogWarning("[Rift Hockey] " + FontTtfPath + " tidak ditemukan.");
        }
        else
        {
            if (existing != null) AssetDatabase.DeleteAsset(FontAssetPath); // sisa asset yang rusak
            try
            {
                var created = CreateFontAsset(ttf);
                if (IsUsable(created)) { FontStatus = "Lilita One (baru dibuat)"; return created; }
                Debug.LogWarning("[Rift Hockey] Font asset Lilita One dibuat tetapi atlasnya kosong.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Rift Hockey] Gagal membuat font asset Lilita One: " + e);
            }
        }

        // 4. Cadangan: font default TextMeshPro.
        var fallback = TMP_Settings.defaultFontAsset;
        FontStatus = "GAGAL membuat Lilita One, sementara memakai " + (fallback ? fallback.name : "font default") + " (detail di Console)";
        return fallback;
    }

    static bool IsUsable(TMP_FontAsset fa) =>
        fa != null && fa.atlasTexture != null && fa.atlasTexture.width > 0 && fa.characterTable != null && fa.characterTable.Count > 0;

    static TMP_FontAsset CreateFontAsset(Font ttf)
    {
        // TMP 3.0.6 membuat tekstur atlas 0x0 yang ditolak Unity 2023.1 ("Failed to create texture because of
        // invalid parameters"). Coba API resminya dulu (versi TMP yang lebih baru sudah memperbaikinya),
        // lalu pakai cara manual dengan tekstur berukuran penuh.
        TMP_FontAsset fa = null;
        try
        {
            fa = TMP_FontAsset.CreateFontAsset(ttf, FontSamplingSize, FontPadding, GlyphRenderMode.SDFAA,
                FontAtlasSize, FontAtlasSize, AtlasPopulationMode.Dynamic);
        }
        catch (Exception) { fa = null; }
        if (fa == null) fa = CreateFontAssetManually(ttf);
        if (fa == null) return null;

        fa.name = "LilitaOne SDF";
        AssetDatabase.CreateAsset(fa, FontAssetPath);
        var atlas = fa.atlasTextures[0];
        atlas.name = "LilitaOne SDF Atlas";
        AssetDatabase.AddObjectToAsset(atlas, fa);
        fa.material.name = "LilitaOne SDF Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);

        string chars = "";
        for (char c = ' '; c <= '~'; c++) chars += c;
        if (!fa.TryAddCharacters(chars, out string missing) && !string.IsNullOrEmpty(missing))
            Debug.LogWarning("[Rift Hockey] Karakter tidak ada di Lilita One: " + missing);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(FontAssetPath);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
    }

    // Sama dengan TMP_FontAsset.CreateFontAsset (TMP 3.0.6), kecuali tekstur atlas langsung dibuat penuh.
    static TMP_FontAsset CreateFontAssetManually(Font ttf)
    {
        FontEngine.InitializeFontEngine();
        if (FontEngine.LoadFontFace(ttf, FontSamplingSize) != FontEngineError.Success)
        {
            Debug.LogWarning("[Rift Hockey] Tidak bisa membaca " + FontTtfPath + ". Pastikan 'Include Font Data' aktif di Import Settings font.");
            return null;
        }

        var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
        fa.faceInfo = FontEngine.GetFaceInfo();
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ttf, out string guid, out long _);

        bool ok = SetField(fa, "m_Version", "1.1.0");
        ok &= SetField(fa, "m_SourceFontFileGUID", guid);
        ok &= SetField(fa, "m_SourceFontFile_EditorRef", ttf);
        ok &= SetField(fa, "m_SourceFontFile", ttf);
        ok &= SetField(fa, "m_AtlasWidth", FontAtlasSize);
        ok &= SetField(fa, "m_AtlasHeight", FontAtlasSize);
        ok &= SetField(fa, "m_AtlasPadding", FontPadding);
        ok &= SetField(fa, "m_AtlasRenderMode", GlyphRenderMode.SDFAA);
        ok &= SetField(fa, "m_FreeGlyphRects", new List<GlyphRect> { new GlyphRect(0, 0, FontAtlasSize - 1, FontAtlasSize - 1) });
        ok &= SetField(fa, "m_UsedGlyphRects", new List<GlyphRect>());
        if (!ok)
        {
            Object.DestroyImmediate(fa);
            return null;
        }
        fa.atlasPopulationMode = AtlasPopulationMode.Dynamic;

        var atlas = new Texture2D(FontAtlasSize, FontAtlasSize, TextureFormat.Alpha8, false);
        atlas.SetPixelData(new byte[FontAtlasSize * FontAtlasSize], 0);
        atlas.Apply(false, false);
        fa.atlasTextures = new[] { atlas };
        fa.isMultiAtlasTexturesEnabled = true;

        var shader = Shader.Find("TextMeshPro/Mobile/Distance Field") ?? Shader.Find("TextMeshPro/Distance Field");
        if (shader == null)
        {
            Debug.LogWarning("[Rift Hockey] Shader TextMeshPro tidak ditemukan. Import 'TMP Essential Resources' dulu.");
            Object.DestroyImmediate(atlas);
            Object.DestroyImmediate(fa);
            return null;
        }
        var mat = new Material(shader);
        mat.SetTexture(ShaderUtilities.ID_MainTex, atlas);
        mat.SetFloat(ShaderUtilities.ID_TextureWidth, FontAtlasSize);
        mat.SetFloat(ShaderUtilities.ID_TextureHeight, FontAtlasSize);
        mat.SetFloat(ShaderUtilities.ID_GradientScale, FontPadding + 1);
        mat.SetFloat(ShaderUtilities.ID_WeightNormal, fa.normalStyle);
        mat.SetFloat(ShaderUtilities.ID_WeightBold, fa.boldStyle);
        fa.material = mat;

        fa.ReadFontAssetDefinition();
        return fa;
    }

    static bool SetField(object target, string name, object value)
    {
        var f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f == null)
        {
            Debug.LogWarning("[Rift Hockey] Field TextMeshPro tidak ditemukan: " + name);
            return false;
        }
        f.SetValue(target, value);
        return true;
    }

    internal static Material GetOrCreateOutlineMaterial(TMP_FontAsset fa)
    {
        if (fa == null || fa.material == null) return null;
        var sdf = Shader.Find("TextMeshPro/Distance Field");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(FontMatPath);
        bool isNew = mat == null;
        if (isNew) mat = new Material(sdf ? sdf : fa.material.shader) { name = "LilitaOne SDF - Outline" };
        else if (sdf) mat.shader = sdf;

        // Selalu samakan dengan atlas font yang dipakai (sebelumnya material ini sempat menunjuk atlas LiberationSans).
        mat.SetTexture(ShaderUtilities.ID_MainTex, fa.atlasTexture);
        mat.SetFloat(ShaderUtilities.ID_TextureWidth, fa.atlasWidth);
        mat.SetFloat(ShaderUtilities.ID_TextureHeight, fa.atlasHeight);
        mat.SetFloat(ShaderUtilities.ID_GradientScale, fa.atlasPadding + 1);
        mat.SetFloat(ShaderUtilities.ID_WeightNormal, fa.normalStyle);
        mat.SetFloat(ShaderUtilities.ID_WeightBold, fa.boldStyle);

        // Outline gelap tebal + bayangan jatuh, seperti teks di splash art.
        mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
        mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
        mat.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.42f);
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        mat.SetColor(ShaderUtilities.ID_UnderlayColor, Color.black);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.45f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.55f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.5f);
        mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
        ShaderUtilities.UpdateShaderRatios(mat);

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

    internal static GameObject NewCanvas(string name, int sortingOrder)
    {
        var canvasGo = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.layer = 5;
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = false;
        canvas.sortingOrder = sortingOrder;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvasGo;
    }

    // ------------------------------------------------------------------ layout

    internal static void BuildUI()
    {
        // Controller + audio
        var controllerGo = new GameObject("MenuController", typeof(AudioSource), typeof(MenuAudio), typeof(MainMenu));
        var menu = controllerGo.GetComponent<MainMenu>();
        var audio = controllerGo.GetComponent<MenuAudio>();
        AssignSounds(audio);

        // Canvas
        var canvasGo = NewCanvas("MenuCanvas", 0);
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
        Entrance(play.transform, new Vector2(0, -90), 0.05f);
        UnityEventTools.AddPersistentListener(play.onClick, menu.OpenCharacterSelect);

        var how = SmallButton(main.transform, "HowToPlayButton", "HOW TO PLAY", Navy, -330, 0.14f);
        UnityEventTools.AddPersistentListener(how.onClick, menu.OpenHowToPlay);
        var settings = SmallButton(main.transform, "SettingsButton", "SETTINGS", Navy, 0, 0.19f);
        UnityEventTools.AddPersistentListener(settings.onClick, menu.OpenSettings);
        var quit = SmallButton(main.transform, "QuitButton", "QUIT", Red, 330, 0.24f);
        UnityEventTools.AddPersistentListener(quit.onClick, menu.OpenQuit);

        // Rekor menang-kalah di pojok kiri bawah
        var record = Chip(main.transform, "RecordChip", "RECORD", "0W - 0L", new Vector2(380, 60), 26, 34, Gold, out var recordValue);
        Anchor(record, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(40, 36), new Vector2(380, 60));
        Entrance(record, new Vector2(-80, 0), 0.3f, false);
        menu.RecordText = recordValue;

        // ---------- CHARACTER ----------
        // Layout "versus" (sketsa 2026-12-19): baris atas = Player (preview kiri, V P B, Random kanan),
        // "VS" di tengah, baris bawah = AI (Random kiri, V P B, preview kanan).
        var chr = MakeScreen("CharacterScreen", root);
        Dim(chr.transform, 0.88f);
        var cTitle = New("Title", chr.transform);
        Anchor(cTitle, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -95), new Vector2(1200, 110));
        Txt(cTitle, "SELECT CHARACTER", 84, Color.white);

        Color aiBlue = AiSide;
        const float topY = 195f, botY = -225f;
        float[] cols = { -250f, -20f, 210f };

        menu.PlayerPreview = Preview(chr.transform, "PlayerPreview", "PLAYER", PlayerSide, new Vector2(-650, topY));
        var playerCards = new List<CharacterCard>();
        for (int i = 0; i < CharacterData.Count; i++)
            playerCards.Add(CharCard(chr.transform, menu, false, i, cols[i], topY));
        playerCards.Add(RandomCard(chr.transform, menu, false, 480f, topY));
        menu.PlayerCharacterCards = playerCards.ToArray();

        var vsGlow = Img(New("VsGlow", chr.transform), sBurst, Red, false);
        Anchor(vsGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-20, -15), new Vector2(380, 250));
        vsGlow.raycastTarget = false;
        var vs = New("Vs", chr.transform);
        Anchor(vs, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-20, -15), new Vector2(380, 180));
        var vsTxt = Txt(vs, "VS", 130, Gold);
        vsTxt.enableWordWrapping = false;

        var aiCards = new List<CharacterCard>();
        aiCards.Add(RandomCard(chr.transform, menu, true, -520f, botY));
        for (int i = 0; i < CharacterData.Count; i++)
            aiCards.Add(CharCard(chr.transform, menu, true, i, cols[i], botY));
        menu.AiCharacterCards = aiCards.ToArray();
        menu.AiPreview = Preview(chr.transform, "AiPreview", "AI", aiBlue, new Vector2(650, botY));

        var cBack = Btn(chr.transform, "BackButton", "BACK", Navy, new Vector2(260, 92), 44, MenuButtonFx.ClickSound.Back);
        Anchor(cBack.transform as RectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(210, 95), new Vector2(260, 92));
        UnityEventTools.AddPersistentListener(cBack.onClick, menu.OpenMain);

        var cNext = Btn(chr.transform, "NextButton", "NEXT", Gold, new Vector2(360, 104), 62, MenuButtonFx.ClickSound.Confirm);
        Anchor(cNext.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(-20, 92), new Vector2(360, 104));
        cNext.GetComponent<MenuButtonFx>().IdleBob = true;
        UnityEventTools.AddPersistentListener(cNext.onClick, menu.OpenDifficulty);
        menu.CharacterNextButton = cNext;
        // ---------- DIFFICULTY ----------
        var diff = MakeScreen("DifficultyScreen", root);
        Dim(diff.transform, 0.88f);
        ScreenTitle(diff.transform, "SELECT DIFFICULTY", "Choose your AI opponent");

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
        UnityEventTools.AddPersistentListener(dBack.onClick, menu.OpenCharacterSelect);

        var start = Btn(diff.transform, "StartButton", "START", Gold, new Vector2(420, 120), 70, MenuButtonFx.ClickSound.Confirm);
        Anchor(start.transform as RectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-290, 105), new Vector2(420, 120));
        start.GetComponent<MenuButtonFx>().IdleBob = true;
        UnityEventTools.AddPersistentListener(start.onClick, menu.StartMatch);
        menu.StartButton = start;

        // ---------- HOW TO PLAY ----------
        var howScreen = MakeScreen("HowToPlayScreen", root);
        Dim(howScreen.transform, 0.88f);
        ScreenTitle(howScreen.transform, "HOW TO PLAY", "Master the rink in three steps");
        HowCard(howScreen.transform, "MoveCard", "MOVE", Cyan, AssetDatabase.LoadAssetAtPath<Sprite>(PlayerRedPath), Color.white, 140, -480, 0.05f,
            "Your red striker follows the mouse. Swing fast for power shots. Press SHIFT to use your character's skill!");
        HowCard(howScreen.transform, "ScoreCard", "SCORE", Gold, AssetDatabase.LoadAssetAtPath<Sprite>(PuckPath), Color.white, 140, 0, 0.12f,
            "Knock the puck into the AI goal at the top. Guard your own goal at the bottom.");
        HowCard(howScreen.transform, "SurviveCard", "SURVIVE", Red, sHeart, Red, 130, 480, 0.19f,
            "Both sides start with 5 HP. Every goal you concede costs 1 HP. Drop the AI to 0 HP to win!");
        var gotIt = Btn(howScreen.transform, "GotItButton", "GOT IT!", Cyan, new Vector2(320, 96), 50, MenuButtonFx.ClickSound.Back);
        Anchor(gotIt.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 95), new Vector2(320, 96));
        Entrance(gotIt.transform, new Vector2(0, -60), 0.3f);
        UnityEventTools.AddPersistentListener(gotIt.onClick, menu.OpenMain);

        // ---------- SETTINGS ----------
        var set = MakeScreen("SettingsScreen", root);
        Dim(set.transform, 0.6f);
        var panel = Panel(set.transform, new Vector2(960, 640));
        var sTitle = New("Title", panel);
        Anchor(sTitle, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -95), new Vector2(800, 100));
        Txt(sTitle, "SETTINGS", 84, Color.white);

        var settingsMenu = set.gameObject.AddComponent<SettingsMenu>();
        Label(panel, "MASTER VOLUME", new Vector2(-400, 60));
        settingsMenu.VolumeSlider = SliderUI(panel, new Vector2(145, 60), new Vector2(320, 44));
        var volVal = New("VolumeValue", panel);
        Anchor(volVal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(368, 60), new Vector2(110, 60));
        settingsMenu.VolumeValue = Txt(volVal, "80%", 44, Gold, true, TextAlignmentOptions.Right);

        Label(panel, "FULLSCREEN", new Vector2(-400, -50));
        settingsMenu.FullscreenToggle = ToggleUI(panel, new Vector2(23, -50));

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
        Txt(qSub, "Are you sure you want to leave the rink?", 36, TextInk, false);
        var no = Btn(qPanel, "NoButton", "NO", Navy, new Vector2(260, 96), 50, MenuButtonFx.ClickSound.Back);
        Anchor(no.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(-150, 95), new Vector2(260, 96));
        UnityEventTools.AddPersistentListener(no.onClick, menu.OpenMain);
        var yes = Btn(qPanel, "YesButton", "YES", Red, new Vector2(260, 96), 50, MenuButtonFx.ClickSound.Click);
        Anchor(yes.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(150, 95), new Vector2(260, 96));
        UnityEventTools.AddPersistentListener(yes.onClick, menu.QuitGame);

        // ---------- LOADING ----------
        var load = MakeScreen("LoadingScreen", root);
        var lbg = Img(New("Backdrop", load.transform), null, Ink, false);
        Stretch(lbg.rectTransform);
        var lTitle = New("Title", load.transform);
        Anchor(lTitle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1000, 110));
        Txt(lTitle, "LOADING", 96, Color.white);
        var lFocus = Img(New("Focus", load.transform), sFocus, new Color(1f, 1f, 1f, 0.1f), false);
        Stretch(lFocus.rectTransform); lFocus.raycastTarget = false;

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

        PageFrame(root);
        var faderImg = Img(New("Fader", root), null, Color.black, false);
        Stretch(faderImg.rectTransform);
        faderImg.raycastTarget = false;
        var fader = faderImg.gameObject.AddComponent<CanvasGroup>();
        fader.alpha = 0f; fader.blocksRaycasts = false; fader.interactable = false;

        // ---------- Wiring ----------
        menu.TitleScreen = title; menu.MainScreen = main; menu.DifficultyScreen = diff;
        menu.SettingsScreen = set; menu.QuitScreen = q; menu.LoadingScreen = load; menu.HowToPlayScreen = howScreen;
        menu.CharacterScreen = chr;
        menu.Fader = fader;
        menu.MainFirst = play; menu.SettingsFirst = settingsMenu.VolumeSlider; menu.QuitFirst = no; menu.HowToPlayFirst = gotIt;

        // Saat di Editor, tampilkan layar utama supaya mudah dilihat; script akan mengatur ulang saat Play.
        foreach (var g in new[] { title, chr, diff, set, q, load, howScreen }) g.gameObject.SetActive(false);

        EditorUtility.SetDirty(menu);
        Selection.activeGameObject = controllerGo;
    }

    // ------------------------------------------------------------------ helpers

    internal static Button SmallButton(Transform parent, string name, string label, Color color, float x, float delay)
    {
        var b = Btn(parent, name, label, color, new Vector2(300, 92), 40, MenuButtonFx.ClickSound.Click);
        Anchor(b.transform as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(x, 135), new Vector2(300, 92));
        Entrance(b.transform, new Vector2(0, -70), delay);
        return b;
    }

    internal static UiEntrance Entrance(Transform t, Vector2 from, float delay, bool overshoot = true)
    {
        if (!t.GetComponent<CanvasGroup>()) t.gameObject.AddComponent<CanvasGroup>();
        var e = t.gameObject.AddComponent<UiEntrance>();
        e.From = from; e.Delay = delay; e.Overshoot = overshoot;
        return e;
    }

    internal static void ScreenTitle(Transform parent, string title, string subtitle)
    {
        var t = New("Title", parent);
        Anchor(t, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(1400, 110));
        Txt(t, title, 92, Color.white);
        var s = New("Subtitle", parent);
        Anchor(s, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -185), new Vector2(1400, 50));
        Txt(s, subtitle, 38, TextSoft, false);
    }

    // Pil gelap berisi label kecil di kiri dan nilai di kanan (RECORD, TIME, dsb).
    internal static RectTransform Chip(Transform parent, string name, string label, string value, Vector2 size,
        float labelSize, float valueSize, Color valueColor, out TextMeshProUGUI valueText)
    {
        var bg = Img(New(name, parent), sPill, new Color(ChipBg.r, ChipBg.g, ChipBg.b, 0.92f), true);
        bg.rectTransform.sizeDelta = size;
        bg.pixelsPerUnitMultiplier = 40f / size.y; // ujung pil tetap bulat penuh
        bg.raycastTarget = false;
        var l = Stretch(New("Label", bg.transform), 24, 0, size.x * 0.45f, 0);
        var lt = Txt(l, label, labelSize, TextInk, false, TextAlignmentOptions.Left);
        AutoSize(lt, labelSize * 0.7f, labelSize);
        var v = Stretch(New("Value", bg.transform), size.x * 0.4f, 2, 24, 0);
        valueText = Txt(v, value, valueSize, valueColor, true, TextAlignmentOptions.Right);
        AutoSize(valueText, valueSize * 0.65f, valueSize);
        return bg.rectTransform;
    }

    // Bingkai halaman komik di tepi layar (gutter kertas + garis tinta). Tidak menangkap klik.
    internal static void PageFrame(Transform parent)
    {
        var f = Img(New("PageFrame", parent), sFrame, Color.white, true);
        f.fillCenter = false;
        f.raycastTarget = false;
        Stretch(f.rectTransform);
    }

    internal static void AutoSize(TMP_Text t, float min, float max)
    {
        t.enableAutoSizing = true;
        t.fontSizeMin = min;
        t.fontSizeMax = max;
        t.enableWordWrapping = false;
    }

    internal static void HowCard(Transform parent, string name, string header, Color color, Sprite icon, Color iconColor, float iconSize,
        float x, float delay, string desc)
    {
        var rt = New(name, parent);
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -20), new Vector2(430, 540));
        Entrance(rt, new Vector2(0, -80), delay);

        var body = Img(New("Body", rt), sCard, Paper, true);
        Stretch(body.rectTransform);
        body.raycastTarget = false;

        var head = Img(New("Header", body.transform), sCard, color, true);
        Anchor(head.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(-32, 110));
        head.raycastTarget = false;
        Txt(Stretch(New("Label", head.transform), 0, 8, 0, 0), header, 62, Color.white);

        var disc = Img(New("IconDisc", body.transform), sCircle, Navy, false);
        Anchor(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(200, 200));
        disc.raycastTarget = false;
        var ic = Img(New("Icon", disc.transform), icon, iconColor, false);
        Anchor(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize));
        ic.preserveAspect = true;
        ic.raycastTarget = false;

        var d = New("Description", body.transform);
        Anchor(d, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(370, 200));
        Txt(d, desc, 31, TextInk, false, TextAlignmentOptions.Top);
    }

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

        var body = Img(New("Body", rt), sCard, Paper, true);
        Stretch(body.rectTransform);

        var header = Img(New("Header", body.transform), sCard, color, true);
        Anchor(header.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(-32, 120));
        header.raycastTarget = false;
        Txt(Stretch(New("Label", header.transform), 0, 8, 0, 0), name, 66, Color.white);

        // Indikator tingkat kesulitan (1-3 pil)
        for (int i = 0; i < 3; i++)
        {
            var pip = Img(New("Pip" + i, body.transform), sPill, i < level ? color : EmptyHeart, true);
            Anchor(pip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 74, -178), new Vector2(62, 28));
            pip.pixelsPerUnitMultiplier = 1.5f;
            pip.raycastTarget = false;
        }

        var dtx = New("Description", body.transform);
        Anchor(dtx, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -212), new Vector2(370, 120));
        Txt(dtx, desc, 30, TextInk, false, TextAlignmentOptions.Top);

        card.SpeedFill = StatBar(body.transform, "SPEED", -350, color);
        card.ReactionFill = StatBar(body.transform, "REACTION", -415, color);
        card.AccuracyFill = StatBar(body.transform, "ACCURACY", -480, color);

        // Rekor melawan AI ini, di bawah kartu
        var rec = New("Record", rt);
        Anchor(rec, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(430, 40));
        card.RecordText = Txt(rec, "NOT PLAYED YET", 28, TextSoft, false);

        // Cap "CLEARED" setelah pernah menang melawan AI ini
        var badge = Img(New("ClearedBadge", rt), sPill, Gold, true);
        Anchor(badge.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-46, 4), new Vector2(180, 52));
        badge.rectTransform.localRotation = Quaternion.Euler(0, 0, -10);
        badge.pixelsPerUnitMultiplier = 40f / 52f;
        badge.raycastTarget = false;
        Txt(Stretch(New("Label", badge.transform), 0, 2, 0, 0), "CLEARED", 30, Ink, false);
        card.ClearedBadge = badge.gameObject;
        badge.gameObject.SetActive(false);

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = body;
        btn.colors = Colors();
        var fx = rt.gameObject.AddComponent<MenuButtonFx>();
        fx.HoverScale = 1.04f;
        UnityEventTools.AddIntPersistentListener(btn.onClick, menu.SelectDifficulty, (int)d);
        card.SetSelected(false);
        return card;
    }

    // Kotak preview besar karakter yang sedang dipilih, dengan label sisi (PLAYER / AI) di bawahnya.
    internal static CharacterPreview Preview(Transform parent, string name, string label, Color side, Vector2 pos)
    {
        const float W = 440, H = 300;
        var mid = new Vector2(0.5f, 0.5f);
        var rt = New(name, parent);
        Anchor(rt, mid, mid, mid, pos, new Vector2(W, H));
        var p = rt.gameObject.AddComponent<CharacterPreview>();
        p.RandomColor = Red;
        p.Faces = faces;

        var glow = Img(New("Glow", rt), sGlow, new Color(1f, 1f, 1f, 0.4f), false);
        Anchor(glow.rectTransform, mid, mid, mid, Vector2.zero, new Vector2(760, 560));
        glow.raycastTarget = false;
        p.Glow = glow;

        var frame = Img(New("Frame", rt), sCard, side, true);
        Stretch(frame.rectTransform, -10, -10, -10, -10);
        frame.raycastTarget = false;
        var body = Img(New("Body", rt), sCard, Paper, true);
        Stretch(body.rectTransform);
        body.raycastTarget = false;

        var disc = Img(New("IconDisc", body.transform), faces[0], Color.white, false);
        Anchor(disc.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), mid, new Vector2(108, 10), new Vector2(190, 190));
        disc.raycastTarget = false;
        p.Disc = disc;

        float left = 212, right = 38;
        var n = New("Name", body.transform);
        Anchor(n, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(left, -24), new Vector2(-(left + right), 64));
        p.NameText = Txt(n, "VOLT", 56, Color.white, true, TextAlignmentOptions.Left);
        AutoSize(p.NameText, 36, 56);

        var sk = New("Skill", body.transform);
        Anchor(sk, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(left, -92), new Vector2(-(left + right), 36));
        p.SkillText = Txt(sk, "THUNDER STUN", 28, Color.white, true, TextAlignmentOptions.Left);
        AutoSize(p.SkillText, 18, 28);

        var d = New("Description", body.transform);
        Anchor(d, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(left, -134), new Vector2(-(left + right), 112));
        p.DescriptionText = Txt(d, "", 23, TextInk, false, TextAlignmentOptions.TopLeft);
        p.DescriptionText.enableAutoSizing = true; p.DescriptionText.fontSizeMin = 16; p.DescriptionText.fontSizeMax = 23;

        var cd = New("Cooldown", body.transform);
        Anchor(cd, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(left, 16), new Vector2(-(left + right), 30));
        p.CooldownText = Txt(cd, "COOLDOWN 30s", 23, Red, false, TextAlignmentOptions.Left);

        var lab = New(name + "Label", parent);
        Anchor(lab, mid, mid, mid, new Vector2(pos.x, pos.y - H / 2 - 38), new Vector2(W, 58));
        Txt(lab, label, 52, Color.white);
        return p;
    }

    // Kartu kecil berisi huruf depan karakter (V / P / B) dan namanya.
    internal static CharacterCard CharCard(Transform parent, MainMenu menu, bool forAi, int index, float x, float y)
    {
        const float S = 190;
        var info = CharacterData.Get((CharacterId)index);
        Color color = info.Color;
        var mid = new Vector2(0.5f, 0.5f);

        var rt = New((forAi ? "Ai" : "Player") + info.Name + "Card", parent);
        Anchor(rt, mid, mid, mid, new Vector2(x, y), new Vector2(S, S));
        var card = rt.gameObject.AddComponent<CharacterCard>();
        card.ForAi = forAi;
        card.Index = index;
        // Tanpa UiEntrance: alpha kartu diatur CharacterCard (terpilih / tidak).
        card.Group = rt.gameObject.AddComponent<CanvasGroup>();

        var body = CardShell(rt, card, color, new Vector2(340, 340));

        var disc = Img(New("IconDisc", body.transform), faces[index], Color.white, false);
        Anchor(disc.rectTransform, mid, mid, mid, new Vector2(0, 18), new Vector2(136, 136));
        disc.raycastTarget = false;
        card.Icon = disc.rectTransform;

        var n = New("Name", body.transform);
        Anchor(n, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(-16, 32));
        Txt(n, info.Name, 27, TextInk, false);

        CardButton(rt, body, menu, forAi, index);
        return card;
    }

    // Tombol RANDOM yang lebar (bisa dipilih seperti kartu).
    internal static CharacterCard RandomCard(Transform parent, MainMenu menu, bool forAi, float x, float y)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var rt = New((forAi ? "Ai" : "Player") + "RandomCard", parent);
        Anchor(rt, mid, mid, mid, new Vector2(x, y), new Vector2(250, 110));
        var card = rt.gameObject.AddComponent<CharacterCard>();
        card.ForAi = forAi;
        card.Index = GameSettings.RandomCharacter;
        card.Group = rt.gameObject.AddComponent<CanvasGroup>();

        var body = CardShell(rt, card, Red, new Vector2(440, 260));
        body.color = Red;
        Txt(Stretch(New("Label", body.transform), 0, 8, 0, 0), "RANDOM", 48, Color.white);

        CardButton(rt, body, menu, forAi, GameSettings.RandomCharacter);
        return card;
    }

    // Glow + bingkai emas (saat terpilih) + badan kartu.
    static Image CardShell(RectTransform rt, CharacterCard card, Color color, Vector2 glowSize)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var glow = Img(New("Glow", rt), sGlow, new Color(color.r, color.g, color.b, 0.6f), false);
        Anchor(glow.rectTransform, mid, mid, mid, Vector2.zero, glowSize);
        glow.raycastTarget = false;
        card.Glow = glow;

        var frame = Img(New("SelectedFrame", rt), sCard, Gold, true);
        Stretch(frame.rectTransform, -10, -10, -10, -10);
        frame.raycastTarget = false;
        card.SelectedFrame = frame.gameObject;

        var body = Img(New("Body", rt), sCard, Paper, true);
        Stretch(body.rectTransform);
        return body;
    }

    static void CardButton(RectTransform rt, Image body, MainMenu menu, bool forAi, int index)
    {
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = body;
        btn.colors = Colors();
        var fx = rt.gameObject.AddComponent<MenuButtonFx>();
        fx.HoverScale = 1.06f;
        if (forAi) UnityEventTools.AddIntPersistentListener(btn.onClick, menu.SelectAiCharacter, index);
        else UnityEventTools.AddIntPersistentListener(btn.onClick, menu.SelectPlayerCharacter, index);
        rt.GetComponent<CharacterCard>().SetSelected(false);
    }

    internal static RectTransform StatBar(Transform parent, string label, float y, Color color)
    {
        var l = New(label + "Label", parent);
        Anchor(l, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-95, y), new Vector2(170, 40));
        Txt(l, label, 26, TextInk, false, TextAlignmentOptions.Left);
        var track = Img(New(label + "Bar", parent), sPill, NavyDark, true);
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
        var bg = Img(New("Background", rt), sPill, NavyDark, true);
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
        var d = Img(New("Dim", parent), null, new Color(Ink.r, Ink.g, Ink.b, alpha), false);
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

    // Set suara UI bawaan, dari paket "Casual Game Sounds U6". Dipakai builder dan Rift Hockey > Update UI Sounds.
    // 21 = blip naik pendek (hover, tik slider), 07 = pop (klik), 16 = boop turun (kembali), 26 = arpeggio naik (PLAY / START).
    internal static readonly string[] UiSoundFiles = { "DM-CGS-21", "DM-CGS-07", "DM-CGS-16", "DM-CGS-26" };

    // Mengembalikan nama file yang tidak ditemukan (kosong kalau semua ada).
    internal static string AssignSounds(MenuAudio a)
    {
        a.Hover = Sfx("DM-CGS-21"); a.HoverVolume = 0.55f;
        a.Click = Sfx("DM-CGS-07"); a.ClickVolume = 0.7f;
        a.Back = Sfx("DM-CGS-16"); a.BackVolume = 0.9f;
        a.Confirm = Sfx("DM-CGS-26"); a.ConfirmVolume = 0.85f;
        a.Tick = Sfx("DM-CGS-21"); a.TickVolume = 0.45f;
        a.PitchJitter = 0.05f; a.HoverCooldown = 0.05f;
        EditorUtility.SetDirty(a);

        var src = a.GetComponent<AudioSource>();
        if (src)
        {
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            EditorUtility.SetDirty(src);
        }

        var missing = new System.Collections.Generic.List<string>();
        foreach (var n in UiSoundFiles)
            if (Sfx(n) == null) missing.Add(n + ".wav");
        return string.Join(", ", missing);
    }

    internal static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
}
