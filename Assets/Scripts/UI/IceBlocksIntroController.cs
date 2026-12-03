using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockMergePuzzle.Audio;
using BlockMergePuzzle.Core;
using BlockMergePuzzle.Utils;

namespace BlockMergePuzzle.UI
{
    public class IceBlocksIntroController : MonoBehaviour
    {
        public enum FeatureIntroKind
        {
            IceBlocks,
            IceGate
        }

        private Canvas _rootCanvas;
        private GameObject _root;
        private Canvas _overlayCanvas;
        private CanvasGroup _rootCanvasGroup;

        private RectTransform _backdropGlowRect;
        private RectTransform _headerRootRect;
        private CanvasGroup _headerCanvasGroup;
        private Vector2 _headerRestPos = Vector2.zero;
        private Text _subtitleText;

        private RectTransform _showcaseRootRect;
        private RectTransform _outerPurpleAuraRect;
        private Image _outerPurpleAuraImg;
        private RectTransform _sunburstRect;
        private RectTransform _innerIceAuraRect;
        private Image _innerIceAuraImg;
        private RectTransform _heroBlockRect;
        private GameObject _iceBlockHeroGroup;
        private RectTransform _iceShineSweepRect;
        private GameObject _iceGateHeroGroup;
        private RectTransform _iceGateTechRingRect;
        private RectTransform _iceGateSnowflakeRect;
        private RectTransform _iceGateShineSweepRect;

        private RectTransform _footerRootRect;
        private CanvasGroup _footerCanvasGroup;
        private Vector2 _footerRestPos = Vector2.zero;
        private Text _descText;
        private Button _continueBtn;
        private RectTransform _continueBtnRect;
        private RectTransform _continueBtnShineRect;

        private struct SparkleParticle
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 BasePos;
            public float Phase;
            public float TwinkleSpeed;
            public float DriftAmp;
            public float RotSpeed;
            public float BaseScale;
            public float BaseAlpha;
        }

        private readonly List<SparkleParticle> _sparkles = new List<SparkleParticle>();
        private Action _onDismissed;
        private Coroutine _introCoroutine;
        private Coroutine _dismissCoroutine;
        private float _animTime = 0f;
        private bool _canClickContinue = false;
        private bool _isDismissing = false;

        public bool IsShowing => _root != null && _root.activeSelf;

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

        public void ShowIntro(Action onDismissed = null)
        {
            ShowFeatureIntro(FeatureIntroKind.IceBlocks, onDismissed);
        }

        public void ShowIceGateIntro(Action onDismissed = null)
        {
            ShowFeatureIntro(FeatureIntroKind.IceGate, onDismissed);
        }

        public void ShowFeatureIntro(FeatureIntroKind kind, Action onDismissed = null)
        {
            EnsureRootReferences();
            EnsureOverlayBuilt();

            if (kind == FeatureIntroKind.IceGate)
            {
                if (_subtitleText != null) _subtitleText.text = "Ice Gate";
                if (_descText != null) _descText.text = "Clear other blocks to unlock the ice gate!";
                if (_iceBlockHeroGroup != null) _iceBlockHeroGroup.SetActive(false);
                if (_iceGateHeroGroup != null) _iceGateHeroGroup.SetActive(true);
            }
            else
            {
                if (_subtitleText != null) _subtitleText.text = "Ice Blocks";
                if (_descText != null) _descText.text = "Clear blocks to break the ice!";
                if (_iceBlockHeroGroup != null) _iceBlockHeroGroup.SetActive(true);
                if (_iceGateHeroGroup != null) _iceGateHeroGroup.SetActive(false);
            }

            _onDismissed = onDismissed;
            _isDismissing = false;
            _canClickContinue = false;
            _animTime = 0f;

            if (_introCoroutine != null)
            {
                StopCoroutine(_introCoroutine);
                _introCoroutine = null;
            }
            if (_dismissCoroutine != null)
            {
                StopCoroutine(_dismissCoroutine);
                _dismissCoroutine = null;
            }

            _root.SetActive(true);
            _root.transform.SetAsLastSibling();

            int rootOrder = _rootCanvas != null ? _rootCanvas.sortingOrder : 0;
            int rootLayerId = _rootCanvas != null ? _rootCanvas.sortingLayerID : 0;
            if (_overlayCanvas != null)
            {
                _overlayCanvas.overrideSorting = true;
                _overlayCanvas.sortingLayerID = rootLayerId;
                _overlayCanvas.sortingOrder = rootOrder + 22;
            }

            if (_continueBtn != null) _continueBtn.interactable = true;
            if (_continueBtnRect != null) _continueBtnRect.localScale = Vector3.one;
            if (_rootCanvasGroup != null) _rootCanvasGroup.blocksRaycasts = true;

            _introCoroutine = StartCoroutine(CoPlayIntro());
        }

        public void StopImmediate()
        {
            if (_introCoroutine != null)
            {
                StopCoroutine(_introCoroutine);
                _introCoroutine = null;
            }
            if (_dismissCoroutine != null)
            {
                StopCoroutine(_dismissCoroutine);
                _dismissCoroutine = null;
            }

            _canClickContinue = false;
            _isDismissing = false;
            _onDismissed = null;

            if (_root != null)
            {
                _root.SetActive(false);
            }
        }

        private void OnContinueClicked()
        {
            if (!_canClickContinue || _isDismissing || !IsShowing) return;
            _isDismissing = true;
            _canClickContinue = false;

            if (_continueBtn != null) _continueBtn.interactable = false;
            SoundManager.Instance?.PlayButton();

            if (_introCoroutine != null)
            {
                StopCoroutine(_introCoroutine);
                _introCoroutine = null;
            }

            _dismissCoroutine = StartCoroutine(CoDismiss());
        }

        private void EnsureOverlayBuilt()
        {
            if (_root != null) return;

            Font font = GetDisplayFont(out FontStyle fontStyle);
            Sprite glowSp = GemSpriteManager.GetWinHelperSprite("win_radial_glow") ?? SpriteGenerator.GetRadialGlowSprite();
            Sprite flareSp = GemSpriteManager.GetWinHelperSprite("win_star_flare") ?? SpriteGenerator.GetStarFlareSprite();
            Sprite sunburstSp = GemSpriteManager.GetWinHelperSprite("win_sunburst") ?? SpriteGenerator.GetWinSunburstSprite();
            Sprite shineSp = GemSpriteManager.GetWinHelperSprite("win_shine_sweep") ?? SpriteGenerator.GetWinShineSweepSprite();
            Sprite snowflakeSp = SpriteGenerator.GetSnowflakeSprite();
            Sprite bannerSp = GemSpriteManager.GetLoseHelperSprite("lose_header_banner") ?? SpriteGenerator.GetLoseHeaderBannerSprite();
            Sprite btnSp = SpriteGenerator.GetPurpleContinueButtonSprite();
            Sprite iceShowcaseSp = SpriteGenerator.GetIceBlockShowcaseSprite();
            Sprite iceCracksSp = GemSpriteManager.GetIceOverlaySprite();

            _root = new GameObject("IceBlocksIntroOverlay", typeof(RectTransform));
            _root.transform.SetParent(transform, false);
            StretchFull(_root.GetComponent<RectTransform>());

            _overlayCanvas = _root.AddComponent<Canvas>();
            _overlayCanvas.overrideSorting = true;
            _root.AddComponent<GraphicRaycaster>();
            _rootCanvasGroup = _root.AddComponent<CanvasGroup>();
            _rootCanvasGroup.alpha = 0f;

            // 1. Backdrop scrim & purple cosmic ambient glow
            GameObject scrimObj = new GameObject("Scrim", typeof(RectTransform));
            scrimObj.transform.SetParent(_root.transform, false);
            StretchFull(scrimObj.GetComponent<RectTransform>());
            Image scrimImg = scrimObj.AddComponent<Image>();
            scrimImg.color = new Color(0.055f, 0.022f, 0.145f, 0.84f);
            scrimImg.raycastTarget = true;

            Image bgGlowImg = CreateOverlayImage(
                "BackdropPurpleGlow", _root.transform,
                Vector2.zero, new Vector2(920f, 920f),
                glowSp, new Color(0.56f, 0.24f, 0.96f, 0.30f), preserveAspect: false);
            _backdropGlowRect = bgGlowImg.rectTransform;

            // 2. Header: "Unlock New Features" + purple gemstone banner "Ice Blocks"
            GameObject headerObj = CreateContainer("HeaderRoot", _root.transform, new Vector2(0.5f, 0.768f), _headerRestPos, new Vector2(960f, 260f));
            _headerRootRect = headerObj.GetComponent<RectTransform>();
            _headerCanvasGroup = headerObj.AddComponent<CanvasGroup>();

            CreateOverlayImage(
                "HeaderGlow", headerObj.transform,
                new Vector2(0f, 34f), new Vector2(800f, 210f),
                glowSp, new Color(0.74f, 0.36f, 1.00f, 0.38f), preserveAspect: false);

            Text titleTxt = CreateStyledText(
                "TitleText", headerObj.transform, "Unlock New Features",
                font, fontStyle, 62, true, 36, 66,
                new Color(1.00f, 0.88f, 0.26f),
                new Vector2(0f, 72f), new Vector2(920f, 96f),
                new Color(0.141f, 0.031f, 0.243f, 0.98f), new Vector2(4f, -4f),
                new Color(0.07f, 0.01f, 0.15f, 0.92f), new Vector2(0f, -7f));
            titleTxt.horizontalOverflow = HorizontalWrapMode.Wrap;

            Image subBannerImg = CreateOverlayImage(
                "SubtitleBanner", headerObj.transform,
                new Vector2(0f, -84f), new Vector2(410f, 82f),
                bannerSp, Color.white, preserveAspect: false);
            subBannerImg.type = Image.Type.Sliced;

            _subtitleText = CreateStyledText(
                "SubtitleText", subBannerImg.transform, "Ice Blocks",
                font, fontStyle, 40, true, 26, 44,
                new Color(0.96f, 0.92f, 1.00f),
                new Vector2(0f, 2f), new Vector2(360f, 64f),
                new Color(0.110f, 0.024f, 0.239f, 0.98f), new Vector2(2.5f, -2.5f),
                new Color(0.06f, 0.01f, 0.14f, 0.90f), new Vector2(0f, -3.5f));

            // 3. Center Showcase: Purple/Ice Auras + Sunburst + Sparkles + Hero Visual
            GameObject showcaseObj = CreateContainer("ShowcaseRoot", _root.transform, new Vector2(0.5f, 0.560f), Vector2.zero, new Vector2(700f, 640f));
            _showcaseRootRect = showcaseObj.GetComponent<RectTransform>();

            _outerPurpleAuraImg = CreateOverlayImage(
                "OuterPurpleAura", showcaseObj.transform,
                Vector2.zero, new Vector2(640f, 640f),
                glowSp, new Color(0.68f, 0.28f, 1.00f, 0.72f), preserveAspect: false);
            _outerPurpleAuraRect = _outerPurpleAuraImg.rectTransform;

            Image sunburstImg = CreateOverlayImage(
                "SunburstRays", showcaseObj.transform,
                Vector2.zero, new Vector2(540f, 540f),
                sunburstSp, new Color(0.76f, 0.62f, 1.00f, 0.44f), preserveAspect: true);
            _sunburstRect = sunburstImg.rectTransform;

            _innerIceAuraImg = CreateOverlayImage(
                "InnerIceAura", showcaseObj.transform,
                Vector2.zero, new Vector2(430f, 430f),
                glowSp, new Color(0.46f, 0.92f, 1.00f, 0.76f), preserveAspect: false);
            _innerIceAuraRect = _innerIceAuraImg.rectTransform;

            GameObject sparklesLayer = CreateContainer("SparklesLayer", showcaseObj.transform, Vector2.zero, new Vector2(680f, 620f));
            BuildSparkles(sparklesLayer.transform, flareSp, snowflakeSp);

            GameObject heroObj = CreateContainer("HeroBlockContainer", showcaseObj.transform, Vector2.zero, new Vector2(310f, 310f));
            _heroBlockRect = heroObj.GetComponent<RectTransform>();

            // 3a. Ice Block Hero Group
            _iceBlockHeroGroup = CreateContainer("IceBlockHeroGroup", heroObj.transform, Vector2.zero, new Vector2(310f, 310f));

            CreateOverlayImage(
                "HeroDropShadow", _iceBlockHeroGroup.transform,
                new Vector2(0f, -14f), new Vector2(330f, 330f),
                glowSp, new Color(0.08f, 0.02f, 0.22f, 0.58f), preserveAspect: false);

            CreateOverlayImage(
                "IceBlockMain", _iceBlockHeroGroup.transform,
                Vector2.zero, new Vector2(302f, 302f),
                iceShowcaseSp, Color.white, preserveAspect: true);

            if (iceCracksSp != null)
            {
                CreateOverlayImage(
                    "IceCracksOverlay", _iceBlockHeroGroup.transform,
                    Vector2.zero, new Vector2(284f, 284f),
                    iceCracksSp, new Color(0.90f, 0.97f, 1.00f, 0.30f), preserveAspect: true);
            }

            GameObject iceShineClip = CreateContainer("IceShineClip", _iceBlockHeroGroup.transform, Vector2.zero, new Vector2(270f, 270f));
            iceShineClip.AddComponent<RectMask2D>();
            Image iceShineImg = CreateOverlayImage(
                "IceShineSweep", iceShineClip.transform,
                new Vector2(-240f, 0f), new Vector2(130f, 340f),
                shineSp, new Color(1f, 1f, 1f, 0.45f), preserveAspect: false);
            _iceShineSweepRect = iceShineImg.rectTransform;
            _iceShineSweepRect.localEulerAngles = new Vector3(0f, 0f, -18f);

            // 3b. Ice Gate Hero Group
            _iceGateHeroGroup = CreateContainer("IceGateHeroGroup", heroObj.transform, Vector2.zero, new Vector2(440f, 250f));

            CreateOverlayImage(
                "HeroGateShadow", _iceGateHeroGroup.transform,
                new Vector2(0f, -14f), new Vector2(480f, 270f),
                glowSp, new Color(0.08f, 0.02f, 0.22f, 0.62f), preserveAspect: false);

            Sprite gatePadSp = GemSpriteManager.GetTechGateHoloPadSprite() ?? SpriteGenerator.GetBlockSprite();
            CreateOverlayImage(
                "GateBasePad", _iceGateHeroGroup.transform,
                Vector2.zero, new Vector2(420f, 218f),
                gatePadSp, new Color(0.76f, 0.38f, 1.00f, 0.96f), preserveAspect: false);

            Sprite gateRingSp = GemSpriteManager.GetTechGateRingSprite();
            if (gateRingSp != null)
            {
                Image ringImg = CreateOverlayImage(
                    "GateTechRing", _iceGateHeroGroup.transform,
                    Vector2.zero, new Vector2(196f, 196f),
                    gateRingSp, new Color(0.92f, 0.78f, 1.00f, 0.50f), preserveAspect: true);
                _iceGateTechRingRect = ringImg.rectTransform;
            }

            Sprite gateIceBarrierSp = GemSpriteManager.GetGateIceBarrierSprite(GateSide.Top);
            CreateOverlayImage(
                "GateIceBarrier", _iceGateHeroGroup.transform,
                Vector2.zero, new Vector2(432f, 230f),
                gateIceBarrierSp, Color.white, preserveAspect: false);

            GameObject gateShineClip = CreateContainer("GateIceShineClip", _iceGateHeroGroup.transform, Vector2.zero, new Vector2(410f, 208f));
            gateShineClip.AddComponent<RectMask2D>();
            Image gateShineImg = CreateOverlayImage(
                "GateIceShineSweep", gateShineClip.transform,
                new Vector2(-280f, 0f), new Vector2(140f, 320f),
                shineSp, new Color(1f, 1f, 1f, 0.42f), preserveAspect: false);
            _iceGateShineSweepRect = gateShineImg.rectTransform;
            _iceGateShineSweepRect.localEulerAngles = new Vector3(0f, 0f, -18f);

            if (snowflakeSp != null)
            {
                Image gateFlakeImg = CreateOverlayImage(
                    "GateIceSnowflake", _iceGateHeroGroup.transform,
                    Vector2.zero, new Vector2(156f, 156f),
                    snowflakeSp, new Color(0.74f, 0.96f, 1.00f, 0.48f), preserveAspect: true);
                _iceGateSnowflakeRect = gateFlakeImg.rectTransform;
            }

            Sprite gateSealSp = GemSpriteManager.GetGateIceSealBadgeSprite();
            Image sealImg = CreateOverlayImage(
                "GateIceSealBadge", _iceGateHeroGroup.transform,
                Vector2.zero, new Vector2(164f, 164f),
                gateSealSp, Color.white, preserveAspect: true);

            CreateStyledText(
                "GateIceSealNumber", sealImg.transform, "2",
                font, fontStyle, 68, true, 42, 74,
                new Color(0.97f, 0.99f, 1.00f),
                Vector2.zero, new Vector2(120f, 100f),
                new Color(0.024f, 0.125f, 0.251f, 0.98f), new Vector2(3.2f, -3.2f),
                new Color(0.01f, 0.05f, 0.14f, 0.92f), new Vector2(0f, -4f));

            _iceGateHeroGroup.SetActive(false);

            // 4. Footer: Description + Purple "Click to continue" button
            GameObject footerObj = CreateContainer("FooterRoot", _root.transform, new Vector2(0.5f, 0.305f), _footerRestPos, new Vector2(920f, 400f));
            _footerRootRect = footerObj.GetComponent<RectTransform>();
            _footerCanvasGroup = footerObj.AddComponent<CanvasGroup>();

            _descText = CreateStyledText(
                "DescText", footerObj.transform, "Clear blocks to break the ice!",
                font, fontStyle, 40, true, 26, 42,
                new Color(0.98f, 0.96f, 1.00f),
                new Vector2(0f, 138f), new Vector2(860f, 96f),
                new Color(0.110f, 0.024f, 0.239f, 0.98f), new Vector2(2.8f, -2.8f),
                new Color(0.06f, 0.01f, 0.14f, 0.92f), new Vector2(0f, -4.5f));

            CreateOverlayImage(
                "ButtonGlow", footerObj.transform,
                new Vector2(0f, -138f), new Vector2(660f, 220f),
                glowSp, new Color(0.68f, 0.30f, 1.00f, 0.62f), preserveAspect: false);

            GameObject btnObj = CreateContainer("Btn_Continue", footerObj.transform, new Vector2(0f, -138f), new Vector2(580f, 134f));
            _continueBtnRect = btnObj.GetComponent<RectTransform>();
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.sprite = btnSp;
            btnImg.type = Image.Type.Sliced;
            btnImg.color = Color.white;

            _continueBtn = btnObj.AddComponent<Button>();
            _continueBtn.targetGraphic = btnImg;
            _continueBtn.onClick.AddListener(OnContinueClicked);

            GameObject btnShineClip = CreateContainer("ShineClip", btnObj.transform, Vector2.zero, new Vector2(540f, 110f));
            btnShineClip.AddComponent<RectMask2D>();
            Image btnShineImg = CreateOverlayImage(
                "BtnShineSweep", btnShineClip.transform,
                new Vector2(-360f, 0f), new Vector2(140f, 240f),
                shineSp, new Color(1f, 1f, 1f, 0.38f), preserveAspect: false);
            _continueBtnShineRect = btnShineImg.rectTransform;
            _continueBtnShineRect.localEulerAngles = new Vector3(0f, 0f, -18f);

            CreateStyledText(
                "ContinueLabel", btnObj.transform, "Click to continue",
                font, fontStyle, 44, true, 28, 46,
                Color.white,
                new Vector2(0f, 3f), new Vector2(520f, 88f),
                new Color(0.141f, 0.031f, 0.298f, 0.98f), new Vector2(3f, -3f),
                new Color(0.07f, 0.01f, 0.18f, 0.92f), new Vector2(0f, -4.5f));

            _root.SetActive(false);
        }

        private void BuildSparkles(Transform parent, Sprite flareSp, Sprite snowflakeSp)
        {
            _sparkles.Clear();

            Color goldCol = new Color(1.000f, 0.910f, 0.361f, 1f);     // #FFE85C
            Color cyanCol = new Color(0.455f, 0.949f, 1.000f, 1f);     // #74F2FF
            Color lavenderCol = new Color(0.871f, 0.620f, 1.000f, 1f); // #DE9EFF

            // 16 star flares + 4 ice snowflakes distributed organically around radius 155..255
            for (int i = 0; i < 20; i++)
            {
                bool isSnowflake = (i % 5 == 4);
                float angleDeg = i * 18f + ((i % 2 == 0) ? 7f : -6f);
                float angleRad = angleDeg * Mathf.Deg2Rad;
                float radius = 172f + ((i * 37) % 105);
                Vector2 pos = new Vector2(Mathf.Cos(angleRad) * radius, Mathf.Sin(angleRad) * radius * 0.96f);

                Color col;
                if (isSnowflake) col = cyanCol;
                else if (i % 3 == 0) col = goldCol;
                else if (i % 3 == 1) col = cyanCol;
                else col = lavenderCol;

                float size = isSnowflake
                    ? 28f + (i % 3) * 6f
                    : 26f + ((i * 11) % 24);

                Image img = CreateOverlayImage(
                    isSnowflake ? $"Snowflake_{i}" : $"Sparkle_{i}",
                    parent, pos, new Vector2(size, size),
                    isSnowflake && snowflakeSp != null ? snowflakeSp : flareSp,
                    col, preserveAspect: true);

                float baseAlpha = isSnowflake ? 0.78f : 0.88f;
                _sparkles.Add(new SparkleParticle
                {
                    Rect = img.rectTransform,
                    Img = img,
                    BasePos = pos,
                    Phase = i * 0.63f,
                    TwinkleSpeed = 2.6f + (i % 4) * 0.55f,
                    DriftAmp = 4.5f + (i % 3) * 2.5f,
                    RotSpeed = isSnowflake ? ((i % 2 == 0) ? 26f : -24f) : ((i % 2 == 0) ? 16f : -14f),
                    BaseScale = 1.0f,
                    BaseAlpha = baseAlpha
                });
            }
        }

        private IEnumerator CoPlayIntro()
        {
            SoundManager.Instance?.PlayFreezeTime();

            if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 0f;
            if (_headerCanvasGroup != null) _headerCanvasGroup.alpha = 0f;
            if (_headerRootRect != null) _headerRootRect.anchoredPosition = _headerRestPos + new Vector2(0f, 70f);
            if (_footerCanvasGroup != null) _footerCanvasGroup.alpha = 0f;
            if (_footerRootRect != null) _footerRootRect.anchoredPosition = _footerRestPos + new Vector2(0f, -65f);
            if (_heroBlockRect != null)
            {
                _heroBlockRect.localScale = Vector3.one * 0.25f;
                _heroBlockRect.anchoredPosition = Vector2.zero;
                _heroBlockRect.localRotation = Quaternion.identity;
            }
            if (_outerPurpleAuraRect != null) _outerPurpleAuraRect.localScale = Vector3.one * 0.55f;
            if (_innerIceAuraRect != null) _innerIceAuraRect.localScale = Vector3.one * 0.55f;

            const float fadeDur = 0.22f;
            const float totalDur = 0.42f;
            float elapsed = 0f;
            while (elapsed < totalDur)
            {
                elapsed += Time.unscaledDeltaTime;

                float scrimT = Mathf.Clamp01(elapsed / fadeDur);
                if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = scrimT;

                float headerT = Mathf.Clamp01((elapsed - 0.04f) / 0.28f);
                if (_headerCanvasGroup != null) _headerCanvasGroup.alpha = headerT;
                if (_headerRootRect != null)
                {
                    float e = EaseOutBack(headerT);
                    _headerRootRect.anchoredPosition = Vector2.LerpUnclamped(_headerRestPos + new Vector2(0f, 70f), _headerRestPos, e);
                }

                float heroT = Mathf.Clamp01((elapsed - 0.06f) / 0.34f);
                float heroScale = Mathf.LerpUnclamped(0.25f, 1.0f, EaseOutBack(heroT));
                if (_heroBlockRect != null) _heroBlockRect.localScale = new Vector3(heroScale, heroScale, 1f);

                float auraScale = Mathf.Lerp(0.55f, 1.0f, EaseOutCubic(heroT));
                if (_outerPurpleAuraRect != null) _outerPurpleAuraRect.localScale = new Vector3(auraScale, auraScale, 1f);
                if (_innerIceAuraRect != null) _innerIceAuraRect.localScale = new Vector3(auraScale, auraScale, 1f);

                float footerT = Mathf.Clamp01((elapsed - 0.12f) / 0.28f);
                float footerEase = EaseOutCubic(footerT);
                if (_footerCanvasGroup != null) _footerCanvasGroup.alpha = footerT;
                if (_footerRootRect != null)
                {
                    _footerRootRect.anchoredPosition = Vector2.Lerp(_footerRestPos + new Vector2(0f, -65f), _footerRestPos, footerEase);
                }

                if (elapsed >= 0.24f)
                {
                    _canClickContinue = true;
                }

                yield return null;
            }

            if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 1f;
            if (_headerCanvasGroup != null) _headerCanvasGroup.alpha = 1f;
            if (_headerRootRect != null) _headerRootRect.anchoredPosition = _headerRestPos;
            if (_footerCanvasGroup != null) _footerCanvasGroup.alpha = 1f;
            if (_footerRootRect != null) _footerRootRect.anchoredPosition = _footerRestPos;
            if (_heroBlockRect != null) _heroBlockRect.localScale = Vector3.one;
            if (_outerPurpleAuraRect != null) _outerPurpleAuraRect.localScale = Vector3.one;
            if (_innerIceAuraRect != null) _innerIceAuraRect.localScale = Vector3.one;
            _canClickContinue = true;
            _introCoroutine = null;
        }

        private IEnumerator CoDismiss()
        {
            if (_rootCanvasGroup != null) _rootCanvasGroup.blocksRaycasts = false;

            const float punchDur = 0.08f;
            float elapsed = 0f;
            while (elapsed < punchDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / punchDur);
                float s = Mathf.Lerp(1.0f, 0.92f, Mathf.Sin(t * Mathf.PI));
                if (_continueBtnRect != null) _continueBtnRect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (_continueBtnRect != null) _continueBtnRect.localScale = Vector3.one;

            const float outDur = 0.18f;
            elapsed = 0f;
            Vector3 heroStartScale = _heroBlockRect != null ? _heroBlockRect.localScale : Vector3.one;
            while (elapsed < outDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / outDur);
                if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 1f - t;
                if (_heroBlockRect != null)
                {
                    _heroBlockRect.localScale = Vector3.Lerp(heroStartScale, Vector3.one * 0.88f, EaseOutCubic(t));
                }
                yield return null;
            }

            if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 0f;
            if (_root != null) _root.SetActive(false);

            _isDismissing = false;
            _dismissCoroutine = null;

            Action cb = _onDismissed;
            _onDismissed = null;
            cb?.Invoke();
        }

        private void Update()
        {
            if (!Application.isPlaying || !IsShowing) return;

            float dt = Time.unscaledDeltaTime;
            _animTime += dt;

            if (_sunburstRect != null)
            {
                _sunburstRect.Rotate(0f, 0f, 16f * dt);
            }

            if (_backdropGlowRect != null)
            {
                float bgPulse = 1.0f + 0.05f * Mathf.Sin(_animTime * 1.8f);
                _backdropGlowRect.localScale = new Vector3(bgPulse, bgPulse, 1f);
            }

            if (_outerPurpleAuraRect != null && _outerPurpleAuraImg != null)
            {
                float s = 1.0f + 0.07f * Mathf.Sin(_animTime * 2.2f);
                _outerPurpleAuraRect.localScale = new Vector3(s, s, 1f);
                Color c = _outerPurpleAuraImg.color;
                c.a = 0.62f + 0.14f * Mathf.Sin(_animTime * 2.2f);
                _outerPurpleAuraImg.color = c;
            }

            if (_innerIceAuraRect != null && _innerIceAuraImg != null)
            {
                float s = 1.0f + 0.06f * Mathf.Sin(_animTime * 2.7f + 0.8f);
                _innerIceAuraRect.localScale = new Vector3(s, s, 1f);
                Color c = _innerIceAuraImg.color;
                c.a = 0.66f + 0.16f * Mathf.Sin(_animTime * 2.7f + 0.8f);
                _innerIceAuraImg.color = c;
            }

            if (_heroBlockRect != null && _introCoroutine == null && !_isDismissing)
            {
                float bob = Mathf.Sin(_animTime * 2.4f) * 9.0f;
                float sway = Mathf.Sin(_animTime * 1.7f) * 1.8f;
                _heroBlockRect.anchoredPosition = new Vector2(0f, bob);
                _heroBlockRect.localRotation = Quaternion.Euler(0f, 0f, sway);
            }

            if (_iceShineSweepRect != null && (_iceBlockHeroGroup == null || _iceBlockHeroGroup.activeSelf))
            {
                float cycle = _animTime % 2.6f;
                float sx = cycle < 0.62f ? Mathf.Lerp(-240f, 240f, cycle / 0.62f) : -240f;
                _iceShineSweepRect.anchoredPosition = new Vector2(sx, 0f);
            }

            if (_iceGateHeroGroup != null && _iceGateHeroGroup.activeSelf)
            {
                if (_iceGateTechRingRect != null)
                {
                    _iceGateTechRingRect.Rotate(0f, 0f, -20f * dt);
                }
                if (_iceGateSnowflakeRect != null)
                {
                    _iceGateSnowflakeRect.Rotate(0f, 0f, 18f * dt);
                }
                if (_iceGateShineSweepRect != null)
                {
                    float cycle = _animTime % 2.6f;
                    float sx = cycle < 0.62f ? Mathf.Lerp(-280f, 280f, cycle / 0.62f) : -280f;
                    _iceGateShineSweepRect.anchoredPosition = new Vector2(sx, 0f);
                }
            }

            if (_continueBtnShineRect != null)
            {
                float cycle = (_animTime + 0.45f) % 2.6f;
                float sx = cycle < 0.65f ? Mathf.Lerp(-360f, 360f, cycle / 0.65f) : -360f;
                _continueBtnShineRect.anchoredPosition = new Vector2(sx, 0f);
            }

            if (_continueBtnRect != null && !_isDismissing)
            {
                float btnPulse = 1.0f + 0.025f * (0.5f + 0.5f * Mathf.Sin(_animTime * 3.1f));
                _continueBtnRect.localScale = new Vector3(btnPulse, btnPulse, 1f);
            }

            for (int i = 0; i < _sparkles.Count; i++)
            {
                SparkleParticle sp = _sparkles[i];
                if (sp.Rect == null || sp.Img == null) continue;

                float wave = Mathf.Sin(_animTime * sp.TwinkleSpeed + sp.Phase);
                float driftY = Mathf.Sin(_animTime * 1.9f + sp.Phase) * sp.DriftAmp;
                float driftX = Mathf.Cos(_animTime * 1.5f + sp.Phase) * (sp.DriftAmp * 0.6f);
                sp.Rect.anchoredPosition = sp.BasePos + new Vector2(driftX, driftY);
                sp.Rect.Rotate(0f, 0f, sp.RotSpeed * dt);

                float s = sp.BaseScale * (0.72f + 0.36f * (0.5f + 0.5f * wave));
                sp.Rect.localScale = new Vector3(s, s, 1f);

                Color c = sp.Img.color;
                c.a = sp.BaseAlpha * (0.45f + 0.55f * (0.5f + 0.5f * wave));
                sp.Img.color = c;
            }
        }

        private static GameObject CreateContainer(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            return CreateContainer(name, parent, new Vector2(0.5f, 0.5f), anchoredPos, sizeDelta);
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

        private static Image CreateOverlayImage(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta, Sprite sprite, Color color, bool preserveAspect)
        {
            GameObject obj = CreateContainer(name, parent, anchoredPos, sizeDelta);
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = preserveAspect;
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateStyledText(
            string name, Transform parent, string content,
            Font font, FontStyle fontStyle, int fontSize, bool bestFit, int minSize, int maxSize,
            Color color, Vector2 anchoredPos, Vector2 sizeDelta,
            Color outlineColor, Vector2 outlineDist,
            Color shadowColor, Vector2 shadowDist)
        {
            GameObject obj = CreateContainer(name, parent, anchoredPos, sizeDelta);
            Text txt = obj.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontStyle = fontStyle;
            txt.fontSize = fontSize;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.resizeTextForBestFit = bestFit;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
            txt.color = color;
            txt.raycastTarget = false;

            Outline outline = obj.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = outlineDist;

            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = shadowColor;
            shadow.effectDistance = shadowDist;

            return txt;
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
