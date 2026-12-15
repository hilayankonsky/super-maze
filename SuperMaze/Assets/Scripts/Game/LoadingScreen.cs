using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Full-screen loading overlay with a slider whose handle is the shopping cart.
// Lives in the prefab Assets/Resources/LoadingScreen.prefab (open it to edit the look).
// Shown in two cases:
//   1. App launch: Bootstrap calls Show() / SetProgress() and finally LoadScene("Home").
//   2. Level start: ScreenFlow.Play() calls LoadScene("Level").
// The slider follows the real async load progress of the scene.
[ExecuteAlways]
public class LoadingScreen : MonoBehaviour
{
    const string PrefabResourcePath = "LoadingScreen";

    [Header("Parts (set by the prefab)")]
    [SerializeField] CanvasGroup group;
    [SerializeField] AspectRatioFitter backgroundFitter;
    [SerializeField] RectTransform slider;
    [SerializeField] Image sliderBackImage;
    [SerializeField] RectTransform fillArea;
    [SerializeField] RectTransform fillMask;
    [SerializeField] Image fillImage;
    [SerializeField] RectTransform cart;

    [Header("Layout (relative to the slider height)")]
    [Tooltip("Rim between the slider frame and the yellow fill, left and right")]
    [SerializeField] float fillInsetX = 0.20f;
    [Tooltip("Rim between the slider frame and the yellow fill, top and bottom")]
    [SerializeField] float fillInsetY = 0.19f;
    [Tooltip("Cart height compared to the slider height")]
    [SerializeField] float cartHeight = 1.45f;
    [Tooltip("Moves the cart up (+) or down (-)")]
    [SerializeField] float cartOffsetY = 0.12f;
    [Tooltip("At 100% the cart stops this many canvas pixels before the end")]
    [SerializeField] float cartEndInset = 5f;
    [Tooltip("On screens much wider than the art, fit the art instead of filling, so the slider stays visible")]
    [SerializeField] bool fitOnWideScreens = true;

    [Header("Motion")]
    [Tooltip("How softly the slider eases toward its target (seconds)")]
    [SerializeField] float smoothTime = 0.35f;
    [Tooltip("Max slider speed (full bar per second)")]
    [SerializeField] float maxFillSpeed = 1.5f;
    [Tooltip("While waiting on a launch step, how fast it drifts toward the next one")]
    [SerializeField] float creepRate = 0.6f;
    [SerializeField] float minVisibleSeconds = 0.6f;
    [SerializeField] float fadeSeconds = 0.25f;
    [Tooltip("Cart wobble while it rolls (degrees)")]
    [SerializeField] float wobbleAngle = 3f;

    [Header("Editor preview")]
    [Range(0f, 1f)]
    [SerializeField] float previewProgress = 0.6f;

    static LoadingScreen instance;

    public static bool IsLoading => instance != null && instance.loading;

    float target;
    float shown;
    float velocity;
    float creepLimit;
    bool loading;

    // ---------- public API ----------

    // Shows the overlay (used by Bootstrap while services start, before any scene loads).
    // creepTo: while the step runs, the slider drifts slowly toward this value.
    public static void Show(float progress = 0f, float creepTo = 0f)
    {
        var screen = Ensure();
        if (screen == null)
            return;

        screen.Open(progress);
        screen.creepLimit = Mathf.Max(screen.target, Mathf.Clamp01(creepTo));
    }

    // Moves the slider forward (never backwards). 0..1
    public static void SetProgress(float progress, float creepTo = 0f)
    {
        if (instance == null || !instance.gameObject.activeSelf)
            return;

        instance.target = Mathf.Max(instance.target, Mathf.Clamp01(progress));
        instance.creepLimit = Mathf.Max(instance.target, Mathf.Clamp01(creepTo));
    }

    // Shows the overlay, loads the scene asynchronously, drives the slider from the real
    // progress and hides the overlay once the new scene is running.
    public static void LoadScene(string sceneName, float fromProgress = 0f)
    {
        var screen = Ensure();
        if (screen == null)
        {
            SceneManager.LoadScene(sceneName);   // prefab missing: still load the scene
            return;
        }

        if (screen.loading)
            return;

        screen.Open(fromProgress);
        screen.StartCoroutine(screen.LoadRoutine(sceneName, fromProgress));
    }

    // ---------- loading ----------

    static LoadingScreen Ensure()
    {
        if (instance != null)
            return instance;

        var prefab = Resources.Load<LoadingScreen>(PrefabResourcePath);
        if (prefab == null)
        {
            Debug.LogWarning("LoadingScreen: Assets/Resources/LoadingScreen.prefab is missing. " +
                             "Use the menu SuperMaze > Loading Screen > Rebuild Prefab.");
            return null;
        }

        instance = Instantiate(prefab);
        instance.name = "LoadingScreen";
        DontDestroyOnLoad(instance.gameObject);
        instance.gameObject.SetActive(false);
        return instance;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Open(float progress)
    {
        if (!gameObject.activeSelf)
        {
            shown = 0f;
            target = 0f;
            velocity = 0f;
            creepLimit = 0f;
            gameObject.SetActive(true);
        }

        group.alpha = 1f;
        target = Mathf.Max(target, Mathf.Clamp01(progress));
        if (shown == 0f)
            shown = target;
        UpdateLayout();
        ApplyProgress(shown);
    }

    IEnumerator LoadRoutine(string sceneName, float fromProgress)
    {
        loading = true;
        float startedAt = Time.unscaledTime;
        float from = Mathf.Max(fromProgress, target);

        yield return null;   // draw the overlay once before the load starts

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        op.allowSceneActivation = false;

        // Unity reports 0..0.9 while loading; 0.9 means "ready to activate".
        while (op.progress < 0.9f)
        {
            target = Mathf.Max(target, Mathf.Lerp(from, 1f, op.progress / 0.9f));
            yield return null;
        }

        target = 1f;
        while (shown < 0.999f || Time.unscaledTime - startedAt < minVisibleSeconds)
            yield return null;

        op.allowSceneActivation = true;
        while (!op.isDone)
            yield return null;

        yield return null;   // let the new scene run its first frame under the overlay

        for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / fadeSeconds;
            yield return null;
        }

        loading = false;
        gameObject.SetActive(false);
    }

    void Update()
    {
        if (!IsReady())
            return;

        if (!Application.isPlaying)
        {
            // editing the prefab: show it at the preview value
            UpdateLayout();
            ApplyProgress(previewProgress);
            cart.localRotation = Quaternion.identity;
            return;
        }

        float dt = Time.unscaledDeltaTime;

        // drift toward the next step so the bar never freezes while services start
        if (creepLimit > target)
            target += (creepLimit - target) * (1f - Mathf.Exp(-creepRate * dt));

        // ease in/out instead of moving at a constant speed
        shown = Mathf.SmoothDamp(shown, target, ref velocity, smoothTime, maxFillSpeed, dt);
        if (target >= 1f && shown > 0.999f)
            shown = 1f;

        UpdateLayout();
        ApplyProgress(shown);

        // small wobble while the cart is rolling
        bool rolling = shown < target - 0.001f && velocity > 0.05f;
        float angle = rolling ? Mathf.Sin(Time.unscaledTime * 18f) * wobbleAngle : 0f;
        cart.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    bool IsReady() =>
        slider != null && sliderBackImage != null && fillArea != null &&
        fillMask != null && fillImage != null && cart != null;

    void ApplyProgress(float value)
    {
        SetIfChanged(fillMask, new Vector2(0f, 0f), new Vector2(value, 1f));
        var anchor = new Vector2(value, 0.5f);
        if (cart.anchorMin != anchor || cart.anchorMax != anchor)
            cart.anchorMin = cart.anchorMax = anchor;

        float h = slider.rect.height;
        // pull the cart back gradually so at 100% it sits cartEndInset px before the end
        var pos = new Vector2(-cartEndInset * value, cartOffsetY * h);
        if (cart.anchoredPosition != pos)
            cart.anchoredPosition = pos;
    }

    // Keeps the rounded ends round and the fill/cart sized to the bar on any screen size.
    void UpdateLayout()
    {
        if (backgroundFitter != null)
        {
            float artAspect = backgroundFitter.aspectRatio;
            float screenAspect = Screen.height > 0 ? (float)Screen.width / Screen.height : artAspect;
            var mode = fitOnWideScreens && screenAspect > artAspect * 1.3f
                ? AspectRatioFitter.AspectMode.FitInParent
                : AspectRatioFitter.AspectMode.EnvelopeParent;
            if (backgroundFitter.aspectMode != mode)
                backgroundFitter.aspectMode = mode;
        }

        float h = slider.rect.height;
        if (h < 1f)
            return;

        SetSliceScale(sliderBackImage, h);

        var offMin = new Vector2(fillInsetX * h, fillInsetY * h);
        if (fillArea.offsetMin != offMin || fillArea.offsetMax != -offMin)
        {
            fillArea.offsetMin = offMin;
            fillArea.offsetMax = -offMin;
        }

        var fill = fillImage.rectTransform;
        var fillSize = new Vector2(fillArea.rect.width, 0f);
        if (fill.sizeDelta != fillSize)
            fill.sizeDelta = fillSize;
        SetSliceScale(fillImage, fillArea.rect.height);

        var cartImage = cart.GetComponent<Image>();
        float aspect = cartImage != null && cartImage.sprite != null
            ? cartImage.sprite.rect.width / cartImage.sprite.rect.height
            : 1f;
        float cartH = cartHeight * h;
        var cartSize = new Vector2(cartH * aspect, cartH);
        if (cart.sizeDelta != cartSize)
            cart.sizeDelta = cartSize;
    }

    static void SetIfChanged(RectTransform rt, Vector2 min, Vector2 max)
    {
        if (rt.anchorMin != min) rt.anchorMin = min;
        if (rt.anchorMax != max) rt.anchorMax = max;
    }

    static void SetSliceScale(Image image, float rectHeight)
    {
        if (image.sprite == null || rectHeight < 1f)
            return;

        // the sprite border is half its height, so this makes each end a half circle of the bar height
        float multiplier = image.sprite.rect.height / rectHeight;
        if (Mathf.Abs(image.pixelsPerUnitMultiplier - multiplier) > 0.001f)
            image.pixelsPerUnitMultiplier = multiplier;
    }

#if UNITY_EDITOR
    // Used only by the editor installer to (re)build the prefab from the reference art.
    public static GameObject BuildForPrefab(Sprite background, Sprite sliderBack, Sprite sliderFill, Sprite cartSprite)
    {
        var go = new GameObject("LoadingScreen", typeof(RectTransform));

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;   // above every other UI

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();   // blocks clicks on the scene underneath
        var screen = go.AddComponent<LoadingScreen>();
        screen.group = go.AddComponent<CanvasGroup>();

        var root = (RectTransform)go.transform;

        // plain cream behind the art, visible only on screens wider than the art
        var backdrop = NewImage("Backdrop", root, null);
        backdrop.color = new Color32(253, 243, 214, 255);
        backdrop.raycastTarget = true;
        Stretch(backdrop.rectTransform);

        var bg = NewImage("Background", root, background);
        Stretch(bg.rectTransform);
        screen.backgroundFitter = bg.gameObject.AddComponent<AspectRatioFitter>();
        screen.backgroundFitter.aspectRatio = background.rect.width / background.rect.height;
        screen.backgroundFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        // slider, placed on the background where the reference image has it
        screen.slider = NewRect("Slider", bg.rectTransform);
        screen.slider.anchorMin = new Vector2(0.098f, 0.183f);
        screen.slider.anchorMax = new Vector2(0.902f, 0.233f);
        screen.slider.offsetMin = screen.slider.offsetMax = Vector2.zero;

        screen.sliderBackImage = NewImage("SliderBackground", screen.slider, sliderBack);
        screen.sliderBackImage.type = Image.Type.Sliced;
        Stretch(screen.sliderBackImage.rectTransform);

        screen.fillArea = NewRect("FillArea", screen.slider);
        screen.fillArea.anchorMin = Vector2.zero;
        screen.fillArea.anchorMax = Vector2.one;

        screen.fillMask = NewRect("FillMask", screen.fillArea);
        screen.fillMask.gameObject.AddComponent<RectMask2D>();
        screen.fillMask.anchorMin = Vector2.zero;
        screen.fillMask.anchorMax = new Vector2(0f, 1f);
        screen.fillMask.offsetMin = screen.fillMask.offsetMax = Vector2.zero;

        screen.fillImage = NewImage("Fill", screen.fillMask, sliderFill);
        screen.fillImage.type = Image.Type.Sliced;
        var fill = screen.fillImage.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.pivot = new Vector2(0f, 0.5f);
        fill.anchoredPosition = Vector2.zero;

        var cartImage = NewImage("CartHandle", screen.fillArea, cartSprite);
        cartImage.preserveAspect = true;
        screen.cart = cartImage.rectTransform;
        screen.cart.pivot = new Vector2(0.35f, 0.5f);

        return go;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite)
    {
        var image = NewRect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
#endif
}
