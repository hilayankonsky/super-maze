// Assets/Editor/LevelDesignBuilder.Build.cs — TEMPORARY: applies the Level HUD redesign.
// Keeps every existing object, name, Button and serialized reference; changes visuals and layout,
// and adds the new HUD objects from the reference design directly in Level.unity.
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

static partial class LevelDesignBuilder
{
    const string UI = "Assets/Art/LevelUI/";
    const string BgPath = "Assets/Art/LevelReference/level_background.jpeg";
    const string FontPath = "Assets/Art/HomeFonts/Fredoka-Bold SDF.asset";
    const string OutlineMatPath = "Assets/Art/LevelUI/Fredoka-Bold SDF Outline.mat";

    static readonly Color Navy = new Color32(0x18, 0x33, 0x56, 0xFF);
    static readonly Color Brown = new Color32(0xA0, 0x6A, 0x36, 0xFF);
    static TMP_FontAsset font;
    static Material outlineMat;

    static partial void ExtraImpl(string[] parts, ref bool handled)
    {
        handled = true;
        switch (parts[0])
        {
            case "build": Build(parts.Length > 1 ? parts[1] : null); break;
            case "capture": Capture(parts[1]); break;
            case "playtest": if (OpenLevel(out _)) { LoadingPlayTest.Begin(); Log("playtest started"); } break;
            case "loading": BuildLoading(parts.Length > 1 ? parts[1] : null); break;
            default: handled = false; break;
        }
    }

    // ------------------------------------------------------------------ assets

    static void ConfigureImporters()
    {
        var paths = Directory.GetFiles(UI, "*.png").Select(p => p.Replace('\\', '/')).ToList();
        paths.Add(BgPath);
        foreach (var p in paths)
        {
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) { Log("missing importer " + p); continue; }
            bool c = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; c = true; }
            if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; c = true; }
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; c = true; }
            if (!p.EndsWith(".jpeg") && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; c = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; c = true; }
            if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; c = true; }
            var border = p.EndsWith("BarTrack.png") ? new Vector4(46, 46, 46, 46) : Vector4.zero;
            if (ti.spriteBorder != border) { ti.spriteBorder = border; c = true; }
            if (c) ti.SaveAndReimport();
        }
    }

    static Sprite Spr(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Log("MISSING SPRITE " + path);
        return s;
    }
    static Sprite U(string n) => Spr(UI + n + ".png");

    static void PrepareFont()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) { Log("MISSING FONT"); return; }
        outlineMat = AssetDatabase.LoadAssetAtPath<Material>(OutlineMatPath);
        if (outlineMat == null)
        {
            outlineMat = new Material(font.material) { name = "Fredoka-Bold SDF Outline" };
            AssetDatabase.CreateAsset(outlineMat, OutlineMatPath);
        }
        outlineMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
        outlineMat.SetColor(ShaderUtilities.ID_OutlineColor, Navy);
        outlineMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.25f);
        outlineMat.EnableKeyword("OUTLINE_ON");
        EditorUtility.SetDirty(outlineMat);
    }

    // ------------------------------------------------------------------ helpers

    static RectTransform Child(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t == null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            t = go.transform;
        }
        return (RectTransform)t;
    }

    static RectTransform Req(Transform root, string path)
    {
        var t = root.Find(path);
        if (t == null) throw new Exception("Not found: " + path);
        return (RectTransform)t;
    }

    // anchor point + position of the centre from that anchor + size
    static void Put(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(.5f, .5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        rt.localRotation = Quaternion.identity; rt.localScale = Vector3.one;
    }

    static void Area(RectTransform rt, Vector2 aMin, Vector2 aMax)
    {
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(.5f, .5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localRotation = Quaternion.identity; rt.localScale = Vector3.one;
    }

    static void Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
    {
        Area(rt, Vector2.zero, Vector2.one);
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }

    static T Get<T>(Component c) where T : Component
    {
        var x = c.GetComponent<T>();
        return x != null ? x : c.gameObject.AddComponent<T>();
    }

    static Image Img(Component c, Sprite s, bool raycast = false)
    {
        var img = Get<Image>(c);
        img.sprite = s; img.type = Image.Type.Simple; img.preserveAspect = true;
        img.raycastTarget = raycast; img.color = Color.white; img.enabled = true;
        return img;
    }

    static TextMeshProUGUI Txt(Component c, string text, float size, Color color, bool outline = false)
    {
        var t = Get<TextMeshProUGUI>(c);
        if (font != null) t.font = font;
        if (outline && outlineMat != null) t.fontSharedMaterial = outlineMat;
        else if (font != null) t.fontSharedMaterial = font.material;
        if (text != null) t.text = text;
        t.fontSize = size; t.enableAutoSizing = false; t.color = color;
        t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false; t.characterSpacing = 0; t.margin = Vector4.zero; t.lineSpacing = 0;
        return t;
    }

    static void Hide(Transform root, string path)
    {
        var t = root.Find(path);
        if (t == null) { Log("hide: not found " + path); return; }
        t.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ build

    static void Build(string captureDir)
    {
        if (!OpenLevel(out string previous)) return;
        AssetDatabase.Refresh();
        ConfigureImporters();
        PrepareFont();

        var canvas = GameObject.Find("Canvas").transform;
        var safe = Req(canvas, "SafeArea");

        BuildBackground(canvas);
        var topBar = Req(safe, "TopBar");
        var tbImg = topBar.GetComponent<Image>();
        if (tbImg != null) tbImg.color = new Color(1, 1, 1, 0);

        BuildPause(topBar);
        BuildLevelBadge(topBar);
        BuildTimer(topBar);
        BuildShoppingList(safe);
        BuildMap(safe);
        BuildJoystick(safe);
        BuildPowerUps(safe);
        BuildCheckout(safe);
        BuildHomeButton(safe);
        BuildTestButtons(safe);
        BuildEndPopups(canvas);

        // Objects that are not part of the reference screen stay in the scene, switched off.
        foreach (var n in new[] { "JumpButton", "PlayerPlaceholder",
                                   "ShelfLeft1", "ShelfLeftUpperVertical", "ShelfRightUpperVertical", "ShelfRight1",
                                   "ShelfLeftBottom", "ShelfRightBottom", "ShelfLeftTop", "ShelfLeftUpperTop",
                                   "ShelfRightUpperTop", "ShelfRightTop" })
            Hide(safe, n);

        // draw order: shopping list hangs behind the timer, everything else on top
        Req(safe, "ShoppingListPanel").SetSiblingIndex(0);
        topBar.SetSiblingIndex(1);

        var scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Log("saved " + scene.path);

        if (!string.IsNullOrEmpty(captureDir)) Capture(captureDir);
    }

    static void BuildBackground(Transform canvas)
    {
        var bg = Req(canvas, "Background");
        bg.SetSiblingIndex(0);
        Area(bg, Vector2.zero, Vector2.one);
        var img = Img(bg, Spr(BgPath));
        img.preserveAspect = false;
        var fit = Get<AspectRatioFitter>(bg);
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1512f / 2688f;
    }

    static void BuildPause(RectTransform topBar)
    {
        var p = Req(topBar, "PauseButton");
        Put(p, new Vector2(0, 1), new Vector2(84, -104), new Vector2(96, 96));
        Img(p, U("PauseButton"), true);
        Hide(p, "Text (TMP)"); // the bars are part of the art
    }

    static void BuildLevelBadge(RectTransform topBar)
    {
        var box = Req(topBar, "LevelBok");
        Put(box, new Vector2(0, 1), new Vector2(214, -130), new Vector2(140, 151));
        Img(box, U("LevelPlate"));
        var t = Req(box, "LevelText");
        Stretch(t, 16, 18, 16, 16);
        var txt = Txt(t, null, 48, Navy);
        txt.textWrappingMode = TextWrappingModes.Normal; // "LEVEL 4" breaks into LEVEL / 4 like the design
        txt.enableAutoSizing = true; txt.fontSizeMin = 24; txt.fontSizeMax = 52;
        txt.lineSpacing = -18;
    }

    static void BuildTimer(RectTransform topBar)
    {
        var box = Req(topBar, "TimerBox");
        Put(box, new Vector2(.5f, 1), new Vector2(-4, -124), new Vector2(304, 167));
        Img(box, U("Timer"));
        var t = Req(box, "TimerText");
        Area(t, new Vector2(.29f, .43f), new Vector2(.96f, .85f));
        var txt = Txt(t, null, 60, Color.white, true);
        txt.enableAutoSizing = true; txt.fontSizeMin = 30; txt.fontSizeMax = 62;

        var bar = Child(box, "TimerBarFill");
        Area(bar, new Vector2(.108f, .145f), new Vector2(.92f, .255f));
        var fill = Img(bar, U("BarFill"));
        fill.preserveAspect = false;
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left; fill.fillAmount = 0.62f;

        var view = Get<LevelHudTimerBar>(box);
        var so = new SerializedObject(view);
        so.FindProperty("timerText").objectReferenceValue = t.GetComponent<TMP_Text>();
        so.FindProperty("fill").objectReferenceValue = fill;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // board art is 2007x1487; slot positions measured on a 700-wide copy of it
    static Vector2 B(float x, float y) => new Vector2(x / 700f, 1f - y / 518.6f);

    static void BuildShoppingList(RectTransform safe)
    {
        var panel = Req(safe, "ShoppingListPanel");
        Put(panel, new Vector2(.5f, 1), new Vector2(0, -288), new Vector2(424, 314));
        Img(panel, U("ShoppingListBoard"));
        float k = 424f / 700f;

        var title = Req(panel, "ShoppingListTitle");
        Put(title, B(350, 257), Vector2.zero, new Vector2(390 * k, 60 * k));
        var tt = Txt(title, "SHOPPING LIST", 27, Color.white);
        tt.enableAutoSizing = true; tt.fontSizeMin = 16; tt.fontSizeMax = 28;

        string[] icons = { "ItemApple", "ItemMilk", "ItemCheese", "ItemBread" };
        float[] xs = { 112, 260, 430, 590 };
        bool[] done = { true, true, false, false };
        for (int i = 0; i < 4; i++)
        {
            int n = i + 1;
            var icon = Child(panel, "Item" + n + "Icon");
            Put(icon, B(xs[i], 378), Vector2.zero, new Vector2(118 * k, 108 * k));
            Img(icon, U(icons[i]));

            var check = Req(panel, "Item" + n + "Checkbox");
            Put(check, B(xs[i], 462), Vector2.zero, new Vector2(78 * k, 60 * k));
            Img(check, U("Check"));
            check.gameObject.SetActive(done[i]);

            var label = Req(panel, "Item" + n + "Text");
            Put(label, B(xs[i], 462), Vector2.zero, new Vector2(130 * k, 64 * k));
            Txt(label, "0/1", 30, Brown);
            label.gameObject.SetActive(!done[i]);
        }
        Hide(panel, "ItemCounter");
        Hide(panel, "ViewAllButton");
    }

    static void BuildMap(RectTransform safe)
    {
        var m = Req(safe, "MapButton");
        Put(m, new Vector2(1, 1), new Vector2(-165, -203), new Vector2(262, 306));
        Img(m, U("Map"), true);
        Hide(m, "Text (TMP)"); // MAP title is part of the art
    }

    static void BuildJoystick(RectTransform safe)
    {
        var bg = Req(safe, "JoystickBackground");
        Put(bg, new Vector2(.5f, 0), new Vector2(0, 276), new Vector2(240, 240));
        Img(bg, U("JoystickBase"), true);
        var h = Req(bg, "JoystickHandle");
        Put(h, new Vector2(.5f, .5f), Vector2.zero, new Vector2(115, 115));
        Img(h, U("JoystickKnob"), true);
    }

    static void BuildPowerUps(RectTransform safe)
    {
        var root = Child(safe, "PowerUps");
        Area(root, Vector2.zero, Vector2.one);
        // Speed Boost and Magnet are not in the game: only the Shield stays.
        foreach (var gone in new[] { "SpeedBoostButton", "MagnetButton" })
        {
            var g = root.Find(gone);
            if (g != null) UnityEngine.Object.DestroyImmediate(g.gameObject);
        }
        (string name, string sprite, string label, string count, float y)[] items =
        {
            ("ShieldButton", "PowerUpShield", "SHIELD", "x1", 278),
        };
        foreach (var it in items)
        {
            var b = Child(root, it.name);
            Put(b, new Vector2(1, 0), new Vector2(-109, it.y), new Vector2(132, 132));
            Img(b, U(it.sprite), true);
            if (b.GetComponent<Button>() == null) b.gameObject.AddComponent<Button>();

            var c = Child(b, "Count");
            Put(c, new Vector2(.5f, .5f), new Vector2(46, -34), new Vector2(80, 50));
            Txt(c, it.count, 38, Color.white, true);

            var l = Child(b, "Label");
            Put(l, new Vector2(.5f, .5f), new Vector2(0, -84), new Vector2(200, 40));
            Txt(l, it.label, 27, Color.white, true);
        }
    }

    static void BuildCheckout(RectTransform safe)
    {
        var root = Child(safe, "CheckoutProgress");
        Put(root, new Vector2(.5f, 0), new Vector2(0, 92), new Vector2(620, 150));

        var track = Child(root, "Track");
        Put(track, new Vector2(.5f, .5f), new Vector2(-10, -8), new Vector2(500, 46));
        var ti = Img(track, U("BarTrack"));
        ti.preserveAspect = false; ti.type = Image.Type.Sliced; ti.pixelsPerUnitMultiplier = 2.1f;

        var fill = Child(track, "Fill");
        Stretch(fill, 8, 8, 8, 8);
        var fi = Img(fill, U("BarFill"));
        fi.preserveAspect = false; fi.type = Image.Type.Filled;
        fi.fillMethod = Image.FillMethod.Horizontal; fi.fillOrigin = 0; fi.fillAmount = 0.35f;

        var cart = Child(root, "CartIcon");
        Put(cart, new Vector2(.5f, .5f), new Vector2(-240, 6), new Vector2(116, 116));
        Img(cart, U("Cart"));

        var flag = Child(root, "FinishFlag");
        Put(flag, new Vector2(.5f, .5f), new Vector2(262, 24), new Vector2(100, 100));
        Img(flag, U("Flag"));

        var label = Child(root, "CheckoutLabel");
        Put(label, new Vector2(.5f, .5f), new Vector2(250, -48), new Vector2(220, 40));
        Txt(label, "CHECKOUT", 28, Color.white, true);
    }

    // Temporary test buttons (WinLevel / LoseLevel), centred on screen on the level plate art.
    static void BuildTestButtons(RectTransform safe)
    {
        foreach (var (name, label, x) in new[] { ("TestWinButton", "TEST WIN", -95f), ("TestLoseButton", "TEST LOSE", 95f) })
        {
            var b = Req(safe, name);
            b.gameObject.SetActive(true);
            Put(b, new Vector2(.5f, .5f), new Vector2(x, 0), new Vector2(150, 162));
            Img(b, U("LevelPlate"), true);
            var t = (RectTransform)b.GetChild(0);
            Stretch(t, 16, 16, 16, 16);
            var txt = Txt(t, null, 34, Navy);
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.enableAutoSizing = true; txt.fontSizeMin = 20; txt.fontSizeMax = 36;
        }
        Req(safe, "TestWinButton").SetAsLastSibling();
        Req(safe, "TestLoseButton").SetAsLastSibling();
    }

    // Win / Lose popups in the Home popup style (Settings / level popup): blue shell, gold plaque
    // title, navy Fredoka text, yellow buttons. Texts, stars, heart and onClick stay as they are.
    static readonly Color TitleNavy = new Color(0.035f, 0.192f, 0.349f);
    static readonly Color BodyNavy = new Color(0.118f, 0.184f, 0.369f);

    static void BuildEndPopups(Transform canvas)
    {
        var overlay = Req(canvas, "EndGameOverlay");
        StylePopup(Req(overlay, "WinPanel"), "WinTitle",
            new[] { "CompletionTimeText", "RewardText" }, "ContinueButton", "WinHomeButton");
        StylePopup(Req(overlay, "LosePanel"), "LoseTitle",
            new[] { "LoseMessageText", "RewardText" }, "RetryButton", "LoseHomeButton");
    }

    static void StylePopup(RectTransform panel, string titleName, string[] bodies, string primary, string secondary)
    {
        Put(panel, new Vector2(.5f, .5f), new Vector2(0, -20), new Vector2(820, 1060));
        var shell = Img(panel, Spr("Assets/Materials/SettingsUI/SettingsShellBlue.png"), true);
        shell.preserveAspect = false; shell.type = Image.Type.Sliced; shell.pixelsPerUnitMultiplier = 2.25f;

        var plaque = Child(panel, "TitlePlaque");
        plaque.SetSiblingIndex(0);
        Put(plaque, new Vector2(.5f, 1), new Vector2(0, -12), new Vector2(620, 192));
        Img(plaque, Spr("Assets/Art/HomeReferenceV2/SettingsPlaqueComplete.png"));

        var title = Req(panel, titleName);
        Put(title, new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(520, 112));
        var tt = Txt(title, null, 66, TitleNavy);
        tt.enableAutoSizing = true; tt.fontSizeMin = 36; tt.fontSizeMax = 66;

        foreach (var b in bodies)
        {
            var t = Req(panel, b);
            t.anchoredPosition = new Vector2(0, t.anchoredPosition.y); // centre in the popup
            var bt = Txt(t, null, t.GetComponent<TMP_Text>().fontSize, BodyNavy);
            bt.textWrappingMode = TextWrappingModes.Normal;
        }

        StyleButton(Req(panel, primary), new Vector2(0, -262), new Vector2(600, 158), 66);
        StyleButton(Req(panel, secondary), new Vector2(0, -415), new Vector2(460, 120), 54);
    }

    static void StyleButton(RectTransform b, Vector2 pos, Vector2 size, float fontSize)
    {
        Put(b, new Vector2(.5f, .5f), pos, size);
        var img = Img(b, Spr("Assets/Art/HomeReferenceV2/SettingsDone.png"), true);
        img.preserveAspect = false; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.715f;
        var label = (RectTransform)b.GetChild(0);
        Stretch(label, 0, 10, 0, 0);
        var t = Txt(label, null, fontSize, BodyNavy);
        t.text = t.text.Trim();
        t.enableAutoSizing = true; t.fontSizeMin = 30; t.fontSizeMax = fontSize;
    }

    static void BuildLoading(string captureDir)
    {
        if (!OpenLevel(out _)) return;
        foreach (var path in new[] { "Assets/Scenes/Bootstrap.unity", "Assets/Scenes/Home.unity", LevelScenePath })
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            bool ok = LoadingScreenPrefabInstaller.AddPanel(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Log(path + ": panel " + (ok ? "added" : "FAILED"));
        }
        if (string.IsNullOrEmpty(captureDir)) return;
        Directory.CreateDirectory(captureDir);
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        HomeDesignBuilder.BeforeRender = (top, bottom) =>
        {
            var ls = UnityEngine.Object.FindFirstObjectByType<LoadingScreen>();
            var so = new SerializedObject(ls);
            so.FindProperty("previewInEditor").boolValue = true;
            so.FindProperty("previewProgress").floatValue = 0.62f;
            so.ApplyModifiedPropertiesWithoutUndo();
            var sa = (RectTransform)ls.transform.Find("Content/SafeArea");
            sa.anchorMin = new Vector2(0, bottom); sa.anchorMax = new Vector2(1, 1 - top);
            sa.offsetMin = sa.offsetMax = Vector2.zero;
            for (int i = 0; i < 3; i++)
            {
                typeof(LoadingScreen).GetMethod("Update", flags).Invoke(ls, null);
                Canvas.ForceUpdateCanvases();
            }
        };
        try
        {
            foreach (var (scenePath, name, w, h, top, bottom) in new[] {
                (LevelScenePath, "loading_level_1080x1920", 1080, 1920, 0f, 0f),
                ("Assets/Scenes/Home.unity", "loading_home_1080x2400_notch", 1080, 2400, 0.045f, 0.03f),
                ("Assets/Scenes/Home.unity", "loading_home_1536x2048_tablet", 1536, 2048, 0f, 0f) })
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                HomeDesignBuilder.CaptureCanvas(Path.Combine(captureDir, name + ".png"), w, h, top, bottom);
            }
        }
        finally { HomeDesignBuilder.BeforeRender = null; }
        EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Single);
        Log("captured loading shots");
    }

    static void BuildHomeButton(RectTransform safe)
    {
        // Not in the reference, but it is the working way back Home, so it stays visible, out of the way.
        var h = Req(safe, "HomeButton");
        Put(h, new Vector2(0, 0), new Vector2(84, 220), new Vector2(112, 121));
        Img(h, U("LevelPlate"), true);
        var t = h.Find("Text (TMP)");
        if (t != null)
        {
            Stretch((RectTransform)t, 10, 10, 10, 10);
            var txt = Txt(t, "HOME", 30, Navy);
            txt.enableAutoSizing = true; txt.fontSizeMin = 18; txt.fontSizeMax = 30;
        }
    }

    // ------------------------------------------------------------------ capture

    static void Capture(string dir)
    {
        Directory.CreateDirectory(dir);
        var shots = new (string n, int w, int h, float top, float bottom)[]
        {
            ("level_1080x1920", 1080, 1920, 0, 0),
            ("level_1080x2340", 1080, 2340, 0, 0),
            ("level_1080x2400_notch", 1080, 2400, 0.045f, 0.03f),
            ("level_1536x2048_tablet", 1536, 2048, 0, 0),
            ("popup_win_1080x1920", 1080, 1920, 0, 0),
            ("popup_lose_1080x1920", 1080, 1920, 0, 0),
            ("popup_lose_1080x2340", 1080, 2340, 0, 0),
        };
        foreach (var s in shots)
        {
            if (!OpenLevel(out _)) return;
            if (s.n.StartsWith("popup_"))
            {
                var ov = GameObject.Find("Canvas").transform.Find("EndGameOverlay");
                ov.gameObject.SetActive(true);
                ov.Find("WinPanel").gameObject.SetActive(s.n.Contains("win"));
                ov.Find("LosePanel").gameObject.SetActive(s.n.Contains("lose"));
            }
            foreach (var f in UnityEngine.Object.FindObjectsByType<AspectRatioFitter>(FindObjectsInactive.Exclude)) { f.enabled = false; f.enabled = true; }
            HomeDesignBuilder.CaptureCanvas(Path.Combine(dir, s.n + ".png"), s.w, s.h, s.top, s.bottom);
            EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Single); // discard capture-only changes
        }
        Log("captured " + shots.Length + " shots to " + dir);
    }
}
