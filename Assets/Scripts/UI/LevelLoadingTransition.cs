using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using BlockMergePuzzle.Audio;
using BlockMergePuzzle.Utils;

namespace BlockMergePuzzle.UI
{
    /// <summary>
    /// Full-screen DontDestroyOnLoad level-loading transition with smooth
    /// Expand Outward ("Toả ra") -> Hold & Load -> Shrink Inward ("Thu vào") choreography.
    /// </summary>
    public class LevelLoadingTransition : MonoBehaviour
    {
        private static LevelLoadingTransition _instance;

        public static bool IsTransitioning { get; private set; }

        private static readonly Color CircleTint = new Color(0.76f, 0.66f, 1.0f, 0.36f);
        private static readonly Color HaloTint = new Color(0.84f, 0.76f, 1.0f, 0.32f);
        private const float PatternTilesX = 3.0f;
        private const float MaxAnimDt = 1f / 30f;

        private static readonly int PropTileScale = Shader.PropertyToID("_TileScale");
        private static readonly int PropScrollOffset = Shader.PropertyToID("_ScrollOffset");
        private static readonly int PropRadius = Shader.PropertyToID("_Radius");
        private static readonly int PropAspect = Shader.PropertyToID("_Aspect");

        private GameObject _overlayRoot;
        private Canvas _canvas;
        private CanvasGroup _rootCanvasGroup;
        private RawImage _backdropRaw;
        private Material _curtainMat;
        private RectTransform _pulseHaloRect;
        private Image _pulseHaloImg;
        private RectTransform _centerCircleRect;
        private Image _centerCircleImg;
        private RectTransform _logoContainerRect;
        private CanvasGroup _logoCanvasGroup;
        private Image _logoImg;

        private Coroutine _transitionCoroutine;

#if UNITY_EDITOR
        private static GameObject _editorPreviewObj;
#endif

        public static LevelLoadingTransition EnsureInstance()
        {
            if (_instance != null) return _instance;

#if UNITY_2023_1_OR_NEWER
            _instance = FindAnyObjectByType<LevelLoadingTransition>();
#else
            _instance = FindObjectOfType<LevelLoadingTransition>();
#endif
            if (_instance == null)
            {
                GameObject go = new GameObject("LevelLoadingTransition");
                _instance = go.AddComponent<LevelLoadingTransition>();
            }
            return _instance;
        }

        public static void LoadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            if (IsTransitioning) return;

            LevelLoadingTransition inst = EnsureInstance();
            inst.BeginLoad(sceneName, -1);
        }

        public static void LoadScene(int buildIndex)
        {
            if (buildIndex < 0) return;
            if (IsTransitioning) return;

            LevelLoadingTransition inst = EnsureInstance();
            inst.BeginLoad(null, buildIndex);
        }

        public static void PlayInSceneTransition(Action onCovered)
        {
            if (IsTransitioning) return;

            LevelLoadingTransition inst = EnsureInstance();
            inst.BeginInScene(onCovered);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            if (Application.isPlaying)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
            }

            BuildOverlayUI();
            if (_overlayRoot != null) _overlayRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_curtainMat != null)
            {
                if (Application.isPlaying) Destroy(_curtainMat);
                else DestroyImmediate(_curtainMat);
                _curtainMat = null;
            }

            if (_instance == this)
            {
                _instance = null;
                IsTransitioning = false;
            }
        }

        private void BeginLoad(string sceneName, int buildIndex)
        {
            if (_overlayRoot == null) BuildOverlayUI();

            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }

            _transitionCoroutine = StartCoroutine(CoRunTransition(sceneName, buildIndex, null));
        }

        private void BeginInScene(Action onCovered)
        {
            if (_overlayRoot == null) BuildOverlayUI();

            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }

            _transitionCoroutine = StartCoroutine(CoRunTransition(null, -1, onCovered));
        }

        private void BuildOverlayUI()
        {
            if (_overlayRoot != null) return;

            _overlayRoot = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            _overlayRoot.transform.SetParent(transform, false);

            _canvas = _overlayRoot.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 9999;

            CanvasScaler scaler = _overlayRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            _rootCanvasGroup = _overlayRoot.GetComponent<CanvasGroup>();
            _rootCanvasGroup.alpha = 1f;
            _rootCanvasGroup.interactable = true;
            _rootCanvasGroup.blocksRaycasts = true;

            RectTransform rootRt = _overlayRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 1. Clean static purple diamond-pattern backdrop with expand/retract disc mask shader
            GameObject bgObj = CreateFullStretchObj("BackdropPattern", rootRt);
            _backdropRaw = bgObj.AddComponent<RawImage>();
            _backdropRaw.texture = LoadDiamondPatternTexture();
            _backdropRaw.color = Color.white;
            _backdropRaw.raycastTarget = true;
            _backdropRaw.uvRect = new Rect(0f, 0f, 1f, 1f);

            Shader irisShader = Resources.Load<Shader>("Shaders/LoadingIrisCurtain");
            if (irisShader != null)
            {
                _curtainMat = new Material(irisShader);
                _curtainMat.hideFlags = HideFlags.DontSave;
                _backdropRaw.material = _curtainMat;
            }
            UpdateBackdropShader(0f);

            Sprite circleSp = LoadPulseCircleSprite();

            // 2. Subtle outward ripple halo behind CenterCircle during Phase 1 expand
            GameObject haloObj = CreateCenteredObj("PulseHalo", rootRt, Vector2.zero, new Vector2(680f, 680f));
            _pulseHaloRect = haloObj.GetComponent<RectTransform>();
            _pulseHaloImg = haloObj.AddComponent<Image>();
            _pulseHaloImg.sprite = circleSp;
            _pulseHaloImg.color = new Color(HaloTint.r, HaloTint.g, HaloTint.b, 0f);
            _pulseHaloImg.preserveAspect = true;
            _pulseHaloImg.raycastTarget = false;

            // 3. Crisp translucent light-lavender circle behind hero logo
            GameObject circleObj = CreateCenteredObj("CenterCircle", rootRt, Vector2.zero, new Vector2(680f, 680f));
            _centerCircleRect = circleObj.GetComponent<RectTransform>();
            _centerCircleImg = circleObj.AddComponent<Image>();
            _centerCircleImg.sprite = circleSp;
            _centerCircleImg.color = CircleTint;
            _centerCircleImg.preserveAspect = true;
            _centerCircleImg.raycastTarget = false;

            // 4. Merge Block Out Hero Logo (914x656 aspect ratio -> 880x632)
            GameObject logoCont = CreateCenteredObj("LogoContainer", rootRt, Vector2.zero, new Vector2(880f, 632f));
            _logoContainerRect = logoCont.GetComponent<RectTransform>();
            _logoCanvasGroup = logoCont.AddComponent<CanvasGroup>();
            _logoCanvasGroup.alpha = 1f;

            GameObject logoObj = CreateFullStretchObj("LogoImage", _logoContainerRect);
            _logoImg = logoObj.AddComponent<Image>();
            _logoImg.sprite = LoadLogoSprite();
            _logoImg.preserveAspect = true;
            _logoImg.raycastTarget = false;
        }

        private float GetCurrentAspect()
        {
            if (_overlayRoot != null)
            {
                Rect r = _overlayRoot.GetComponent<RectTransform>().rect;
                if (r.width > 1f && r.height > 1f)
                {
                    return Mathf.Max(0.25f, r.width / r.height);
                }
            }

            if (Screen.height > 0 && Screen.width > 0)
            {
                return Mathf.Max(0.25f, (float)Screen.width / Screen.height);
            }

            return 9f / 16f;
        }

        private float GetMaxDiscRadius()
        {
            float aspect = GetCurrentAspect();
            return Mathf.Sqrt(1f + (1f / aspect) * (1f / aspect)) + 0.18f;
        }

        private void UpdateBackdropShader(float discRadius)
        {
            if (_backdropRaw == null) return;

            float aspect = GetCurrentAspect();
            float tilesY = PatternTilesX / aspect;

            if (_curtainMat != null)
            {
                _backdropRaw.uvRect = new Rect(0f, 0f, 1f, 1f);
                _curtainMat.SetVector(PropTileScale, new Vector4(PatternTilesX, tilesY, 0f, 0f));
                _curtainMat.SetVector(PropScrollOffset, Vector4.zero);
                _curtainMat.SetFloat(PropAspect, aspect);
                _curtainMat.SetFloat(PropRadius, discRadius);
            }
            else
            {
                _backdropRaw.uvRect = new Rect(0f, 0f, PatternTilesX, tilesY);
            }
        }

        private IEnumerator CoRunTransition(string sceneName, int buildIndex, Action onCovered)
        {
            IsTransitioning = true;
            Time.timeScale = 1f;

            _overlayRoot.SetActive(true);
            _overlayRoot.transform.SetAsLastSibling();
            _rootCanvasGroup.blocksRaycasts = true;
            _rootCanvasGroup.alpha = _curtainMat != null ? 1f : 0f;
            UpdateBackdropShader(0f);

            _pulseHaloRect.anchoredPosition = Vector2.zero;
            _pulseHaloRect.localScale = new Vector3(0.35f, 0.35f, 1f);
            _pulseHaloImg.color = new Color(HaloTint.r, HaloTint.g, HaloTint.b, 0f);

            _centerCircleRect.anchoredPosition = Vector2.zero;
            _centerCircleRect.localScale = Vector3.zero;
            _centerCircleImg.color = new Color(CircleTint.r, CircleTint.g, CircleTint.b, 0f);

            _logoContainerRect.anchoredPosition = Vector2.zero;
            _logoContainerRect.localScale = new Vector3(0.22f, 0.22f, 1f);
            _logoCanvasGroup.alpha = 0f;

            bool isSceneLoad = !string.IsNullOrEmpty(sceneName) || buildIndex >= 0;
            bool playedInSound = false;
            float maxRadius = GetMaxDiscRadius();

            // =========================================================================
            // PHASE 1: TOẢ RA (Expand outward smoothly from center, 0.22s)
            // =========================================================================
            const float expandDur = 0.22f;
            float t = 0f;

            while (t < expandDur)
            {
                t = Mathf.Min(expandDur, t + Mathf.Min(Time.unscaledDeltaTime, MaxAnimDt));

                if (!playedInSound && t >= 0.01f)
                {
                    playedInSound = true;
                    if (SoundManager.Instance != null) SoundManager.Instance.PlayTransitionIn();
                }

                // Curtain disc radiates outward smoothly (0 -> maxRadius)
                float curtainU = Mathf.Clamp01(t / 0.18f);
                if (_curtainMat != null)
                {
                    _rootCanvasGroup.alpha = 1f;
                    UpdateBackdropShader(Mathf.Lerp(0f, maxRadius, EaseOutQuart(curtainU)));
                }
                else
                {
                    _rootCanvasGroup.alpha = EaseOutQuad(Mathf.Clamp01(t / 0.14f));
                    UpdateBackdropShader(3.5f);
                }

                // PulseHalo outward ripple (0.03s .. 0.22s)
                if (t >= 0.03f)
                {
                    float hu = Mathf.Clamp01((t - 0.03f) / 0.19f);
                    float hs = Mathf.Lerp(0.35f, 1.42f, EaseOutCubic(hu));
                    float ha = HaloTint.a * (1f - EaseOutQuad(hu));
                    _pulseHaloRect.localScale = new Vector3(hs, hs, 1f);
                    _pulseHaloImg.color = new Color(HaloTint.r, HaloTint.g, HaloTint.b, ha);
                }

                // CenterCircle blooms outward with gentle overshoot (0.02s .. 0.20s)
                if (t >= 0.02f)
                {
                    float cu = Mathf.Clamp01((t - 0.02f) / 0.18f);
                    float cs = Mathf.Max(0f, EaseOutBack(cu, 1.15f));
                    float ca = CircleTint.a * EaseOutQuad(cu);
                    _centerCircleRect.localScale = new Vector3(cs, cs, 1f);
                    _centerCircleImg.color = new Color(CircleTint.r, CircleTint.g, CircleTint.b, ca);
                }

                // Hero Logo pops outward from center (0.03s .. 0.22s)
                _logoCanvasGroup.alpha = Smooth01(Mathf.Clamp01((t - 0.02f) / 0.07f));
                if (t >= 0.03f)
                {
                    float lu = Mathf.Clamp01((t - 0.03f) / 0.19f);
                    float ls = Mathf.Max(0f, Mathf.LerpUnclamped(0.22f, 1f, EaseOutBack(lu, 1.30f)));
                    _logoContainerRect.localScale = new Vector3(ls, ls, 1f);
                }

                yield return null;
            }

            // Snap cleanly to covered resting pose before starting async scene work
            _rootCanvasGroup.alpha = 1f;
            UpdateBackdropShader(3.5f);
            _pulseHaloImg.color = new Color(HaloTint.r, HaloTint.g, HaloTint.b, 0f);
            _centerCircleRect.localScale = Vector3.one;
            _centerCircleImg.color = CircleTint;
            _logoContainerRect.localScale = Vector3.one;
            _logoCanvasGroup.alpha = 1f;

            // =========================================================================
            // PHASE 2: GIỮ NHỊP & LOAD SCENE (100% covered)
            // =========================================================================
            AsyncOperation asyncOp = null;
            if (isSceneLoad)
            {
                asyncOp = !string.IsNullOrEmpty(sceneName)
                    ? SceneManager.LoadSceneAsync(sceneName)
                    : SceneManager.LoadSceneAsync(buildIndex);

                if (asyncOp != null)
                {
                    asyncOp.allowSceneActivation = false;
                }
            }
            else
            {
                onCovered?.Invoke();
            }

            const float minHoldDur = 0.12f;
            float holdElapsed = 0f;
            while (holdElapsed < minHoldDur || (isSceneLoad && asyncOp != null && asyncOp.progress < 0.9f))
            {
                holdElapsed += Mathf.Min(Time.unscaledDeltaTime, MaxAnimDt);
                UpdateBackdropShader(3.5f);

                float blend = Smooth01(Mathf.Clamp01(holdElapsed / 0.06f));
                float logoS = 1.00f + blend * 0.018f * Mathf.Sin(holdElapsed * 4.5f);
                float circS = 1.00f + blend * 0.032f * Mathf.Sin(holdElapsed * 4.5f - 0.35f);
                _logoContainerRect.localScale = new Vector3(logoS, logoS, 1f);
                _centerCircleRect.localScale = new Vector3(circS, circS, 1f);

                yield return null;
            }

            if (asyncOp != null)
            {
                asyncOp.allowSceneActivation = true;
                while (!asyncOp.isDone)
                {
                    yield return null;
                }
            }

            // Let new scene Awake/Start settle while 100% covered
            yield return null;

            // =========================================================================
            // PHASE 3: THU VÀO (Shrink smoothly inward to center, 0.22s)
            // =========================================================================
            if (SoundManager.Instance != null) SoundManager.Instance.PlayTransitionPop();

            float startLogoS = _logoContainerRect.localScale.x;
            float startCircleS = _centerCircleRect.localScale.x;
            maxRadius = GetMaxDiscRadius();

            const float retractDur = 0.22f;
            float rTime = 0f;

            while (rTime < retractDur)
            {
                rTime = Mathf.Min(retractDur, rTime + Mathf.Min(Time.unscaledDeltaTime, MaxAnimDt));

                // Logo pulls inward (0.00s .. 0.13s)
                float lu = Mathf.Clamp01(rTime / 0.13f);
                float lb = EaseInBack(lu, 1.20f);
                float ls = Mathf.Max(0f, startLogoS * (1f - lb));
                _logoContainerRect.localScale = new Vector3(ls, ls, 1f);
                _logoCanvasGroup.alpha = 1f - Smooth01(Mathf.Clamp01((lu - 0.55f) / 0.45f));

                // CenterCircle pulls inward right after logo (0.015s .. 0.15s)
                float cu = Mathf.Clamp01((rTime - 0.015f) / 0.135f);
                float cb = EaseInBack(cu, 1.05f);
                float cs = Mathf.Max(0f, startCircleS * (1f - cb));
                _centerCircleRect.localScale = new Vector3(cs, cs, 1f);
                _centerCircleImg.color = new Color(CircleTint.r, CircleTint.g, CircleTint.b,
                    CircleTint.a * (1f - Smooth01(Mathf.Clamp01((cu - 0.50f) / 0.50f))));

                // Backdrop disc shrinks smoothly back into center (0.03s .. 0.22s)
                float du = Mathf.Clamp01((rTime - 0.03f) / 0.19f);
                if (_curtainMat != null)
                {
                    UpdateBackdropShader(Mathf.Lerp(maxRadius, 0f, EaseInOutCubic(du)));
                }
                else
                {
                    _rootCanvasGroup.alpha = 1f - EaseInOutCubic(du);
                }

                yield return null;
            }

            UpdateBackdropShader(0f);
            _rootCanvasGroup.alpha = 0f;
            _rootCanvasGroup.blocksRaycasts = false;
            _overlayRoot.SetActive(false);
            _transitionCoroutine = null;
            IsTransitioning = false;
        }

        private static float EaseOutQuart(float t)
        {
            float u = 1f - t;
            return 1f - u * u * u * u;
        }

        private static float EaseOutCubic(float t)
        {
            float u = 1f - t;
            return 1f - u * u * u;
        }

        private static float EaseOutQuad(float t)
        {
            float u = 1f - t;
            return 1f - u * u;
        }

        private static float EaseInOutCubic(float t)
        {
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        private static float EaseOutBack(float t, float s)
        {
            float u = t - 1f;
            return 1f + (s + 1f) * u * u * u + s * u * u;
        }

        private static float EaseInBack(float t, float s)
        {
            return (s + 1f) * t * t * t - s * t * t;
        }

        private static float Smooth01(float t)
        {
            return t * t * (3f - 2f * t);
        }

        private static Texture2D LoadDiamondPatternTexture()
        {
            Texture2D tex = Resources.Load<Texture2D>("Sprites/LoadingUI/loading_diamond_pattern");
#if UNITY_EDITOR
            if (tex == null)
            {
                tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Sprites/LoadingUI/loading_diamond_pattern.png");
            }
#endif
            return tex != null ? tex : SpriteGenerator.GetLoadingDiamondPatternTexture();
        }

        private static Sprite LoadPulseCircleSprite()
        {
            Sprite sp = Resources.Load<Sprite>("Sprites/LoadingUI/loading_pulse_circle");
#if UNITY_EDITOR
            if (sp == null)
            {
                sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/LoadingUI/loading_pulse_circle.png");
            }
#endif
            return sp != null ? sp : SpriteGenerator.GetLoadingPulseCircleSprite();
        }

        private static Sprite LoadLogoSprite()
        {
            Sprite sp = Resources.Load<Sprite>("Sprites/LoadingUI/game_logo");
#if UNITY_EDITOR
            if (sp == null)
            {
                sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/LoadingUI/game_logo.png");
            }
#endif
            return sp;
        }

        private static GameObject CreateFullStretchObj(string objName, Transform parent)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreateCenteredObj(string objName, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return go;
        }

#if UNITY_EDITOR
        public static void ShowEditorPreview()
        {
            HideEditorPreview();

            _editorPreviewObj = new GameObject("LevelLoadingTransition_EditorPreview");
            _editorPreviewObj.hideFlags = HideFlags.DontSave;

            LevelLoadingTransition preview = _editorPreviewObj.AddComponent<LevelLoadingTransition>();
            preview.BuildOverlayUI();
            if (preview._overlayRoot != null)
            {
                if (Camera.main != null)
                {
                    preview._canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    preview._canvas.worldCamera = Camera.main;
                    preview._canvas.planeDistance = 2f;
                }
                preview._overlayRoot.SetActive(true);
                preview._rootCanvasGroup.alpha = 1f;
                preview._pulseHaloImg.color = new Color(HaloTint.r, HaloTint.g, HaloTint.b, 0f);
                preview._logoContainerRect.anchoredPosition = Vector2.zero;
                preview._logoContainerRect.localScale = Vector3.one;
                preview._logoCanvasGroup.alpha = 1f;
                preview._centerCircleRect.localScale = Vector3.one;
                preview._centerCircleImg.color = CircleTint;
                Canvas.ForceUpdateCanvases();
                preview.UpdateBackdropShader(3.5f);
            }
        }

        public static void HideEditorPreview()
        {
            if (_editorPreviewObj != null)
            {
                if (Application.isPlaying) Destroy(_editorPreviewObj);
                else DestroyImmediate(_editorPreviewObj);
                _editorPreviewObj = null;
            }
        }
#endif
    }
}
