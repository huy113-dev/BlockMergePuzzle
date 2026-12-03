using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BlockMergePuzzle.Core;
using BlockMergePuzzle.Utils;

namespace BlockMergePuzzle.Gameplay
{
    public class ExitGateView : MonoBehaviour
    {
        [field: SerializeField] public PieceColor GateColor { get; private set; }
        [field: SerializeField] public int RequiredValue { get; private set; }
        [field: SerializeField] public GateSide Side { get; private set; }
        [field: SerializeField] public Vector2 ExitDirection { get; private set; }
        [field: SerializeField] public Vector2Int TriggerDirection { get; private set; }
        [field: SerializeField] public bool IsTechHologram { get; private set; }
        [field: Tooltip("Giá trị số trên lớp băng của cổng (0 = không đóng băng; > 0 = số block cần thoát qua cổng khác để phá băng cổng này).")]
        [field: SerializeField] public int IceCount { get; private set; }
        public bool IsFrozen => IceCount > 0;
        [field: SerializeField] public List<Vector2Int> TriggerCoords { get; private set; } = new List<Vector2Int>();
        [field: SerializeField] public List<Vector2Int> GateCoords { get; private set; } = new List<Vector2Int>();
        [field: SerializeField] public Bounds DetectionBounds { get; private set; }

        [SerializeField] private int _initialIceCount;
        [SerializeField] private Vector2 _gateSize;

        private TextMesh _numberLabel;
        private TextMesh _shadowLabel;
        private MeshRenderer _numberMesh;
        private MeshRenderer _shadowMesh;
        private Transform _labelRoot;
        private Transform _techRingTransform;
        private Transform _innerRingTransform;
        private Transform _floatingDigitRoot;
        private Transform _iceOverlayRoot;
        private Transform _iceSnowflakeTransform;
        private readonly List<SpriteRenderer> _iceRenderers = new List<SpriteRenderer>();
        private readonly List<TextMesh> _iceTextLayers = new List<TextMesh>();
        private Coroutine _iceAnimCoroutine;
        private Coroutine _shakeCoroutine;
        private Vector3 _labelRootBaseScale = Vector3.one;
        private float _pulseTimer;
        private bool _isHovered;
        private float _baseInnerRingScale = 0.340f;

        public string ColorDisplayName => GameConfig.GetColorNameVietnamese(GateColor);

        public bool ContainsGateCell(Vector2Int coord)
        {
            if (GateCoords != null && GateCoords.Contains(coord)) return true;
            if (TriggerCoords != null && TriggerDirection != Vector2Int.zero)
            {
                foreach (var tc in TriggerCoords)
                {
                    if (tc - TriggerDirection == coord) return true;
                }
            }
            return false;
        }

        public void EnsureGateCoords()
        {
            if ((GateCoords == null || GateCoords.Count == 0) && TriggerCoords != null && TriggerDirection != Vector2Int.zero)
            {
                if (GateCoords == null) GateCoords = new List<Vector2Int>();
                foreach (var tc in TriggerCoords)
                {
                    Vector2Int gc = tc - TriggerDirection;
                    if (!GateCoords.Contains(gc)) GateCoords.Add(gc);
                }
            }
        }

        public static ExitGateView Create(
            PieceColor gateColor,
            int requiredValue,
            GateSide side,
            Vector2 exitDir,
            Vector3 worldPos,
            Vector2 gateSize,
            Transform parent,
            Vector2Int[] triggerCoords = null,
            Vector2Int triggerDir = default,
            bool isTechHologram = false,
            Vector2Int[] gateCoords = null)
        {
            GameObject go = new GameObject($"Gate_{gateColor}_{side}_{requiredValue}");
            go.transform.SetParent(parent);
            go.transform.position = worldPos;

            ExitGateView gate = go.AddComponent<ExitGateView>();
            gate.Initialize(gateColor, requiredValue, side, exitDir, worldPos, gateSize, triggerCoords, triggerDir, isTechHologram, gateCoords);
            return gate;
        }

        private void Initialize(
            PieceColor gateColor,
            int requiredValue,
            GateSide side,
            Vector2 exitDir,
            Vector3 worldPos,
            Vector2 gateSize,
            Vector2Int[] triggerCoords,
            Vector2Int triggerDir,
            bool isTechHologram,
            Vector2Int[] gateCoords = null)
        {
            GateColor = gateColor;
            RequiredValue = requiredValue;
            Side = side;
            ExitDirection = exitDir;
            IsTechHologram = isTechHologram;
            _gateSize = gateSize;
            IceCount = 0;
            _initialIceCount = 0;
            DetectionBounds = new Bounds(worldPos, new Vector3(gateSize.x, gateSize.y, 5f));

            if (triggerDir != default)
            {
                TriggerDirection = triggerDir;
            }
            else
            {
                switch (side)
                {
                    case GateSide.Top: TriggerDirection = new Vector2Int(0, -1); break;
                    case GateSide.Bottom: TriggerDirection = new Vector2Int(0, 1); break;
                    case GateSide.Left: TriggerDirection = new Vector2Int(-1, 0); break;
                    case GateSide.Right: TriggerDirection = new Vector2Int(1, 0); break;
                }
            }

            if (triggerCoords != null && triggerCoords.Length > 0)
            {
                TriggerCoords.AddRange(triggerCoords);
            }

            if (gateCoords != null && gateCoords.Length > 0)
            {
                GateCoords.AddRange(gateCoords);
            }
            else if (triggerCoords != null && TriggerDirection != Vector2Int.zero)
            {
                foreach (var tc in triggerCoords)
                {
                    Vector2Int gc = tc - TriggerDirection;
                    if (!GateCoords.Contains(gc)) GateCoords.Add(gc);
                }
            }

            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.size = gateSize;
            col.isTrigger = true;

            if (IsTechHologram)
                BuildTechHologramLabel();
            else
                BuildNumberLabel();
        }

        private TextMesh CreateDigitLayer(string name, Transform parent, Vector3 localPos, int fontSize, float charSize, Color color, int sortingOrder)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;

            TextMesh tm = obj.AddComponent<TextMesh>();
            tm.text = RequiredValue.ToString();
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;

            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            mr.sortingOrder = sortingOrder;
            return tm;
        }

        private static Color GetPureNeonColor(PieceColor gateColor)
        {
            Color baseCol = GameConfig.GetColorRGB(gateColor);
            float maxC = Mathf.Max(baseCol.r, Mathf.Max(baseCol.g, baseCol.b));
            if (maxC > 0.01f)
            {
                baseCol.r /= maxC;
                baseCol.g /= maxC;
                baseCol.b /= maxC;
            }
            baseCol.a = 1f;
            return baseCol;
        }

        private void BuildTechHologramLabel()
        {
            _labelRoot = new GameObject("LabelRoot").transform;
            _labelRoot.SetParent(transform, false);

            Color pureNeon = GetPureNeonColor(GateColor);
            Color padTint = Color.Lerp(pureNeon, Color.white, 0.12f);
            Color ringTint = Color.Lerp(pureNeon, Color.white, 0.16f);
            Color innerTint = Color.Lerp(pureNeon, Color.white, 0.10f);

            bool isWideShortGate = DetectionBounds.size.y < 0.75f && DetectionBounds.size.x > 1.2f;
            bool isNarrowGate = DetectionBounds.size.x < 0.75f;

            // 1. Holographic emitter pad & glowing corner brackets tinted to gate color
            Sprite padSprite = GemSpriteManager.GetTechGateHoloPadSprite();
            if (padSprite != null)
            {
                GameObject padObj = new GameObject("GateHoloPad");
                padObj.transform.SetParent(_labelRoot, false);
                padObj.transform.localPosition = new Vector3(0f, 0f, -0.05f);
                if (isWideShortGate)
                    padObj.transform.localScale = new Vector3(0.58f, 0.28f, 1f);
                else if (isNarrowGate)
                    padObj.transform.localScale = DetectionBounds.size.y > 1.3f ? new Vector3(0.26f, 0.52f, 1f) : new Vector3(0.26f, 0.34f, 1f);
                else
                    padObj.transform.localScale = new Vector3(0.485f, 0.39f, 1f);
                SpriteRenderer padSr = padObj.AddComponent<SpriteRenderer>();
                padSr.sprite = padSprite;
                padSr.color = padTint;
                padSr.sortingOrder = 3;
            }

            // 2. Outer rotating segmented cyber ring tinted to gate color
            Sprite ringSprite = GemSpriteManager.GetTechGateRingSprite();
            if (ringSprite != null)
            {
                GameObject ringObj = new GameObject("GateTechRing");
                ringObj.transform.SetParent(_labelRoot, false);
                ringObj.transform.localPosition = new Vector3(0f, 0f, -0.08f);
                float rScale = isWideShortGate ? 0.280f : (isNarrowGate ? 0.265f : 0.345f);
                ringObj.transform.localScale = new Vector3(rScale, rScale, 1f);
                SpriteRenderer ringSr = ringObj.AddComponent<SpriteRenderer>();
                ringSr.sprite = ringSprite;
                ringSr.color = ringTint;
                ringSr.sortingOrder = 4;
                _techRingTransform = ringObj.transform;
            }

            // 3. Inner counter-rotating precision ring & dark glass visor tinted to gate color
            Sprite innerSprite = GemSpriteManager.GetTechGateInnerRingSprite();
            if (innerSprite != null)
            {
                GameObject innerObj = new GameObject("GateInnerRing");
                innerObj.transform.SetParent(_labelRoot, false);
                innerObj.transform.localPosition = new Vector3(0f, 0f, -0.11f);
                float iScale = isWideShortGate ? 0.275f : (isNarrowGate ? 0.260f : 0.340f);
                _baseInnerRingScale = iScale;
                innerObj.transform.localScale = new Vector3(iScale, iScale, 1f);
                SpriteRenderer innerSr = innerObj.AddComponent<SpriteRenderer>();
                innerSr.sprite = innerSprite;
                innerSr.color = innerTint;
                innerSr.sortingOrder = 5;
                _innerRingTransform = innerObj.transform;
            }

            const int fs = 140;
            float cs = (isWideShortGate || isNarrowGate) ? 0.032f : 0.040f;

            // 4. Projected floor cast shadow so the digit visibly levitates above the gate
            _shadowLabel = CreateDigitLayer(
                "GateCastShadow", _labelRoot,
                new Vector3(0.038f, -0.046f, -0.12f),
                fs, cs,
                new Color(pureNeon.r * 0.08f, pureNeon.g * 0.05f, pureNeon.b * 0.05f, 0.85f),
                6);
            _shadowMesh = _shadowLabel.GetComponent<MeshRenderer>();

            // 5. Floating 3D-extruded & neon-glowing digit root matched to gate color
            _floatingDigitRoot = new GameObject("FloatingDigit").transform;
            _floatingDigitRoot.SetParent(_labelRoot, false);
            _floatingDigitRoot.localPosition = new Vector3(0f, 0.014f, -0.15f);

            // Outer neon glow aura matching gate color (8 directions)
            Vector2[] haloDirs = {
                new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1),
                new Vector2(-0.707f, -0.707f), new Vector2(0.707f, -0.707f),
                new Vector2(-0.707f, 0.707f), new Vector2(0.707f, 0.707f)
            };
            Color outerHaloCol = new Color(pureNeon.r, pureNeon.g * 0.7f, pureNeon.b * 0.7f, 0.56f);
            for (int i = 0; i < haloDirs.Length; i++)
            {
                Vector3 off = new Vector3(haloDirs[i].x * 0.022f, haloDirs[i].y * 0.022f, 0.01f);
                CreateDigitLayer($"HoloGlow_{i}", _floatingDigitRoot, off, fs, cs, outerHaloCol, 7);
            }

            // 3D Extruded embossed depth stack matching gate color (dark deep hue -> mid hue)
            Color ext3 = new Color(pureNeon.r * 0.18f, pureNeon.g * 0.18f, pureNeon.b * 0.18f, 0.98f);
            Color ext2 = new Color(pureNeon.r * 0.42f, pureNeon.g * 0.42f, pureNeon.b * 0.42f, 0.98f);
            Color ext1 = new Color(pureNeon.r * 0.74f, pureNeon.g * 0.74f, pureNeon.b * 0.74f, 0.98f);
            CreateDigitLayer("Extrude_3", _floatingDigitRoot, new Vector3(0.022f, -0.025f, -0.01f), fs, cs, ext3, 8);
            CreateDigitLayer("Extrude_2", _floatingDigitRoot, new Vector3(0.015f, -0.017f, -0.02f), fs, cs, ext2, 8);
            CreateDigitLayer("Extrude_1", _floatingDigitRoot, new Vector3(0.008f, -0.009f, -0.03f), fs, cs, ext1, 9);

            // Crisp neon inner rim (4 cardinal directions)
            Color rimCol = Color.Lerp(pureNeon, Color.white, 0.28f);
            rimCol.a = 0.95f;
            Vector2[] rimDirs = { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) };
            for (int i = 0; i < rimDirs.Length; i++)
            {
                Vector3 off = new Vector3(rimDirs[i].x * 0.011f, rimDirs[i].y * 0.011f, -0.035f);
                CreateDigitLayer($"NeonRim_{i}", _floatingDigitRoot, off, fs, cs, rimCol, 9);
            }

            // Top-left specular bevel highlight
            Color bevelCol = Color.Lerp(pureNeon, Color.white, 0.52f);
            bevelCol.a = 0.95f;
            CreateDigitLayer("BevelHighlight", _floatingDigitRoot, new Vector3(-0.006f, 0.008f, -0.04f), fs, cs, bevelCol, 10);

            // Main luminous gate-colored digit face
            Color faceCol = Color.Lerp(pureNeon, Color.white, 0.14f);
            _numberLabel = CreateDigitLayer(
                "GateNumber", _floatingDigitRoot,
                new Vector3(0f, 0f, -0.05f),
                fs, cs,
                faceCol,
                11);
            _numberMesh = _numberLabel.GetComponent<MeshRenderer>();
        }

        private void BuildNumberLabel()
        {
            _labelRoot = new GameObject("LabelRoot").transform;
            _labelRoot.SetParent(transform, false);

            // Contrast badge behind number for clear visibility over gate arrows or backgrounds
            GameObject badgeObj = new GameObject("GateBadge");
            badgeObj.transform.SetParent(_labelRoot, false);
            badgeObj.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            badgeObj.transform.localScale = new Vector3(0.52f, 0.52f, 1f);

            SpriteRenderer badgeSr = badgeObj.AddComponent<SpriteRenderer>();
            badgeSr.sprite = SpriteGenerator.GetCircleSprite();
            badgeSr.color = new UnityEngine.Color(0.08f, 0.09f, 0.14f, 0.88f);
            badgeSr.sortingOrder = 4;

            // Drop shadow text
            GameObject shadowObj = new GameObject("GateShadow");
            shadowObj.transform.SetParent(_labelRoot, false);
            shadowObj.transform.localPosition = new Vector3(0.025f, -0.025f, -0.1f);

            _shadowLabel = shadowObj.AddComponent<TextMesh>();
            _shadowLabel.text = RequiredValue.ToString();
            _shadowLabel.fontSize = 62;
            _shadowLabel.characterSize = 0.088f;
            _shadowLabel.anchor = TextAnchor.MiddleCenter;
            _shadowLabel.alignment = TextAlignment.Center;
            _shadowLabel.fontStyle = FontStyle.Bold;
            _shadowLabel.color = new UnityEngine.Color(0.05f, 0.05f, 0.12f, 0.95f);

            _shadowMesh = shadowObj.GetComponent<MeshRenderer>();
            _shadowMesh.sortingOrder = 5;

            // Main text
            GameObject textObj = new GameObject("GateNumber");
            textObj.transform.SetParent(_labelRoot, false);
            textObj.transform.localPosition = new Vector3(0f, 0f, -0.15f);

            _numberLabel = textObj.AddComponent<TextMesh>();
            _numberLabel.text = RequiredValue.ToString();
            _numberLabel.fontSize = 62;
            _numberLabel.characterSize = 0.088f;
            _numberLabel.anchor = TextAnchor.MiddleCenter;
            _numberLabel.alignment = TextAlignment.Center;
            _numberLabel.fontStyle = FontStyle.Bold;
            _numberLabel.color = UnityEngine.Color.white;

            _numberMesh = textObj.GetComponent<MeshRenderer>();
            _numberMesh.sortingOrder = 6;
        }

        private void Awake()
        {
            EnsureGateCoords();
            RefreshValueLabels();
            EnsureIceReferences();
            if (_labelRoot != null)
            {
                _labelRootBaseScale = _labelRoot.localScale;
            }
            if (_initialIceCount == 0 && IceCount > 0)
            {
                _initialIceCount = IceCount;
            }
            RefreshIceStateVisuals();
        }

        private void OnValidate()
        {
            IceCount = Mathf.Max(0, IceCount);
            if (!Application.isPlaying)
            {
                _initialIceCount = IceCount;
            }
            RefreshValueLabels();
            EnsureIceReferences();
            UpdateIceNumberLabels();
            RefreshIceStateVisuals();

#if UNITY_EDITOR
            if (IceCount > 0 && _iceOverlayRoot == null)
            {
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (this != null && IceCount > 0 && _iceOverlayRoot == null)
                    {
                        SetIceCount(IceCount, true);
                    }
                };
            }
#endif
        }

        public void RefreshValueLabels()
        {
            if (_labelRoot == null)
            {
                _labelRoot = transform.Find("LabelRoot");
            }
            if (_labelRoot != null)
            {
                _floatingDigitRoot = _labelRoot.Find("FloatingDigit");
                _techRingTransform = _labelRoot.Find("GateTechRing");
                _innerRingTransform = _labelRoot.Find("GateInnerRing");
                if (_innerRingTransform != null && _innerRingTransform.localScale.x > 0.01f)
                {
                    _baseInnerRingScale = _innerRingTransform.localScale.x;
                }

                Transform tNum = _floatingDigitRoot != null ? _floatingDigitRoot.Find("GateNumber") : _labelRoot.Find("GateNumber");
                if (tNum != null) _numberLabel = tNum.GetComponent<TextMesh>();
                Transform tShadow = _labelRoot.Find("GateCastShadow") ?? _labelRoot.Find("GateShadow");
                if (tShadow != null) _shadowLabel = tShadow.GetComponent<TextMesh>();

                string valStr = RequiredValue.ToString();
                foreach (var tm in _labelRoot.GetComponentsInChildren<TextMesh>(true))
                {
                    if (tm != null) tm.text = valStr;
                }
            }
        }

        private void Update()
        {
            if (IsFrozen)
            {
                if (_iceSnowflakeTransform != null)
                {
                    _iceSnowflakeTransform.Rotate(0f, 0f, 18f * Time.deltaTime);
                }
                return;
            }

            _pulseTimer += Time.deltaTime * (_isHovered ? 6f : 2.5f);

            if (IsTechHologram)
            {
                if (_techRingTransform != null)
                {
                    _techRingTransform.Rotate(0f, 0f, -18f * Time.deltaTime);
                }
                if (_innerRingTransform != null)
                {
                    _innerRingTransform.Rotate(0f, 0f, 25f * Time.deltaTime);
                    float ringPulse = _baseInnerRingScale + Mathf.Sin(_pulseTimer * 1.8f) * (_baseInnerRingScale * 0.041f);
                    _innerRingTransform.localScale = new Vector3(ringPulse, ringPulse, 1f);
                }
                if (_floatingDigitRoot != null)
                {
                    float bobY = 0.014f + Mathf.Sin(_pulseTimer * 1.4f) * (_isHovered ? 0.030f : 0.020f);
                    _floatingDigitRoot.localPosition = new Vector3(0f, bobY, -0.15f);
                    float scaleBoost = _isHovered ? 1.12f : (1.0f + Mathf.Sin(_pulseTimer) * 0.025f);
                    _floatingDigitRoot.localScale = Vector3.one * scaleBoost;
                }
            }
            else
            {
                // Subtle idle breathing pulse on the gate number
                float scaleMultiplier = 1.0f + Mathf.Sin(_pulseTimer) * (_isHovered ? 0.12f : 0.04f);
                if (_labelRoot != null)
                {
                    _labelRoot.localScale = Vector3.one * scaleMultiplier;
                }
            }
        }

        public void SetHovered(bool hovered)
        {
            _isHovered = hovered;
            if (_numberLabel != null)
            {
                if (IsTechHologram)
                {
                    Color pureNeon = GetPureNeonColor(GateColor);
                    _numberLabel.color = hovered
                        ? Color.Lerp(pureNeon, Color.white, 0.38f)
                        : Color.Lerp(pureNeon, Color.white, 0.14f);
                }
                else
                {
                    _numberLabel.color = hovered ? new UnityEngine.Color(1f, 1f, 0.6f) : UnityEngine.Color.white;
                }
            }
        }

        public bool ContainsPoint(Vector2 point)
        {
            return DetectionBounds.Contains(point);
        }

        /// <summary>Scales holographic gate visuals proportionally to fit custom cell sizes and gate spans.</summary>
        public void ApplyResponsiveVisualScale(float cellSize, Vector2 gateSize)
        {
            _gateSize = gateSize;
            if (_labelRoot == null) _labelRoot = transform.Find("LabelRoot");
            if (_labelRoot == null) return;

            float minDim = Mathf.Min(gateSize.x, gateSize.y);
            float rootScale = Mathf.Clamp(minDim / 0.88f, 0.48f, 1.05f);
            _labelRoot.localScale = new Vector3(rootScale, rootScale, 1f);
            _labelRootBaseScale = _labelRoot.localScale;

            Transform pad = _labelRoot.Find("GateHoloPad");
            if (pad != null)
            {
                float padW = Mathf.Max(0.30f, gateSize.x * 0.88f);
                float padH = Mathf.Max(0.30f, gateSize.y * 0.88f);
                pad.localScale = new Vector3(padW / (2.40f * rootScale), padH / (2.40f * rootScale), 1f);
            }

            float ringScale = Mathf.Clamp(cellSize / 1.02f, 0.72f, 1.05f);
            Transform outerRing = _labelRoot.Find("GateTechRing");
            if (outerRing != null)
            {
                outerRing.localScale = new Vector3(0.345f * ringScale, 0.345f * ringScale, 1f);
            }

            Transform innerRing = _labelRoot.Find("GateInnerRing");
            if (innerRing != null)
            {
                _baseInnerRingScale = 0.340f * ringScale;
                innerRing.localScale = new Vector3(_baseInnerRingScale, _baseInnerRingScale, 1f);
            }

            if (IceCount > 0)
            {
                BuildIceOverlay();
                UpdateIceNumberLabels();
                RefreshIceStateVisuals();
            }
        }

        public void SetIceCount(int iceCount, bool updateInitial = true)
        {
            if (_iceAnimCoroutine != null)
            {
                StopCoroutine(_iceAnimCoroutine);
                _iceAnimCoroutine = null;
            }

            IceCount = Mathf.Max(0, iceCount);
            if (updateInitial)
            {
                _initialIceCount = IceCount;
            }
            EnsureIceReferences();

            if (IceCount > 0)
            {
                if (_iceOverlayRoot == null)
                {
                    BuildIceOverlay();
                }
                if (_iceOverlayRoot != null)
                {
                    _iceOverlayRoot.localScale = Vector3.one;
                    _iceOverlayRoot.localPosition = new Vector3(0f, 0f, -0.22f);
                }
                for (int i = 0; i < _iceRenderers.Count; i++)
                {
                    if (_iceRenderers[i] != null)
                    {
                        Color c = _iceRenderers[i].color;
                        c.a = _iceRenderers[i].gameObject.name == "GateIceSnowflake" ? 0.45f : 1f;
                        _iceRenderers[i].color = c;
                    }
                }
                for (int i = 0; i < _iceTextLayers.Count; i++)
                {
                    TextMesh tm = _iceTextLayers[i];
                    if (tm != null)
                    {
                        Color tc = tm.color;
                        tc.a = tm.gameObject.name.StartsWith("IceGlow_") ? 0.52f : 1f;
                        tm.color = tc;
                    }
                }
                UpdateIceNumberLabels();
            }

            RefreshIceStateVisuals();
        }

        public void ResetIceToInitial()
        {
            if (_iceAnimCoroutine != null)
            {
                StopCoroutine(_iceAnimCoroutine);
                _iceAnimCoroutine = null;
            }
            if (_shakeCoroutine != null)
            {
                StopCoroutine(_shakeCoroutine);
                _shakeCoroutine = null;
            }
            if (_iceOverlayRoot != null)
            {
                _iceOverlayRoot.localPosition = new Vector3(0f, 0f, -0.22f);
                _iceOverlayRoot.localScale = Vector3.one;
            }
            SetIceCount(_initialIceCount, updateInitial: false);
        }

        private void EnsureIceReferences()
        {
            if (_labelRoot == null)
            {
                _labelRoot = transform.Find("LabelRoot");
            }
            if (_iceOverlayRoot == null)
            {
                _iceOverlayRoot = transform.Find("IceOverlayRoot");
            }
            if (_iceOverlayRoot != null)
            {
                if (_iceSnowflakeTransform == null)
                {
                    _iceSnowflakeTransform = _iceOverlayRoot.Find("GateIceSnowflake");
                }
                if (_iceRenderers.Count == 0)
                {
                    _iceRenderers.AddRange(_iceOverlayRoot.GetComponentsInChildren<SpriteRenderer>(true));
                }
                if (_iceTextLayers.Count == 0)
                {
                    _iceTextLayers.AddRange(_iceOverlayRoot.GetComponentsInChildren<TextMesh>(true));
                }
            }
        }

        private Vector2 GetEffectiveGateSize()
        {
            if (_gateSize.x > 0.05f && _gateSize.y > 0.05f) return _gateSize;
            return new Vector2(Mathf.Max(0.6f, DetectionBounds.size.x), Mathf.Max(0.6f, DetectionBounds.size.y));
        }

        private void BuildIceOverlay()
        {
            Transform existing = transform.Find("IceOverlayRoot");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }
            _iceRenderers.Clear();
            _iceTextLayers.Clear();
            _iceSnowflakeTransform = null;

            _iceOverlayRoot = new GameObject("IceOverlayRoot").transform;
            _iceOverlayRoot.SetParent(transform, false);
            _iceOverlayRoot.localPosition = new Vector3(0f, 0f, -0.22f);

            Vector2 size = GetEffectiveGateSize();
            Sprite barrierSprite = GemSpriteManager.GetGateIceBarrierSprite(Side);

            int tileCount = (GateCoords != null && GateCoords.Count >= 3) ? GateCoords.Count : 1;
            if (tileCount >= 3)
            {
                bool horizontal = (Side == GateSide.Top || Side == GateSide.Bottom);
                float totalLong = horizontal ? size.x * 1.02f : size.y * 1.02f;
                float step = totalLong / tileCount;
                Vector2 tileSize = horizontal
                    ? new Vector2(step * 0.98f, size.y * 1.04f)
                    : new Vector2(size.x * 1.04f, step * 0.98f);

                for (int i = 0; i < tileCount; i++)
                {
                    float offset = -totalLong * 0.5f + step * (i + 0.5f);
                    Vector3 localPos = horizontal ? new Vector3(offset, 0f, 0f) : new Vector3(0f, offset, 0f);
                    CreateIceGateSprite(i == 0 ? "IceGateSprite" : $"IceGateSprite_{i}", barrierSprite, localPos, tileSize, 14);
                }
            }
            else
            {
                CreateIceGateSprite("IceGateSprite", barrierSprite, Vector3.zero, new Vector2(size.x * 1.04f, size.y * 1.04f), 14);
            }

            float minDim = Mathf.Min(size.x, size.y);

            // Rotating subtle snowflake accent behind the seal medallion
            Sprite snowflakeSprite = SpriteGenerator.GetSnowflakeSprite();
            if (snowflakeSprite != null)
            {
                float flakeSize = minDim * 0.72f;
                SpriteRenderer flakeSr = CreateIceGateSprite(
                    "GateIceSnowflake",
                    snowflakeSprite,
                    new Vector3(0f, 0f, -0.02f),
                    new Vector2(flakeSize, flakeSize),
                    15);
                flakeSr.color = new Color(0.65f, 0.96f, 1.00f, 0.45f);
                _iceSnowflakeTransform = flakeSr.transform;
            }

            // Faceted dark-glacial diamond/octagon seal medallion
            Sprite sealSprite = GemSpriteManager.GetGateIceSealBadgeSprite();
            if (sealSprite != null)
            {
                float badgeSize = Mathf.Clamp(minDim * 0.76f, 0.46f, 0.86f);
                CreateIceGateSprite(
                    "GateIceSealBadge",
                    sealSprite,
                    new Vector3(0f, 0f, -0.04f),
                    new Vector2(badgeSize, badgeSize),
                    16);
            }

            const int fs = 140;
            float cs = Mathf.Clamp(minDim * 0.044f, 0.026f, 0.046f);
            float offScale = cs / 0.046f;

            // 1. Electric cyan outer glow inside seal medallion
            Color cyanGlow = new Color(0.18f, 0.92f, 1.00f, 0.52f);
            Vector2[] glowDirs = new Vector2[]
            {
                new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(0f, 1f),
                new Vector2(-0.707f, -0.707f), new Vector2(0.707f, -0.707f),
                new Vector2(-0.707f, 0.707f), new Vector2(0.707f, 0.707f)
            };
            for (int i = 0; i < glowDirs.Length; i++)
            {
                Vector3 off = new Vector3(glowDirs[i].x * 0.042f * offScale, glowDirs[i].y * 0.042f * offScale, -0.06f);
                CreateIceDigitLayer($"IceGlow_{i}", off, fs, cs, cyanGlow, 17);
            }

            // 2. Deep glacial navy crisp outline (#062040)
            Color navyOutline = new Color(0.025f, 0.11f, 0.24f, 1.00f);
            const int ringSteps = 12;
            float outlineRadius = 0.028f * offScale;
            for (int i = 0; i < ringSteps; i++)
            {
                float ang = (i * Mathf.PI * 2f) / ringSteps;
                Vector3 off = new Vector3(Mathf.Cos(ang) * outlineRadius, Mathf.Sin(ang) * outlineRadius, -0.08f);
                CreateIceDigitLayer($"IceOutline_{i}", off, fs, cs, navyOutline, 18);
            }

            // 3. Luminous snow-white main digit face (#F5FEFF)
            Color snowWhite = new Color(0.96f, 0.995f, 1.00f, 1.00f);
            CreateIceDigitLayer("IceNumberFace", new Vector3(0f, 0f, -0.10f), fs, cs, snowWhite, 19);
        }

        private SpriteRenderer CreateIceGateSprite(string objName, Sprite iceSprite, Vector3 localPos, Vector2 targetSize, int sortOrder)
        {
            GameObject spriteObj = new GameObject(objName);
            spriteObj.transform.SetParent(_iceOverlayRoot, false);
            spriteObj.transform.localPosition = localPos;

            SpriteRenderer sr = spriteObj.AddComponent<SpriteRenderer>();
            sr.sprite = iceSprite;
            sr.sortingOrder = sortOrder;
            sr.color = Color.white;
            _iceRenderers.Add(sr);

            if (iceSprite != null && iceSprite.rect.width > 0 && iceSprite.rect.height > 0)
            {
                float nativeW = iceSprite.rect.width / iceSprite.pixelsPerUnit;
                float nativeH = iceSprite.rect.height / iceSprite.pixelsPerUnit;
                spriteObj.transform.localScale = new Vector3(targetSize.x / nativeW, targetSize.y / nativeH, 1f);
            }
            return sr;
        }

        private TextMesh CreateIceDigitLayer(string layerName, Vector3 localPos, int fontSize, float charSize, Color color, int sortOrder)
        {
            GameObject obj = new GameObject(layerName);
            obj.transform.SetParent(_iceOverlayRoot, false);
            obj.transform.localPosition = localPos;

            TextMesh tm = obj.AddComponent<TextMesh>();
            tm.text = IceCount.ToString();
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;

            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            mr.sortingOrder = sortOrder;

            _iceTextLayers.Add(tm);
            return tm;
        }

        private void UpdateIceNumberLabels()
        {
            if (_iceTextLayers == null) return;
            string s = IceCount.ToString();
            for (int i = 0; i < _iceTextLayers.Count; i++)
            {
                if (_iceTextLayers[i] != null) _iceTextLayers[i].text = s;
            }
        }

        private void RefreshIceStateVisuals()
        {
            bool frozen = IsFrozen;
            if (_iceOverlayRoot != null)
            {
                _iceOverlayRoot.gameObject.SetActive(frozen);
            }
            if (_labelRoot != null)
            {
                _labelRoot.gameObject.SetActive(!frozen);
            }
        }

        public void DecrementIceCount()
        {
            if (!IsFrozen) return;
            EnsureIceReferences();

            IceCount = Mathf.Max(0, IceCount - 1);
            if (IceCount > 0)
            {
                Audio.SoundManager.Instance?.PlayIceFracture();
                UpdateIceNumberLabels();
                if (gameObject.activeInHierarchy)
                {
                    if (_iceAnimCoroutine != null) StopCoroutine(_iceAnimCoroutine);
                    _iceAnimCoroutine = StartCoroutine(CoIceCrackPulse());
                }
            }
            else
            {
                Audio.SoundManager.Instance?.PlayIceCrack(1.0f, 1.0f);
                if (gameObject.activeInHierarchy)
                {
                    if (_iceAnimCoroutine != null) StopCoroutine(_iceAnimCoroutine);
                    _iceAnimCoroutine = StartCoroutine(CoShatterIce());
                }
                else
                {
                    RefreshIceStateVisuals();
                }
            }
        }

        public void PlayFrozenShake()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = StartCoroutine(CoFrozenShake());
        }

        private IEnumerator CoFrozenShake()
        {
            EnsureIceReferences();
            Vector3 baseLocalPos = new Vector3(0f, 0f, -0.22f);
            float duration = 0.24f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float damper = 1f - t;
                float offsetX = Mathf.Sin(t * Mathf.PI * 5f) * 0.085f * damper;
                if (_iceOverlayRoot != null)
                {
                    _iceOverlayRoot.localPosition = new Vector3(offsetX, 0f, baseLocalPos.z);
                }
                yield return null;
            }

            if (_iceOverlayRoot != null) _iceOverlayRoot.localPosition = baseLocalPos;
            _shakeCoroutine = null;
        }

        private IEnumerator CoIceCrackPulse()
        {
            SpawnIceShardsVFX(10, 0.7f);
            if (_iceOverlayRoot == null)
            {
                _iceAnimCoroutine = null;
                yield break;
            }

            float duration = 0.20f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float bump = Mathf.Sin(t * Mathf.PI);
                _iceOverlayRoot.localScale = Vector3.one * (1f + 0.13f * bump);
                yield return null;
            }
            _iceOverlayRoot.localScale = Vector3.one;
            _iceAnimCoroutine = null;
        }

        private IEnumerator CoShatterIce()
        {
            if (_labelRoot != null)
            {
                _labelRoot.gameObject.SetActive(true);
            }

            SpawnIceShardsVFX(26, 1.25f);

            float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (_iceOverlayRoot != null)
                {
                    _iceOverlayRoot.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.32f, t);
                }
                for (int i = 0; i < _iceRenderers.Count; i++)
                {
                    if (_iceRenderers[i] != null)
                    {
                        Color c = _iceRenderers[i].color;
                        c.a = 1f - t;
                        _iceRenderers[i].color = c;
                    }
                }
                for (int i = 0; i < _iceTextLayers.Count; i++)
                {
                    if (_iceTextLayers[i] != null)
                    {
                        Color tc = _iceTextLayers[i].color;
                        tc.a = 1f - t;
                        _iceTextLayers[i].color = tc;
                    }
                }
                if (_labelRoot != null)
                {
                    float pop = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f;
                    _labelRoot.localScale = _labelRootBaseScale * pop;
                }

                yield return null;
            }

            if (_labelRoot != null) _labelRoot.localScale = _labelRootBaseScale;
            if (_iceOverlayRoot != null)
            {
                _iceOverlayRoot.localScale = Vector3.one;
                _iceOverlayRoot.gameObject.SetActive(false);
            }
            _iceAnimCoroutine = null;
        }

        private void SpawnIceShardsVFX(int count, float intensity)
        {
            GameObject vfx = new GameObject("GateIceShatterVFX");
            vfx.transform.position = transform.position + new Vector3(0f, 0f, -0.5f);
            GateIceShatterVfxRunner runner = vfx.AddComponent<GateIceShatterVfxRunner>();
            runner.Play(count, intensity);
        }

        private class GateIceShatterVfxRunner : MonoBehaviour
        {
            private struct IceParticle
            {
                public Transform Tr;
                public SpriteRenderer Sr;
                public Vector3 Vel;
                public float Spin;
                public float Scale;
                public float Lifetime;
                public float Age;
            }

            public void Play(int count, float intensity)
            {
                StartCoroutine(CoRun(count, intensity));
            }

            private IEnumerator CoRun(int count, float intensity)
            {
                Sprite shardSp = SpriteGenerator.GetShardSprite();
                List<IceParticle> list = new List<IceParticle>(count);

                for (int i = 0; i < count; i++)
                {
                    GameObject go = new GameObject("IceShard");
                    go.transform.SetParent(transform, false);
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    float dist = UnityEngine.Random.Range(0.05f, 0.55f * intensity);
                    go.transform.localPosition = new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
                    go.transform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

                    float sc = UnityEngine.Random.Range(0.08f, 0.22f) * intensity;
                    go.transform.localScale = Vector3.one * sc;

                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = shardSp;
                    sr.sortingOrder = 130;
                    sr.color = (i % 2 == 0)
                        ? new Color(0.75f, 0.96f, 1.00f, 0.95f)
                        : new Color(0.42f, 0.72f, 0.98f, 0.95f);

                    float speed = UnityEngine.Random.Range(1.8f, 4.5f) * intensity;
                    Vector3 vel = new Vector3(Mathf.Cos(ang) * speed, Mathf.Sin(ang) * speed + 0.8f, 0f);

                    list.Add(new IceParticle
                    {
                        Tr = go.transform,
                        Sr = sr,
                        Vel = vel,
                        Spin = UnityEngine.Random.Range(-420f, 420f),
                        Scale = sc,
                        Lifetime = UnityEngine.Random.Range(0.24f, 0.42f),
                        Age = 0f
                    });
                }

                while (list.Count > 0)
                {
                    float dt = Time.deltaTime;
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        IceParticle p = list[i];
                        p.Age += dt;
                        if (p.Age >= p.Lifetime)
                        {
                            if (p.Tr != null) Destroy(p.Tr.gameObject);
                            list.RemoveAt(i);
                            continue;
                        }
                        float t = p.Age / p.Lifetime;
                        p.Vel += new Vector3(0f, -6.5f * dt, 0f);
                        if (p.Tr != null)
                        {
                            p.Tr.localPosition += p.Vel * dt;
                            p.Tr.Rotate(0f, 0f, p.Spin * dt);
                            p.Tr.localScale = Vector3.one * (p.Scale * (1f - t * 0.7f));
                        }
                        if (p.Sr != null)
                        {
                            Color c = p.Sr.color;
                            c.a = 1f - t * t;
                            p.Sr.color = c;
                        }
                        list[i] = p;
                    }
                    yield return null;
                }

                Destroy(gameObject);
            }
        }
    }
}
