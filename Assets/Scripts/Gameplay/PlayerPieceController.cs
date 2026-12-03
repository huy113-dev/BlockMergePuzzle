using System;
using UnityEngine;
using UnityEngine.EventSystems;
using BlockMergePuzzle.Core;
using BlockMergePuzzle.UI;

namespace BlockMergePuzzle.Gameplay
{
    public class PlayerPieceController : MonoBehaviour
    {
        public static PlayerPieceController Instance { get; private set; }

        private Camera _mainCamera;
        private PuzzlePiece _selectedPiece;
        private Vector2Int _startOrigin;
        private Vector2Int _currentOrigin;
        private Vector3 _grabOffset;
        private bool _isDragging;

        public bool IsDragging => _isDragging;
        public PuzzlePiece SelectedPiece => _selectedPiece;

        public void ResetSelection()
        {
            _isDragging = false;
            _selectedPiece = null;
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

            Vector3 mouseWorld = _mainCamera.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = 0f;

            if (GameUI.Instance != null && GameUI.Instance.IsMagnetBusy)
            {
                if (_isDragging || _selectedPiece != null) CancelActiveDragIfNeeded();
                if (GameUI.Instance.IsMagnetTargeting && Input.GetMouseButtonDown(0))
                {
                    if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    {
                        GameUI.Instance.HandleMagnetWorldTap(mouseWorld);
                    }
                }
                return;
            }

            if (GameUI.Instance != null && GameUI.Instance.IsWandBusy)
            {
                if (_isDragging || _selectedPiece != null) CancelActiveDragIfNeeded();
                if (GameUI.Instance.IsWandTargeting && Input.GetMouseButtonDown(0))
                {
                    if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    {
                        GameUI.Instance.HandleWandWorldTap(mouseWorld);
                    }
                }
                return;
            }

            HandleMouseOrTouchInput(mouseWorld);
            HandleKeyboardInput();
        }

        private void HandleMouseOrTouchInput(Vector3 mouseWorld)
        {
            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

                Collider2D hit = Physics2D.OverlapPoint(mouseWorld);
                if (hit != null)
                {
                    PuzzlePiece piece = hit.GetComponentInParent<PuzzlePiece>();
                    if (piece != null && !piece.IsSliding && !piece.IsEscaping)
                    {
                        if (piece.IsStone)
                        {
                            piece.PlayFrozenShake();
                            GameUI.Instance?.ShowFeedbackError("Khối đá cố định không thể di chuyển!");
                            _selectedPiece = null;
                            return;
                        }
                        if (piece.IsFrozen)
                        {
                            piece.PlayFrozenShake();
                            GameUI.Instance?.ShowFeedbackError($"Khối đang bị đóng băng! Hãy đưa {piece.IceCount} khối khác thoát cổng để phá băng.");
                            _selectedPiece = null;
                            return;
                        }

                        _selectedPiece = piece;
                        _startOrigin = piece.GridOrigin;
                        _currentOrigin = _startOrigin;
                        _grabOffset = piece.transform.position - mouseWorld;
                        _isDragging = true;

                        // Game feel: Lift block on touch
                        _selectedPiece.SetLifted(true);
                        Audio.SoundManager.Instance?.PlayPickup();
                        GameUI.Instance?.BeginTimerOnFirstInteraction();

                        // Temporarily clear from grid so piece can move through its own start cells
                        LevelManager.Instance.ClearPieceFromGrid(_selectedPiece);
                    }
                }
                else
                {
                    _selectedPiece = null;
                }
            }
            else if (_isDragging && Input.GetMouseButton(0))
            {
                if (_selectedPiece == null || _selectedPiece.IsSliding || _selectedPiece.IsEscaping)
                {
                    CancelDrag();
                    return;
                }

                Vector3 targetWorld = mouseWorld + _grabOffset;
                float cw = LevelManager.Instance != null ? LevelManager.Instance.CurrentCellWidth : GameConfig.CellWidth;
                float ch = LevelManager.Instance != null ? LevelManager.Instance.CurrentCellHeight : GameConfig.CellHeight;
                bool allowX = _selectedPiece.MoveAxis != MoveAxisConstraint.VerticalOnly;
                bool allowY = _selectedPiece.MoveAxis != MoveAxisConstraint.HorizontalOnly;

                // Advance current origin along open cells as finger moves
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

                _selectedPiece.transform.position = currentCellCenter + new Vector3(moveX, moveY, 0f);

                // Subtle dynamic tilt
                float tilt = -Mathf.Clamp(moveX * 3.0f, -3.5f, 3.5f);
                _selectedPiece.SetTilt(tilt);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                if (_isDragging && _selectedPiece != null && !_selectedPiece.IsSliding && !_selectedPiece.IsEscaping)
                {
                    Vector3 currentCellCenter = LevelManager.Instance.CalculatePieceWorldCenter(_selectedPiece.Shape, _currentOrigin);
                    Vector3 offset = _selectedPiece.transform.position - currentCellCenter;
                    float cw = LevelManager.Instance != null ? LevelManager.Instance.CurrentCellWidth : GameConfig.CellWidth;
                    float ch = LevelManager.Instance != null ? LevelManager.Instance.CurrentCellHeight : GameConfig.CellHeight;
                    bool allowX = _selectedPiece.MoveAxis != MoveAxisConstraint.VerticalOnly;
                    bool allowY = _selectedPiece.MoveAxis != MoveAxisConstraint.HorizontalOnly;

                    bool actionExecuted = false;

                    // Check Merge or Escape trigger along X
                    if (allowX && Mathf.Abs(offset.x) >= 0.35f * cw)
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
                    if (!actionExecuted && allowY && Mathf.Abs(offset.y) >= 0.35f * ch)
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
                        if (allowX && Mathf.Abs(offset.x) >= 0.35f * cw)
                            attemptedDir = (offset.x > 0) ? new Vector2Int(1, 0) : new Vector2Int(-1, 0);
                        else if (allowY && Mathf.Abs(offset.y) >= 0.35f * ch)
                            attemptedDir = (offset.y > 0) ? new Vector2Int(0, -1) : new Vector2Int(0, 1);

                        if (attemptedDir != Vector2Int.zero)
                        {
                            var slideCheck = LevelManager.Instance.RaycastSlide(_selectedPiece, attemptedDir, 1);
                            if (slideCheck.TargetGate != null && slideCheck.TargetGate.IsFrozen)
                            {
                                slideCheck.TargetGate.PlayFrozenShake();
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
