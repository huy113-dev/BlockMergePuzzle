using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BlockMergePuzzle.Core;
using BlockMergePuzzle.Utils;

namespace BlockMergePuzzle.Gameplay
{
    [ExecuteAlways]
    public class PuzzlePiece : MonoBehaviour
    {
        [field: SerializeField] public PieceColor PieceColor { get; private set; }
        [field: SerializeField] public PieceShape Shape { get; private set; }
        [field: SerializeField] public int Value { get; private set; }
        [field: Tooltip("Giá trị số trên lớp băng (0 = không đóng băng; > 0 = số khối khác cần thoát cổng để phá băng).")]
        [field: SerializeField] public int IceCount { get; private set; }
        [field: SerializeField] public MoveAxisConstraint MoveAxis { get; private set; } = MoveAxisConstraint.None;
        [field: SerializeField] public bool IsStone { get; private set; } = false;

        public bool IsFrozen => !IsStone && IceCount > 0;

        [field: SerializeField] public Vector2Int GridOrigin { get; private set; }
        [field: SerializeField] public List<Vector2Int> ShapeOffsets { get; private set; } = new List<Vector2Int>();
        [SerializeField] private Vector2 _cellSize;
        public List<Vector2Int> OccupiedCells => GetOccupiedCellsForOrigin(GridOrigin);

        public bool IsSliding { get; private set; }
        public bool IsEscaping { get; private set; }

        private Transform _visualRoot;
        private Transform _iceOverlayRoot;
        private Transform _axisOverlayRoot;
        private SpriteRenderer _iceRenderer;
        private List<TextMesh> _iceTextLayers = new List<TextMesh>();
        private string _lastSyncedIceString = "";
        private List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
        private List<SpriteRenderer> _axisRenderers = new List<SpriteRenderer>();
        private List<TextMesh> _textLayers = new List<TextMesh>();
        private List<MeshRenderer> _textMeshLayers = new List<MeshRenderer>();
        private TextMesh _numberLabel;
        private MeshRenderer _numberMesh;
        private List<Collider2D> _colliders = new List<Collider2D>();
        private int _baseSortingOrder = 10;
        private Coroutine _activeTween;
        private Coroutine _liftCoroutine;
        private float _currentLiftProgress = 0f;

        public string ColorDisplayName => GameConfig.GetColorNameVietnamese(PieceColor);

        private void Awake()
        {
            if (ShapeOffsets == null || ShapeOffsets.Count == 0)
            {
                SetupShapeOffsets(Shape);
            }

            EnsureVisualReferences();
            SyncIceCountFromChildTextIfEdited();
            _lastSyncedIceString = IceCount.ToString();
            RefreshIceStateVisuals();
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                SyncIceCountFromChildTextIfEdited();
            }
#endif
        }

        private void SyncIceCountFromChildTextIfEdited()
        {
            if (_iceOverlayRoot == null)
            {
                if (_visualRoot == null) _visualRoot = transform.Find("VisualRoot");
                if (_visualRoot != null) _iceOverlayRoot = _visualRoot.Find("IceOverlayRoot");
            }
            if (_iceOverlayRoot == null) return;

            if (_iceTextLayers == null || _iceTextLayers.Count == 0)
            {
                _iceTextLayers = new List<TextMesh>(_iceOverlayRoot.GetComponentsInChildren<TextMesh>(true));
            }
            if (_iceTextLayers.Count == 0) return;

            if (string.IsNullOrEmpty(_lastSyncedIceString))
            {
                _lastSyncedIceString = IceCount.ToString();
            }

            for (int i = 0; i < _iceTextLayers.Count; i++)
            {
                TextMesh tm = _iceTextLayers[i];
                if (tm != null && tm.text != _lastSyncedIceString)
                {
                    string raw = tm.text != null ? tm.text.Trim() : "";
                    if (int.TryParse(raw, out int parsedIce) && parsedIce >= 0)
                    {
                        IceCount = parsedIce;
                        _lastSyncedIceString = IceCount.ToString();
                        UpdateIceNumberLabels();
                        RefreshIceStateVisuals();
                        LevelManager lm = GetComponentInParent<LevelManager>();
                        if (lm != null && !Application.isPlaying) lm.SyncInspectorIceCountFromPiece(IceCount);
                    }
                    break;
                }
            }
        }

        private void EnsureVisualReferences()
        {
            if (_visualRoot == null)
            {
                _visualRoot = transform.Find("VisualRoot");
            }

            if (_visualRoot != null)
            {
                _iceOverlayRoot = _visualRoot.Find("IceOverlayRoot");
                if (_iceOverlayRoot != null)
                {
                    Transform iceSpriteTr = _iceOverlayRoot.Find("IceBlockSprite");
                    if (iceSpriteTr != null) _iceRenderer = iceSpriteTr.GetComponent<SpriteRenderer>();
                    _iceTextLayers = new List<TextMesh>(_iceOverlayRoot.GetComponentsInChildren<TextMesh>(true));
                }

                _axisOverlayRoot = _visualRoot.Find("AxisOverlayRoot");
                if (_axisOverlayRoot != null && (_axisRenderers == null || _axisRenderers.Count == 0))
                {
                    _axisRenderers = new List<SpriteRenderer>(_axisOverlayRoot.GetComponentsInChildren<SpriteRenderer>(true));
                }

                if (_renderers == null || _renderers.Count == 0)
                {
                    _renderers = new List<SpriteRenderer>();
                    foreach (var sr in _visualRoot.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        if (_iceOverlayRoot != null && sr.transform.IsChildOf(_iceOverlayRoot)) continue;
                        if (_axisOverlayRoot != null && sr.transform.IsChildOf(_axisOverlayRoot)) continue;
                        _renderers.Add(sr);
                    }
                }

                if (_textLayers == null || _textLayers.Count == 0)
                {
                    _textLayers = new List<TextMesh>();
                    _textMeshLayers = new List<MeshRenderer>();
                    string[] layerNames = new[] { "NumberCarveHighlight", "NumberCarveShadow", "NumberCarveDepth", "NumberLabel", "NumberShadow" };
                    foreach (var n in layerNames)
                    {
                        Transform t = _visualRoot.Find(n);
                        if (t != null)
                        {
                            var tm = t.GetComponent<TextMesh>();
                            var mr = t.GetComponent<MeshRenderer>();
                            if (tm != null && !_textLayers.Contains(tm)) _textLayers.Add(tm);
                            if (mr != null && !_textMeshLayers.Contains(mr)) _textMeshLayers.Add(mr);
                            if (n == "NumberLabel") { _numberLabel = tm; _numberMesh = mr; }
                        }
                    }
                }
            }
        }

        public static PuzzlePiece Create(
            PieceColor pieceColor,
            PieceShape shape,
            int value,
            Vector2Int origin,
            Vector3 worldPos,
            Transform parent,
            Vector2? customCellSize = null)
        {
            GameObject go = new GameObject($"Piece_{pieceColor}_{shape}_{value}");
            go.transform.SetParent(parent);
            go.transform.position = worldPos;

            PuzzlePiece piece = go.AddComponent<PuzzlePiece>();
            piece.Initialize(pieceColor, shape, value, origin, worldPos, customCellSize);
            return piece;
        }

        private void Initialize(PieceColor pieceColor, PieceShape shape, int value, Vector2Int origin, Vector3 worldPos, Vector2? customCellSize = null)
        {
            PieceColor = pieceColor;
            Shape = shape;
            Value = value;
            GridOrigin = origin;
            SetupShapeOffsets(shape);

            _visualRoot = new GameObject("VisualRoot").transform;
            _visualRoot.SetParent(transform, false);

            Vector2 cellSize = customCellSize ?? new Vector2(GameConfig.CellWidth, GameConfig.CellHeight);
            _cellSize = cellSize;
            BuildVisuals(cellSize);
            BuildColliders(cellSize);
            BuildNumberLabel();
            if (MoveAxis != MoveAxisConstraint.None && !IsStone) BuildAxisOverlay();
        }

        public void SetShape(PieceShape newShape)
        {
            if (Shape == newShape) return;
            Shape = newShape;
            RebuildAllGeometry();
        }

        private void RebuildAllGeometry()
        {
            SetupShapeOffsets(Shape);

            EnsureVisualReferences();
            Vector2 cellSize = (_cellSize.x > 0.01f && _cellSize.y > 0.01f)
                ? _cellSize
                : new Vector2(
                    LevelManager.Instance != null ? LevelManager.Instance.CurrentCellWidth : GameConfig.CellWidth,
                    LevelManager.Instance != null ? LevelManager.Instance.CurrentCellHeight : GameConfig.CellHeight);
            _cellSize = cellSize;

            if (_visualRoot != null)
            {
                for (int i = _visualRoot.childCount - 1; i >= 0; i--)
                {
                    if (Application.isPlaying) Destroy(_visualRoot.GetChild(i).gameObject);
                    else DestroyImmediate(_visualRoot.GetChild(i).gameObject);
                }
            }
            _renderers.Clear();
            _axisRenderers.Clear();
            _textLayers.Clear();
            _textMeshLayers.Clear();
            _iceOverlayRoot = null;
            _axisOverlayRoot = null;
            _iceTextLayers.Clear();

            foreach (var col in GetComponents<Collider2D>())
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            _colliders.Clear();

            BuildVisuals(cellSize);
            BuildColliders(cellSize);
            BuildNumberLabel();
            if (IceCount > 0 && !IsStone) BuildIceOverlay();
            if (MoveAxis != MoveAxisConstraint.None && !IsStone) BuildAxisOverlay();
            RefreshIceStateVisuals();
        }

        private void SetupShapeOffsets(PieceShape shape)
        {
            ShapeOffsets.Clear();
            ShapeOffsets.AddRange(GameConfig.GetShapeOffsets(shape));
        }

        public List<Vector2Int> GetOccupiedCellsForOrigin(Vector2Int origin)
        {
            List<Vector2Int> cells = new List<Vector2Int>(ShapeOffsets.Count);
            foreach (var off in ShapeOffsets)
            {
                cells.Add(origin + off);
            }
            return cells;
        }

        public void FillOccupiedCellsForOrigin(Vector2Int origin, List<Vector2Int> buffer)
        {
            buffer.Clear();
            for (int i = 0; i < ShapeOffsets.Count; i++)
            {
                buffer.Add(origin + ShapeOffsets[i]);
            }
        }

        private Vector3 GetOffsetLocalCenter(Vector2Int cellOffset, Vector2 cellSize)
        {
            Vector2Int b = GameConfig.GetShapeBoundingSize(Shape);
            float centerX = (b.x - 1) * 0.5f;
            float centerY = (b.y - 1) * 0.5f;
            float cw = cellSize.x > 0.01f ? cellSize.x : GameConfig.CellWidth;
            float ch = cellSize.y > 0.01f ? cellSize.y : GameConfig.CellHeight;
            return new Vector3((cellOffset.x - centerX) * cw, -(cellOffset.y - centerY) * ch, 0f);
        }

        private void BuildVisuals(Vector2 cellSize)
        {
            float cw = cellSize.x;
            float ch = cellSize.y;

            if (IsStone)
            {
                Sprite stoneSprite = SpriteGenerator.GetStoneObstacleSprite();
                bool isRect = Shape == PieceShape.Single_1x1 || Shape == PieceShape.Vertical_1x2 ||
                              Shape == PieceShape.Horizontal_2x1 || Shape == PieceShape.Square_2x2 ||
                              Shape == PieceShape.Vertical_1x3 || Shape == PieceShape.Horizontal_3x1;
                if (isRect)
                {
                    CreateSubRenderer($"Cell_{Shape}_Stone", stoneSprite, Vector3.zero, GetShapeVisualSize(cellSize));
                }
                else
                {
                    for (int i = 0; i < ShapeOffsets.Count; i++)
                    {
                        CreateSubRenderer($"StoneCell_{i}", stoneSprite, GetOffsetLocalCenter(ShapeOffsets[i], cellSize), new Vector2(cw * 0.96f, ch * 0.96f));
                    }
                }
                return;
            }

            Sprite sprite = GemSpriteManager.GetPieceSprite(PieceColor, Shape);
            string subName;
            switch (Shape)
            {
                case PieceShape.Single_1x1: subName = "Cell_1x1"; break;
                case PieceShape.Vertical_1x2: subName = "Cell_1x2"; break;
                case PieceShape.Horizontal_2x1: subName = "Cell_2x1"; break;
                case PieceShape.ShapeL_TopRight: subName = "ShapeL_TopRight"; break;
                case PieceShape.ShapeL_TopLeft: subName = "ShapeL_TopLeft"; break;
                case PieceShape.ShapeL_BottomLeft: subName = "ShapeL_BottomLeft"; break;
                case PieceShape.Square_2x2: subName = "Cell_2x2"; break;
                case PieceShape.Cross_3x3: subName = "Cell_Cross_3x3"; break;
                default: subName = $"Cell_{Shape}"; break;
            }
            CreateSubRenderer(subName, sprite, Vector3.zero, GetShapeVisualSize(cellSize));
        }

        private SpriteRenderer CreateSubRenderer(string subName, Sprite sprite, Vector3 localPos, Vector2 targetSize)
        {
            GameObject subObj = new GameObject(subName);
            subObj.transform.SetParent(_visualRoot, false);
            subObj.transform.localPosition = localPos;

            SpriteRenderer sr = subObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = _baseSortingOrder;

            // Only tint uncolored procedural sprites; pre-colored assets (Vector*, Group*, gem_*, block_*) stay true to artwork
            bool isPreColored = IsStone || (sprite != null &&
                (sprite.name.StartsWith("Vector") || sprite.name.StartsWith("Group") || sprite.name.StartsWith("gem_") || sprite.name.StartsWith("block_")));
            sr.color = isPreColored ? UnityEngine.Color.white : GameConfig.GetColorRGB(PieceColor);

            if (sprite != null && sprite.rect.width > 0 && sprite.rect.height > 0)
            {
                float nativeW = sprite.rect.width / sprite.pixelsPerUnit;
                float nativeH = sprite.rect.height / sprite.pixelsPerUnit;
                subObj.transform.localScale = new Vector3(targetSize.x / nativeW, targetSize.y / nativeH, 1f);
            }

            _renderers.Add(sr);
            return sr;
        }

        private void BuildColliders(Vector2 cellSize)
        {
            float cw = cellSize.x;
            float ch = cellSize.y;

            switch (Shape)
            {
                case PieceShape.Single_1x1:
                case PieceShape.Vertical_1x2:
                case PieceShape.Horizontal_2x1:
                case PieceShape.Square_2x2:
                case PieceShape.Vertical_1x3:
                case PieceShape.Horizontal_3x1:
                    BoxCollider2D boxRect = gameObject.AddComponent<BoxCollider2D>();
                    boxRect.size = GetShapeVisualSize(cellSize);
                    _colliders.Add(boxRect);
                    break;

                case PieceShape.ShapeL_TopRight:
                    BoxCollider2D boxTop = gameObject.AddComponent<BoxCollider2D>();
                    boxTop.offset = new Vector2(0f, ch * 0.5f);
                    boxTop.size = new Vector2(cw * 1.96f, ch * 0.96f);
                    _colliders.Add(boxTop);

                    BoxCollider2D boxBR = gameObject.AddComponent<BoxCollider2D>();
                    boxBR.offset = new Vector2(cw * 0.5f, -ch * 0.5f);
                    boxBR.size = new Vector2(cw * 0.96f, ch * 0.96f);
                    _colliders.Add(boxBR);
                    break;

                case PieceShape.ShapeL_TopLeft:
                    BoxCollider2D boxTopL = gameObject.AddComponent<BoxCollider2D>();
                    boxTopL.offset = new Vector2(0f, ch * 0.5f);
                    boxTopL.size = new Vector2(cw * 1.96f, ch * 0.96f);
                    _colliders.Add(boxTopL);

                    BoxCollider2D boxBL = gameObject.AddComponent<BoxCollider2D>();
                    boxBL.offset = new Vector2(-cw * 0.5f, -ch * 0.5f);
                    boxBL.size = new Vector2(cw * 0.96f, ch * 0.96f);
                    _colliders.Add(boxBL);
                    break;

                case PieceShape.ShapeL_BottomLeft:
                    BoxCollider2D boxTL = gameObject.AddComponent<BoxCollider2D>();
                    boxTL.offset = new Vector2(-cw * 0.5f, ch * 0.5f);
                    boxTL.size = new Vector2(cw * 0.96f, ch * 0.96f);
                    _colliders.Add(boxTL);

                    BoxCollider2D boxBot = gameObject.AddComponent<BoxCollider2D>();
                    boxBot.offset = new Vector2(0f, -ch * 0.5f);
                    boxBot.size = new Vector2(cw * 1.96f, ch * 0.96f);
                    _colliders.Add(boxBot);
                    break;

                case PieceShape.ShapeL_BottomRight:
                    BoxCollider2D boxTR = gameObject.AddComponent<BoxCollider2D>();
                    boxTR.offset = new Vector2(cw * 0.5f, ch * 0.5f);
                    boxTR.size = new Vector2(cw * 0.96f, ch * 0.96f);
                    _colliders.Add(boxTR);

                    BoxCollider2D boxBotR = gameObject.AddComponent<BoxCollider2D>();
                    boxBotR.offset = new Vector2(0f, -ch * 0.5f);
                    boxBotR.size = new Vector2(cw * 1.96f, ch * 0.96f);
                    _colliders.Add(boxBotR);
                    break;

                case PieceShape.ShapeT_Up:
                    BoxCollider2D tUpStem = gameObject.AddComponent<BoxCollider2D>();
                    tUpStem.offset = new Vector2(0f, ch * 0.5f);
                    tUpStem.size = new Vector2(cw * 0.96f, ch * 0.96f);
                    _colliders.Add(tUpStem);

                    BoxCollider2D tUpBar = gameObject.AddComponent<BoxCollider2D>();
                    tUpBar.offset = new Vector2(0f, -ch * 0.5f);
                    tUpBar.size = new Vector2(cw * 2.96f, ch * 0.96f);
                    _colliders.Add(tUpBar);
                    break;

                case PieceShape.ShapeT_Down:
                    BoxCollider2D tDownBar = gameObject.AddComponent<BoxCollider2D>();
                    tDownBar.offset = new Vector2(0f, ch * 0.5f);
                    tDownBar.size = new Vector2(cw * 2.96f, ch * 0.96f);
                    _colliders.Add(tDownBar);

                    BoxCollider2D tDownStem = gameObject.AddComponent<BoxCollider2D>();
                    tDownStem.offset = new Vector2(0f, -ch * 0.5f);
                    tDownStem.size = new Vector2(cw * 0.96f, ch * 0.96f);
                    _colliders.Add(tDownStem);
                    break;

                case PieceShape.ShapeT_Left:
                    BoxCollider2D tLeftStem = gameObject.AddComponent<BoxCollider2D>();
                    tLeftStem.offset = new Vector2(-cw * 0.5f, 0f);
                    tLeftStem.size = new Vector2(cw * 0.96f, ch * 0.96f);
                    _colliders.Add(tLeftStem);

                    BoxCollider2D tLeftBar = gameObject.AddComponent<BoxCollider2D>();
                    tLeftBar.offset = new Vector2(cw * 0.5f, 0f);
                    tLeftBar.size = new Vector2(cw * 0.96f, ch * 2.96f);
                    _colliders.Add(tLeftBar);
                    break;

                case PieceShape.ShapeT_Right:
                    BoxCollider2D tRightBar = gameObject.AddComponent<BoxCollider2D>();
                    tRightBar.offset = new Vector2(-cw * 0.5f, 0f);
                    tRightBar.size = new Vector2(cw * 0.96f, ch * 2.96f);
                    _colliders.Add(tRightBar);

                    BoxCollider2D tRightStem = gameObject.AddComponent<BoxCollider2D>();
                    tRightStem.offset = new Vector2(cw * 0.5f, 0f);
                    tRightStem.size = new Vector2(cw * 0.96f, ch * 0.96f);
                    _colliders.Add(tRightStem);
                    break;

                case PieceShape.Cross_3x3:
                    BoxCollider2D boxCrossH = gameObject.AddComponent<BoxCollider2D>();
                    boxCrossH.offset = Vector2.zero;
                    boxCrossH.size = new Vector2(cw * 2.96f, ch * 0.96f);
                    _colliders.Add(boxCrossH);

                    BoxCollider2D boxCrossV = gameObject.AddComponent<BoxCollider2D>();
                    boxCrossV.offset = Vector2.zero;
                    boxCrossV.size = new Vector2(cw * 0.96f, ch * 2.96f);
                    _colliders.Add(boxCrossV);
                    break;
            }
        }

        private static UnityEngine.Color GetStoneSurfaceColor(PieceColor color)
        {
            switch (color)
            {
                case PieceColor.Red:    return new UnityEngine.Color(0.855f, 0.180f, 0.204f);
                case PieceColor.Pink:   return new UnityEngine.Color(0.859f, 0.192f, 0.573f);
                case PieceColor.Green:  return new UnityEngine.Color(0.306f, 0.694f, 0.176f);
                case PieceColor.Yellow: return new UnityEngine.Color(0.980f, 0.733f, 0.224f);
                case PieceColor.Orange: return new UnityEngine.Color(0.980f, 0.443f, 0.031f);
                case PieceColor.Blue:   return new UnityEngine.Color(0.020f, 0.561f, 0.937f);
                case PieceColor.Purple: return new UnityEngine.Color(0.537f, 0.216f, 0.980f);
                default:                return GameConfig.GetColorRGB(color);
            }
        }

        private TextMesh CreateDigitLayer(string layerName, Vector3 localPos, int fontSize, float charSize, UnityEngine.Color color, int sortOrder)
        {
            GameObject obj = new GameObject(layerName);
            obj.transform.SetParent(_visualRoot, false);
            obj.transform.localPosition = localPos;

            TextMesh tm = obj.AddComponent<TextMesh>();
            tm.text = Value.ToString();
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;

            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            mr.sortingOrder = sortOrder;

            _textLayers.Add(tm);
            _textMeshLayers.Add(mr);
            return tm;
        }

        private Vector3 GetDigitLocalOffset(Vector2 cellSize)
        {
            float cw = cellSize.x > 0.01f ? cellSize.x : GameConfig.CellWidth;
            float ch = cellSize.y > 0.01f ? cellSize.y : GameConfig.CellHeight;

            switch (Shape)
            {
                case PieceShape.ShapeL_TopRight:    return new Vector3(cw * 0.42f, ch * 0.44f, 0f);
                case PieceShape.ShapeL_TopLeft:     return new Vector3(-cw * 0.42f, ch * 0.44f, 0f);
                case PieceShape.ShapeL_BottomLeft:  return new Vector3(-cw * 0.40f, -ch * 0.45f, 0f);
                case PieceShape.ShapeL_BottomRight: return new Vector3(cw * 0.40f, -ch * 0.45f, 0f);
                case PieceShape.ShapeT_Up:          return new Vector3(0f, -ch * 0.45f, 0f);
                case PieceShape.ShapeT_Down:        return new Vector3(0f, ch * 0.45f, 0f);
                case PieceShape.ShapeT_Left:        return new Vector3(cw * 0.45f, 0f, 0f);
                case PieceShape.ShapeT_Right:       return new Vector3(-cw * 0.45f, 0f, 0f);
                default:                            return Vector3.zero;
            }
        }

        private void BuildNumberLabel()
        {
            _textLayers.Clear();
            _textMeshLayers.Clear();
            if (IsStone) return;

            float ch = _cellSize.y > 0.01f ? _cellSize.y : GameConfig.CellHeight;
            Vector3 textOffset = GetDigitLocalOffset(_cellSize);

            const int fs = 140;
            float cs = ch < 0.85f ? 0.028f : 0.036f;
            UnityEngine.Color stone = GetStoneSurfaceColor(PieceColor);

            // Reversed lighting (top-left light source) creates recessed chiseled-in-stone deboss:
            // 1. Bottom-right specular catchlight lip (light catching lower carved edge)
            UnityEngine.Color rimHighlight = UnityEngine.Color.Lerp(stone, UnityEngine.Color.white, 0.72f);
            rimHighlight.a = 0.90f;
            CreateDigitLayer("NumberCarveHighlight", textOffset + new Vector3(0.016f, -0.019f, -0.02f), fs, cs, rimHighlight, _baseSortingOrder + 1);

            // 2. Top-left deep inner shadow wall (stone lip casts shadow down-right into groove)
            UnityEngine.Color deepShadow = new UnityEngine.Color(stone.r * 0.08f, stone.g * 0.05f, stone.b * 0.09f, 0.96f);
            CreateDigitLayer("NumberCarveShadow", textOffset + new Vector3(-0.015f, 0.018f, -0.04f), fs, cs, deepShadow, _baseSortingOrder + 2);

            // 3. Recessed bevel slope transition
            UnityEngine.Color bevelStep = new UnityEngine.Color(stone.r * 0.28f, stone.g * 0.19f, stone.b * 0.33f, 0.96f);
            CreateDigitLayer("NumberCarveDepth", textOffset + new Vector3(-0.005f, 0.006f, -0.06f), fs, cs, bevelStep, _baseSortingOrder + 3);

            // 4. Deep sunken stone cavity floor
            UnityEngine.Color cavityFloor = new UnityEngine.Color(stone.r * 0.48f, stone.g * 0.34f, stone.b * 0.52f, 0.98f);
            _numberLabel = CreateDigitLayer("NumberLabel", textOffset + new Vector3(0f, 0f, -0.08f), fs, cs, cavityFloor, _baseSortingOrder + 4);
            _numberMesh = _numberLabel.GetComponent<MeshRenderer>();
        }

        public void SetValue(int newValue)
        {
            Value = newValue;
            EnsureVisualReferences();
            if (_textLayers != null)
            {
                for (int i = 0; i < _textLayers.Count; i++)
                {
                    if (_textLayers[i] != null) _textLayers[i].text = Value.ToString();
                }
            }
        }

        private void OnValidate()
        {
            IceCount = Mathf.Max(0, IceCount);
            Value = Mathf.Max(1, Value);

            EnsureVisualReferences();
            if (_visualRoot != null)
            {
                string valStr = Value.ToString();
                string iceStr = IceCount.ToString();
                _lastSyncedIceString = iceStr;

                foreach (var tm in _visualRoot.GetComponentsInChildren<TextMesh>(true))
                {
                    if (tm == null) continue;
                    if (_iceOverlayRoot != null && tm.transform.IsChildOf(_iceOverlayRoot))
                        tm.text = iceStr;
                    else
                        tm.text = valStr;
                }

                RefreshIceStateVisuals();
                LevelManager lm = GetComponentInParent<LevelManager>();
                if (lm != null && !Application.isPlaying) lm.SyncInspectorIceCountFromPiece(IceCount);

#if UNITY_EDITOR
                if (IceCount > 0 && _iceOverlayRoot == null)
                {
                    UnityEditor.EditorApplication.delayCall += () =>
                    {
                        if (this != null && IceCount > 0 && _iceOverlayRoot == null)
                        {
                            SetIceCount(IceCount);
                        }
                    };
                }
#endif
            }
        }

        public void SetIceCount(int iceCount)
        {
            IceCount = IsStone ? 0 : Mathf.Max(0, iceCount);
            _lastSyncedIceString = IceCount.ToString();
            EnsureVisualReferences();

            if (IceCount > 0)
            {
                if (_iceOverlayRoot == null)
                {
                    BuildIceOverlay();
                }
                UpdateIceNumberLabels();
            }

            RefreshIceStateVisuals();
        }

        public void SetMoveAxis(MoveAxisConstraint axis)
        {
            MoveAxis = IsStone ? MoveAxisConstraint.None : axis;
            EnsureVisualReferences();
            BuildAxisOverlay();
            RefreshIceStateVisuals();
        }

        public void SetStone(bool isStone)
        {
            if (IsStone == isStone) return;
            IsStone = isStone;
            if (IsStone)
            {
                IceCount = 0;
                MoveAxis = MoveAxisConstraint.None;
            }
            RebuildAllGeometry();
        }

        private void BuildAxisOverlay()
        {
            if (_visualRoot == null) return;
            Transform existing = _visualRoot.Find("AxisOverlayRoot");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }
            _axisOverlayRoot = null;
            _axisRenderers.Clear();

            if (IsStone || MoveAxis == MoveAxisConstraint.None) return;

            bool horizontal = (MoveAxis == MoveAxisConstraint.HorizontalOnly);
            Sprite arrowSprite = SpriteGenerator.GetAxisArrowSprite(horizontal);
            if (arrowSprite == null) return;

            _axisOverlayRoot = new GameObject("AxisOverlayRoot").transform;
            _axisOverlayRoot.SetParent(_visualRoot, false);

            float cw = _cellSize.x > 0.01f ? _cellSize.x : GameConfig.CellWidth;
            float ch = _cellSize.y > 0.01f ? _cellSize.y : GameConfig.CellHeight;
            Vector3 digitPos = GetDigitLocalOffset(_cellSize);

            Vector3 arrowLocalPos = horizontal
                ? digitPos + new Vector3(0f, -ch * 0.29f, -0.09f)
                : digitPos + new Vector3(cw * 0.29f, 0f, -0.09f);
            Vector2 targetSize = horizontal
                ? new Vector2(cw * 0.56f, ch * 0.24f)
                : new Vector2(cw * 0.24f, ch * 0.56f);

            GameObject arrowObj = new GameObject("AxisArrow");
            arrowObj.transform.SetParent(_axisOverlayRoot, false);
            arrowObj.transform.localPosition = arrowLocalPos;

            SpriteRenderer sr = arrowObj.AddComponent<SpriteRenderer>();
            sr.sprite = arrowSprite;
            sr.sortingOrder = _baseSortingOrder + 5;
            sr.color = new UnityEngine.Color(0.92f, 0.99f, 1.0f, 0.92f);

            float nativeW = arrowSprite.rect.width / arrowSprite.pixelsPerUnit;
            float nativeH = arrowSprite.rect.height / arrowSprite.pixelsPerUnit;
            if (nativeW > 0.001f && nativeH > 0.001f)
            {
                arrowObj.transform.localScale = new Vector3(targetSize.x / nativeW, targetSize.y / nativeH, 1f);
            }
            _axisRenderers.Add(sr);
        }

        private Vector2 GetShapeVisualSize(Vector2 cellSize)
        {
            float cw = cellSize.x > 0.01f ? cellSize.x : GameConfig.CellWidth;
            float ch = cellSize.y > 0.01f ? cellSize.y : GameConfig.CellHeight;
            Vector2Int b = GameConfig.GetShapeBoundingSize(Shape);
            return new Vector2(cw * (b.x - 0.04f), ch * (b.y - 0.04f));
        }

        private void BuildIceOverlay()
        {
            if (_visualRoot == null) return;
            Transform existing = _visualRoot.Find("IceOverlayRoot");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            _iceOverlayRoot = new GameObject("IceOverlayRoot").transform;
            _iceOverlayRoot.SetParent(_visualRoot, false);
            _iceOverlayRoot.localPosition = new Vector3(0f, 0f, -0.10f);

            float cw = _cellSize.x > 0.01f ? _cellSize.x : GameConfig.CellWidth;
            float ch = _cellSize.y > 0.01f ? _cellSize.y : GameConfig.CellHeight;
            Sprite iceSprite = GemSpriteManager.GetIceOverlaySprite();

            bool useSingleOverlay = Shape == PieceShape.Single_1x1 || Shape == PieceShape.Vertical_1x2 ||
                                    Shape == PieceShape.Horizontal_2x1 || Shape == PieceShape.Square_2x2;
            if (useSingleOverlay)
            {
                Vector2 targetSize = GetShapeVisualSize(_cellSize);
                GameObject spriteObj = new GameObject("IceBlockSprite");
                spriteObj.transform.SetParent(_iceOverlayRoot, false);
                spriteObj.transform.localPosition = Vector3.zero;

                _iceRenderer = spriteObj.AddComponent<SpriteRenderer>();
                _iceRenderer.sprite = iceSprite;
                _iceRenderer.sortingOrder = _baseSortingOrder + 6;
                _iceRenderer.color = UnityEngine.Color.white;

                if (iceSprite != null && iceSprite.rect.width > 0 && iceSprite.rect.height > 0)
                {
                    float nativeW = iceSprite.rect.width / iceSprite.pixelsPerUnit;
                    float nativeH = iceSprite.rect.height / iceSprite.pixelsPerUnit;
                    spriteObj.transform.localScale = new Vector3(targetSize.x / nativeW, targetSize.y / nativeH, 1f);
                }
            }
            else
            {
                Vector2 cellTarget = new Vector2(cw * 0.96f, ch * 0.96f);
                for (int i = 0; i < ShapeOffsets.Count; i++)
                {
                    GameObject spriteObj = new GameObject(i == 0 ? "IceBlockSprite" : $"IceBlockSprite_{i}");
                    spriteObj.transform.SetParent(_iceOverlayRoot, false);
                    spriteObj.transform.localPosition = GetOffsetLocalCenter(ShapeOffsets[i], _cellSize);

                    SpriteRenderer sr = spriteObj.AddComponent<SpriteRenderer>();
                    sr.sprite = iceSprite;
                    sr.sortingOrder = _baseSortingOrder + 6;
                    sr.color = UnityEngine.Color.white;
                    if (i == 0) _iceRenderer = sr;

                    if (iceSprite != null && iceSprite.rect.width > 0 && iceSprite.rect.height > 0)
                    {
                        float nativeW = iceSprite.rect.width / iceSprite.pixelsPerUnit;
                        float nativeH = iceSprite.rect.height / iceSprite.pixelsPerUnit;
                        spriteObj.transform.localScale = new Vector3(cellTarget.x / nativeW, cellTarget.y / nativeH, 1f);
                    }
                }
            }

            _iceTextLayers.Clear();
            const int fs = 140;
            bool isLargeShape = (Shape == PieceShape.Square_2x2 || Shape == PieceShape.Cross_3x3);
            float cs = isLargeShape ? 0.070f : 0.046f;
            Vector3 digitAnchor = GetDigitLocalOffset(_cellSize);

            // 1. Soft icy cyan outer glow around digit
            UnityEngine.Color cyanGlow = new UnityEngine.Color(0.35f, 0.92f, 1.00f, 0.56f);
            Vector2[] glowDirs = new Vector2[]
            {
                new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(0f, 1f),
                new Vector2(-0.707f, -0.707f), new Vector2(0.707f, -0.707f),
                new Vector2(-0.707f, 0.707f), new Vector2(0.707f, 0.707f)
            };
            for (int i = 0; i < glowDirs.Length; i++)
            {
                Vector3 off = digitAnchor + new Vector3(glowDirs[i].x * 0.052f, glowDirs[i].y * 0.052f, -0.02f);
                CreateIceDigitLayer($"IceGlow_{i}", off, fs, cs, cyanGlow, _baseSortingOrder + 7);
            }

            // 2. Thick white 3D lower-left/bottom frost extrusion matching reference image
            UnityEngine.Color frostRim = new UnityEngine.Color(0.95f, 0.99f, 1.00f, 1.00f);
            Vector2[] extrudeOffsets = new Vector2[]
            {
                new Vector2(-0.036f, -0.038f),
                new Vector2(-0.018f, -0.042f),
                new Vector2( 0.000f, -0.042f),
                new Vector2( 0.020f, -0.038f),
                new Vector2(-0.040f, -0.018f),
                new Vector2(-0.040f,  0.000f),
                new Vector2(-0.032f,  0.018f)
            };
            for (int i = 0; i < extrudeOffsets.Length; i++)
            {
                Vector3 off = digitAnchor + new Vector3(extrudeOffsets[i].x, extrudeOffsets[i].y, -0.04f);
                CreateIceDigitLayer($"IceExtrude_{i}", off, fs, cs, frostRim, _baseSortingOrder + 8);
            }

            // 3. Crisp thick pure-white outline surrounding the blue number
            UnityEngine.Color pureWhite = UnityEngine.Color.white;
            int ringSteps = 16;
            float outlineRadius = 0.031f;
            for (int i = 0; i < ringSteps; i++)
            {
                float ang = (i * Mathf.PI * 2f) / ringSteps;
                Vector3 off = digitAnchor + new Vector3(Mathf.Cos(ang) * outlineRadius, Mathf.Sin(ang) * outlineRadius, -0.06f);
                CreateIceDigitLayer($"IceOutline_{i}", off, fs, cs, pureWhite, _baseSortingOrder + 9);
            }

            // 4. Vibrant royal-blue main digit face (#0358FA)
            UnityEngine.Color royalBlue = new UnityEngine.Color(0.015f, 0.345f, 0.980f, 1.00f);
            CreateIceDigitLayer("IceNumberFace", digitAnchor + new Vector3(0f, 0f, -0.08f), fs, cs, royalBlue, _baseSortingOrder + 10);
        }

        private TextMesh CreateIceDigitLayer(string layerName, Vector3 localPos, int fontSize, float charSize, UnityEngine.Color color, int sortOrder)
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
            _lastSyncedIceString = s;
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

            // Hide underlying block and its carved number while encased in ice ("block ẩn bên trong")
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Count; i++)
                {
                    if (_renderers[i] != null) _renderers[i].enabled = !frozen;
                }
            }
            if (_textMeshLayers != null)
            {
                for (int i = 0; i < _textMeshLayers.Count; i++)
                {
                    if (_textMeshLayers[i] != null) _textMeshLayers[i].enabled = !frozen && !IsStone;
                }
            }
            if (_axisOverlayRoot != null)
            {
                _axisOverlayRoot.gameObject.SetActive(!frozen && !IsStone && MoveAxis != MoveAxisConstraint.None);
            }
        }

        public void DecrementIceCount()
        {
            if (!IsFrozen) return;
            EnsureVisualReferences();

            IceCount = Mathf.Max(0, IceCount - 1);
            if (IceCount > 0)
            {
                Audio.SoundManager.Instance?.PlayIceFracture();
                UpdateIceNumberLabels();
                if (gameObject.activeInHierarchy)
                {
                    StartCoroutine(CoIceCrackPulse());
                }
            }
            else
            {
                Audio.SoundManager.Instance?.PlayIceCrack(1.0f, 1.0f);
                if (gameObject.activeInHierarchy)
                {
                    StartCoroutine(CoShatterIce());
                }
                else
                {
                    RefreshIceStateVisuals();
                    LevelManager lm = GetComponentInParent<LevelManager>();
                    if (lm != null && !Application.isPlaying) lm.SyncInspectorIceCountFromPiece(IceCount);
                }
            }
        }

        public void PlayFrozenShake()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_activeTween != null) StopCoroutine(_activeTween);
            _activeTween = StartCoroutine(CoFrozenShake());
        }

        private IEnumerator CoFrozenShake()
        {
            EnsureVisualReferences();
            Vector3 baseLocalPos = Vector3.zero;
            float duration = 0.24f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float damper = 1f - t;
                float offsetX = Mathf.Sin(t * Mathf.PI * 5f) * 0.085f * damper;
                if (_visualRoot != null)
                {
                    _visualRoot.localPosition = new Vector3(offsetX, 0f, 0f);
                }
                yield return null;
            }

            if (_visualRoot != null) _visualRoot.localPosition = baseLocalPos;
            _activeTween = null;
        }

        private IEnumerator CoIceCrackPulse()
        {
            SpawnIceShardsVFX(10, 0.7f);
            if (_iceOverlayRoot == null) yield break;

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
        }

        private IEnumerator CoShatterIce()
        {
            // Reveal hidden block inside immediately as the ice shell bursts apart
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Count; i++)
                    if (_renderers[i] != null) _renderers[i].enabled = true;
            }
            if (_textMeshLayers != null)
            {
                for (int i = 0; i < _textMeshLayers.Count; i++)
                    if (_textMeshLayers[i] != null) _textMeshLayers[i].enabled = true;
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
                if (_iceRenderer != null)
                {
                    UnityEngine.Color c = _iceRenderer.color;
                    c.a = 1f - t;
                    _iceRenderer.color = c;
                }
                if (_iceTextLayers != null)
                {
                    for (int i = 0; i < _iceTextLayers.Count; i++)
                    {
                        if (_iceTextLayers[i] != null)
                        {
                            UnityEngine.Color tc = _iceTextLayers[i].color;
                            tc.a = (1f - t);
                            _iceTextLayers[i].color = tc;
                        }
                    }
                }
                if (_visualRoot != null)
                {
                    float pop = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f;
                    _visualRoot.localScale = Vector3.one * pop;
                }

                yield return null;
            }

            if (_visualRoot != null) _visualRoot.localScale = Vector3.one;
            if (_iceOverlayRoot != null)
            {
                _iceOverlayRoot.localScale = Vector3.one;
                _iceOverlayRoot.gameObject.SetActive(false);
            }
        }

        private void SpawnIceShardsVFX(int count, float intensity)
        {
            GameObject vfx = new GameObject("IceShatterVFX");
            vfx.transform.position = transform.position + new Vector3(0f, 0f, -0.5f);
            IceShatterVfxRunner runner = vfx.AddComponent<IceShatterVfxRunner>();
            runner.Play(count, intensity);
        }

        private class IceShatterVfxRunner : MonoBehaviour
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
                        ? new UnityEngine.Color(0.75f, 0.96f, 1.00f, 0.95f)
                        : new UnityEngine.Color(0.42f, 0.72f, 0.98f, 0.95f);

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
                            UnityEngine.Color c = p.Sr.color;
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

        public void SetGridOrigin(Vector2Int newOrigin)
        {
            GridOrigin = newOrigin;
        }

        public void SetSortingOrder(int order)
        {
            EnsureVisualReferences();
            for (int i = 0; i < _renderers.Count; i++)
            {
                SpriteRenderer r = _renderers[i];
                if (r == null) continue;
                string n = r.gameObject.name;
                if (n.StartsWith("Shadow25D")) r.sortingOrder = order - 4;
                else if (n.StartsWith("Depth25D_")) r.sortingOrder = order - 2;
                else if (n.StartsWith("Specular25D")) r.sortingOrder = order + 1;
                else r.sortingOrder = order;
            }
            if (_textMeshLayers != null)
            {
                for (int i = 0; i < _textMeshLayers.Count; i++)
                {
                    if (_textMeshLayers[i] != null) _textMeshLayers[i].sortingOrder = order + 2 + i;
                }
            }
            if (_axisRenderers != null)
            {
                for (int i = 0; i < _axisRenderers.Count; i++)
                {
                    if (_axisRenderers[i] != null) _axisRenderers[i].sortingOrder = order + 5;
                }
            }
        }

        public void Apply25DBlockExtrusion()
        {
            EnsureVisualReferences();
            if (_visualRoot == null || _renderers == null || _renderers.Count == 0) return;

            SpriteRenderer mainSr = null;
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] != null && _renderers[i].gameObject.name.StartsWith("Cell_") || (_renderers[i] != null && _renderers[i].gameObject.name.StartsWith("ShapeL_")))
                {
                    mainSr = _renderers[i];
                    break;
                }
            }
            if (mainSr == null) mainSr = _renderers[0];
            if (mainSr == null || mainSr.sprite == null) return;

            // Clean any previous 2.5D layers
            for (int i = _visualRoot.childCount - 1; i >= 0; i--)
            {
                Transform c = _visualRoot.GetChild(i);
                if (c.name.StartsWith("Shadow25D") || c.name.StartsWith("Depth25D_") || c.name.StartsWith("Specular25D"))
                {
                    if (Application.isPlaying) Destroy(c.gameObject);
                    else DestroyImmediate(c.gameObject);
                }
            }

            Sprite sp = mainSr.sprite;
            Vector3 mainScale = mainSr.transform.localScale;
            UnityEngine.Color baseStone = GetStoneSurfaceColor(PieceColor);

            // Elevate top face slightly so front 3D bevel wall is visible in cell socket
            Vector3 topFaceOffset = new Vector3(0f, 0.055f, -0.06f);
            mainSr.transform.localPosition = topFaceOffset;

            // 1. Deep floor drop shadow inside cell socket
            GameObject shadowObj = new GameObject("Shadow25D");
            shadowObj.transform.SetParent(_visualRoot, false);
            shadowObj.transform.localPosition = new Vector3(0.025f, -0.115f, 0.02f);
            shadowObj.transform.localScale = new Vector3(mainScale.x * 1.03f, mainScale.y * 1.02f, 1f);
            SpriteRenderer shadowSr = shadowObj.AddComponent<SpriteRenderer>();
            shadowSr.sprite = sp;
            shadowSr.color = new UnityEngine.Color(0.02f, 0.02f, 0.06f, 0.72f);
            shadowSr.sortingOrder = _baseSortingOrder - 4;
            _renderers.Add(shadowSr);

            // 2. Stacked 2.5D front-side crystal extrusion wall (6 slices from bottom to top face)
            int steps = 6;
            for (int s = steps; s >= 1; s--)
            {
                float t = (float)s / steps; // 1 = bottom-most edge, 0 = top face
                GameObject sliceObj = new GameObject($"Depth25D_{s}");
                sliceObj.transform.SetParent(_visualRoot, false);
                float yPos = Mathf.Lerp(topFaceOffset.y, -0.070f, t);
                float zPos = Mathf.Lerp(topFaceOffset.z, -0.01f, t);
                sliceObj.transform.localPosition = new Vector3(0f, yPos, zPos);
                sliceObj.transform.localScale = mainScale;

                SpriteRenderer sliceSr = sliceObj.AddComponent<SpriteRenderer>();
                sliceSr.sprite = sp;
                float shade = Mathf.Lerp(0.68f, 0.34f, t);
                sliceSr.color = new UnityEngine.Color(
                    Mathf.Clamp01(baseStone.r * shade + 0.05f),
                    Mathf.Clamp01(baseStone.g * shade + 0.05f),
                    Mathf.Clamp01(baseStone.b * shade + 0.08f),
                    1.0f);
                sliceSr.sortingOrder = _baseSortingOrder - 2;
                _renderers.Add(sliceSr);
            }

            // Shift carved digit layers along with elevated top face
            string[] layerNames = new[] { "NumberCarveHighlight", "NumberCarveShadow", "NumberCarveDepth", "NumberLabel", "NumberShadow" };
            foreach (var n in layerNames)
            {
                Transform t = _visualRoot.Find(n);
                if (t != null)
                {
                    t.localPosition += new Vector3(0f, 0.055f, -0.06f);
                }
            }

            Update25DPerspectiveScale();
        }

        public void Update25DPerspectiveScale()
        {
            if (LevelManager.Instance != null && LevelManager.Instance.CurrentLevel != LevelId.Level9) return;
            // Match the 2.5D trapezoidal perspective taper of the board (top narrower, bottom wider)
            float wy = transform.position.y;
            float normY = Mathf.Clamp((wy - 0.073f) / 4.2f, -1f, 1f);
            float perspScaleX = Mathf.Lerp(1.045f, 0.905f, (normY + 1f) * 0.5f);
            transform.localScale = new Vector3(perspScaleX, 0.90f, 1f);
        }

        public void SetLifted(bool lifted, bool changeSortingOrder = true)
        {
            if (IsSliding || IsEscaping) return;
            EnsureVisualReferences();
            if (_liftCoroutine != null) StopCoroutine(_liftCoroutine);
            _liftCoroutine = StartCoroutine(CoAnimateLift(lifted, changeSortingOrder));
        }

        public void LockForMerge()
        {
            IsSliding = true;
            if (_liftCoroutine != null)
            {
                StopCoroutine(_liftCoroutine);
                _liftCoroutine = null;
            }
            if (_activeTween != null)
            {
                StopCoroutine(_activeTween);
                _activeTween = null;
            }
        }

        public void SetTilt(float angleZ)
        {
            if (_visualRoot != null)
            {
                _visualRoot.localRotation = Quaternion.Euler(0f, 0f, angleZ);
            }
        }

        private IEnumerator CoAnimateLift(bool lifted, bool changeSortingOrder = true)
        {
            float startProg = _currentLiftProgress;
            float targetProg = lifted ? 1f : 0f;
            float duration = lifted ? 0.08f : 0.09f;
            float elapsed = 0f;

            if (lifted && changeSortingOrder)
            {
                SetSortingOrder(50);
            }

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - t) * (1f - t);
                _currentLiftProgress = Mathf.Lerp(startProg, targetProg, ease);
                ApplyLiftVisuals(_currentLiftProgress);
                yield return null;
            }

            _currentLiftProgress = targetProg;
            ApplyLiftVisuals(_currentLiftProgress);

            if (!lifted && !IsSliding && !IsEscaping)
            {
                if (changeSortingOrder) SetSortingOrder(_baseSortingOrder);
                SetTilt(0f);
            }
            _liftCoroutine = null;
        }

        private void ApplyLiftVisuals(float progress)
        {
            if (_visualRoot == null) return;
            float scale = Mathf.Lerp(1.0f, 1.075f, progress);
            _visualRoot.localScale = Vector3.one * scale;
            float yOffset = Mathf.Lerp(0f, 0.08f, progress);
            _visualRoot.localPosition = new Vector3(0f, yOffset, -0.1f * progress);
        }

        public void SlideTo(Vector3 targetWorldPos, Vector2Int newOrigin, float duration, Action onArrival)
        {
            if (_liftCoroutine != null)
            {
                StopCoroutine(_liftCoroutine);
                _liftCoroutine = null;
            }
            if (_activeTween != null) StopCoroutine(_activeTween);
            _activeTween = StartCoroutine(CoSlideTo(targetWorldPos, newOrigin, duration, onArrival));
        }

        public void SlideAndSlamMerge(Vector3 targetWorldPos, Vector2Int targetOrigin, PuzzlePiece targetPiece, Action onImpact, Action onArrival, float approachDuration = 0.12f)
        {
            if (_liftCoroutine != null)
            {
                StopCoroutine(_liftCoroutine);
                _liftCoroutine = null;
            }
            if (_activeTween != null) StopCoroutine(_activeTween);
            _activeTween = StartCoroutine(CoSlideAndSlamMerge(targetWorldPos, targetOrigin, targetPiece, onImpact, onArrival, approachDuration));
        }

        private IEnumerator CoSlideAndSlamMerge(Vector3 targetWorldPos, Vector2Int targetOrigin, PuzzlePiece targetPiece, Action onImpact, Action onArrival, float approachDuration)
        {
            IsSliding = true;
            EnsureVisualReferences();

            SetSortingOrder(65);
            Vector3 startPos = transform.position;
            Vector3 startRootPos = _visualRoot != null ? _visualRoot.localPosition : Vector3.zero;
            Vector3 startRootScale = _visualRoot != null ? _visualRoot.localScale : Vector3.one;
            Quaternion startRot = _visualRoot != null ? _visualRoot.localRotation : Quaternion.identity;

            float dist = Vector3.Distance(startPos, targetWorldPos);
            float approachDur = Mathf.Clamp(approachDuration > 0f ? approachDuration : (dist / 9.5f), 0.05f, 0.14f);
            float elapsed = 0f;

            // Phase 1: Approach target while hovering above
            while (elapsed < approachDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / approachDur);
                float ease = 1f - (1f - t) * (1f - t);

                transform.position = Vector3.Lerp(startPos, targetWorldPos, ease);

                if (_visualRoot != null)
                {
                    float hoverY = Mathf.Lerp(startRootPos.y, 0.24f, ease);
                    float hoverZ = Mathf.Lerp(startRootPos.z, -0.40f, ease);
                    _visualRoot.localPosition = new Vector3(0f, hoverY, hoverZ);
                    _visualRoot.localScale = Vector3.Lerp(startRootScale, Vector3.one * 1.16f, ease);
                    _visualRoot.localRotation = Quaternion.Slerp(startRot, Quaternion.identity, ease);
                }

                yield return null;
            }

            transform.position = targetWorldPos;

            // Phase 2: Slam down onto target block
            float slamDur = 0.065f;
            elapsed = 0f;
            Vector3 targetInitialScale = (targetPiece != null) ? targetPiece.transform.localScale : Vector3.one;

            while (elapsed < slamDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / slamDur);
                float slamEase = t * t;

                if (_visualRoot != null)
                {
                    float y = Mathf.Lerp(0.24f, 0f, slamEase);
                    _visualRoot.localPosition = new Vector3(0f, y, -0.40f * (1f - slamEase));

                    float sx = Mathf.Lerp(1.16f, 1.28f, slamEase);
                    float sy = Mathf.Lerp(1.16f, 0.72f, slamEase);
                    _visualRoot.localScale = new Vector3(sx, sy, 1f);
                }

                if (targetPiece != null)
                {
                    float tx = Mathf.Lerp(targetInitialScale.x, 1.15f, slamEase);
                    float ty = Mathf.Lerp(targetInitialScale.y, 0.35f, slamEase);
                    targetPiece.transform.localScale = new Vector3(tx, ty, 1f);
                }

                yield return null;
            }

            if (_visualRoot != null)
            {
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localScale = new Vector3(1.28f, 0.72f, 1f);
            }

            // Phase 3: Impact callbacks + white silhouette flash
            onImpact?.Invoke();
            StartCoroutine(CoFlashOverlay(0.16f));

            // Phase 4: Elastic rebound back to 1.0
            float reboundDur = 0.22f;
            elapsed = 0f;

            while (elapsed < reboundDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / reboundDur);

                if (_visualRoot != null)
                {
                    float d = Mathf.Cos(t * Mathf.PI * 2.5f) * Mathf.Exp(-t * 3.2f) * (1f - t);
                    float sx = 1.0f + 0.28f * d;
                    float sy = 1.0f - 0.28f * d;
                    _visualRoot.localScale = new Vector3(sx, sy, 1f);
                }

                yield return null;
            }

            if (_visualRoot != null)
            {
                _visualRoot.localScale = Vector3.one;
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localRotation = Quaternion.identity;
            }

            GridOrigin = targetOrigin;
            IsSliding = false;
            _currentLiftProgress = 0f;
            SetSortingOrder(_baseSortingOrder);
            _activeTween = null;

            onArrival?.Invoke();
        }

        public void JumpAndSlamMerge(Vector3 targetWorldPos, Vector2Int targetOrigin, PuzzlePiece targetPiece, Action onImpact, Action onArrival, float jumpDuration = 0.38f)
        {
            if (_liftCoroutine != null)
            {
                StopCoroutine(_liftCoroutine);
                _liftCoroutine = null;
            }
            if (_activeTween != null) StopCoroutine(_activeTween);
            _activeTween = StartCoroutine(CoJumpAndSlamMerge(targetWorldPos, targetOrigin, targetPiece, onImpact, onArrival, jumpDuration));
        }

        private IEnumerator CoJumpAndSlamMerge(Vector3 targetWorldPos, Vector2Int targetOrigin, PuzzlePiece targetPiece, Action onImpact, Action onArrival, float jumpDuration)
        {
            IsSliding = true;
            EnsureVisualReferences();

            SetSortingOrder(85);
            Vector3 startPos = transform.position;
            Vector3 startRootPos = _visualRoot != null ? _visualRoot.localPosition : Vector3.zero;
            Vector3 startRootScale = _visualRoot != null ? _visualRoot.localScale : Vector3.one;
            Quaternion startRot = _visualRoot != null ? _visualRoot.localRotation : Quaternion.identity;

            float dist = Vector3.Distance(startPos, targetWorldPos);
            float arcHeight = Mathf.Clamp(dist * 0.45f, 1.45f, 2.75f);
            float dur = Mathf.Max(0.24f, jumpDuration);
            float tiltTarget = Mathf.Clamp((targetWorldPos.x - startPos.x) * -4f, -14f, 14f);
            float elapsed = 0f;

            // Phase 1: High parabolic magnetic arc over the board to hover above target
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - (1f - t) * (1f - t);

                transform.position = Vector3.Lerp(startPos, targetWorldPos, ease);

                if (_visualRoot != null)
                {
                    float baseHoverY = Mathf.Lerp(startRootPos.y, 0.55f, ease);
                    float arcY = Mathf.Sin(t * Mathf.PI) * arcHeight;
                    float hoverZ = Mathf.Lerp(startRootPos.z, -0.55f, ease);
                    _visualRoot.localPosition = new Vector3(0f, baseHoverY + arcY, hoverZ);

                    float scaleVal = Mathf.Lerp(startRootScale.x, 1.22f, ease) + Mathf.Sin(t * Mathf.PI) * 0.12f;
                    _visualRoot.localScale = Vector3.one * scaleVal;

                    float rotZ = Mathf.Sin(t * Mathf.PI) * tiltTarget;
                    _visualRoot.localRotation = Quaternion.Slerp(startRot, Quaternion.Euler(0f, 0f, rotZ), Mathf.Clamp01(t * 2f));
                }

                yield return null;
            }

            transform.position = targetWorldPos;

            // Phase 2: Fast cubic slam straight down onto target block
            float slamDur = 0.095f;
            elapsed = 0f;
            Vector3 targetInitialScale = (targetPiece != null) ? targetPiece.transform.localScale : Vector3.one;

            while (elapsed < slamDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / slamDur);
                float slamEase = t * t * t;

                if (_visualRoot != null)
                {
                    float y = Mathf.Lerp(0.55f, 0f, slamEase);
                    _visualRoot.localPosition = new Vector3(0f, y, -0.55f * (1f - slamEase));

                    float sx = Mathf.Lerp(1.22f, 1.34f, slamEase);
                    float sy = Mathf.Lerp(1.22f, 0.65f, slamEase);
                    _visualRoot.localScale = new Vector3(sx, sy, 1f);
                    _visualRoot.localRotation = Quaternion.identity;
                }

                if (targetPiece != null)
                {
                    float tx = Mathf.Lerp(targetInitialScale.x, 1.20f, slamEase);
                    float ty = Mathf.Lerp(targetInitialScale.y, 0.28f, slamEase);
                    targetPiece.transform.localScale = new Vector3(tx, ty, 1f);
                }

                yield return null;
            }

            if (_visualRoot != null)
            {
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localScale = new Vector3(1.34f, 0.65f, 1f);
                _visualRoot.localRotation = Quaternion.identity;
            }

            // Phase 3: Impact callback + flash overlay
            onImpact?.Invoke();
            StartCoroutine(CoFlashOverlay(0.18f));

            // Phase 4: Damped elastic rebound back to 1.0
            float reboundDur = 0.24f;
            elapsed = 0f;

            while (elapsed < reboundDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / reboundDur);

                if (_visualRoot != null)
                {
                    float d = Mathf.Cos(t * Mathf.PI * 2.5f) * Mathf.Exp(-t * 3.2f) * (1f - t);
                    float sx = 1.0f + 0.30f * d;
                    float sy = 1.0f - 0.30f * d;
                    _visualRoot.localScale = new Vector3(sx, sy, 1f);
                }

                yield return null;
            }

            if (_visualRoot != null)
            {
                _visualRoot.localScale = Vector3.one;
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localRotation = Quaternion.identity;
            }

            GridOrigin = targetOrigin;
            IsSliding = false;
            _currentLiftProgress = 0f;
            SetSortingOrder(_baseSortingOrder);
            _activeTween = null;

            onArrival?.Invoke();
        }

        public void JumpToGate(Vector3 gateWorldPos, Action onArrival, float jumpDuration = 0.36f)
        {
            if (_liftCoroutine != null)
            {
                StopCoroutine(_liftCoroutine);
                _liftCoroutine = null;
            }
            if (_activeTween != null) StopCoroutine(_activeTween);
            _activeTween = StartCoroutine(CoJumpToGate(gateWorldPos, onArrival, jumpDuration));
        }

        private IEnumerator CoJumpToGate(Vector3 gateWorldPos, Action onArrival, float jumpDuration)
        {
            IsSliding = true;
            EnsureVisualReferences();

            SetSortingOrder(110);
            Vector3 startPos = transform.position;
            Vector3 startRootPos = _visualRoot != null ? _visualRoot.localPosition : Vector3.zero;
            Vector3 startRootScale = _visualRoot != null ? _visualRoot.localScale : Vector3.one;
            Quaternion startRot = _visualRoot != null ? _visualRoot.localRotation : Quaternion.identity;

            float dist = Vector3.Distance(startPos, gateWorldPos);
            float arcHeight = Mathf.Clamp(dist * 0.40f, 1.15f, 2.20f);
            float dur = Mathf.Max(0.22f, jumpDuration);
            float tiltTarget = Mathf.Clamp((gateWorldPos.x - startPos.x) * -3.5f, -12f, 12f);
            float elapsed = 0f;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - (1f - t) * (1f - t);

                transform.position = Vector3.Lerp(startPos, gateWorldPos, ease);

                if (_visualRoot != null)
                {
                    float arcY = Mathf.Sin(t * Mathf.PI) * arcHeight;
                    float hoverY = Mathf.Lerp(startRootPos.y, 0f, ease) + arcY;
                    float hoverZ = Mathf.Lerp(startRootPos.z, -0.45f * Mathf.Sin(t * Mathf.PI), ease);
                    _visualRoot.localPosition = new Vector3(0f, hoverY, hoverZ);

                    float scaleVal = Mathf.Lerp(startRootScale.x, 1.0f, ease) + Mathf.Sin(t * Mathf.PI) * 0.22f;
                    _visualRoot.localScale = Vector3.one * scaleVal;

                    float rotZ = Mathf.Sin(t * Mathf.PI) * tiltTarget;
                    _visualRoot.localRotation = Quaternion.Slerp(startRot, Quaternion.Euler(0f, 0f, rotZ), Mathf.Clamp01(t * 2f));
                }

                yield return null;
            }

            transform.position = gateWorldPos;

            if (_visualRoot != null)
            {
                _visualRoot.localPosition = Vector3.zero;
                _visualRoot.localScale = Vector3.one;
                _visualRoot.localRotation = Quaternion.identity;
            }

            IsSliding = false;
            _currentLiftProgress = 0f;
            _activeTween = null;

            onArrival?.Invoke();
        }

        private static Material _cachedWhiteFlashMat;

        private static Material GetWhiteFlashMaterial()
        {
            if (_cachedWhiteFlashMat != null) return _cachedWhiteFlashMat;
            // ponytail: built-in GUI/Text Shader gives solid white silhouette without custom shader asset
            Shader s = Shader.Find("GUI/Text Shader");
            if (s != null)
            {
                _cachedWhiteFlashMat = new Material(s);
                _cachedWhiteFlashMat.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
            }
            return _cachedWhiteFlashMat;
        }

        private IEnumerator CoFlashOverlay(float duration)
        {
            if (_visualRoot == null) yield break;

            GameObject flashObj = new GameObject("MergeFlashOverlay");
            flashObj.transform.SetParent(_visualRoot, false);
            flashObj.transform.localPosition = Vector3.zero;

            Material flashMat = GetWhiteFlashMaterial();
            List<SpriteRenderer> flashRenderers = new List<SpriteRenderer>();

            foreach (var r in _renderers)
            {
                if (r == null || r.gameObject == null) continue;
                GameObject subFlash = new GameObject("Flash_" + r.name);
                subFlash.transform.SetParent(flashObj.transform, false);
                subFlash.transform.localPosition = r.transform.localPosition;
                subFlash.transform.localScale = r.transform.localScale;
                subFlash.transform.localRotation = r.transform.localRotation;

                SpriteRenderer fsr = subFlash.AddComponent<SpriteRenderer>();
                fsr.sprite = (r.sprite != null && flashMat != null) ? r.sprite : SpriteGenerator.GetBlockSprite();
                if (flashMat != null) fsr.material = flashMat;
                fsr.sortingOrder = 75;
                fsr.color = new UnityEngine.Color(1f, 1f, 1f, 0.88f);
                flashRenderers.Add(fsr);
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float alpha = (1f - t) * 0.88f;

                for (int i = 0; i < flashRenderers.Count; i++)
                {
                    if (flashRenderers[i] != null)
                    {
                        flashRenderers[i].color = new UnityEngine.Color(1f, 1f, 1f, alpha);
                    }
                }

                yield return null;
            }

            Destroy(flashObj);
        }

        private IEnumerator CoSlideTo(Vector3 targetWorldPos, Vector2Int newOrigin, float duration, Action onArrival)
        {
            IsSliding = true;
            SetSortingOrder(40);
            Vector3 startPos = transform.position;
            float startLift = _currentLiftProgress;
            Quaternion startRot = (_visualRoot != null) ? _visualRoot.localRotation : Quaternion.identity;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease out quad: smooth continuation and gentle deceleration into target slot
                float ease = 1f - (1f - t) * (1f - t);
                transform.position = Vector3.Lerp(startPos, targetWorldPos, ease);

                // Smoothly lower lifted block back to board as it slides into place
                _currentLiftProgress = Mathf.Lerp(startLift, 0f, ease);
                ApplyLiftVisuals(_currentLiftProgress);
                if (_visualRoot != null)
                {
                    _visualRoot.localRotation = Quaternion.Slerp(startRot, Quaternion.identity, ease);
                }

                yield return null;
            }

            transform.position = targetWorldPos;
            GridOrigin = newOrigin;
            IsSliding = false;
            _currentLiftProgress = 0f;
            ApplyLiftVisuals(0f);
            SetTilt(0f);
            SetSortingOrder(_baseSortingOrder);
            _activeTween = null;

            onArrival?.Invoke();
        }

        public void Bump(Vector2 direction)
        {
            if (_activeTween != null || IsSliding || IsEscaping) return;
            _activeTween = StartCoroutine(CoBump(direction));
        }

        private IEnumerator CoBump(Vector2 direction)
        {
            Vector3 startPos = transform.position;
            Vector3 bumpTarget = startPos + (Vector3)(direction.normalized * 0.12f);
            float duration = 0.12f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float curve = Mathf.Sin(t * Mathf.PI);
                transform.position = Vector3.Lerp(startPos, bumpTarget, curve);
                yield return null;
            }

            transform.position = startPos;
            _activeTween = null;
        }

        public void PlayMergeEffect()
        {
            StartCoroutine(CoFlashOverlay(0.16f));
        }

        public void PlayEscapeAnimation(Vector2 exitDir, Action onDone)
        {
            IsEscaping = true;
            if (_activeTween != null) StopCoroutine(_activeTween);
            _activeTween = StartCoroutine(CoEscape(exitDir, onDone));
        }

        private IEnumerator CoEscape(Vector2 exitDir, Action onDone)
        {
            EnsureVisualReferences();
            SetSortingOrder(120);

            Vector2 dir = exitDir.sqrMagnitude > 0.001f ? exitDir.normalized : Vector2.up;
            Vector2 perp = new Vector2(-dir.y, dir.x);

            Bounds worldBounds = new Bounds(transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (var r in _renderers)
            {
                if (r != null)
                {
                    if (!hasBounds) { worldBounds = r.bounds; hasBounds = true; }
                    else worldBounds.Encapsulate(r.bounds);
                }
            }

            float halfAlong = hasBounds ? (Mathf.Abs(dir.x) * worldBounds.extents.x + Mathf.Abs(dir.y) * worldBounds.extents.y) : 0.65f;
            float halfPerp = hasBounds ? (Mathf.Abs(perp.x) * worldBounds.extents.x + Mathf.Abs(perp.y) * worldBounds.extents.y) : 0.65f;
            halfAlong = Mathf.Max(halfAlong, 0.45f);
            halfPerp = Mathf.Max(halfPerp, 0.45f);

            Vector3 startPos = transform.position;
            Vector3 gatePlanePos = startPos + (Vector3)(dir * (halfAlong * 0.78f));
            float moveDist = halfAlong * 2.05f + 0.40f;
            Vector3 targetPos = startPos + (Vector3)(dir * moveDist);
            float duration = 0.50f;

            // Load directional voxel dissolve shader
            Shader dissolveShader = Resources.Load<Shader>("Shaders/SpritePortalDissolve") ?? Shader.Find("Custom/SpritePortalDissolve");
            List<Material> tempMats = null;
            if (dissolveShader != null)
            {
                tempMats = new List<Material>(_renderers.Count);
                foreach (var r in _renderers)
                {
                    if (r != null)
                    {
                        Material m = new Material(dissolveShader);
                        m.SetVector("_DissolveDir", new Vector4(dir.x, dir.y, 0f, 0f));
                        m.SetVector("_PlaneOrigin", new Vector4(gatePlanePos.x, gatePlanePos.y, 0f, 0f));
                        m.SetFloat("_EdgeWidth", 0.44f);
                        m.SetColor("_GlowColor", new UnityEngine.Color(0.32f, 0.96f, 1.0f, 1.0f));
                        r.material = m;
                        tempMats.Add(m);
                    }
                }
            }

            // Spawn independent portal curtain & disintegrating shard particles
            GameObject vfxObj = new GameObject("EscapeDisintegrationVFX");
            EscapeVfxRunner vfxRunner = vfxObj.AddComponent<EscapeVfxRunner>();
            vfxRunner.Play(gatePlanePos, dir, perp, halfPerp, GameConfig.GetColorRGB(PieceColor), duration);

            // Cache initial text colors
            UnityEngine.Color[] textInitColors = null;
            if (_textLayers != null && _textLayers.Count > 0)
            {
                textInitColors = new UnityEngine.Color[_textLayers.Count];
                for (int i = 0; i < _textLayers.Count; i++)
                {
                    if (_textLayers[i] != null) textInitColors[i] = _textLayers[i].color;
                }
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = t * (0.45f + 0.55f * t);

                transform.position = Vector3.Lerp(startPos, targetPos, ease);

                if (tempMats == null)
                {
                    // Fallback if custom shader unavailable
                    transform.localScale = Vector3.one * Mathf.Lerp(1.0f, 0.25f, t * t);
                    float alpha = 1f - t;
                    foreach (var r in _renderers)
                    {
                        if (r != null)
                        {
                            UnityEngine.Color c = r.color;
                            c.a = alpha;
                            r.color = c;
                        }
                    }
                }

                // Fade carved digit smoothly as block crosses the portal curtain
                if (_textLayers != null && textInitColors != null)
                {
                    float textAlpha = Mathf.Clamp01(1f - Mathf.Max(0f, t - 0.12f) / 0.42f);
                    for (int i = 0; i < _textLayers.Count; i++)
                    {
                        if (_textLayers[i] != null)
                        {
                            UnityEngine.Color c = textInitColors[i];
                            c.a *= textAlpha;
                            _textLayers[i].color = c;
                        }
                    }
                }

                yield return null;
            }

            if (tempMats != null)
            {
                for (int i = 0; i < tempMats.Count; i++)
                {
                    if (tempMats[i] != null) Destroy(tempMats[i]);
                }
            }

            onDone?.Invoke();
            Destroy(gameObject);
        }

        private class EscapeVfxRunner : MonoBehaviour
        {
            private struct Shard
            {
                public Transform Transform;
                public SpriteRenderer Renderer;
                public UnityEngine.Color BaseColor;
                public Vector3 Velocity;
                public float SpinSpeed;
                public float StartScale;
                public float Age;
                public float Lifetime;
            }

            public void Play(Vector3 planePos, Vector2 dir, Vector2 perp, float halfPerp, UnityEngine.Color gemColor, float dissolveDuration)
            {
                StartCoroutine(CoRun(planePos, dir, perp, halfPerp, gemColor, dissolveDuration));
            }

            private IEnumerator CoRun(Vector3 planePos, Vector2 dir, Vector2 perp, float halfPerp, UnityEngine.Color gemColor, float dissolveDuration)
            {
                Sprite shardSprite = SpriteGenerator.GetShardSprite();
                Sprite sparkSprite = SpriteGenerator.GetCircleSprite();
                Sprite glowSprite = SpriteGenerator.GetRadialGlowSprite();

                UnityEngine.Color cyanPortal = new UnityEngine.Color(0.28f, 0.96f, 1.0f, 1.0f);
                UnityEngine.Color darkFacet = UnityEngine.Color.Lerp(gemColor, new UnityEngine.Color(0.06f, 0.22f, 0.30f, 1f), 0.65f);

                GameObject haloObj = new GameObject("PortalHalo");
                haloObj.transform.SetParent(transform, false);
                haloObj.transform.position = new Vector3(planePos.x, planePos.y, -0.25f);
                haloObj.transform.localScale = Vector3.one * (halfPerp * 2.2f + 0.6f);
                SpriteRenderer haloSr = haloObj.AddComponent<SpriteRenderer>();
                haloSr.sprite = glowSprite;
                haloSr.sortingOrder = 115;
                haloSr.color = new UnityEngine.Color(0.28f, 0.95f, 1.0f, 0.55f);

                List<Shard> shards = new List<Shard>(56);
                float spawnInterval = dissolveDuration / 14f;
                float nextSpawn = 0f;
                float elapsed = 0f;
                float maxTotalDuration = dissolveDuration + 0.50f;

                while (elapsed < maxTotalDuration)
                {
                    float dt = Time.deltaTime;
                    elapsed += dt;

                    // Emit batches of square shards & glowing sparks while block crosses portal line
                    if (elapsed <= dissolveDuration * 0.90f && elapsed >= nextSpawn)
                    {
                        nextSpawn += spawnInterval;
                        int count = 4;
                        for (int i = 0; i < count; i++)
                        {
                            float lat = UnityEngine.Random.Range(-halfPerp * 0.95f, halfPerp * 0.95f);
                            float jitter = UnityEngine.Random.Range(-0.10f, 0.14f);
                            Vector3 spawnPos = planePos + (Vector3)(perp * lat + dir * jitter);
                            spawnPos.z = -0.45f;

                            float roll = UnityEngine.Random.value;
                            UnityEngine.Color col;
                            Sprite sp;
                            float size;
                            if (roll < 0.45f)
                            {
                                col = gemColor;
                                sp = shardSprite;
                                size = UnityEngine.Random.Range(0.08f, 0.18f);
                            }
                            else if (roll < 0.68f)
                            {
                                col = darkFacet;
                                sp = shardSprite;
                                size = UnityEngine.Random.Range(0.06f, 0.14f);
                            }
                            else if (roll < 0.88f)
                            {
                                col = cyanPortal;
                                sp = UnityEngine.Random.value < 0.5f ? shardSprite : sparkSprite;
                                size = UnityEngine.Random.Range(0.045f, 0.10f);
                            }
                            else
                            {
                                col = UnityEngine.Color.white;
                                sp = sparkSprite;
                                size = UnityEngine.Random.Range(0.035f, 0.075f);
                            }

                            GameObject pObj = new GameObject("Shard");
                            pObj.transform.SetParent(transform, false);
                            pObj.transform.position = spawnPos;
                            pObj.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
                            pObj.transform.localScale = Vector3.one * size;

                            SpriteRenderer psr = pObj.AddComponent<SpriteRenderer>();
                            psr.sprite = sp;
                            psr.sortingOrder = roll >= 0.68f ? 128 : 124;
                            psr.color = col;

                            Vector3 vel = (Vector3)(dir * UnityEngine.Random.Range(1.6f, 3.8f) + perp * UnityEngine.Random.Range(-1.25f, 1.25f));
                            shards.Add(new Shard
                            {
                                Transform = pObj.transform,
                                Renderer = psr,
                                BaseColor = col,
                                Velocity = vel,
                                SpinSpeed = UnityEngine.Random.Range(-380f, 380f),
                                StartScale = size,
                                Age = 0f,
                                Lifetime = UnityEngine.Random.Range(0.28f, 0.48f)
                            });
                        }
                    }

                    // Update portal halo fade
                    if (haloSr != null)
                    {
                        float haloAlpha = elapsed < dissolveDuration
                            ? 0.50f
                            : Mathf.Clamp01(1f - (elapsed - dissolveDuration) / 0.22f) * 0.50f;
                        haloSr.color = new UnityEngine.Color(0.28f, 0.95f, 1.0f, haloAlpha);
                    }

                    // Update active shards
                    for (int i = shards.Count - 1; i >= 0; i--)
                    {
                        Shard s = shards[i];
                        s.Age += dt;
                        if (s.Age >= s.Lifetime)
                        {
                            if (s.Transform != null) Destroy(s.Transform.gameObject);
                            shards.RemoveAt(i);
                            continue;
                        }

                        float pt = s.Age / s.Lifetime;
                        float drag = Mathf.Lerp(1f, 0.35f, pt);
                        if (s.Transform != null)
                        {
                            s.Transform.position += s.Velocity * (drag * dt);
                            s.Transform.Rotate(0f, 0f, s.SpinSpeed * dt);
                            s.Transform.localScale = Vector3.one * (s.StartScale * Mathf.Lerp(1f, 0.15f, pt * pt));
                        }
                        if (s.Renderer != null)
                        {
                            UnityEngine.Color c = s.BaseColor;
                            c.a = 1f - pt * pt;
                            s.Renderer.color = c;
                        }
                        shards[i] = s;
                    }

                    if (elapsed > dissolveDuration && shards.Count == 0)
                    {
                        break;
                    }

                    yield return null;
                }

                Destroy(gameObject);
            }
        }
    }
}
