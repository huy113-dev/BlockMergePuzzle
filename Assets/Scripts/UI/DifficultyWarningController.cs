using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockMergePuzzle.Audio;
using BlockMergePuzzle.Utils;

namespace BlockMergePuzzle.UI
{
    public class DifficultyWarningController : MonoBehaviour
    {
        private Canvas _rootCanvas;
        private GameObject _root;
        private Canvas _overlayCanvas;
        private CanvasGroup _rootCanvasGroup;
        private Image _scrimImg;

        private RectTransform _bannerRootRect;
        private Image _bannerGlowImg;
        private RectTransform _bannerGlowRect;
        private Image _ribbonImg;
        private RectTransform _shineSweepRect;
        private Text _warningTitleText;
        private Outline _titleOutline;

        private RectTransform _crestRootRect;
        private Image _crestGlowImg;
        private RectTransform _crestGlowRect;
        private Image _crestIconImg;

        private struct SparkleNode
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 RestPos;
            public float Phase;
            public float BaseScale;
        }

        private readonly List<SparkleNode> _sparkles = new List<SparkleNode>();
        private Coroutine _warningCoroutine;
        private bool _isBlockingInput = false;
        private bool _currentIsSuperHard = false;

        public bool IsShowing => _root != null && _root.activeSelf;
        public bool IsBlockingInput => _isBlockingInput;

        private void Awake()
        {
            EnsureRootReferences();
        }

        private void OnDestroy()
        {
            StopImmediate();
        }

        private void EnsureRootReferences()
        {
            if (_rootCanvas == null)
            {
                _rootCanvas = GetComponent<Canvas>() ?? GetComponentInParent<Canvas>();
            }
        }

        private static Font GetDisplayFont(out FontStyle style)
        {
            Font custom = Resources.Load<Font>("Fonts/HomeLevelFont");
#if UNITY_EDITOR
            if (custom == null)
            {
                custom = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/HomeLevelFont.ttf");
            }
#endif
            if (custom != null)
            {
                style = FontStyle.Normal;
                return custom;
            }

            style = FontStyle.Bold;
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fallback == null) fallback = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return fallback;
        }

        public void ShowWarning(bool isSuperHard)
        {
            if (IsShowing) return;

            EnsureRootReferences();
            EnsureOverlayBuilt();

            _currentIsSuperHard = isSuperHard;
            ApplyDifficultyTheme(isSuperHard);

            if (_warningCoroutine != null)
            {
                StopCoroutine(_warningCoroutine);
                _warningCoroutine = null;
            }

            _root.SetActive(true);
            _root.transform.SetAsLastSibling();

            int rootOrder = _rootCanvas != null ? _rootCanvas.sortingOrder : 0;
            int rootLayerId = _rootCanvas != null ? _rootCanvas.sortingLayerID : 0;
            if (_overlayCanvas != null)
            {
                _overlayCanvas.overrideSorting = true;
                _overlayCanvas.sortingLayerID = rootLayerId;
                _overlayCanvas.sortingOrder = rootOrder + 21;
            }

            _isBlockingInput = true;
            if (_rootCanvasGroup != null) _rootCanvasGroup.blocksRaycasts = true;
            if (_scrimImg != null) _scrimImg.raycastTarget = true;

            _warningCoroutine = StartCoroutine(CoPlayWarning(isSuperHard));
        }

        public void StopImmediate()
        {
            if (_warningCoroutine != null)
            {
                StopCoroutine(_warningCoroutine);
                _warningCoroutine = null;
            }

            _isBlockingInput = false;
            if (_rootCanvasGroup != null)
            {
                _rootCanvasGroup.alpha = 0f;
                _rootCanvasGroup.blocksRaycasts = false;
            }
            if (_scrimImg != null) _scrimImg.raycastTarget = false;
            if (_root != null) _root.SetActive(false);
        }

        private void EnsureOverlayBuilt()
        {
            if (_root != null) return;

            Font font = GetDisplayFont(out FontStyle fontStyle);
            Sprite glowSp = GemSpriteManager.GetWinHelperSprite("win_radial_glow") ?? SpriteGenerator.GetRadialGlowSprite();
            Sprite flareSp = GemSpriteManager.GetWinHelperSprite("win_star_flare") ?? SpriteGenerator.GetStarFlareSprite();
            Sprite shineSp = GemSpriteManager.GetWinHelperSprite("win_shine_sweep") ?? SpriteGenerator.GetWinShineSweepSprite();

            _root = new GameObject("DifficultyWarningOverlay", typeof(RectTransform));
            _root.transform.SetParent(transform, false);
            StretchFull(_root.GetComponent<RectTransform>());

            _overlayCanvas = _root.AddComponent<Canvas>();
            _overlayCanvas.overrideSorting = true;
            _root.AddComponent<GraphicRaycaster>();
            _rootCanvasGroup = _root.AddComponent<CanvasGroup>();
            _rootCanvasGroup.alpha = 0f;

            // Scrim
            GameObject scrimObj = new GameObject("Scrim", typeof(RectTransform));
            scrimObj.transform.SetParent(_root.transform, false);
            StretchFull(scrimObj.GetComponent<RectTransform>());
            _scrimImg = scrimObj.AddComponent<Image>();
            _scrimImg.color = new Color(0.05f, 0.02f, 0.13f, 0.44f);
            _scrimImg.raycastTarget = true;

            // BannerRoot centered around (0.5, 0.52) stretching edge-to-edge across portrait screens
            GameObject bannerObj = CreateContainer("BannerRoot", _root.transform, new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(1140f, 200f));
            _bannerRootRect = bannerObj.GetComponent<RectTransform>();

            _bannerGlowImg = CreateImage("BannerGlow", bannerObj.transform, Vector2.zero, new Vector2(1180f, 360f), glowSp, Color.white, preserveAspect: false);
            _bannerGlowRect = _bannerGlowImg.rectTransform;

            _ribbonImg = CreateImage("RibbonImage", bannerObj.transform, Vector2.zero, new Vector2(1140f, 168f),
                SpriteGenerator.GetDifficultyWarningBannerSprite(false), Color.white, preserveAspect: false);
            _ribbonImg.type = Image.Type.Sliced;

            GameObject shineClip = CreateContainer("ShineClip", _ribbonImg.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 148f));
            shineClip.AddComponent<RectMask2D>();
            Image shineImg = CreateImage("RibbonShineSweep", shineClip.transform, new Vector2(-640f, 0f), new Vector2(180f, 280f),
                shineSp, new Color(1f, 1f, 1f, 0.44f), preserveAspect: false);
            _shineSweepRect = shineImg.rectTransform;
            _shineSweepRect.localEulerAngles = new Vector3(0f, 0f, -18f);

            GameObject titleObj = CreateContainer("WarningTitleText", _ribbonImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(920f, 112f));
            _warningTitleText = titleObj.AddComponent<Text>();
            _warningTitleText.text = "Hard Level!";
            _warningTitleText.font = font;
            _warningTitleText.fontStyle = fontStyle;
            _warningTitleText.fontSize = 66;
            _warningTitleText.alignment = TextAnchor.MiddleCenter;
            _warningTitleText.resizeTextForBestFit = true;
            _warningTitleText.resizeTextMinSize = 38;
            _warningTitleText.resizeTextMaxSize = 68;
            _warningTitleText.color = Color.white;
            _warningTitleText.raycastTarget = false;

            _titleOutline = titleObj.AddComponent<Outline>();
            _titleOutline.effectColor = new Color(0.24f, 0.02f, 0.04f, 0.98f);
            _titleOutline.effectDistance = new Vector2(3.5f, -3.5f);

            Shadow titleShadow = titleObj.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.10f, 0.01f, 0.06f, 0.92f);
            titleShadow.effectDistance = new Vector2(0f, -6f);

            // Sparkles along left & right edges of the ribbon
            GameObject sparklesObj = CreateContainer("SparklesRoot", bannerObj.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 240f));
            BuildSparkles(sparklesObj.transform, flareSp);

            // Top-center crest (skull for Hard, alien for SuperHard)
            GameObject crestObj = CreateContainer("CrestRoot", bannerObj.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 96f), new Vector2(176f, 176f));
            _crestRootRect = crestObj.GetComponent<RectTransform>();

            _crestGlowImg = CreateImage("CrestGlow", crestObj.transform, Vector2.zero, new Vector2(250f, 250f), glowSp, Color.white, preserveAspect: false);
            _crestGlowRect = _crestGlowImg.rectTransform;

            _crestIconImg = CreateImage("CrestIcon", crestObj.transform, Vector2.zero, new Vector2(172f, 172f),
                SpriteGenerator.GetHardSkullEmblemSprite(), Color.white, preserveAspect: true);

            _root.SetActive(false);
        }

        private void BuildSparkles(Transform parent, Sprite flareSp)
        {
            _sparkles.Clear();
            Vector2[] positions = new Vector2[]
            {
                new Vector2(-430f, 52f),
                new Vector2(-345f, -48f),
                new Vector2(-240f, 64f),
                new Vector2(-175f, -56f),
                new Vector2(175f, -56f),
                new Vector2(240f, 64f),
                new Vector2(345f, -48f),
                new Vector2(430f, 52f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                float size = 28f + (i % 3) * 8f;
                Image img = CreateImage($"Sparkle_{i}", parent, positions[i], new Vector2(size, size), flareSp, Color.white, preserveAspect: true);
                _sparkles.Add(new SparkleNode
                {
                    Rect = img.rectTransform,
                    Img = img,
                    RestPos = positions[i],
                    Phase = i * 0.72f,
                    BaseScale = 1f
                });
            }
        }

        private void ApplyDifficultyTheme(bool isSuperHard)
        {
            if (_ribbonImg != null)
            {
                _ribbonImg.sprite = SpriteGenerator.GetDifficultyWarningBannerSprite(isSuperHard);
            }

            if (_warningTitleText != null)
            {
                _warningTitleText.text = isSuperHard ? "Super Hard Level!" : "Hard Level!";
            }

            if (_titleOutline != null)
            {
                _titleOutline.effectColor = isSuperHard
                    ? new Color(0.141f, 0.024f, 0.298f, 0.98f)
                    : new Color(0.240f, 0.020f, 0.040f, 0.98f);
            }

            if (_bannerGlowImg != null)
            {
                _bannerGlowImg.color = isSuperHard
                    ? new Color(0.74f, 0.28f, 1.00f, 0.65f)
                    : new Color(1.00f, 0.34f, 0.12f, 0.65f);
            }

            if (_crestGlowImg != null)
            {
                _crestGlowImg.color = isSuperHard
                    ? new Color(0.84f, 0.42f, 1.00f, 0.80f)
                    : new Color(1.00f, 0.56f, 0.18f, 0.80f);
            }

            if (_crestIconImg != null)
            {
                _crestIconImg.sprite = isSuperHard
                    ? SpriteGenerator.GetSuperHardAlienEmblemSprite()
                    : SpriteGenerator.GetHardSkullEmblemSprite();
            }

            Color spGold = isSuperHard ? new Color(0.95f, 0.72f, 1.00f, 1f) : new Color(1.00f, 0.88f, 0.36f, 1f);
            Color spAlt = isSuperHard ? new Color(0.76f, 0.44f, 1.00f, 1f) : new Color(1.00f, 0.52f, 0.22f, 1f);
            for (int i = 0; i < _sparkles.Count; i++)
            {
                if (_sparkles[i].Img != null)
                {
                    _sparkles[i].Img.color = (i % 2 == 0) ? spGold : spAlt;
                }
            }
        }

        private IEnumerator CoPlayWarning(bool isSuperHard)
        {
            SoundManager.Instance?.PlayHardWarning(isSuperHard);

            const float slamDur = 0.24f;
            const float holdEnd = 1.45f;
            const float totalDur = 1.85f;

            if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 0f;
            if (_bannerRootRect != null) _bannerRootRect.localScale = new Vector3(1.12f, 0.14f, 1f);
            if (_crestRootRect != null)
            {
                _crestRootRect.localScale = Vector3.one * 0.15f;
                _crestRootRect.localRotation = Quaternion.identity;
            }
            if (_shineSweepRect != null) _shineSweepRect.anchoredPosition = new Vector2(-640f, 0f);

            float elapsed = 0f;
            while (elapsed < totalDur)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.04f);
                elapsed += dt;

                if (elapsed < slamDur)
                {
                    // 0.00s .. 0.24s: Slam-In
                    float t = Mathf.Clamp01(elapsed / slamDur);
                    if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = Mathf.Clamp01(t * 1.4f);

                    float bannerEase = EaseOutBack(t);
                    if (_bannerRootRect != null)
                    {
                        _bannerRootRect.localScale = new Vector3(
                            Mathf.LerpUnclamped(1.12f, 1.0f, bannerEase),
                            Mathf.LerpUnclamped(0.14f, 1.0f, bannerEase),
                            1f);
                    }

                    float crestT = Mathf.Clamp01((elapsed - 0.05f) / 0.25f);
                    float crestS = Mathf.LerpUnclamped(0.15f, 1.0f, EaseOutBack(crestT));
                    if (_crestRootRect != null) _crestRootRect.localScale = new Vector3(crestS, crestS, 1f);
                }
                else if (elapsed < holdEnd)
                {
                    // 0.24s .. 1.45s: Hold & Warning Pulse
                    if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 1f;
                    if (_bannerRootRect != null) _bannerRootRect.localScale = Vector3.one;

                    // Finish crest pop if still between 0.24..0.30
                    if (elapsed < 0.30f && _crestRootRect != null)
                    {
                        float crestT = Mathf.Clamp01((elapsed - 0.05f) / 0.25f);
                        float crestS = Mathf.LerpUnclamped(0.15f, 1.0f, EaseOutBack(crestT));
                        _crestRootRect.localScale = new Vector3(crestS, crestS, 1f);
                    }
                    else if (_crestRootRect != null)
                    {
                        _crestRootRect.localScale = Vector3.one;
                    }

                    // Damped warning shake on crest (0.24s .. 0.62s)
                    if (_crestRootRect != null)
                    {
                        if (elapsed <= 0.62f)
                        {
                            float shakeT = Mathf.Clamp01((elapsed - 0.24f) / 0.38f);
                            float angle = Mathf.Sin(shakeT * 28f) * (1f - shakeT) * 9f;
                            _crestRootRect.localRotation = Quaternion.Euler(0f, 0f, angle);
                        }
                        else
                        {
                            _crestRootRect.localRotation = Quaternion.identity;
                        }
                    }

                    // Shine sweep left-to-right (0.28s .. 0.85s)
                    if (_shineSweepRect != null)
                    {
                        float shineT = Mathf.Clamp01((elapsed - 0.28f) / 0.57f);
                        _shineSweepRect.anchoredPosition = new Vector2(Mathf.Lerp(-640f, 640f, shineT), 0f);
                    }

                    // Pulse glows
                    if (_bannerGlowRect != null)
                    {
                        float gp = 1.0f + 0.05f * Mathf.Sin((elapsed - slamDur) * 7f);
                        _bannerGlowRect.localScale = new Vector3(gp, gp, 1f);
                    }
                    if (_crestGlowRect != null)
                    {
                        float cp = 1.0f + 0.08f * Mathf.Sin((elapsed - slamDur) * 8f);
                        _crestGlowRect.localScale = new Vector3(cp, cp, 1f);
                    }
                }
                else
                {
                    // 1.45s .. 1.85s: Auto-Exit
                    if (_isBlockingInput)
                    {
                        _isBlockingInput = false;
                        if (_scrimImg != null) _scrimImg.raycastTarget = false;
                        if (_rootCanvasGroup != null) _rootCanvasGroup.blocksRaycasts = false;
                    }

                    float outT = Mathf.Clamp01((elapsed - holdEnd) / (totalDur - holdEnd));
                    float easeOut = EaseOutCubic(outT);
                    if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 1f - outT;

                    if (_bannerRootRect != null)
                    {
                        _bannerRootRect.localScale = new Vector3(
                            Mathf.Lerp(1.0f, 1.06f, easeOut),
                            Mathf.Lerp(1.0f, 0.12f, easeOut),
                            1f);
                    }
                    if (_crestRootRect != null)
                    {
                        float cs = Mathf.Lerp(1.0f, 0.55f, easeOut);
                        _crestRootRect.localScale = new Vector3(cs, cs, 1f);
                        _crestRootRect.localRotation = Quaternion.identity;
                    }
                }

                UpdateSparkles(elapsed, dt);
                yield return null;
            }

            _isBlockingInput = false;
            if (_scrimImg != null) _scrimImg.raycastTarget = false;
            if (_rootCanvasGroup != null)
            {
                _rootCanvasGroup.alpha = 0f;
                _rootCanvasGroup.blocksRaycasts = false;
            }
            if (_root != null) _root.SetActive(false);
            _warningCoroutine = null;
        }

        private void UpdateSparkles(float elapsed, float dt)
        {
            for (int i = 0; i < _sparkles.Count; i++)
            {
                SparkleNode sp = _sparkles[i];
                if (sp.Rect == null || sp.Img == null) continue;

                float wave = Mathf.Sin(elapsed * 7.5f + sp.Phase);
                float scale = sp.BaseScale * (0.65f + 0.45f * (0.5f + 0.5f * wave));
                sp.Rect.localScale = new Vector3(scale, scale, 1f);
                sp.Rect.Rotate(0f, 0f, ((i % 2 == 0) ? 28f : -28f) * dt);

                float burstOut = Mathf.Clamp01(elapsed / 0.35f);
                sp.Rect.anchoredPosition = sp.RestPos * Mathf.Lerp(0.75f, 1.0f, burstOut);

                Color c = sp.Img.color;
                c.a = 0.45f + 0.55f * (0.5f + 0.5f * wave);
                sp.Img.color = c;
            }
        }

        private static GameObject CreateContainer(string name, Transform parent, Vector2 anchor, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return obj;
        }

        private static Image CreateImage(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta, Sprite sprite, Color color, bool preserveAspect)
        {
            GameObject obj = CreateContainer(name, parent, new Vector2(0.5f, 0.5f), anchoredPos, sizeDelta);
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = preserveAspect;
            img.raycastTarget = false;
            return img;
        }

        private static void StretchFull(RectTransform rt)
        {
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static float EaseOutCubic(float t)
        {
            float p = 1f - Mathf.Clamp01(t);
            return 1f - p * p * p;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }
    }
}
