using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockMergePuzzle.Core;
using BlockMergePuzzle.Gameplay;
using BlockMergePuzzle.Utils;

namespace BlockMergePuzzle.UI
{
    public class TutorialHandGuide : MonoBehaviour
    {
        public enum TutorialPhase
        {
            Disabled,
            Merge,
            ExitGate,
            Completed
        }

        private TutorialPhase _currentPhase = TutorialPhase.Disabled;
        public TutorialPhase CurrentPhase => _currentPhase;

        private RectTransform _canvasRect;

        // Banner UI (Canvas)
        private GameObject _bannerObj;
        private RectTransform _bannerRect;
        private Text _bannerText;
        private bool _bannerStyled = false;

        // World-Space Hand Sprite (exact world coordinates matching blocks)
        private GameObject _handRootObj;
        private SpriteRenderer _handSr;
        private SpriteRenderer _pressGlowSr;

        private const float BaseHandScale = 0.46f;
        private static readonly Vector3 FingerTipToCenterOffset = new Vector3(0.217f, -0.495f, 0f);

        // Animation state
        private float _cycleTimer = 0f;
        private float _idleResumeTimer = 0f;
        private const float CycleDuration = 2.0f;
        private bool _isPlayerInteracting = false;
        private bool _preserveBannerPos = false;

        private void Awake()
        {
            _canvasRect = GetComponentInParent<Canvas>()?.GetComponent<RectTransform>();
        }

        private void Start()
        {
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.OnLevelInitialized += HandleLevelReset;
                LevelManager.Instance.OnRemainingBlocksChanged += HandleRemainingBlocksChanged;
            }

            EvaluatePhase();
        }

        private void OnDestroy()
        {
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.OnLevelInitialized -= HandleLevelReset;
                LevelManager.Instance.OnRemainingBlocksChanged -= HandleRemainingBlocksChanged;
            }

            if (_handRootObj != null)
            {
                if (Application.isPlaying) Destroy(_handRootObj);
                else DestroyImmediate(_handRootObj);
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

        public void SetupComponents(GameObject bannerObj, Text bannerText)
        {
            _preserveBannerPos = false;
            _bannerStyled = false;
            if (_canvasRect == null)
            {
                _canvasRect = GetComponentInParent<Canvas>()?.GetComponent<RectTransform>();
            }
            _bannerObj = bannerObj;
            if (_bannerObj != null)
            {
                _bannerRect = _bannerObj.GetComponent<RectTransform>();
            }
            _bannerText = bannerText;
            ApplyBannerStyle();

            EvaluatePhase();
            if (_currentPhase != TutorialPhase.Disabled && _currentPhase != TutorialPhase.Completed)
            {
                PositionBanner();
            }
        }

        public void SetupExistingComponents(GameObject bannerObj, Text bannerText)
        {
            _preserveBannerPos = false;
            _bannerStyled = false;
            if (_canvasRect == null)
            {
                _canvasRect = GetComponentInParent<Canvas>()?.GetComponent<RectTransform>();
            }
            _bannerObj = bannerObj;
            if (_bannerObj != null)
            {
                _bannerRect = _bannerObj.GetComponent<RectTransform>();
            }
            _bannerText = bannerText;
            ApplyBannerStyle();

            EvaluatePhase();
            if (_currentPhase != TutorialPhase.Disabled && _currentPhase != TutorialPhase.Completed)
            {
                PositionBanner();
            }
        }

        private void ApplyBannerStyle()
        {
            if (_bannerObj == null || _bannerText == null) return;

            _preserveBannerPos = false;
            if (_bannerRect == null) _bannerRect = _bannerObj.GetComponent<RectTransform>();
            if (_bannerRect != null)
            {
                _bannerRect.anchorMin = new Vector2(0.5f, 0.5f);
                _bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
                _bannerRect.pivot = new Vector2(0.5f, 0.5f);
                _bannerRect.sizeDelta = new Vector2(820f, 92f);
            }

            Image bannerBg = _bannerObj.GetComponent<Image>();
            if (bannerBg != null)
            {
                bannerBg.color = new Color(0f, 0f, 0f, 0f);
                bannerBg.raycastTarget = false;
            }

            Outline boxOutline = _bannerObj.GetComponent<Outline>();
            if (boxOutline != null)
            {
                boxOutline.enabled = false;
            }

            // Soft cosmic-purple backing glow so prompt text pops cleanly without a boxy panel
            Transform glowTr = _bannerObj.transform.Find("BannerGlow");
            GameObject glowObj = glowTr != null ? glowTr.gameObject : new GameObject("BannerGlow", typeof(RectTransform));
            if (glowTr == null)
            {
                glowObj.transform.SetParent(_bannerObj.transform, false);
            }
            glowObj.transform.SetAsFirstSibling();

            RectTransform glowRect = glowObj.GetComponent<RectTransform>();
            if (glowRect != null)
            {
                glowRect.anchorMin = new Vector2(0.5f, 0.5f);
                glowRect.anchorMax = new Vector2(0.5f, 0.5f);
                glowRect.pivot = new Vector2(0.5f, 0.5f);
                glowRect.anchoredPosition = Vector2.zero;
                glowRect.sizeDelta = new Vector2(760f, 150f);
            }

            Image glowImg = glowObj.GetComponent<Image>();
            if (glowImg == null) glowImg = glowObj.AddComponent<Image>();
            Sprite bannerGlowSp = GemSpriteManager.GetWinHelperSprite("win_radial_glow");
            if (bannerGlowSp == null) bannerGlowSp = SpriteGenerator.GetRadialGlowSprite();
            glowImg.sprite = bannerGlowSp;
            glowImg.color = new Color(0.42f, 0.16f, 0.82f, 0.42f);
            glowImg.raycastTarget = false;
            glowImg.preserveAspect = false;

            RectTransform textRect = _bannerText.rectTransform;
            if (textRect != null)
            {
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(12f, 0f);
                textRect.offsetMax = new Vector2(-12f, 0f);
            }

            Font displayFont = GetDisplayFont(out FontStyle displayStyle);
            _bannerText.font = displayFont;
            _bannerText.fontStyle = displayStyle;
            _bannerText.fontSize = 48;
            _bannerText.resizeTextForBestFit = true;
            _bannerText.resizeTextMinSize = 30;
            _bannerText.resizeTextMaxSize = 50;
            _bannerText.alignment = TextAnchor.MiddleCenter;
            _bannerText.color = Color.white;
            _bannerText.raycastTarget = false;

            Outline textOutline = _bannerText.GetComponent<Outline>();
            if (textOutline == null) textOutline = _bannerText.gameObject.AddComponent<Outline>();
            textOutline.enabled = true;
            textOutline.effectColor = new Color(0.24f, 0.06f, 0.52f, 0.98f);
            textOutline.effectDistance = new Vector2(3f, -3f);

            Shadow textShadow = _bannerText.GetComponent<Shadow>();
            if (textShadow == null) textShadow = _bannerText.gameObject.AddComponent<Shadow>();
            textShadow.enabled = true;
            textShadow.effectColor = new Color(0.05f, 0.01f, 0.14f, 0.92f);
            textShadow.effectDistance = new Vector2(0f, -5f);

            _bannerStyled = true;
        }

        private void EnsureWorldHand()
        {
            var scene = gameObject.scene;
            if (scene.isLoaded)
            {
                var roots = scene.GetRootGameObjects();
                foreach (var go in roots)
                {
                    if (go.name == "TutorialHand_World")
                    {
                        if (_handRootObj == null || _handRootObj == go)
                        {
                            _handRootObj = go;
                            Transform handTr = _handRootObj.transform.Find("HandSprite");
                            _handSr = handTr != null ? handTr.GetComponent<SpriteRenderer>() : _handRootObj.GetComponentInChildren<SpriteRenderer>(true);
                        }
                        else
                        {
                            if (Application.isPlaying) Destroy(go);
                            else DestroyImmediate(go);
                        }
                    }
                }
            }
            else if (_handRootObj == null)
            {
                GameObject existing = GameObject.Find("TutorialHand_World");
                if (existing != null)
                {
                    _handRootObj = existing;
                    Transform handTr = _handRootObj.transform.Find("HandSprite");
                    _handSr = handTr != null ? handTr.GetComponent<SpriteRenderer>() : _handRootObj.GetComponentInChildren<SpriteRenderer>(true);
                }
            }

            if (_handRootObj == null && scene.isLoaded)
            {
                _handRootObj = new GameObject("TutorialHand_World");
                GameObject spriteChild = new GameObject("HandSprite");
                spriteChild.transform.SetParent(_handRootObj.transform, false);
                spriteChild.transform.localPosition = FingerTipToCenterOffset;
                spriteChild.transform.localScale = new Vector3(BaseHandScale, BaseHandScale, 1f);

                _handSr = spriteChild.AddComponent<SpriteRenderer>();
                _handSr.sprite = GemSpriteManager.GetMainUISprite("UI_hand");
                _handSr.sortingOrder = 95;
            }
            else if (_handSr != null)
            {
                _handSr.sprite = GemSpriteManager.GetMainUISprite("UI_hand");
                _handSr.sortingOrder = 95;
                _handSr.transform.localPosition = FingerTipToCenterOffset;
                _handSr.transform.localScale = new Vector3(BaseHandScale, BaseHandScale, 1f);
            }

            if (_handRootObj != null)
            {
                Transform pressTr = _handRootObj.transform.Find("PressGlow");
                GameObject pressObj = pressTr != null ? pressTr.gameObject : new GameObject("PressGlow");
                if (pressTr == null)
                {
                    pressObj.transform.SetParent(_handRootObj.transform, false);
                }
                pressObj.transform.localPosition = new Vector3(0f, 0f, 0.02f);

                _pressGlowSr = pressObj.GetComponent<SpriteRenderer>();
                if (_pressGlowSr == null) _pressGlowSr = pressObj.AddComponent<SpriteRenderer>();
                Sprite glowSp = GemSpriteManager.GetWinHelperSprite("win_radial_glow");
                if (glowSp == null) glowSp = SpriteGenerator.GetRadialGlowSprite();
                _pressGlowSr.sprite = glowSp;
                _pressGlowSr.sortingOrder = 94;
                _pressGlowSr.color = new Color(0.85f, 0.72f, 1.0f, 0f);
                if (glowSp != null && glowSp.rect.width > 0f)
                {
                    float nativeW = glowSp.rect.width / glowSp.pixelsPerUnit;
                    float glowScale = 0.68f / nativeW;
                    pressObj.transform.localScale = new Vector3(glowScale, glowScale, 1f);
                }
                else
                {
                    pressObj.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
                }
            }
        }

        public void HandleLevelReset()
        {
            _cycleTimer = 0f;
            _idleResumeTimer = 0.5f;
            _isPlayerInteracting = false;
            EvaluatePhase();
            if (!_preserveBannerPos) PositionBanner();
        }

        private void HandleRemainingBlocksChanged(int count)
        {
            EvaluatePhase();
        }

        public void EvaluatePhase()
        {
            if (_bannerObj == null)
            {
                Transform localBanner = transform.Find("InstructionBanner");
                GameObject banner = localBanner != null ? localBanner.gameObject : GameObject.Find("InstructionBanner");
                if (banner != null)
                {
                    _bannerObj = banner;
                    _bannerRect = banner.GetComponent<RectTransform>();
                    _bannerText = banner.GetComponentInChildren<Text>(true);
                }
            }
            if (!_bannerStyled && _bannerObj != null && _bannerText != null)
            {
                ApplyBannerStyle();
            }

            LevelManager lm = LevelManager.Instance;
#if UNITY_EDITOR
            if (lm == null)
            {
#if UNITY_2023_1_OR_NEWER
                lm = Object.FindAnyObjectByType<LevelManager>();
#else
                lm = Object.FindObjectOfType<LevelManager>();
#endif
            }
#endif

            if (lm == null || lm.CurrentLevelNumber != 1)
            {
                SetVisible(false);
                _currentPhase = TutorialPhase.Disabled;
                return;
            }

            EnsureWorldHand();

            if (!Application.isPlaying)
            {
                _currentPhase = TutorialPhase.Merge;
                SetVisible(true);
                if (_bannerText != null) _bannerText.text = "Swipe block to merge";
                PositionInitialHand(lm);
                if (!_preserveBannerPos) PositionBanner();
                return;
            }

            int pieceCount = 0;
            var activePieces = lm.ActivePieces;
            if (activePieces != null && activePieces.Count > 0)
            {
                for (int i = 0; i < activePieces.Count; i++)
                {
                    PuzzlePiece p = activePieces[i];
                    if (p != null && !p.IsEscaping) pieceCount++;
                }
            }
            else
            {
                pieceCount = lm.RemainingBlocksCount;
            }

            if (pieceCount >= 2)
            {
                _currentPhase = TutorialPhase.Merge;
                SetVisible(true);
                if (_bannerText != null) _bannerText.text = "Swipe block to merge";
                if (!_preserveBannerPos) PositionBanner();
            }
            else if (pieceCount == 1)
            {
                bool changed = _currentPhase != TutorialPhase.ExitGate;
                _currentPhase = TutorialPhase.ExitGate;
                SetVisible(true);
                if (_bannerText != null) _bannerText.text = "Swipe block to exit gate";
                if (changed) _cycleTimer = 0f;
                if (!_preserveBannerPos) PositionBanner();
            }
            else
            {
                _currentPhase = TutorialPhase.Completed;
                SetVisible(false);
            }
        }

        private void PositionInitialHand(LevelManager lm)
        {
            if (_handRootObj == null || lm == null) return;
            Vector3 worldPos = lm.GridToWorld(0, 2);
            if (lm.ActivePieces != null && lm.ActivePieces.Count > 0)
            {
                PuzzlePiece leftmost = null;
                foreach (var p in lm.ActivePieces)
                {
                    if (p == null || p.IsEscaping) continue;
                    if (leftmost == null || p.transform.position.x < leftmost.transform.position.x)
                    {
                        leftmost = p;
                    }
                }
                if (leftmost != null) worldPos = leftmost.transform.position;
            }

            _handRootObj.transform.position = new Vector3(worldPos.x, worldPos.y, -2.0f);
            _handRootObj.transform.localScale = Vector3.one;
            _handRootObj.transform.localRotation = Quaternion.identity;
            if (_handSr != null) _handSr.color = Color.white;
        }

        private void SetVisible(bool visible)
        {
            if (_bannerObj != null) _bannerObj.SetActive(visible);
            else
            {
                var b = GameObject.Find("InstructionBanner");
                if (b != null) b.SetActive(visible);
            }

            if (visible)
            {
                if (_handRootObj != null) _handRootObj.SetActive(true);
                else
                {
                    var h = GameObject.Find("TutorialHand_World");
                    if (h != null) h.SetActive(true);
                }
                return;
            }

            if (_handRootObj != null) _handRootObj.SetActive(false);

            var scene = gameObject.scene;
            if (scene.isLoaded)
            {
                var roots = scene.GetRootGameObjects();
                foreach (var go in roots)
                {
                    if (go != null && go.name == "TutorialHand_World")
                    {
                        go.SetActive(false);
                    }
                }
            }
            else
            {
                var h = GameObject.Find("TutorialHand_World");
                if (h != null) h.SetActive(false);
            }
        }

        private void Update()
        {
            if (_currentPhase == TutorialPhase.Disabled || _currentPhase == TutorialPhase.Completed)
            {
                return;
            }

            bool overlayBlocked = (GameUI.Instance != null &&
                (GameUI.Instance.IsVictoryShowing || GameUI.Instance.IsTimeOutShowing || GameUI.Instance.IsBoosterTutorialShowing))
                || Time.timeScale <= 0.01f;
            if (overlayBlocked)
            {
                if (_bannerObj != null && _bannerObj.activeSelf) _bannerObj.SetActive(false);
                SetHandAlpha(0f);
                return;
            }

            if (_bannerObj != null && !_bannerObj.activeSelf)
            {
                _bannerObj.SetActive(true);
            }

            if (_bannerRect != null)
            {
                float breath = 1.0f + Mathf.Sin(Time.time * 2.5f) * 0.022f;
                _bannerRect.localScale = new Vector3(breath, breath, 1f);
            }

            bool isDragging = PlayerPieceController.Instance != null && PlayerPieceController.Instance.IsDragging;
            if (isDragging)
            {
                _isPlayerInteracting = true;
                _idleResumeTimer = 0.7f;
                SetHandAlpha(0f);
                return;
            }

            if (_isPlayerInteracting)
            {
                _idleResumeTimer -= Time.deltaTime;
                if (_idleResumeTimer <= 0f)
                {
                    _isPlayerInteracting = false;
                    _cycleTimer = 0f;
                }
                else
                {
                    SetHandAlpha(0f);
                    return;
                }
            }

            AnimateHandSwipe();
        }

        private void LateUpdate()
        {
            if (!_preserveBannerPos && _currentPhase != TutorialPhase.Disabled && _currentPhase != TutorialPhase.Completed)
            {
                PositionBanner();
            }
        }

        private void PositionBanner()
        {
            if (_bannerRect == null) return;
            Camera cam = Camera.main;
            if (cam == null || _canvasRect == null) return;

            // Convert world Y directly to Canvas local Y based on orthographic camera height
            float camHalfH = cam.orthographicSize;
            float canvasHalfH = _canvasRect.rect.height > 100f ? _canvasRect.rect.height * 0.5f : 960f;
            float worldY = 3.25f - cam.transform.position.y;
            float localY = (worldY / camHalfH) * canvasHalfH;
            localY = Mathf.Clamp(localY, 370f, 540f);
            _bannerRect.anchoredPosition = new Vector2(0f, localY);
        }

        private void SetHandAlpha(float alpha)
        {
            float clamped = Mathf.Clamp01(alpha);
            if (_handSr != null)
            {
                Color c = _handSr.color;
                c.a = clamped;
                _handSr.color = c;
            }
            if (_pressGlowSr != null && clamped <= 0.01f)
            {
                Color gc = _pressGlowSr.color;
                gc.a = 0f;
                _pressGlowSr.color = gc;
            }
        }

        private void SetPressGlowAlpha(float alpha)
        {
            if (_pressGlowSr == null) return;
            Color c = _pressGlowSr.color;
            c.a = Mathf.Clamp01(alpha);
            _pressGlowSr.color = c;
        }

        private void AnimateHandSwipe()
        {
            if (_handRootObj == null || _handSr == null) return;
            LevelManager lm = LevelManager.Instance;
            if (lm == null) return;

            List<Vector3> waypoints = GetCurrentWaypoints(lm);
            if (waypoints == null || waypoints.Count < 2)
            {
                SetHandAlpha(0f);
                return;
            }

            _cycleTimer += Time.deltaTime;
            if (_cycleTimer >= CycleDuration)
            {
                _cycleTimer = 0f;
            }

            float tCycle = _cycleTimer;
            float tMotion = Mathf.Clamp01((tCycle - 0.35f) / 1.15f);

            Vector3 tipWorldPos = SampleWaypoints(waypoints, EaseInOutCubic(tMotion));
            _handRootObj.transform.position = new Vector3(tipWorldPos.x, tipWorldPos.y, -2.0f);

            float targetAlpha;
            if (tCycle < 0.20f) targetAlpha = tCycle / 0.20f;
            else if (tCycle < 1.45f) targetAlpha = 1.0f;
            else if (tCycle < 1.70f) targetAlpha = 1.0f - (tCycle - 1.45f) / 0.25f;
            else targetAlpha = 0f;
            SetHandAlpha(targetAlpha);

            float scale;
            float rotZ = 0f;
            float pressAlpha = 0f;
            if (tCycle < 0.20f)
            {
                scale = Mathf.Lerp(1.10f, 1.0f, tCycle / 0.20f);
            }
            else if (tCycle < 0.35f)
            {
                float p = (tCycle - 0.20f) / 0.15f;
                scale = Mathf.Lerp(1.0f, 0.86f, p);
                rotZ = Mathf.Lerp(0f, -5f, p);
                pressAlpha = p * 0.65f * targetAlpha;
            }
            else if (tCycle < 1.45f)
            {
                scale = 0.86f;
                rotZ = -5f;
                pressAlpha = (0.55f + 0.12f * Mathf.Sin(tCycle * 10f)) * targetAlpha;
            }
            else
            {
                float r = Mathf.Clamp01((tCycle - 1.45f) / 0.15f);
                scale = Mathf.Lerp(0.86f, 1.0f, r);
                rotZ = Mathf.Lerp(-5f, 0f, r);
                pressAlpha = (1f - r) * 0.55f * targetAlpha;
            }

            SetPressGlowAlpha(pressAlpha);
            _handRootObj.transform.localScale = new Vector3(scale, scale, 1f);
            _handRootObj.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        }

        private List<Vector3> GetCurrentWaypoints(LevelManager lm)
        {
            var pieces = lm.ActivePieces;
            if (pieces == null) return null;

            List<Vector3> waypoints = new List<Vector3>();

            if (_currentPhase == TutorialPhase.Merge)
            {
                PuzzlePiece pieceA = null;
                PuzzlePiece pieceB = null;

                foreach (var p in pieces)
                {
                    if (p == null || p.IsEscaping) continue;
                    if (pieceA == null) pieceA = p;
                    else if (pieceB == null) pieceB = p;
                }

                if (pieceA == null || pieceB == null) return null;

                if (pieceA.transform.position.x > pieceB.transform.position.x)
                {
                    var temp = pieceA;
                    pieceA = pieceB;
                    pieceB = temp;
                }

                waypoints.Add(pieceA.transform.position);
                waypoints.Add(pieceB.transform.position);
            }
            else if (_currentPhase == TutorialPhase.ExitGate)
            {
                PuzzlePiece targetPiece = null;
                foreach (var p in pieces)
                {
                    if (p != null && !p.IsEscaping) { targetPiece = p; break; }
                }

                if (targetPiece == null) return null;

                var gates = lm.Gates;
                if (gates == null || gates.Count == 0 || gates[0] == null) return null;

                ExitGateView targetGate = gates[0];
                Vector3 gatePos = targetGate.transform.position;
                Vector3 piecePos = targetPiece.transform.position;
                Vector2Int origin = targetPiece.GridOrigin;

                waypoints.Add(piecePos);

                int gateCol = (targetGate.TriggerCoords != null && targetGate.TriggerCoords.Count > 0)
                    ? targetGate.TriggerCoords[0].x
                    : 2;
                if (origin.x != gateCol)
                {
                    Vector3 corridorCorner = lm.GridToWorld(gateCol, origin.y);
                    waypoints.Add(corridorCorner);
                }

                waypoints.Add(gatePos);
            }

            return waypoints;
        }

        private Vector3 SampleWaypoints(List<Vector3> pts, float t)
        {
            if (pts.Count == 0) return Vector3.zero;
            if (pts.Count == 1) return pts[0];
            if (pts.Count == 2) return Vector3.Lerp(pts[0], pts[1], t);

            float totalDist = 0f;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                totalDist += Vector3.Distance(pts[i], pts[i + 1]);
            }

            if (totalDist < 0.001f) return pts[0];

            float targetDist = t * totalDist;
            float accum = 0f;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                float segmentDist = Vector3.Distance(pts[i], pts[i + 1]);
                if (accum + segmentDist >= targetDist)
                {
                    float segT = (targetDist - accum) / segmentDist;
                    return Vector3.Lerp(pts[i], pts[i + 1], segT);
                }
                accum += segmentDist;
            }

            return pts[pts.Count - 1];
        }

        private float EaseInOutCubic(float t)
        {
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }
    }
}
