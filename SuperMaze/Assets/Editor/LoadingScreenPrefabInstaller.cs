// Assets/Editor/LoadingScreenPrefabInstaller.cs: runs only in the editor, never in the game.
// 1. Adds named sprites (with 9-slice borders) to the images in Assets/Art/LoadingReference.
//    Only import settings change; the image files themselves are not touched.
// 2. Creates Assets/Resources/LoadingScreen.prefab once, if it does not exist yet.
//    After that the prefab is yours to edit; it is never overwritten automatically.
//    SuperMaze > Loading Screen > Rebuild Prefab recreates it from scratch (your edits are lost).
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

[InitializeOnLoad]
static class LoadingScreenPrefabInstaller
{
    const string Folder = "Assets/Art/LoadingReference/";
    const string PrefabPath = "Assets/Resources/LoadingScreen.prefab";

    // Where each part sits inside its 1512x2688 PNG (pixels, bottom-left origin).
    static readonly Rect SliderBackPixels = new Rect(136, 1237, 1240, 214);
    static readonly Rect SliderFillPixels = new Rect(146, 1350, 1220, 191);
    static readonly Rect CartPixels = new Rect(381, 999, 750, 687);

    static LoadingScreenPrefabInstaller()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
                Build();
        };
    }

    [MenuItem("SuperMaze/Loading Screen/Rebuild Prefab")]
    static void RebuildFromMenu()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null &&
            !EditorUtility.DisplayDialog("Rebuild loading screen",
                "This replaces LoadingScreen.prefab and loses your edits to it. Continue?",
                "Rebuild", "Cancel"))
            return;

        Build();
    }

    static void Build()
    {
        Sprite background = EnsureSprite("loading_background_img.jpeg", "Loading_Background", null, false);
        Sprite sliderBack = EnsureSprite("loading_background_slider.png", "Loading_SliderBackground", SliderBackPixels, true);
        Sprite sliderFill = EnsureSprite("loading_fill_slider.png", "Loading_SliderFill", SliderFillPixels, true);
        Sprite cart = EnsureSprite("shoppingCart.png", "Loading_Cart", CartPixels, false);

        if (background == null || sliderBack == null || sliderFill == null || cart == null)
        {
            Debug.LogWarning("Loading screen: could not prepare the images in " + Folder);
            return;
        }

        GameObject go = LoadingScreen.BuildForPrefab(background, sliderBack, sliderFill, cart);
        PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        Debug.Log("Loading screen: prefab created at " + PrefabPath);
    }

    // Adds (or updates) one named sprite in the texture and returns it.
    // pixels == null means the whole image.
    static Sprite EnsureSprite(string file, string spriteName, Rect? pixels, bool slicedPill)
    {
        string path = Folder + file;
        if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            return null;

        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            changed = true;
        }
        if (importer.spriteImportMode != SpriteImportMode.Multiple)
        {
            importer.spriteImportMode = SpriteImportMode.Multiple;
            changed = true;
        }
        if (importer.maxTextureSize < 4096)
        {
            importer.maxTextureSize = 4096;
            changed = true;
        }
        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }
        if (changed)
            importer.SaveAndReimport();

        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        float sx = width / 1512f, sy = height / 2688f;
        Rect rect = pixels.HasValue
            ? new Rect(pixels.Value.x * sx, pixels.Value.y * sy, pixels.Value.width * sx, pixels.Value.height * sy)
            : new Rect(0, 0, width, height);
        float b = slicedPill ? Mathf.Floor(rect.height * 0.5f) : 0f;
        var border = new Vector4(b, 0f, b, 0f);   // left/right ends stay round when stretched

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        List<SpriteRect> rects = provider.GetSpriteRects().ToList();
        SpriteRect existing = rects.FirstOrDefault(r => r.name == spriteName);
        bool dirty = false;
        if (existing == null)
        {
            existing = new SpriteRect
            {
                name = spriteName,
                spriteID = GUID.Generate(),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
            };
            rects.Add(existing);

            var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (names != null)
            {
                var pairs = names.GetNameFileIdPairs().ToList();
                pairs.Add(new SpriteNameFileIdPair(spriteName, existing.spriteID));
                names.SetNameFileIdPairs(pairs);
            }
            dirty = true;
        }

        if (existing.rect != rect || existing.border != border)
        {
            existing.rect = rect;
            existing.border = border;
            dirty = true;
        }

        if (dirty)
        {
            provider.SetSpriteRects(rects.ToArray());
            provider.Apply();
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .FirstOrDefault(s => s.name == spriteName);
    }
}
