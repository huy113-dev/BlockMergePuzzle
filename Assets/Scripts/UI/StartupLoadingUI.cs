using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FMODUnity;
using BlockMergePuzzle.Utils;

namespace BlockMergePuzzle.UI
{
    /// <summary>
    /// Fullscreen cosmic startup loading screen matching the Merge Block Out hero splash:
    /// deep-space background, glowing vortex portal behind the hero logo, and pointed hexagonal progress bar.
    /// </summary>
    public class StartupLoadingUI : MonoBehaviour
    {
        [Header("Startup Loading Settings")]
        [SerializeField] private string _targetSceneName = "HomeScene";
        [SerializeField, Range(0.5f, 6f)] private float _minimumLoadDuration = 2.0f;
        [SerializeField, Range(0f, 1f)] private float _editorPreviewProgress = 0.65f;
        [SerializeField] private Color _backgroundTint = new Color(0.48f, 0.44f, 0.56f, 1f);

        private Canvas _canvas;
        private CanvasScaler _scaler;

        private Image _bgImage;
        private Image _vignetteImg;
        private RectTransform _ambientStarsRoot;

        private RectTransform _heroLogoGroupRect;
        private RectTransform _vortexGlowRect;
        private Image _vortexGlowImg;
        private RectTransform _vortexRingRect;
        private Image _vortexRingImg;
        private RectTransform _logoRect;
        private Image _logoImg;

        private GameObject _barFillObj;
        private RectTransform _barFillRect;
        private Image _barTrackImg;
        private Image _barMaskImg;
        private Image _barFillImg;
        private Image _barFrameImg;
        private RectTransform _barShineRect;
        private Image _barShineImg;
        private Text _loadingTitleText;
        private Text _percentText;

        private CanvasGroup _fadeOverlayGroup;

        private float _animTime = 0f;
        private float _currentProgress = 0f;
        private bool _hasStartedLoading = false;
#if UNITY_EDITOR
        private bool _editorRefreshPending = false;
#endif

        private void Awake()
        {
            if (transform.childCount > 0)
            {
                BindExistingUI();
            }
            else
            {
                BuildLoadingUIHierarchy();
            }

            if (Application.isPlaying)
            {
                SetProgress(0f);
                if (_heroLogoGroupRect != null)
                {
                    _heroLogoGroupRect.localScale = new Vector3(0.78f, 0.78f, 1f);
                }
                if (_fadeOverlayGroup != null)
                {
                    _fadeOverlayGroup.alpha = 0f;
                }
            }
            else
            {
                SetProgress(_editorPreviewProgress);
            }
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            Time.timeScale = 1f;
            if (!_hasStartedLoading)
            {
                _hasStartedLoading = true;
                StartCoroutine(CoLoadTargetScene());
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            float dt = Time.unscaledDeltaTime;
            _animTime += dt;

            // Gentle pop-in settle for HeroLogoGroup over first 0.35s
            if (_heroLogoGroupRect != null)
            {
                if (_animTime < 0.35f)
                {
                    float u = Mathf.Clamp01(_animTime / 0.35f);
                    float s = Mathf.LerpUnclamped(0.78f, 1f, EaseOutBack(u, 1.15f));
                    _heroLogoGroupRect.localScale = new Vector3(s, s, 1f);
                }
                else
                {
                    float breathe = 1.0f + 0.014f * Mathf.Sin((_animTime - 0.35f) * 2.1f);
                    _heroLogoGroupRect.localScale = new Vector3(breathe, breathe, 1f);
                    float floatY = 32f + Mathf.Sin((_animTime - 0.35f) * 1.7f) * 5f;
                    _heroLogoGroupRect.anchoredPosition = new Vector2(0f, floatY);
                }
            }

            if (_vortexGlowRect != null && _vortexGlowImg != null)
            {
                float gs = 1.0f + 0.055f * Mathf.Sin(_animTime * 2.4f);
                _vortexGlowRect.localScale = new Vector3(gs, gs, 1f);
                float ga = 0.50f + 0.14f * Mathf.Sin(_animTime * 2.4f);
                _vortexGlowImg.color = new Color(0.62f, 0.24f, 1.00f, ga);
            }

            if (_vortexRingRect != null)
            {
                _vortexRingRect.Rotate(0f, 0f, -18f * dt);
            }

            if (_ambientStarsRoot != null)
            {
                for (int i = 0; i < _ambientStarsRoot.childCount; i++)
                {
                    Transform st = _ambientStarsRoot.GetChild(i);
                    if (st == null) continue;
                    float s = 0.62f + 0.42f * Mathf.Sin(_animTime * 2.7f + i * 1.13f);
                    st.localScale = new Vector3(s, s, 1f);
                }
            }

            if (_barShineRect != null && _barFillObj != null && _barFillObj.activeSelf)
            {
                float cycle = _animTime % 2.1f;
                float sx = cycle < 0.72f ? Mathf.Lerp(-360f, 360f, cycle / 0.72f) : -360f;
                _barShineRect.anchoredPosition = new Vector2(sx, 0f);
            }
        }

        private void OnValidate()
        {
            _minimumLoadDuration = Mathf.Clamp(_minimumLoadDuration, 0.5f, 6f);
            _editorPreviewProgress = Mathf.Clamp01(_editorPreviewProgress);

            if (Application.isPlaying || transform.childCount == 0) return;

#if UNITY_EDITOR
            if (!_editorRefreshPending)
            {
                _editorRefreshPending = true;
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    _editorRefreshPending = false;
                    if (this == null || transform == null || transform.childCount == 0) return;
                    if (_barFillRect == null || _percentText == null) BindExistingUI();
                    if (_bgImage != null) _bgImage.color = _backgroundTint;
                    SetProgress(_editorPreviewProgress);
                    UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                };
            }
#endif
        }

        [ContextMenu("Rebuild Loading UI")]
        public void RebuildLoadingUI()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Destroy(transform.GetChild(i).gameObject);
                else DestroyImmediate(transform.GetChild(i).gameObject);
            }

            BuildLoadingUIHierarchy();
            SetProgress(Application.isPlaying ? _currentProgress : _editorPreviewProgress);
        }

        public void SetProgress(float normalizedProgress)
        {
            _currentProgress = Mathf.Clamp01(normalizedProgress);

            if (_barFillRect != null)
            {
                _barFillRect.anchorMin = Vector2.zero;
                _barFillRect.anchorMax = new Vector2(_currentProgress, 1f);
                _barFillRect.offsetMin = Vector2.zero;
                _barFillRect.offsetMax = Vector2.zero;
            }

            if (_barFillObj != null)
            {
                bool showFill = _currentProgress > 0.002f;
                if (_barFillObj.activeSelf != showFill)
                {
                    _barFillObj.SetActive(showFill);
                }
            }

            if (_percentText != null)
            {
                _percentText.text = $"{Mathf.RoundToInt(_currentProgress * 100f)}%";
            }
        }

        private IEnumerator CoLoadTargetScene()
        {
            string target = string.IsNullOrWhiteSpace(_targetSceneName) ? "HomeScene" : _targetSceneName.Trim();
            bool canStream = Application.CanStreamedLevelBeLoaded(target);

            AsyncOperation asyncOp = canStream ? SceneManager.LoadSceneAsync(target) : null;
            if (asyncOp != null)
            {
                asyncOp.allowSceneActivation = false;
            }

            float elapsed = 0f;
            float displayedProgress = 0f;
            const float bankWaitTimeout = 1.5f;

            while (true)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

                float timeFraction = Mathf.Clamp01(elapsed / Mathf.Max(0.5f, _minimumLoadDuration));
                float easedTimeProgress = EaseInOutSine(timeFraction);

                float sceneProgress = asyncOp != null ? Mathf.Clamp01(asyncOp.progress / 0.9f) : 1f;
                bool banksReady = RuntimeManager.HaveAllBanksLoaded || elapsed >= bankWaitTimeout;

                bool readyToFinish = (asyncOp == null || asyncOp.progress >= 0.9f) && banksReady && elapsed >= _minimumLoadDuration;
                float targetCap = readyToFinish ? 1.0f : Mathf.Min(0.92f, Mathf.Min(easedTimeProgress, 0.25f + 0.75f * sceneProgress));

                displayedProgress = Mathf.MoveTowards(displayedProgress, targetCap, Time.unscaledDeltaTime * (readyToFinish ? 1.8f : 0.95f));
                SetProgress(displayedProgress);

                if (readyToFinish && displayedProgress >= 0.999f)
                {
                    SetProgress(1f);
                    break;
                }

                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.16f);

            if (_fadeOverlayGroup != null)
            {
                float fadeElapsed = 0f;
                const float fadeDur = 0.22f;
                while (fadeElapsed < fadeDur)
                {
                    fadeElapsed += Time.unscaledDeltaTime;
                    _fadeOverlayGroup.alpha = Mathf.Clamp01(fadeElapsed / fadeDur);
                    yield return null;
                }
                _fadeOverlayGroup.alpha = 1f;
            }

            if (asyncOp != null)
            {
                asyncOp.allowSceneActivation = true;
                while (!asyncOp.isDone)
                {
                    yield return null;
                }
            }
            else if (canStream)
            {
                SceneManager.LoadScene(target);
            }
        }

        private void BuildLoadingUIHierarchy()
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = Camera.main;
            _canvas.planeDistance = 5f;
            _canvas.sortingOrder = 100;

            _scaler = GetComponent<CanvasScaler>();
            if (_scaler == null) _scaler = gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1080f, 1920f);
            _scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            BuildBackgroundLayer();
            BuildHeroLogoGroup();
            BuildLoadingBarGroup(font);
            BuildFadeOverlay();

            EnsureLoadingSprites();
        }

        private void BindExistingUI()
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = Camera.main;
            _canvas.planeDistance = 5f;
            _canvas.sortingOrder = 100;

            _scaler = GetComponent<CanvasScaler>();
            if (_scaler == null) _scaler = gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1080f, 1920f);
            _scaler.matchWidthOrHeight = 0.5f;

            Transform bgLayer = transform.Find("BackgroundLayer");
            Transform heroGroup = transform.Find("HeroLogoGroup");
            Transform barGroup = transform.Find("LoadingBarGroup");
            Transform fadeTr = transform.Find("FadeOverlay");

            if (bgLayer == null || heroGroup == null || barGroup == null ||
                barGroup.Find("ProgressBarRoot/BarFillMask/BarFill") == null)
            {
                RebuildLoadingUI();
                return;
            }

            _bgImage = bgLayer.Find("BgImage")?.GetComponent<Image>();
            _vignetteImg = bgLayer.Find("DarkVignette")?.GetComponent<Image>();
            _ambientStarsRoot = bgLayer.Find("AmbientStars") as RectTransform;

            _heroLogoGroupRect = heroGroup as RectTransform;
            Transform glowTr = heroGroup.Find("VortexGlow");
            _vortexGlowRect = glowTr as RectTransform;
            _vortexGlowImg = glowTr?.GetComponent<Image>();

            Transform ringTr = heroGroup.Find("VortexRingSpin");
            _vortexRingRect = ringTr as RectTransform;
            _vortexRingImg = ringTr?.GetComponent<Image>();

            Transform logoTr = heroGroup.Find("LogoImage");
            _logoRect = logoTr as RectTransform;
            _logoImg = logoTr?.GetComponent<Image>();

            _loadingTitleText = barGroup.Find("LoadingTitleText")?.GetComponent<Text>();
            Transform barRoot = barGroup.Find("ProgressBarRoot");
            if (barRoot != null)
            {
                _barTrackImg = barRoot.Find("BarTrackBg")?.GetComponent<Image>();
                Transform maskTr = barRoot.Find("BarFillMask");
                _barMaskImg = maskTr?.GetComponent<Image>();
                Transform fillTr = maskTr?.Find("BarFill");
                _barFillObj = fillTr?.gameObject;
                _barFillRect = fillTr as RectTransform;
                _barFillImg = fillTr?.GetComponent<Image>();
                Transform shineTr = fillTr?.Find("BarShine");
                _barShineRect = shineTr as RectTransform;
                _barShineImg = shineTr?.GetComponent<Image>();
                _barFrameImg = barRoot.Find("BarFrameBorder")?.GetComponent<Image>();
                _percentText = barRoot.Find("PercentText")?.GetComponent<Text>();
            }

            _fadeOverlayGroup = fadeTr?.GetComponent<CanvasGroup>();

            EnsureLoadingSprites();
        }

        private void EnsureLoadingSprites()
        {
            Sprite bgSp = GemSpriteManager.GetBackgroundSprite();
            if (_bgImage != null)
            {
                _bgImage.color = _backgroundTint;
                if (bgSp != null)
                {
                    _bgImage.sprite = bgSp;
                    AspectRatioFitter fitter = _bgImage.GetComponent<AspectRatioFitter>();
                    if (fitter != null && bgSp.rect.height > 0f)
                    {
                        fitter.aspectRatio = bgSp.rect.width / bgSp.rect.height;
                    }
                }
            }

            if (_vignetteImg != null)
            {
                _vignetteImg.sprite = LoadLoadingSprite("startup_vignette", SpriteGenerator.GetStartupLoadingVignetteSprite);
            }

            Sprite flareSp = GemSpriteManager.GetWinHelperSprite("win_star_flare") ?? SpriteGenerator.GetStarFlareSprite();
            if (_ambientStarsRoot != null && flareSp != null)
            {
                for (int i = 0; i < _ambientStarsRoot.childCount; i++)
                {
                    Image img = _ambientStarsRoot.GetChild(i).GetComponent<Image>();
                    if (img != null) img.sprite = flareSp;
                }
            }

            if (_vortexGlowImg != null)
            {
                _vortexGlowImg.sprite = GemSpriteManager.GetWinHelperSprite("win_radial_glow") ?? SpriteGenerator.GetRadialGlowSprite();
            }
            if (_vortexRingImg != null)
            {
                _vortexRingImg.sprite = LoadLoadingSprite("startup_vortex_ring", SpriteGenerator.GetStartupLoadingVortexRingSprite);
            }
            if (_logoImg != null)
            {
                _logoImg.sprite = LoadLogoSprite();
            }

            if (_barTrackImg != null)
            {
                _barTrackImg.sprite = LoadLoadingSprite("startup_bar_track", SpriteGenerator.GetStartupLoadingBarTrackSprite);
            }
            if (_barMaskImg != null)
            {
                _barMaskImg.sprite = LoadLoadingSprite("startup_bar_mask", SpriteGenerator.GetStartupLoadingBarMaskSprite);
            }
            if (_barFillImg != null)
            {
                _barFillImg.sprite = LoadLoadingSprite("startup_bar_fill", SpriteGenerator.GetStartupLoadingBarFillSprite);
            }
            if (_barFrameImg != null)
            {
                _barFrameImg.sprite = LoadLoadingSprite("startup_bar_frame", SpriteGenerator.GetStartupLoadingBarFrameSprite);
            }
            if (_barShineImg != null)
            {
                _barShineImg.sprite = GemSpriteManager.GetWinHelperSprite("win_shine_sweep") ?? SpriteGenerator.GetWinShineSweepSprite();
            }
        }

        private void BuildBackgroundLayer()
        {
            GameObject bgLayer = CreateStretchObj("BackgroundLayer", transform);

            GameObject bgImgObj = CreateStretchObj("BgImage", bgLayer.transform);
            _bgImage = bgImgObj.AddComponent<Image>();
            _bgImage.color = _backgroundTint;
            _bgImage.raycastTarget = false;
            bgImgObj.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            GameObject vignetteObj = CreateStretchObj("DarkVignette", bgLayer.transform);
            _vignetteImg = vignetteObj.AddComponent<Image>();
            _vignetteImg.color = Color.white;
            _vignetteImg.raycastTarget = false;

            GameObject starsObj = CreateStretchObj("AmbientStars", bgLayer.transform);
            _ambientStarsRoot = starsObj.GetComponent<RectTransform>();

            Vector2[] starPositions =
            {
                new Vector2(-390f, 560f),
                new Vector2(320f, 620f),
                new Vector2(-240f, 390f),
                new Vector2(430f, 290f),
                new Vector2(-430f, 140f),
                new Vector2(390f, -140f),
                new Vector2(-360f, -290f),
                new Vector2(280f, -340f),
                new Vector2(430f, -760f),
                new Vector2(-120f, 740f)
            };
            float[] starSizes = { 22f, 18f, 16f, 20f, 15f, 19f, 24f, 16f, 28f, 14f };

            for (int i = 0; i < starPositions.Length; i++)
            {
                GameObject st = CreateCenteredObj($"Star_{i}", _ambientStarsRoot, starPositions[i], new Vector2(starSizes[i], starSizes[i]));
                Image stImg = st.AddComponent<Image>();
                stImg.color = new Color(0.92f, 0.88f, 1.00f, 0.56f);
                stImg.preserveAspect = true;
                stImg.raycastTarget = false;
            }
        }

        private void BuildHeroLogoGroup()
        {
            GameObject groupObj = CreateCenteredObj("HeroLogoGroup", transform, new Vector2(0f, 32f), new Vector2(900f, 700f));
            _heroLogoGroupRect = groupObj.GetComponent<RectTransform>();

            GameObject glowObj = CreateCenteredObj("VortexGlow", _heroLogoGroupRect, new Vector2(0f, 44f), new Vector2(800f, 800f));
            _vortexGlowRect = glowObj.GetComponent<RectTransform>();
            _vortexGlowImg = glowObj.AddComponent<Image>();
            _vortexGlowImg.color = new Color(0.62f, 0.24f, 1.00f, 0.56f);
            _vortexGlowImg.preserveAspect = true;
            _vortexGlowImg.raycastTarget = false;

            GameObject ringObj = CreateCenteredObj("VortexRingSpin", _heroLogoGroupRect, new Vector2(0f, 44f), new Vector2(640f, 640f));
            _vortexRingRect = ringObj.GetComponent<RectTransform>();
            _vortexRingImg = ringObj.AddComponent<Image>();
            _vortexRingImg.color = new Color(0.85f, 0.55f, 1.00f, 0.42f);
            _vortexRingImg.preserveAspect = true;
            _vortexRingImg.raycastTarget = false;

            GameObject logoObj = CreateCenteredObj("LogoImage", _heroLogoGroupRect, Vector2.zero, new Vector2(900f, 650f));
            _logoRect = logoObj.GetComponent<RectTransform>();
            _logoImg = logoObj.AddComponent<Image>();
            _logoImg.color = Color.white;
            _logoImg.preserveAspect = true;
            _logoImg.raycastTarget = false;
        }

        private void BuildLoadingBarGroup(Font font)
        {
            GameObject barGroup = CreateAnchoredObj("LoadingBarGroup", transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 148f), new Vector2(740f, 130f));

            // Title "LOADING..."
            GameObject titleObj = CreateCenteredObj("LoadingTitleText", barGroup.transform, new Vector2(0f, 44f), new Vector2(520f, 50f));
            _loadingTitleText = titleObj.AddComponent<Text>();
            _loadingTitleText.text = "LOADING...";
            _loadingTitleText.font = font;
            _loadingTitleText.fontSize = 36;
            _loadingTitleText.fontStyle = FontStyle.Bold;
            _loadingTitleText.alignment = TextAnchor.MiddleCenter;
            _loadingTitleText.color = Color.white;
            _loadingTitleText.raycastTarget = false;

            Shadow titleShadow = titleObj.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.03f, 0.01f, 0.08f, 0.92f);
            titleShadow.effectDistance = new Vector2(0f, -2.5f);

            // Progress Bar Root
            GameObject barRoot = CreateCenteredObj("ProgressBarRoot", barGroup.transform, new Vector2(0f, -14f), new Vector2(704f, 48f));

            GameObject trackObj = CreateStretchObj("BarTrackBg", barRoot.transform);
            _barTrackImg = trackObj.AddComponent<Image>();
            _barTrackImg.color = Color.white;
            _barTrackImg.raycastTarget = false;

            // Clipped fill mask
            GameObject maskObj = CreateStretchObj("BarFillMask", barRoot.transform);
            RectTransform maskRt = maskObj.GetComponent<RectTransform>();
            maskRt.offsetMin = new Vector2(6f, 5f);
            maskRt.offsetMax = new Vector2(-6f, -5f);
            _barMaskImg = maskObj.AddComponent<Image>();
            _barMaskImg.color = Color.white;
            _barMaskImg.raycastTarget = false;
            Mask mask = maskObj.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            _barFillObj = CreateStretchObj("BarFill", maskRt);
            _barFillRect = _barFillObj.GetComponent<RectTransform>();
            _barFillRect.anchorMin = Vector2.zero;
            _barFillRect.anchorMax = new Vector2(0.65f, 1f);
            _barFillRect.offsetMin = Vector2.zero;
            _barFillRect.offsetMax = Vector2.zero;
            _barFillImg = _barFillObj.AddComponent<Image>();
            _barFillImg.type = Image.Type.Simple;
            _barFillImg.color = Color.white;
            _barFillImg.raycastTarget = false;

            GameObject shineObj = CreateCenteredObj("BarShine", _barFillRect, new Vector2(-300f, 0f), new Vector2(160f, 72f));
            _barShineRect = shineObj.GetComponent<RectTransform>();
            _barShineRect.localRotation = Quaternion.Euler(0f, 0f, -14f);
            _barShineImg = shineObj.AddComponent<Image>();
            _barShineImg.color = new Color(1f, 1f, 1f, 0.30f);
            _barShineImg.preserveAspect = true;
            _barShineImg.raycastTarget = false;

            // Bezel frame overlay
            GameObject frameObj = CreateStretchObj("BarFrameBorder", barRoot.transform);
            _barFrameImg = frameObj.AddComponent<Image>();
            _barFrameImg.color = Color.white;
            _barFrameImg.raycastTarget = false;

            // Centered Percentage Text
            GameObject pctObj = CreateStretchObj("PercentText", barRoot.transform);
            RectTransform pctRt = pctObj.GetComponent<RectTransform>();
            pctRt.anchoredPosition = new Vector2(0f, 1f);
            _percentText = pctObj.AddComponent<Text>();
            _percentText.text = "65%";
            _percentText.font = font;
            _percentText.fontSize = 27;
            _percentText.fontStyle = FontStyle.Bold;
            _percentText.alignment = TextAnchor.MiddleCenter;
            _percentText.color = Color.white;
            _percentText.raycastTarget = false;

            Outline pctOutline = pctObj.AddComponent<Outline>();
            pctOutline.effectColor = new Color(0.05f, 0.02f, 0.14f, 0.85f);
            pctOutline.effectDistance = new Vector2(1.2f, -1.2f);

            Shadow pctShadow = pctObj.AddComponent<Shadow>();
            pctShadow.effectColor = new Color(0.03f, 0.01f, 0.08f, 0.90f);
            pctShadow.effectDistance = new Vector2(0f, -2f);
        }

        private void BuildFadeOverlay()
        {
            GameObject fadeObj = CreateStretchObj("FadeOverlay", transform);
            Image fadeImg = fadeObj.AddComponent<Image>();
            fadeImg.color = new Color(0.04f, 0.02f, 0.10f, 1f);
            fadeImg.raycastTarget = false;

            _fadeOverlayGroup = fadeObj.AddComponent<CanvasGroup>();
            _fadeOverlayGroup.alpha = 0f;
            _fadeOverlayGroup.blocksRaycasts = false;
            _fadeOverlayGroup.interactable = false;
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

        private static Sprite LoadLoadingSprite(string resourceName, Func<Sprite> proceduralFallback)
        {
            Sprite sp = Resources.Load<Sprite>($"Sprites/LoadingUI/{resourceName}");
#if UNITY_EDITOR
            if (sp == null)
            {
                sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/Sprites/LoadingUI/{resourceName}.png");
            }
#endif
            return sp != null ? sp : proceduralFallback?.Invoke();
        }

        private static float EaseOutBack(float t, float s)
        {
            float u = t - 1f;
            return 1f + (s + 1f) * u * u * u + s * u * u;
        }

        private static float EaseInOutSine(float t)
        {
            return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
        }

        private static GameObject CreateStretchObj(string objName, Transform parent)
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
            return CreateAnchoredObj(objName, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), anchoredPos, sizeDelta);
        }

        private static GameObject CreateAnchoredObj(string objName, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return go;
        }
    }
}
