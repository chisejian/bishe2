using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dynamic minimalist crosshair for Third-Person Aim Mode.
/// Smoothly fades in when aiming, changes size/color when hovering a grabbable Interactive object
/// or while actively dragging, and tracks screen center (locked) or mouse cursor (unlocked).
/// </summary>
public class ThirdPersonAimCrosshair : MonoBehaviour
{
    [Header("References")]
    public ThirdPersonAimController aimController;
    public DragRigidbody dragRigidbody;

    [Header("Crosshair Style")]
    public Color idleAimColor = new Color(1f, 1f, 1f, 0.88f);
    public Color hoverInteractiveColor = new Color(0.32f, 0.93f, 0.96f, 0.98f);
    public Color grabbingColor = new Color(1f, 0.82f, 0.36f, 1f);
    public float baseRingSize = 36f;
    public float hoverRingScale = 1.28f;
    public float grabbingRingScale = 0.86f;
    public float dotSize = 6f;
    public float transitionSpeed = 14f;

    private Canvas _canvas;
    private CanvasGroup _canvasGroup;
    private RectTransform _reticleRoot;
    private RectTransform _ringRect;
    private Image _ringImage;
    private Image _dotImage;

    private Texture2D _ringTex;
    private Texture2D _dotTex;
    private Sprite _ringSprite;
    private Sprite _dotSprite;

    private Color _currentColor;
    private float _currentScale = 1f;

    private void Awake()
    {
        if (aimController == null) aimController = GetComponent<ThirdPersonAimController>();
        if (dragRigidbody == null) dragRigidbody = GetComponent<DragRigidbody>();

        _currentColor = idleAimColor;
        BuildOverlayUI();
    }

    private void OnDestroy()
    {
        if (_canvas != null) Destroy(_canvas.gameObject);
        if (_ringSprite != null) Destroy(_ringSprite);
        if (_dotSprite != null) Destroy(_dotSprite);
        if (_ringTex != null) Destroy(_ringTex);
        if (_dotTex != null) Destroy(_dotTex);
    }

    private void BuildOverlayUI()
    {
        var canvasGo = new GameObject("ThirdPersonAimCrosshairCanvas");
        canvasGo.transform.SetParent(transform.root, false);

        _canvas = canvasGo.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 100;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var rootGo = new GameObject("ReticleRoot");
        rootGo.transform.SetParent(canvasGo.transform, false);
        _reticleRoot = rootGo.AddComponent<RectTransform>();
        _reticleRoot.anchorMin = new Vector2(0.5f, 0.5f);
        _reticleRoot.anchorMax = new Vector2(0.5f, 0.5f);
        _reticleRoot.pivot = new Vector2(0.5f, 0.5f);
        _reticleRoot.sizeDelta = new Vector2(64f, 64f);
        _reticleRoot.anchoredPosition = Vector2.zero;

        _canvasGroup = rootGo.AddComponent<CanvasGroup>();
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;

        _ringTex = CreateRingTexture(64, 0.72f, 0.90f);
        _ringSprite = Sprite.Create(_ringTex, new Rect(0, 0, _ringTex.width, _ringTex.height), new Vector2(0.5f, 0.5f));

        _dotTex = CreateDotTexture(32);
        _dotSprite = Sprite.Create(_dotTex, new Rect(0, 0, _dotTex.width, _dotTex.height), new Vector2(0.5f, 0.5f));

        var ringGo = new GameObject("Ring");
        ringGo.transform.SetParent(rootGo.transform, false);
        _ringRect = ringGo.AddComponent<RectTransform>();
        _ringRect.anchorMin = new Vector2(0.5f, 0.5f);
        _ringRect.anchorMax = new Vector2(0.5f, 0.5f);
        _ringRect.sizeDelta = new Vector2(baseRingSize, baseRingSize);
        _ringImage = ringGo.AddComponent<Image>();
        _ringImage.sprite = _ringSprite;
        _ringImage.raycastTarget = false;

        var dotGo = new GameObject("CenterDot");
        dotGo.transform.SetParent(rootGo.transform, false);
        var dotRect = dotGo.AddComponent<RectTransform>();
        dotRect.anchorMin = new Vector2(0.5f, 0.5f);
        dotRect.anchorMax = new Vector2(0.5f, 0.5f);
        dotRect.sizeDelta = new Vector2(dotSize, dotSize);
        _dotImage = dotGo.AddComponent<Image>();
        _dotImage.sprite = _dotSprite;
        _dotImage.raycastTarget = false;
    }

    private void LateUpdate()
    {
        if (aimController == null || _canvasGroup == null)
            return;

        float weight = aimController.AimWeight;
        _canvasGroup.alpha = Mathf.SmoothStep(0f, 1f, weight);
        if (weight <= 0.001f)
            return;

        // Track screen center when cursor locked, or actual aim screen position when unlocked
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            _reticleRoot.anchoredPosition = Vector2.zero;
        }
        else
        {
            Vector3 screenPos = aimController.GetAimScreenPosition();
            if (_canvas != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _canvas.transform as RectTransform, screenPos, null, out Vector2 localPt))
            {
                _reticleRoot.anchoredPosition = localPt;
            }
            else
            {
                _reticleRoot.position = screenPos;
            }
        }

        bool isDragging = dragRigidbody != null && dragRigidbody.IsDragging;
        bool isHover = !isDragging && aimController.HasInteractiveHover;

        Color targetColor = isDragging ? grabbingColor : (isHover ? hoverInteractiveColor : idleAimColor);
        float targetScale = isDragging ? grabbingRingScale : (isHover ? hoverRingScale : 1f);

        float t = 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime);
        _currentColor = Color.Lerp(_currentColor, targetColor, t);
        _currentScale = Mathf.Lerp(_currentScale, targetScale, t);

        _ringImage.color = _currentColor;
        _dotImage.color = _currentColor;
        _ringRect.localScale = Vector3.one * _currentScale;
    }

    private static float SmoothStepRange(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.00001f, edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    private static Texture2D CreateRingTexture(int size, float innerRadius, float outerRadius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float half = (size - 1) * 0.5f;
        float feather = 2.5f / size;
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                // Subtle 4-gap crosshair ring (gaps at 0/90/180/270 deg) for a sleek tactical look
                float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                float mod90 = Mathf.Abs(((angle + 360f + 45f) % 90f) - 45f);
                float gapMask = SmoothStepRange(8f, 14f, mod90);

                float outerA = 1f - SmoothStepRange(outerRadius - feather, outerRadius + feather, r);
                float innerA = SmoothStepRange(innerRadius - feather, innerRadius + feather, r);
                float alpha = outerA * innerA * gapMask;

                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateDotTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float half = (size - 1) * 0.5f;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = 1f - SmoothStepRange(0.65f, 0.95f, r);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}
