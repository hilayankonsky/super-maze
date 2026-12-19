using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Full-screen loading panel with a slider whose handle is the shopping cart.
// One panel lives inside each scene (Canvas/LoadingPanel in Bootstrap, Home and Level),
// so its look and position can be edited directly in the scene. It is hidden until needed.
// Shown when:
//   1. App launch: Bootstrap calls Show() / SetProgress() and finally LoadScene("Home").
//   2. Level start: ScreenFlow.Play() calls LoadScene("Level").
//   3. Back to Home from a level: LevelGameManager / ScreenFlow.Back call LoadScene("Home").
// The slider follows the real async load progress of the scene. When the old scene is
// replaced, the new scene's panel takes over at 100% and fades out, so the screen never blinks.
[ExecuteAlways]
[DefaultExecutionOrder(-1000)]   // registers before Bootstrap.Awake calls Show()
public class LoadingScreen : MonoBehaviour
{
    [Header("Parts (set when the panel is built)")]
    [SerializeField] GameObject content;
    [SerializeField] CanvasGroup group;
    [SerializeField] AspectRatioFitter backgroundFitter;
    [SerializeField] RectTransform safeArea;
    [SerializeField] RectTransform slider;
    [SerializeField] Image sliderBackImage;
    [SerializeField] RectTransform fillArea;
    [SerializeField] RectTransform fillMask;
    [SerializeField] Image fillImage;
    [SerializeField] RectTransform cart;

    [Header("Slider slot on the background art (0..1 of the art)")]
    [SerializeField] Vector2 slotMin = new Vector2(0.098f, 0.183f);
    [SerializeField] Vector2 slotMax = new Vector2(0.902f, 0.233f);
    [Tooltip("Smallest gap between the slider and the safe area edge, in canvas pixels")]
    [SerializeField] float safeMargin = 24f;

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
    [Tooltip("Show the panel in the Scene/Game view while editing (it is always hidden when the game starts)")]
    [SerializeField] bool previewInEditor = false;
    [Range(0f, 1f)]
    [SerializeField] float previewProgress = 0.6f;

    static LoadingScreen instance;
    // Set by the scene that is leaving, read by the panel of the scene that arrives.
    static bool handOff;

    public static bool IsLoading => instance != null && instance.loading;

    float target;
    float shown;
    float velocity;
    float creepLimit;
    bool loading;
    bool open;

    // ---------- public API ----------

    // Shows the panel (used by Bootstrap while services start, before any scene loads).
    // creepTo: while the step runs, the slider drifts slowly toward this value.
    public static void Show(float progress = 0f, float creepTo = 0f)
    {
        if (instance == null)
            return;

        instance.Open(progress);
        instance.creepLimit = Mathf.Max(instance.target, Mathf.Clamp01(creepTo));
    }

    // Moves the slider forward (never backwards). 0..1
    public static void SetProgress(float progress, float creepTo = 0f)
    {
        if (instance == null || !instance.open)
            return;

        instance.target = Mathf.Max(instance.target, Mathf.Clamp01(progress));
        instance.creepLimit = Mathf.Max(instance.target, Mathf.Clamp01(creepTo));
    }

    // Shows the panel, loads the scene asynchronously, drives the slider from the real
    // progress; the next scene's panel then fades out once that scene is running.
    public static void LoadScene(string sceneName, float fromProgress = 0f)
    {
        if (instance == null)
        {
            Debug.LogWarning("LoadingScreen: no LoadingPanel in this scene, loading without it.");
            SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            return;
        }

        if (instance.loading)
            return;

        instance.Open(fromProgress);
        instance.StartCoroutine(instance.LoadRoutine(sceneName, fromProgress));
    }

    // ---------- lifetime ----------

    // Enter Play Mode without domain reload keeps statics: start every session clean.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        handOff = false;
    }

    void Awake()
    {
        if (!Application.isPlaying)
            return;

        instance = this;
        SetVisible(false);

        if (handOff)
        {
            // the previous scene's panel was full when it was replaced: continue from there
            handOff = false;
            Open(1f);
            shown = 1f;
            StartCoroutine(FadeOutRoutine());
        }
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void SetVisible(bool visible)
    {
        open = visible;
        if (content != null && content.activeSelf != visible)
            content.SetActive(visible);
    }

    void Open(float progress)
    {
        if (!open)
        {
            shown = 0f;
            target = 0f;
            velocity = 0f;
            creepLimit = 0f;
            SetVisible(true);
        }

        group.alpha = 1f;
        group.blocksRaycasts = true;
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

        yield return null;   // draw the panel once before the load starts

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

        // this scene (and this panel) is about to be replaced: the next panel takes over
        handOff = true;
        op.allowSceneActivation = true;
        while (!op.isDone)
            yield return null;

        // only reached if the new scene has no panel of its own
        loading = false;
        SetVisible(false);
    }

    IEnumerator FadeOutRoutine()
    {
        loading = true;
        yield return null;   // let the new scene run its first frame under the panel

        for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / fadeSeconds;
            yield return null;
        }

        loading = false;
        SetVisible(false);
    }

    void Update()
    {
        if (!IsReady())
            return;

        if (!Application.isPlaying)
        {
            // editing the scene: optionally show the panel at the preview value
            if (content.activeSelf != previewInEditor)
                content.SetActive(previewInEditor);
            if (previewInEditor)
            {
                UpdateLayout();
                ApplyProgress(previewProgress);
                cart.localRotation = Quaternion.identity;
            }
            return;
        }

        if (!open)
            return;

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
        content != null && group != null && safeArea != null && slider != null && sliderBackImage != null &&
        fillArea != null && fillMask != null && fillImage != null && cart != null;

    void ApplyProgress(float value)
    {
        SetIfChanged(fillMask, new Vector2(0f, 0f), new Vector2(value, 1f));
        var anchor = new Vector2(0f, 0.5f);
        if (cart.anchorMin != anchor || cart.anchorMax != anchor)
            cart.anchorMin = cart.anchorMax = anchor;

        // The whole cart always stays inside the slider (and so inside the safe area):
        // at 0% its left side touches the slider's left end, at 100% its right side stops
        // cartEndInset px before the slider's right end. It always covers the fill's edge.
        float h = slider.rect.height;
        float rim = fillInsetX * h;
        float cartW = cart.rect.width;
        float minX = cartW * cart.pivot.x - rim;
        float maxX = fillArea.rect.width + rim - cartW * (1f - cart.pivot.x) - cartEndInset;
        var pos = new Vector2(Mathf.Lerp(minX, Mathf.Max(minX, maxX), value), cartOffsetY * h);
        if (cart.anchoredPosition != pos)
            cart.anchoredPosition = pos;
    }

    static readonly Vector3[] corners = new Vector3[4];

    // Keeps the slider on its slot in the art, inside the safe area, with round ends on any screen.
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
            PlaceSlider((RectTransform)backgroundFitter.transform);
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

    // The slider sits on the empty slot of the background art. On tall or notched phones the
    // art is cropped at the sides, so the slider is kept inside the safe area instead.
    void PlaceSlider(RectTransform art)
    {
        art.GetWorldCorners(corners);
        Vector2 a = safeArea.InverseTransformPoint(corners[0]);
        Vector2 b = safeArea.InverseTransformPoint(corners[2]);
        Rect s = safeArea.rect;

        float xMin = Mathf.Lerp(a.x, b.x, slotMin.x), xMax = Mathf.Lerp(a.x, b.x, slotMax.x);
        float yMin = Mathf.Lerp(a.y, b.y, slotMin.y), yMax = Mathf.Lerp(a.y, b.y, slotMax.y);
        xMin = Mathf.Max(xMin, s.xMin + safeMargin);
        xMax = Mathf.Min(xMax, s.xMax - safeMargin);
        float lift = Mathf.Max(0f, s.yMin + safeMargin - yMin);   // never below the safe area
        yMin += lift; yMax += lift;

        var size = new Vector2(Mathf.Max(0f, xMax - xMin), yMax - yMin);
        var centre = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f) - s.center;
        var mid = new Vector2(0.5f, 0.5f);
        if (slider.anchorMin != mid || slider.anchorMax != mid) slider.anchorMin = slider.anchorMax = mid;
        if ((slider.sizeDelta - size).sqrMagnitude > 0.01f) slider.sizeDelta = size;
        if ((slider.anchoredPosition - centre).sqrMagnitude > 0.01f) slider.anchoredPosition = centre;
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
    // Used only by the editor tool to (re)build the panel inside a scene's Canvas.
    public static GameObject BuildPanel(Transform canvas, Sprite background, Sprite sliderBack, Sprite sliderFill, Sprite cartSprite)
    {
        var go = NewRect("LoadingPanel", canvas).gameObject;
        go.transform.SetAsLastSibling();
        Stretch((RectTransform)go.transform);

        // own sorting so it draws above every popup of the scene
        var canvasComp = go.AddComponent<Canvas>();
        canvasComp.overrideSorting = true;
        canvasComp.sortingOrder = 1000;
        go.AddComponent<GraphicRaycaster>();   // blocks clicks on the scene underneath
        var screen = go.AddComponent<LoadingScreen>();
        screen.group = go.AddComponent<CanvasGroup>();

        var content = NewRect("Content", go.transform);
        Stretch(content);
        screen.content = content.gameObject;

        // plain cream behind the art, visible only on screens wider than the art
        var backdrop = NewImage("Backdrop", content, null);
        backdrop.color = new Color32(253, 243, 214, 255);
        backdrop.raycastTarget = true;
        Stretch(backdrop.rectTransform);

        var bg = NewImage("Background", content, background);
        Stretch(bg.rectTransform);
        screen.backgroundFitter = bg.gameObject.AddComponent<AspectRatioFitter>();
        screen.backgroundFitter.aspectRatio = background.rect.width / background.rect.height;
        screen.backgroundFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        // same safe area handling as the other screens (the editor tool adds SafeAreaFitter to it)
        screen.safeArea = NewRect("SafeArea", content);
        Stretch(screen.safeArea);

        screen.slider = NewRect("Slider", screen.safeArea);
        screen.slider.sizeDelta = new Vector2(870f, 96f);
        screen.slider.anchoredPosition = new Vector2(0f, -556f);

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

        content.gameObject.SetActive(false);   // hidden until a load starts
        return go;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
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
