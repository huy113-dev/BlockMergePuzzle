using System;
using UnityEngine;
using UnityEngine.EventSystems;
using BlockMergePuzzle.Core;
using BlockMergePuzzle.UI;
using BlockMergePuzzle.Utils;

namespace BlockMergePuzzle.Gameplay
{
    public class PlayerPieceController : MonoBehaviour
    {
        public static PlayerPieceController Instance { get; private set; }

        private enum PointerPhase
        {
            None,
            Down,
            Held,
            Up
        }

        private Camera _mainCamera;
        private PuzzlePiece _selectedPiece;
        private Vector2Int _startOrigin;
        private Vector2Int _currentOrigin;
        private Vector3 _grabOffset;
        private bool _isDragging;

        private int _activeFingerId = -1;
        private Vector2 _lastPointerScreenPos;
        private Vector3 _prevPointerWorld;
        private Vector3 _pointerVelocityWorld;
        private readonly Collider2D[] _pickupHits = new Collider2D[8];
        private ContactFilter2D _pickupFilter;

        public bool IsDragging => _isDragging;
        public PuzzlePiece SelectedPiece => _selectedPiece;

        public void ResetSelection()
        {
            _isDragging = false;
            _selectedPiece = null;
            _activeFingerId = -1;
            _pointerVelocityWorld = Vector3.zero;
        }

        public void CancelActiveDragIfNeeded()
        {
            if (_isDragging && _selectedPiece != null)
            {
                CancelDrag();
            }
            else
            {
                ResetSelection();
            }
        }

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _pickupFilter = new ContactFilter2D();
            _pickupFilter.NoFilter();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (GameUI.Instance != null && (GameUI.Instance.IsVictoryShowing || GameUI.Instance.IsTimeOutShowing || GameUI.Instance.IsBoosterTutorialShowing))
            {
                if (_isDragging || _selectedPiece != null) CancelActiveDragIfNeeded();
                return;
            }

            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            TryGetPointerInput(out PointerPhase phase, out Vector2 screenPos, out int fingerId);
            Vector3 pointerWorld = Vector3.zero;
            if (phase != PointerPhase.None)
            {
                _lastPointerScreenPos = screenPos;
                pointerWorld = _mainCamera.ScreenToWorldPoint(screenPos);
                pointerWorld.z = 0f;
            }

            if (GameUI.Instance != null && GameUI.Instance.IsMagnetBusy)
            {
                if (_isDragging || _selectedPiece != null) CancelActiveDragIfNeeded();
                if (GameUI.Instance.IsMagnetTargeting && phase == PointerPhase.Down)
                {
                    if (!IsPointerOverUI(fingerId))
                    {
                        GameUI.Instance.HandleMagnetWorldTap(pointerWorld);
                    }
                }
                return;
            }

            if (GameUI.Instance != null && GameUI.Instance.IsWandBusy)
            {
                if (_isDragging || _selectedPiece != null) CancelActiveDragIfNeeded();
                if (GameUI.Instance.IsWandTargeting && phase == PointerPhase.Down)
                {
                    if (!IsPointerOverUI(fingerId))
                    {
                        GameUI.Instance.HandleWandWorldTap(pointerWorld);
                    }
                }
                return;
            }

            HandleMouseOrTouchInput(phase, pointerWorld, fingerId);
            HandleKeyboardInput();
        }

        private bool TryGetPointerInput(out PointerPhase phase, out Vector2 screenPos, out int fingerId)
        {
            if (Input.touchCount > 0)
            {
                if (_activeFingerId >= 0)
                {
                    for (int i = 0; i < Input.touchCount; i++)
                    {
                        Touch t = Input.GetTouch(i);
                        if (t.fingerId != _activeFingerId) continue;

                        screenPos = t.position;
                        fingerId = t.fingerId;
                        if (t.phase == TouchPhase.Began)
                        {
                            phase = PointerPhase.Down;
                            return true;
                        }
                        if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                        {
                            phase = PointerPhase.Held;
                            return true;
                        }

                        _activeFingerId = -1;
                        phase = PointerPhase.Up;
                        return true;
                    }

                    _activeFingerId = -1;
                    screenPos = _lastPointerScreenPos;
                    fingerId = -1;
                    phase = PointerPhase.Up;
                    return true;
                }

                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began)
                    {
                        _activeFingerId = t.fingerId;
                        screenPos = t.position;
                        fingerId = t.fingerId;
                        phase = PointerPhase.Down;
                        return true;
                    }
                }

                phase = PointerPhase.None;
                screenPos = Vector2.zero;
                fingerId = -1;
                return false;
            }

            if (_activeFingerId >= 0)
            {
                _activeFingerId = -1;
                screenPos = _lastPointerScreenPos;
                fingerId = -1;
                phase = PointerPhase.Up;
                return true;
            }

            fingerId = -1;
            screenPos = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                phase = PointerPhase.Down;
                return true;
            }
            if (Input.GetMouseButton(0))
            {
                phase = PointerPhase.Held;
                return true;
            }
            if (Input.GetMouseButtonUp(0))
            {
                phase = PointerPhase.Up;
                return true;
            }

            phase = PointerPhase.None;
            return false;
        }

        private static bool IsPointerOverUI(int fingerId)
        {
            if (EventSystem.current == null) return false;
            return fingerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(fingerId)
                : EventSystem.current.IsPointerOverGameObject();
        }

        private PuzzlePiece FindPickupPieceAt(Vector3 pointerWorld, float cw)
        {
            Collider2D hit = Physics2D.OverlapPoint(pointerWorld);
            if (hit != null)
            {
                PuzzlePiece direct = hit.GetComponentInParent<PuzzlePiece>();
                if (direct != null && !direct.IsSliding && !direct.IsEscaping)
                {
                    return direct;
                }
            }

            float radius = Mathf.Max(0.18f, 0.28f * cw);
            int count = Physics2D.OverlapCircle((Vector2)pointerWorld, radius, _pickupFilter, _pickupHits);
            PuzzlePiece bestPiece = null;
            float bestDistSq = float.MaxValue;
            bool bestIsMovable = false;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _pickupHits[i];
                _pickupHits[i] = null;
                if (col == null) continue;

                PuzzlePiece candidate = col.GetComponentInParent<PuzzlePiece>();
                if (candidate == null || candidate.IsSliding || candidate.IsEscaping) continue;

                Vector2 closest = col.ClosestPoint(pointerWorld);
                float distSq = ((Vector2)pointerWorld - closest).sqrMagnitude;
                bool isMovable = !candidate.IsStone && !candidate.IsFrozen;

                if (bestPiece == null
                    || (isMovable && !bestIsMovable && distSq <= bestDistSq + 0.04f)
                    || (isMovable == bestIsMovable && distSq < bestDistSq))
                {
                    bestPiece = candidate;
                    bestDistSq = distSq;
                    bestIsMovable = isMovable;
                }
            }

            return bestPiece;
        }

        private void HandleMouseOrTouchInput(PointerPhase phase, Vector3 pointerWorld, int fingerId)
        {
            if (phase == PointerPhase.Down)
            {
                if (IsPointerOverUI(fingerId)) return;

                float cw = LevelManager.Instance != null ? LevelManager.Instance.CurrentCellWidth : GameConfig.CellWidth;
                PuzzlePiece piece = FindPickupPieceAt(pointerWorld, cw);
                if (piece != null)
                {
                    if (piece.IsStone)
                    {
                        piece.PlayFrozenShake();
                        HapticFeedback.ErrorBump();
                        GameUI.Instance?.ShowFeedbackError("Khối đá cố định không thể di chuyển!");
                        _selectedPiece = null;
                        return;
                    }
                    if (piece.IsFrozen)
                    {
                        piece.PlayFrozenShake();
                        HapticFeedback.ErrorBump();
                        GameUI.Instance?.ShowFeedbackError($"Khối đang bị đóng băng! Hãy đưa {piece.IceCount} khối khác thoát cổng để phá băng.");
                        _selectedPiece = null;
                        return;
                    }

                    _selectedPiece = piece;
                    _startOrigin = piece.GridOrigin;
                    _currentOrigin = _startOrigin;
                    _grabOffset = piece.transform.position - pointerWorld;
                    _prevPointerWorld = pointerWorld;
                    _pointerVelocityWorld = Vector3.zero;
                    _isDragging = true;

                    // Game feel: Lift block on touch
                    _selectedPiece.SetLifted(true);
                    HapticFeedback.LightTick();
                    Audio.SoundManager.Instance?.PlayPickup();
                    GameUI.Instance?.BeginTimerOnFirstInteraction();

                    // Temporarily clear from grid so piece can move through its own start cells
                    LevelManager.Instance.ClearPieceFromGrid(_selectedPiece);
                }
                else
                {
                    _selectedPiece = null;
                }
            }
            else if (_isDragging && phase == PointerPhase.Held)
            {
                if (_selectedPiece == null || _selectedPiece.IsSliding || _selectedPiece.IsEscaping)
                {
                    CancelDrag();
                    return;
                }

                float dt = Mathf.Max(Time.deltaTime, 0.0001f);
                Vector3 instVel = (pointerWorld - _prevPointerWorld) / dt;
                _pointerVelocityWorld = Vector3.Lerp(_pointerVelocityWorld, instVel, 1f - Mathf.Exp(-24f * dt));
                _prevPointerWorld = pointerWorld;

                Vector3 targetWorld = pointerWorld + _grabOffset;
                float cw = LevelManager.Instance != null ? LevelManager.Instance.CurrentCellWidth : GameConfig.CellWidth;
                float ch = LevelManager.Instance != null ? LevelManager.Instance.CurrentCellHeight : GameConfig.CellHeight;
                bool allowX = _selectedPiece.MoveAxis != MoveAxisConstraint.VerticalOnly;
                bool allowY = _selectedPiece.MoveAxis != MoveAxisConstraint.HorizontalOnly;

                // Advance current origin along open cells as finger moves
                Vector2Int prevOrigin = _currentOrigin;
                bool advanced = true;
                int maxAdvances = 4;
                Vector3 currentCellCenter = LevelManager.Instance.CalculatePieceWorldCenter(_selectedPiece.Shape, _currentOrigin);
                Vector3 delta = targetWorld - currentCellCenter;

                while (advanced && maxAdvances-- > 0)
                {
                    advanced = false;
                    currentCellCenter = LevelManager.Instance.CalculatePieceWorldCenter(_selectedPiece.Shape, _currentOrigin);
                    delta = targetWorld - currentCellCenter;

                    if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    {
                        Vector2Int dX = (delta.x > 0) ? new Vector2Int(1, 0) : new Vector2Int(-1, 0);
                        if (allowX && Math.Abs(delta.x) >= 0.5f * cw && LevelManager.Instance.CanPieceFitAt(_selectedPiece, _currentOrigin + dX))
                        {
                            _currentOrigin += dX;
                            advanced = true;
                            continue;
                        }
                        Vector2Int dY = (delta.y > 0) ? new Vector2Int(0, -1) : new Vector2Int(0, 1);
                        if (allowY && Mathf.Abs(delta.y) >= 0.5f * ch && LevelManager.Instance.CanPieceFitAt(_selectedPiece, _currentOrigin + dY))
                        {
                            _currentOrigin += dY;
                            advanced = true;
                            continue;
                        }
                    }
                    else
                    {
                        Vector2Int dY = (delta.y > 0) ? new Vector2Int(0, -1) : new Vector2Int(0, 1);
                        if (allowY && Mathf.Abs(delta.y) >= 0.5f * ch && LevelManager.Instance.CanPieceFitAt(_selectedPiece, _currentOrigin + dY))
                        {
                            _currentOrigin += dY;
                            advanced = true;
                            continue;
                        }
                        Vector2Int dX = (delta.x > 0) ? new Vector2Int(1, 0) : new Vector2Int(-1, 0);
                        if (allowX && Mathf.Abs(delta.x) >= 0.5f * cw && LevelManager.Instance.CanPieceFitAt(_selectedPiece, _currentOrigin + dX))
                        {
                            _currentOrigin += dX;
                            advanced = true;
                            continue;
                        }
                    }
                }

                if (_currentOrigin != prevOrigin)
                {
                    HapticFeedback.LightTick();
                }

                // Re-evaluate from current cell center
                currentCellCenter = LevelManager.Instance.CalculatePieceWorldCenter(_selectedPiece.Shape, _currentOrigin);
                delta = targetWorld - currentCellCenter;

                Vector2Int dirX = (delta.x >= 0) ? new Vector2Int(1, 0) : new Vector2Int(-1, 0);
                bool canMoveX = allowX && LevelManager.Instance.CanPieceFitAt(_selectedPiece, _currentOrigin + dirX);
                bool canMergeX = allowX && LevelManager.Instance.CheckMergeOpportunity(_selectedPiece, _currentOrigin, dirX, out _);
                ExitGateView escapeGateX = null;
                bool canEscapeX = allowX && LevelManager.Instance.CheckEscapeOpportunity(_selectedPiece, _currentOrigin, dirX, out escapeGateX);
                float maxEscapeX = (canEscapeX && escapeGateX != null)
                    ? Mathf.Clamp(Mathf.Abs(escapeGateX.transform.position.x - currentCellCenter.x), 0.55f * cw, 1.05f * cw)
                    : cw * 0.85f;

                Vector2Int dirY = (delta.y >= 0) ? new Vector2Int(0, -1) : new Vector2Int(0, 1);
                bool canMoveY = allowY && LevelManager.Instance.CanPieceFitAt(_selectedPiece, _currentOrigin + dirY);
                bool canMergeY = allowY && LevelManager.Instance.CheckMergeOpportunity(_selectedPiece, _currentOrigin, dirY, out _);
                ExitGateView escapeGateY = null;
                bool canEscapeY = allowY && LevelManager.Instance.CheckEscapeOpportunity(_selectedPiece, _currentOrigin, dirY, out escapeGateY);
                float maxEscapeY = (canEscapeY && escapeGateY != null)
                    ? Mathf.Clamp(Mathf.Abs(escapeGateY.transform.position.y - currentCellCenter.y), 0.55f * ch, 1.05f * ch)
                    : ch * 0.85f;

                float moveX;
                if (!allowX)
                {
                    moveX = Mathf.Clamp(delta.x * 0.08f, -0.04f, 0.04f);
                }
                else if (delta.x >= 0)
                {
                    if (canMoveX) moveX = Mathf.Min(delta.x, cw);
                    else if (canEscapeX) moveX = Mathf.Min(delta.x, maxEscapeX);
                    else if (canMergeX) moveX = Mathf.Min(delta.x, cw * 0.85f);
                    else moveX = Mathf.Clamp(delta.x * 0.15f, 0f, 0.08f);
                }
                else
                {
                    if (canMoveX) moveX = Mathf.Max(delta.x, -cw);
                    else if (canEscapeX) moveX = Mathf.Max(delta.x, -maxEscapeX);
                    else if (canMergeX) moveX = Mathf.Max(delta.x, -cw * 0.85f);
                    else moveX = Mathf.Clamp(delta.x * 0.15f, -0.08f, 0f);
                }

                float moveY;
                if (!allowY)
                {
                    moveY = Mathf.Clamp(delta.y * 0.08f, -0.04f, 0.04f);
                }
                else if (delta.y >= 0)
                {
                    if (canMoveY) moveY = Mathf.Min(delta.y, ch);
                    else if (canEscapeY) moveY = Mathf.Min(delta.y, maxEscapeY);
                    else if (canMergeY) moveY = Mathf.Min(delta.y, ch * 0.85f);
                    else moveY = Mathf.Clamp(delta.y * 0.15f, 0f, 0.08f);
                }
                else
                {
                    if (canMoveY) moveY = Mathf.Max(delta.y, -ch);
                    else if (canEscapeY) moveY = Mathf.Max(delta.y, -maxEscapeY);
                    else if (canMergeY) moveY = Mathf.Max(delta.y, -ch * 0.85f);
                    else moveY = Mathf.Clamp(delta.y * 0.15f, -0.08f, 0f);
                }

                // Prevent cutting corners through diagonal obstacles
                if (allowX && allowY && Mathf.Abs(moveX) > 0.05f && Mathf.Abs(moveY) > 0.05f)
                {
                    Vector2Int diagDir = dirX + dirY;
                    if (!LevelManager.Instance.CanPieceFitAt(_selectedPiece, _currentOrigin + diagDir))
                    {
                        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y)) moveY = 0f;
                        else moveX = 0f;
                    }
                }

                Vector3 desiredPos = currentCellCenter + new Vector3(moveX, moveY, 0f);
                float smoothT = 1f - Mathf.Exp(-42f * dt);
                _selectedPiece.transform.position = Vector3.Lerp(_selectedPiece.transform.position, desiredPos, smoothT);

                // Subtle dynamic tilt
                float tilt = -Mathf.Clamp(moveX * 3.0f, -3.5f, 3.5f);
                _selectedPiece.SetTilt(tilt);
            }
            else if (phase == PointerPhase.Up)
            {
                if (_isDragging && _selectedPiece != null && !_selectedPiece.IsSliding && !_selectedPiece.IsEscaping)
                {
                    Vector3 currentCellCenter = LevelManager.Instance.CalculatePieceWorldCenter(_selectedPiece.Shape, _currentOrigin);
                    Vector3 offset = _selectedPiece.transform.position - currentCellCenter;
                    float cw = LevelManager.Instance != null ? LevelManager.Instance.CurrentCellWidth : GameConfig.CellWidth;
                    float ch = LevelManager.Instance != null ? LevelManager.Instance.CurrentCellHeight : GameConfig.CellHeight;
                    bool allowX = _selectedPiece.MoveAxis != MoveAxisConstraint.VerticalOnly;
                    bool allowY = _selectedPiece.MoveAxis != MoveAxisConstraint.HorizontalOnly;

                    bool flickX = allowX && Mathf.Abs(_pointerVelocityWorld.x) >= 3.2f * cw && Mathf.Abs(offset.x) >= 0.14f * cw
                        && Mathf.Sign(_pointerVelocityWorld.x) == Mathf.Sign(offset.x);
                    bool flickY = allowY && Mathf.Abs(_pointerVelocityWorld.y) >= 3.2f * ch && Mathf.Abs(offset.y) >= 0.14f * ch
                        && Mathf.Sign(_pointerVelocityWorld.y) == Mathf.Sign(offset.y);

                    bool actionExecuted = false;

                    // Check Merge or Escape trigger along X
                    if ((allowX && Mathf.Abs(offset.x) >= 0.35f * cw) || flickX)
                    {
                        Vector2Int dirX = (offset.x > 0) ? new Vector2Int(1, 0) : new Vector2Int(-1, 0);
                        if (LevelManager.Instance.CheckMergeOpportunity(_selectedPiece, _currentOrigin, dirX, out PuzzlePiece mergeTarget))
                        {
                            LevelManager.Instance.ExecuteMerge(_selectedPiece, mergeTarget);
                            actionExecuted = true;
                        }
                        else if (LevelManager.Instance.CheckEscapeOpportunity(_selectedPiece, _currentOrigin, dirX, out ExitGateView escapeGate))
                        {
                            LevelManager.Instance.ExecuteEscape(_selectedPiece, escapeGate);
                            actionExecuted = true;
                        }
                    }

                    // Check Merge or Escape trigger along Y
                    if (!actionExecuted && ((allowY && Mathf.Abs(offset.y) >= 0.35f * ch) || flickY))
                    {
                        Vector2Int dirY = (offset.y > 0) ? new Vector2Int(0, -1) : new Vector2Int(0, 1);
                        if (LevelManager.Instance.CheckMergeOpportunity(_selectedPiece, _currentOrigin, dirY, out PuzzlePiece mergeTarget))
                        {
                            LevelManager.Instance.ExecuteMerge(_selectedPiece, mergeTarget);
                            actionExecuted = true;
                        }
                        else if (LevelManager.Instance.CheckEscapeOpportunity(_selectedPiece, _currentOrigin, dirY, out ExitGateView escapeGate))
                        {
                            LevelManager.Instance.ExecuteEscape(_selectedPiece, escapeGate);
                            actionExecuted = true;
                        }
                    }

                    // Otherwise, snap into current cell origin
                    if (!actionExecuted)
                    {
                        Vector2Int attemptedDir = Vector2Int.zero;
                        if ((allowX && Mathf.Abs(offset.x) >= 0.35f * cw) || flickX)
                            attemptedDir = (offset.x > 0) ? new Vector2Int(1, 0) : new Vector2Int(-1, 0);
                        else if ((allowY && Mathf.Abs(offset.y) >= 0.35f * ch) || flickY)
                            attemptedDir = (offset.y > 0) ? new Vector2Int(0, -1) : new Vector2Int(0, 1);

                        if (attemptedDir != Vector2Int.zero)
                        {
                            var slideCheck = LevelManager.Instance.RaycastSlide(_selectedPiece, attemptedDir, 1);
                            if (slideCheck.TargetGate != null && slideCheck.TargetGate.IsFrozen)
                            {
                                slideCheck.TargetGate.PlayFrozenShake();
                                HapticFeedback.ErrorBump();
                            }
                            if (!string.IsNullOrEmpty(slideCheck.FailReason))
                            {
                                GameUI.Instance?.ShowFeedbackError(slideCheck.FailReason);
                            }
                        }

                        LevelManager.Instance.ExecuteSlide(_selectedPiece, _currentOrigin);
                        _selectedPiece.SetLifted(false);
                        _selectedPiece.SetTilt(0f);
                    }
                }

                _isDragging = false;
                _selectedPiece = null;
                _activeFingerId = -1;
                _pointerVelocityWorld = Vector3.zero;
            }
        }

        private void CancelDrag()
        {
            if (_selectedPiece != null)
            {
                LevelManager.Instance.ExecuteSlide(_selectedPiece, _startOrigin);
                _selectedPiece.SetLifted(false);
                _selectedPiece.SetTilt(0f);
            }
            _isDragging = false;
            _selectedPiece = null;
            _activeFingerId = -1;
            _pointerVelocityWorld = Vector3.zero;
        }

        private void HandleKeyboardInput()
        {
            if (_selectedPiece == null || _selectedPiece.IsSliding || _selectedPiece.IsEscaping) return;

            Vector2Int keyDir = Vector2Int.zero;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) keyDir = new Vector2Int(0, -1);
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) keyDir = new Vector2Int(0, 1);
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) keyDir = new Vector2Int(-1, 0);
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) keyDir = new Vector2Int(1, 0);

            if (keyDir != Vector2Int.zero)
            {
                // Keyboard arrow moves 1 step at a time for fine control
                GameUI.Instance?.BeginTimerOnFirstInteraction();
                LevelManager.Instance.TrySlidePieceSteps(_selectedPiece, keyDir, 1);
            }
        }

        private Vector2Int DetectCardinalDirection(Vector3 delta)
        {
            // Note: in grid coordinates, (0, -1) is UP (towards row 0), (0, 1) is DOWN (towards row 7)
            // In Unity world coordinates: delta.y > 0 is UP, delta.y < 0 is DOWN
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                return delta.x > 0 ? new Vector2Int(1, 0) : new Vector2Int(-1, 0);
            }
            else
            {
                return delta.y > 0 ? new Vector2Int(0, -1) : new Vector2Int(0, 1);
            }
        }
    }
}
