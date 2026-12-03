using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using BlockMergePuzzle.Audio;
using BlockMergePuzzle.Core;
using BlockMergePuzzle.Utils;

namespace BlockMergePuzzle.UI
{
    public enum HomeLevelDifficulty
    {
        Easy,
        Hard,
        SuperHard
    }

    public class HomeUI : MonoBehaviour
    {
        public static HomeUI Instance { get; private set; }

        [Header("Home Scene Settings")]
        [Tooltip("0 = tự đọc từ BMP_CurrentLevel; nhập > 0 để xem thử độ khó từng level (VD: 1=Easy, 3=Hard, 5=SuperHard).")]
        [SerializeField] private int _previewLevelOverride = 0;

        [Header("Cỡ Số Các Level (Chỉnh trực tiếp tại đây)")]
        [Tooltip("Font tùy chỉnh cho số level (để trống = tự dùng Assets/Resources/Fonts/HomeLevelFont.ttf).")]
        [SerializeField] private Font _levelNumberFontOverride;

        [Tooltip("Kiểu chữ khi dùng font tùy chỉnh / HomeLevelFont (mặc định Normal vì HomeLevelFont đã là nét Black dày sẵn).")]
        [SerializeField] private FontStyle _levelNumberFontStyle = FontStyle.Normal;

        [Tooltip("Tỉ lệ phóng to / thu nhỏ đồng loạt TẤT CẢ các cỡ số level.")]
        [Range(0.5f, 2.0f)]
        [SerializeField] private float _allLevelNumbersScale = 1.0f;

        [Tooltip("Cỡ số ô đang chọn (Node_0 - ô lớn nằm ngay trên nút PLAY).")]
        [Range(24, 140)]
        [SerializeField] private int _activeNodeFontSize = 72;

        [Tooltip("Cỡ số ô level kế tiếp thứ 1 (Node_1).")]
        [Range(24, 140)]
        [SerializeField] private int _node1FontSize = 58;

        [Tooltip("Cỡ số ô level kế tiếp thứ 2 (Node_2).")]
        [Range(24, 140)]
        [SerializeField] private int _node2FontSize = 58;

        [Tooltip("Cỡ số ô level mờ trên cùng (Node_3).")]
        [Range(24, 140)]
        [SerializeField] private int _node3FontSize = 58;

        [Tooltip("Cỡ số các ô level trong bảng chọn Levels (Tab Collection / Cards).")]
        [Range(24, 140)]
        [SerializeField] private int _collectionLevelFontSize = 54;

        [Tooltip("Thu nhỏ nhẹ khi số level có từ 2 chữ số trở lên (VD: 0.90 để số 33, 100 gọn hơn; để 1.0 nếu giữ nguyên cỡ).")]
        [Range(0.6f, 1.0f)]
        [SerializeField] private float _multiDigitScale = 1.0f;

        [Tooltip("Dịch vị trí dọc (Y) của chữ số trên các ô thang level (Node_0..Node_3).")]
        [Range(-25f, 35f)]
        [SerializeField] private float _ladderNumberOffsetY = 8f;

        [Tooltip("Dịch vị trí dọc (Y) của chữ số trên các ô trong bảng chọn Levels.")]
        [Range(-25f, 35f)]
        [SerializeField] private float _collectionNumberOffsetY = 6f;

        [Header("Remove Ads Popup Settings")]
        [SerializeField] private string _removeAdsPriceText = "₫264,000";
        [SerializeField] private int _removeAdsBonusCoins = 600;
        [SerializeField] private int _removeAdsBonusBoosterCount = 3;

        [Header("Add More Lives Popup Settings")]
        [SerializeField] private int _refillLivesCoinCost = 900;
        [SerializeField] private int _starterBrickCoins = 450;
        [SerializeField] private int _starterBrickBoosterCount = 1;
        [SerializeField] private string _starterBrickDiscountText = "-75%";
        [SerializeField] private string _starterBrickPriceText = "₫52,000";

        private const string PrefCurrentLevelKey = "BMP_CurrentLevel";
        private const string PrefCoinsKey = "BMP_TotalCoins";
        private const string PrefLivesKey = "BMP_Lives";
        private const string PrefFbClaimedKey = "BMP_FbRewardClaimed";
        private const string PrefNoAdsKey = "BMP_NoAdsPurchased";
        private const string PrefSoundKey = SoundManager.PrefSoundKey;
        private const string PrefMusicKey = SoundManager.PrefMusicKey;
        private const string PrefMasterVolumeKey = SoundManager.PrefMasterVolumeKey;
        private const string PrefAudioMutedKey = SoundManager.PrefAudioMutedKey;
        private const string PrefVibrationKey = "BMP_VibrationEnabled";
        private const string PrefJustWonLevelKey = "BMP_JustWonLevel";
        private const string PrefBoosterFreezeKey = "BMP_BoosterFreeze";
        private const string PrefBoosterMagnetKey = "BMP_BoosterMagnet";
        private const string PrefBoosterWandKey = "BMP_BoosterWand";

        private const int DefaultLives = 5;
        private const int MaxLives = 5;
        private const int DefaultCoins = 356;
        private const int MaxPlayableLevel = 10;

        private Canvas _canvas;
        private CanvasScaler _scaler;

        private RectTransform _ambientStarsRoot;
        private Text _livesCountText;
        private Text _livesStatusText;
        private Text _coinsCountText;
        private Button _livesBtn;
        private Button _coinsBtn;
        private Button _settingsBtn;

        private GameObject _homeContentRoot;
        private Button _fbBtn;
        private GameObject _fbBadgeObj;
        private Button _removeAdsBtn;

        private RectTransform[] _nodeRects = new RectTransform[4];
        private Image[] _nodeBgImgs = new Image[4];
        private Text[] _nodeNumberTexts = new Text[4];
        private Shadow[] _nodeNumberShadows = new Shadow[4];
        private CanvasGroup[] _nodeGroups = new CanvasGroup[4];
        private Image _activeNodeGlowImg;
        private RectTransform _activeNodeGlowRect;

        private RectTransform _playContainerRect;
        private Image _playAuraImg;
        private RectTransform _playAuraRect;
        private Button _playBtn;
        private Image _playBtnImg;
        private RectTransform _playBtnRect;
        private RectTransform _playShineRect;

        private GameObject _shopPanel;
        private ScrollRect _shopScrollRect;
        private GameObject _collectionPanel;
        private RectTransform[] _collectionTileRects;
        private Image[] _collectionTileImgs;
        private Text[] _collectionNumberTexts;

        private RectTransform[] _tabRects = new RectTransform[3];
        private Image[] _tabBgImgs = new Image[3];
        private RectTransform[] _tabIconRects = new RectTransform[3];
        private Image[] _tabIconImgs = new Image[3];
        private Text[] _tabLabelTexts = new Text[3];
        private Image[] _tabGlowImgs = new Image[3];
        private int _activeTabIndex = 1; // 0 = Shop, 1 = Home, 2 = Collection

        private GameObject _settingsPanel;
        private Image _soundIconImg;
        private Image _soundToggleImg;
        private Image _musicIconImg;
        private Image _musicToggleImg;
        private Image _volumeIconImg;
        private Text _volumePercentText;
        private Slider _volumeSlider;
        private Image _volumeSliderTrackImg;
        private Image _volumeSliderFillImg;
        private Image _volumeSliderHandleImg;
        private Button _volumeDownBtn;
        private Button _volumeUpBtn;
        private Image _muteIconImg;
        private Image _muteBtnImg;
        private Text _muteBtnLabel;
        private Button _muteToggleBtn;
        private bool _soundEnabled = true;
        private bool _musicEnabled = true;
        private float _masterVolume = 1.0f;
        private bool _isMuted = false;
        private bool _isUpdatingVolumeSlider = false;

        private GameObject _removeAdsPanel;
        private CanvasGroup _removeAdsCanvasGroup;
        private RectTransform _removeAdsDialogRect;
        private RectTransform _removeAdsBuyBtnRect;
        private RectTransform _removeAdsBuyShineRect;
        private Text _removeAdsPriceLabel;
        private CanvasGroup _removeAdsTapContinueGroup;
        private RectTransform _removeAdsHeroFreezeRect;
        private RectTransform _removeAdsHeroWandRect;
        private RectTransform _removeAdsHeroMagnetRect;
        private RectTransform _removeAdsBottomGlowRect;
        private Coroutine _removeAdsAnimCoroutine;

        // Add More Lives Popup references
        private GameObject _addLivesPanel;
        private CanvasGroup _addLivesCanvasGroup;
        private RectTransform _addLivesDialogRect;
        private RectTransform _addLivesHeroHeartRect;
        private RectTransform _addLivesStarterShineRect;
        private Text _addLivesHeartCountText;
        private Text _addLivesTimerText;
        private Text _addLivesRefillCostText;
        private Text _addLivesStarterCoinsText;
        private Text _addLivesDiscountTagText;
        private Text _addLivesStarterPriceText;
        private Text _addLivesBooster1CountText;
        private Text _addLivesBooster2CountText;
        private Text _addLivesBooster3CountText;
        private Button _addLivesRefillBtn;
        private Button _addLivesAdBtn;
        private Button _addLivesStarterBtn;
        private Coroutine _addLivesAnimCoroutine;

        private GameObject _feedbackBanner;
        private CanvasGroup _feedbackCanvasGroup;
        private Text _feedbackText;
        private Coroutine _feedbackCoroutine;

        private float _idleTime = 0f;
        private float _lifeRegenTimer = 28f * 60f + 15f;
        private bool _isLoadingLevel = false;
#if UNITY_EDITOR
        private bool _editorRefreshPending = false;
#endif

        private static readonly Color EasyGlowColor = new Color(0.32f, 0.96f, 0.24f, 0.78f);
        private static readonly Color HardGlowColor = new Color(1.00f, 0.44f, 0.14f, 0.86f);
        private static readonly Color SuperHardGlowColor = new Color(0.76f, 0.30f, 1.00f, 0.88f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _soundEnabled = PlayerPrefs.GetInt(PrefSoundKey, 1) == 1;
            _musicEnabled = PlayerPrefs.GetInt(PrefMusicKey, 1) == 1;
            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolumeKey, 1.0f));
            _isMuted = PlayerPrefs.GetInt(PrefAudioMutedKey, 0) == 1;
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SoundEnabled = _soundEnabled;
                SoundManager.Instance.MusicEnabled = _musicEnabled;
                SoundManager.Instance.SetMasterVolume(_masterVolume, unmuteIfPositive: false);
                SoundManager.Instance.IsMuted = _isMuted;
            }

            if (transform.childCount > 0)
            {
                BindExistingUI();
            }
            else
            {
                BuildHomeUIHierarchy();
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (!PlayerPrefs.HasKey(PrefLivesKey)) PlayerPrefs.SetInt(PrefLivesKey, DefaultLives);
            if (!PlayerPrefs.HasKey(PrefCoinsKey)) PlayerPrefs.SetInt(PrefCoinsKey, DefaultCoins);
            if (!PlayerPrefs.HasKey(PrefCurrentLevelKey)) PlayerPrefs.SetInt(PrefCurrentLevelKey, 1);
            PlayerPrefs.Save();

            RefreshHomeDisplay();
            SetActiveTab(1, playSound: false);

            if (PlayerPrefs.GetInt(PrefJustWonLevelKey, 0) == 1)
            {
                PlayerPrefs.SetInt(PrefJustWonLevelKey, 0);
                PlayerPrefs.Save();
                StartCoroutine(CoCelebrateReturnedFromWin());
            }
        }

        private IEnumerator CoCelebrateReturnedFromWin()
        {
            yield return new WaitForSecondsRealtime(0.08f);

            if (_coinsBtn != null)
            {
                StartCoroutine(CoPunch(_coinsBtn.transform));
            }

            RectTransform activeNode = _nodeRects != null && _nodeRects.Length > 0 ? _nodeRects[0] : null;
            if (activeNode == null) yield break;

            float elapsed = 0f;
            const float dur = 0.36f;
            while (elapsed < dur && activeNode != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float s;
                if (t < 0.55f)
                {
                    float k = Mathf.Sin((t / 0.55f) * Mathf.PI * 0.5f);
                    s = Mathf.Lerp(0.85f, 1.14f, k);
                }
                else
                {
                    float k2 = (t - 0.55f) / 0.45f;
                    s = Mathf.Lerp(1.14f, 1.0f, k2);
                }
                activeNode.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (activeNode != null) activeNode.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnValidate()
        {
            _previewLevelOverride = Mathf.Max(0, _previewLevelOverride);
            _allLevelNumbersScale = Mathf.Clamp(_allLevelNumbersScale, 0.5f, 2.0f);
            _activeNodeFontSize = Mathf.Clamp(_activeNodeFontSize, 16, 180);
            _node1FontSize = Mathf.Clamp(_node1FontSize, 16, 180);
            _node2FontSize = Mathf.Clamp(_node2FontSize, 16, 180);
            _node3FontSize = Mathf.Clamp(_node3FontSize, 16, 180);
            _collectionLevelFontSize = Mathf.Clamp(_collectionLevelFontSize, 16, 180);
            _multiDigitScale = Mathf.Clamp(_multiDigitScale, 0.5f, 1.0f);

            if (transform.childCount == 0) return;

            if (Application.isPlaying)
            {
                if (_nodeBgImgs[0] == null) BindExistingUI();
                RefreshHomeDisplay();
                return;
            }

#if UNITY_EDITOR
            if (!_editorRefreshPending)
            {
                _editorRefreshPending = true;
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    _editorRefreshPending = false;
                    if (this == null || transform == null || transform.childCount == 0) return;
                    if (_nodeBgImgs[0] == null) BindExistingUI();
                    RefreshHomeDisplay();
                    UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                };
            }
#endif
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            float dt = Time.unscaledDeltaTime;
            _idleTime += dt;

            int lives = PlayerPrefs.GetInt(PrefLivesKey, DefaultLives);
            if (lives < MaxLives)
            {
                _lifeRegenTimer -= dt;
                if (_lifeRegenTimer <= 0f)
                {
                    _lifeRegenTimer = 30f * 60f;
                    lives = Mathf.Min(MaxLives, lives + 1);
                    PlayerPrefs.SetInt(PrefLivesKey, lives);
                    PlayerPrefs.Save();
                    if (_livesCountText != null) _livesCountText.text = lives.ToString();
                }
                if (_livesStatusText != null) _livesStatusText.text = FormatTimeMMSS(_lifeRegenTimer);
            }

            if (_ambientStarsRoot != null)
            {
                for (int i = 0; i < _ambientStarsRoot.childCount; i++)
                {
                    Transform st = _ambientStarsRoot.GetChild(i);
                    if (st == null) continue;
                    float s = 0.65f + 0.40f * Mathf.Sin(_idleTime * 2.8f + i * 1.15f);
                    st.localScale = new Vector3(s, s, 1f);
                }
            }

            if (_homeContentRoot != null && _homeContentRoot.activeSelf)
            {
                if (_activeNodeGlowRect != null)
                {
                    float gPulse = 1.0f + Mathf.Sin(_idleTime * 2.6f) * 0.06f;
                    _activeNodeGlowRect.localScale = new Vector3(gPulse, gPulse, 1f);
                }
                if (_playContainerRect != null)
                {
                    float pPulse = 1.0f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(_idleTime * 2.2f)), 4f) * 0.032f;
                    _playContainerRect.localScale = new Vector3(pPulse, pPulse, 1f);
                }
                if (_playAuraRect != null)
                {
                    float aPulse = 1.0f + Mathf.Sin(_idleTime * 2.2f) * 0.05f;
                    _playAuraRect.localScale = new Vector3(aPulse, aPulse, 1f);
                }
                if (_playShineRect != null)
                {
                    float cycle = _idleTime % 2.8f;
                    float sx = cycle < 0.65f ? Mathf.Lerp(-360f, 360f, cycle / 0.65f) : -360f;
                    _playShineRect.anchoredPosition = new Vector2(sx, 0f);
                }
            }

            if (_tabGlowImgs != null && _activeTabIndex >= 0 && _activeTabIndex < _tabGlowImgs.Length && _tabGlowImgs[_activeTabIndex] != null)
            {
                float s = 1.0f + Mathf.Sin(_idleTime * 2.5f) * 0.04f;
                _tabGlowImgs[_activeTabIndex].rectTransform.localScale = new Vector3(s, s, 1f);
            }

            if (_removeAdsPanel != null && _removeAdsPanel.activeSelf)
            {
                if (_removeAdsHeroFreezeRect != null)
                {
                    _removeAdsHeroFreezeRect.anchoredPosition = new Vector2(-186f, 88f + Mathf.Sin(_idleTime * 2.2f) * 3.5f);
                }
                if (_removeAdsHeroWandRect != null)
                {
                    _removeAdsHeroWandRect.anchoredPosition = new Vector2(204f, 242f + Mathf.Sin(_idleTime * 2.2f + 1.4f) * 3.5f);
                }
                if (_removeAdsHeroMagnetRect != null)
                {
                    _removeAdsHeroMagnetRect.anchoredPosition = new Vector2(184f, 88f + Mathf.Sin(_idleTime * 2.2f + 2.8f) * 3.5f);
                }
                if (_removeAdsBottomGlowRect != null)
                {
                    float gs = 1.0f + Mathf.Sin(_idleTime * 2.6f) * 0.06f;
                    _removeAdsBottomGlowRect.localScale = new Vector3(gs, gs, 1f);
                }
                if (_removeAdsBuyShineRect != null)
                {
                    float cycle = _idleTime % 2.6f;
                    float sx = cycle < 0.65f ? Mathf.Lerp(-340f, 340f, cycle / 0.65f) : -340f;
                    _removeAdsBuyShineRect.anchoredPosition = new Vector2(sx, 0f);
                }
                if (_removeAdsTapContinueGroup != null)
                {
                    _removeAdsTapContinueGroup.alpha = 0.62f + 0.38f * (0.5f + 0.5f * Mathf.Sin(_idleTime * 3.0f));
                }
            }

            if (_addLivesPanel != null && _addLivesPanel.activeSelf)
            {
                UpdateAddLivesDynamicLabels();
                if (_addLivesHeroHeartRect != null)
                {
                    float pulse = 1.0f + 0.025f * Mathf.Sin(_idleTime * 2.6f);
                    _addLivesHeroHeartRect.localScale = new Vector3(pulse, pulse, 1f);
                }
                if (_addLivesStarterShineRect != null)
                {
                    float period = 2.8f;
                    float t = (_idleTime % period) / period;
                    float x = Mathf.Lerp(-520f, 520f, t);
                    _addLivesStarterShineRect.anchoredPosition = new Vector2(x, 0f);
                }
            }
        }

        public static HomeLevelDifficulty GetLevelDifficulty(int levelNumber)
        {
            if (levelNumber <= 0) return HomeLevelDifficulty.Easy;
            if (CustomLevelRepository.TryGetLevel(levelNumber, out CustomLevelData customData) &&
                !string.IsNullOrEmpty(customData.difficulty))
            {
                if (Enum.TryParse(customData.difficulty, true, out HomeLevelDifficulty customDiff))
                {
                    return customDiff;
                }
            }
            if (levelNumber <= 10)
            {
                return (levelNumber == 6 || levelNumber == 10)
                    ? HomeLevelDifficulty.Hard
                    : HomeLevelDifficulty.Easy;
            }

            int mod = levelNumber % 5;
            if (mod == 0) return HomeLevelDifficulty.SuperHard;
            if (mod == 3) return HomeLevelDifficulty.Hard;
            return HomeLevelDifficulty.Easy;
        }

        public void SetPreviewLevel(int levelNumber)
        {
            _previewLevelOverride = Mathf.Max(0, levelNumber);
            if (transform.childCount == 0)
            {
                BuildHomeUIHierarchy();
            }
            else if (_nodeBgImgs[0] == null)
            {
                BindExistingUI();
            }
            RefreshHomeDisplay();
        }

        public int GetActiveLevelNumber()
        {
            if (_previewLevelOverride > 0) return _previewLevelOverride;
            return Mathf.Max(1, PlayerPrefs.GetInt(PrefCurrentLevelKey, 1));
        }

        [ContextMenu("Áp Dụng Cỡ Số Level Ngay")]
        public void ApplyLevelNumberSizesNow()
        {
            if (transform.childCount == 0) return;
            if (_nodeBgImgs[0] == null) BindExistingUI();
            RefreshHomeDisplay();
        }

        [ContextMenu("Khôi Phục Cỡ Số Level Mặc Định")]
        public void ResetLevelNumberSizesToDefault()
        {
            _allLevelNumbersScale = 1.0f;
            _activeNodeFontSize = 72;
            _node1FontSize = 58;
            _node2FontSize = 58;
            _node3FontSize = 58;
            _collectionLevelFontSize = 54;
            _multiDigitScale = 1.0f;
            _ladderNumberOffsetY = 8f;
            _collectionNumberOffsetY = 6f;
            _levelNumberFontStyle = FontStyle.Normal;
            if (transform.childCount > 0)
            {
                if (_nodeBgImgs[0] == null) BindExistingUI();
                RefreshHomeDisplay();
            }
        }

        [ContextMenu("Rebuild Home UI")]
        public void RebuildHomeUI()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Destroy(transform.GetChild(i).gameObject);
                else DestroyImmediate(transform.GetChild(i).gameObject);
            }

            BuildHomeUIHierarchy();
            RefreshHomeDisplay();
            SetActiveTab(1, playSound: false);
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
            Transform topBar = transform.Find("TopBar");
            Transform homeContent = transform.Find("HomeContentRoot");
            Transform navBar = transform.Find("BottomNavBar");
            Transform settingsTr = transform.Find("SettingsPanel");
            Transform feedbackTr = transform.Find("FeedbackBanner");

            if (bgLayer == null || topBar == null || homeContent == null || navBar == null ||
                homeContent.Find("LadderGroup/Node_0") == null ||
                homeContent.Find("LadderGroup/PlayButtonContainer/Btn_Play") == null)
            {
                RebuildHomeUI();
                return;
            }

            _ambientStarsRoot = bgLayer.Find("AmbientStars") as RectTransform;

            // TopBar
            Transform livesTr = topBar.Find("Btn_Lives");
            if (livesTr != null)
            {
                _livesBtn = livesTr.GetComponent<Button>();
                _livesCountText = livesTr.Find("LivesCountText")?.GetComponent<Text>();
                _livesStatusText = livesTr.Find("LivesStatusText")?.GetComponent<Text>();
                RebindButton(_livesBtn, OnLivesPillClicked);
            }

            Transform coinsTr = topBar.Find("Btn_Coins");
            if (coinsTr != null)
            {
                _coinsBtn = coinsTr.GetComponent<Button>();
                _coinsCountText = coinsTr.Find("CoinsCountText")?.GetComponent<Text>();
                RebindButton(_coinsBtn, OnCoinsPillClicked);
            }

            Transform gearTr = topBar.Find("Btn_Settings");
            if (gearTr != null)
            {
                _settingsBtn = gearTr.GetComponent<Button>();
                RebindButton(_settingsBtn, OnSettingsClicked);
            }

            // HomeContentRoot
            _homeContentRoot = homeContent.gameObject;
            Transform fbTr = homeContent.Find("Btn_Facebook");
            if (fbTr != null)
            {
                _fbBtn = fbTr.GetComponent<Button>();
                _fbBadgeObj = fbTr.Find("RewardPill")?.gameObject;
                RebindButton(_fbBtn, OnFacebookClicked);
            }

            Transform noAdsTr = homeContent.Find("Btn_RemoveAds");
            if (noAdsTr != null)
            {
                _removeAdsBtn = noAdsTr.GetComponent<Button>();
                RebindButton(_removeAdsBtn, OnRemoveAdsClicked);
            }

            Transform ladderTr = homeContent.Find("LadderGroup");
            if (ladderTr != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    Transform nodeTr = ladderTr.Find("Node_" + i);
                    if (nodeTr == null) continue;
                    _nodeRects[i] = nodeTr as RectTransform;
                    _nodeBgImgs[i] = nodeTr.GetComponent<Image>();
                    _nodeGroups[i] = nodeTr.GetComponent<CanvasGroup>();
                    _nodeNumberTexts[i] = nodeTr.Find("LevelNumText")?.GetComponent<Text>();
                    _nodeNumberShadows[i] = _nodeNumberTexts[i]?.GetComponent<Shadow>();
                    if (i == 0)
                    {
                        Transform glowTr = nodeTr.Find("NodeGlow");
                        _activeNodeGlowRect = glowTr as RectTransform;
                        _activeNodeGlowImg = glowTr?.GetComponent<Image>();
                    }
                    int idx = i;
                    Button nBtn = nodeTr.GetComponent<Button>();
                    RebindButton(nBtn, () => OnLadderNodeClicked(idx));
                }

                Transform playContTr = ladderTr.Find("PlayButtonContainer");
                if (playContTr != null)
                {
                    _playContainerRect = playContTr as RectTransform;
                    Transform auraTr = playContTr.Find("PlayAura");
                    _playAuraRect = auraTr as RectTransform;
                    _playAuraImg = auraTr?.GetComponent<Image>();
                    Transform playBtnTr = playContTr.Find("Btn_Play");
                    if (playBtnTr != null)
                    {
                        _playBtnRect = playBtnTr as RectTransform;
                        _playBtnImg = playBtnTr.GetComponent<Image>();
                        _playBtn = playBtnTr.GetComponent<Button>();
                        _playShineRect = playBtnTr.Find("ShineClip/ShineSweep") as RectTransform;
                        RebindButton(_playBtn, OnPlayClicked);
                    }
                }
            }

            // ShopPanel & CollectionPanel
            _shopPanel = transform.Find("ShopPanel")?.gameObject;
            if (_shopPanel != null) BindShopPanel(_shopPanel.transform);

            _collectionPanel = transform.Find("CollectionPanel")?.gameObject;
            if (_collectionPanel != null) BindCollectionPanel(_collectionPanel.transform);

            // BottomNavBar
            string[] tabNames = { "Tab_Shop", "Tab_Home", "Tab_Collection" };
            for (int i = 0; i < 3; i++)
            {
                Transform tTr = navBar.Find(tabNames[i]);
                if (tTr == null) continue;
                _tabRects[i] = tTr as RectTransform;
                _tabBgImgs[i] = tTr.GetComponent<Image>();
                _tabGlowImgs[i] = tTr.Find("TabGlow")?.GetComponent<Image>();
                Transform iconTr = tTr.Find("TabIcon");
                _tabIconRects[i] = iconTr as RectTransform;
                _tabIconImgs[i] = iconTr?.GetComponent<Image>();
                _tabLabelTexts[i] = tTr.Find("TabLabel")?.GetComponent<Text>();
                int tabIdx = i;
                RebindButton(tTr.GetComponent<Button>(), () => SetActiveTab(tabIdx, playSound: true));
            }

            if (settingsTr != null)
            {
                _settingsPanel = settingsTr.gameObject;
                BindSettingsPanel(_settingsPanel.transform);
            }

            Transform removeAdsTr = transform.Find("RemoveAdsPanel");
            if (removeAdsTr != null)
            {
                _removeAdsPanel = removeAdsTr.gameObject;
                BindRemoveAdsPanel(removeAdsTr);
            }
            else
            {
                Font fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (fallbackFont == null) fallbackFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                BuildRemoveAdsPanel(fallbackFont);
                if (_removeAdsPanel != null && feedbackTr != null)
                {
                    _removeAdsPanel.transform.SetSiblingIndex(Mathf.Max(0, feedbackTr.GetSiblingIndex()));
                }
            }

            Transform addLivesTr = transform.Find("AddLivesPanel");
            if (addLivesTr != null)
            {
                BindAddLivesPanel(addLivesTr);
            }
            else
            {
                Font fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (fallbackFont == null) fallbackFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                BuildAddLivesPanel(fallbackFont);
                if (_addLivesPanel != null && feedbackTr != null)
                {
                    _addLivesPanel.transform.SetSiblingIndex(Mathf.Max(0, feedbackTr.GetSiblingIndex()));
                }
            }

            if (feedbackTr != null)
            {
                _feedbackBanner = feedbackTr.gameObject;
                _feedbackCanvasGroup = _feedbackBanner.GetComponent<CanvasGroup>();
                _feedbackText = _feedbackBanner.GetComponentInChildren<Text>(true);
                _feedbackBanner.transform.SetAsLastSibling();
            }

            EnsureHomeSprites();
            RefreshHomeDisplay();
        }

        private void EnsureHomeSprites()
        {
            Sprite bgSp = GemSpriteManager.GetBackgroundSprite();
            Sprite flareSp = GemSpriteManager.GetWinHelperSprite("win_star_flare") ?? SpriteGenerator.GetStarFlareSprite();
            Sprite glowSp = GemSpriteManager.GetWinHelperSprite("win_radial_glow") ?? SpriteGenerator.GetRadialGlowSprite();
            Sprite shineSp = GemSpriteManager.GetWinHelperSprite("win_shine_sweep") ?? SpriteGenerator.GetWinShineSweepSprite();

            Sprite heartSp = GemSpriteManager.GetHomeSceneSprite("heart");
            Sprite coinsSp = GemSpriteManager.GetHomeSceneSprite("coins");
            Sprite uiBg1Sp = GemSpriteManager.GetHomeSceneSprite("UI_BG1");
            Sprite settingIconSp = GemSpriteManager.GetHomeSceneSprite("UI_setting");
            Sprite noAdsSp = GemSpriteManager.GetHomeSceneSprite("No ads");
            Sprite fbIconSp = GemSpriteManager.GetHomeHelperSprite("home_fb_icon") ?? SpriteGenerator.GetHomeFacebookIconSprite();
            Sprite badgePillSp = GemSpriteManager.GetHomeHelperSprite("home_badge_pill") ?? SpriteGenerator.GetHomeBadgePillSprite();
            Sprite beamSp = GemSpriteManager.GetHomeHelperSprite("home_ladder_beam") ?? SpriteGenerator.GetHomeLadderBeamSprite();
            Sprite coinSp = GemSpriteManager.GetWinSceneSprite("Coin");

            SetImageSprite(transform.Find("BackgroundLayer/BgImage"), bgSp);
            if (_ambientStarsRoot != null)
            {
                for (int i = 0; i < _ambientStarsRoot.childCount; i++)
                {
                    SetImageSprite(_ambientStarsRoot.GetChild(i), flareSp);
                }
            }

            SetImageSprite(transform.Find("TopBar/Btn_Lives"), heartSp);
            SetImageSprite(transform.Find("TopBar/Btn_Coins"), coinsSp);
            SetImageSprite(transform.Find("TopBar/Btn_Settings"), uiBg1Sp);
            SetImageSprite(transform.Find("TopBar/Btn_Settings/SettingsIcon"), settingIconSp);

            Transform homeContent = transform.Find("HomeContentRoot");
            if (homeContent != null)
            {
                SetImageSprite(homeContent.Find("Btn_Facebook"), uiBg1Sp);
                SetImageSprite(homeContent.Find("Btn_Facebook/FbIcon"), fbIconSp);
                SetImageSprite(homeContent.Find("Btn_Facebook/RewardPill"), badgePillSp, Image.Type.Sliced);
                SetImageSprite(homeContent.Find("Btn_Facebook/RewardPill/CoinIcon"), coinSp);
                SetImageSprite(homeContent.Find("Btn_RemoveAds"), noAdsSp);
                SetImageSprite(homeContent.Find("LadderGroup/LadderBeam"), beamSp);
                SetImageSprite(homeContent.Find("LadderGroup/Node_0/NodeGlow"), glowSp);
                SetImageSprite(homeContent.Find("LadderGroup/PlayButtonContainer/PlayAura"), glowSp);
                SetImageSprite(homeContent.Find("LadderGroup/PlayButtonContainer/Btn_Play/ShineClip/ShineSweep"), shineSp);
            }

            string[] tabNames = { "Tab_Shop", "Tab_Home", "Tab_Collection" };
            string[] tabIcons = { "shop", "home", "collection" };
            Transform navBar = transform.Find("BottomNavBar");
            if (navBar != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    Transform tTr = navBar.Find(tabNames[i]);
                    if (tTr == null) continue;
                    SetImageSprite(tTr.Find("TabGlow"), glowSp);
                    SetImageSprite(tTr.Find("TabIcon"), GemSpriteManager.GetHomeSceneSprite(tabIcons[i]));
                }
            }

            Font levelFont = GetResolvedLevelNumberFont();
            if (levelFont != null)
            {
                FontStyle style = GetResolvedLevelNumberFontStyle(levelFont);
                for (int i = 0; i < 4; i++)
                {
                    if (_nodeNumberTexts[i] != null)
                    {
                        _nodeNumberTexts[i].font = levelFont;
                        _nodeNumberTexts[i].fontStyle = style;
                    }
                }
                if (_collectionNumberTexts != null)
                {
                    for (int i = 0; i < _collectionNumberTexts.Length; i++)
                    {
                        if (_collectionNumberTexts[i] != null)
                        {
                            _collectionNumberTexts[i].font = levelFont;
                            _collectionNumberTexts[i].fontStyle = style;
                        }
                    }
                }
            }

            EnsureShopPanelSprites();
            EnsureRemoveAdsPanelSprites();
            EnsureAddLivesPanelSprites();
        }

        private void BuildHomeUIHierarchy()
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
            BuildTopBar(font);
            BuildHomeContent(font);
            BuildShopPanel(font);
            BuildCollectionPanel(font);
            BuildBottomNavBar(font);
            BuildSettingsPanel(font);
            BuildRemoveAdsPanel(font);
            BuildAddLivesPanel(font);
            BuildFeedbackBanner(font);

            RefreshHomeDisplay();
        }

        private void BuildBackgroundLayer()
        {
            GameObject bgLayer = CreateContainer("BackgroundLayer", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            GameObject bgImgObj = CreateContainer("BgImage", bgLayer.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image bgImg = bgImgObj.AddComponent<Image>();
            bgImg.sprite = GemSpriteManager.GetBackgroundSprite();
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;

            AspectRatioFitter fitter = bgImgObj.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            if (bgImg.sprite != null && bgImg.sprite.rect.height > 0f)
            {
                fitter.aspectRatio = bgImg.sprite.rect.width / bgImg.sprite.rect.height;
            }
            else
            {
                fitter.aspectRatio = 0.45f;
            }

            GameObject starsObj = CreateContainer("AmbientStars", bgLayer.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _ambientStarsRoot = starsObj.GetComponent<RectTransform>();
            Sprite flareSp = GemSpriteManager.GetWinHelperSprite("win_star_flare") ?? SpriteGenerator.GetStarFlareSprite();

            Vector2[] starAnchors = {
                new Vector2(0.18f, 0.72f), new Vector2(0.84f, 0.78f),
                new Vector2(0.14f, 0.44f), new Vector2(0.88f, 0.50f),
                new Vector2(0.24f, 0.28f), new Vector2(0.79f, 0.30f),
                new Vector2(0.32f, 0.85f), new Vector2(0.72f, 0.65f)
            };
            float[] starSizes = { 22f, 26f, 20f, 24f, 18f, 22f, 20f, 18f };
            for (int i = 0; i < starAnchors.Length; i++)
            {
                GameObject sObj = CreateContainer("Star_" + i, _ambientStarsRoot,
                    starAnchors[i], starAnchors[i], Vector2.zero, new Vector2(starSizes[i], starSizes[i]));
                Image sImg = sObj.AddComponent<Image>();
                sImg.sprite = flareSp;
                sImg.color = new Color(0.88f, 0.80f, 1.00f, 0.68f);
                sImg.preserveAspect = true;
                sImg.raycastTarget = false;
            }
        }

        private void BuildTopBar(Font font)
        {
            GameObject topBar = CreateContainer("TopBar", transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(920f, 118f));

            // Lives Pill (heart.png: 305x114)
            GameObject livesObj = CreatePanel("Btn_Lives", topBar.transform, new Vector2(-118f, 0f), new Vector2(274f, 102f),
                GemSpriteManager.GetHomeSceneSprite("heart"), preserveAspect: true);
            _livesBtn = livesObj.AddComponent<Button>();
            _livesBtn.targetGraphic = livesObj.GetComponent<Image>();
            _livesBtn.onClick.AddListener(OnLivesPillClicked);

            _livesCountText = CreateOutlinedText("LivesCountText", livesObj.transform, DefaultLives.ToString(), font, 38,
                Color.white, new Vector2(-86f, 7f), new Vector2(64f, 52f),
                new Color(0.361f, 0.055f, 0.157f, 0.98f), new Vector2(2.2f, -2.2f), TextAnchor.MiddleCenter);

            _livesStatusText = CreateStyledText("LivesStatusText", livesObj.transform, "Full", font, 33,
                new Color(0.153f, 0.094f, 0.329f), new Vector2(46f, 2f), new Vector2(148f, 52f),
                new Color(1f, 1f, 1f, 0.55f), new Vector2(0f, -1f));

            // Coins Pill (coins.png: 333x131)
            GameObject coinsObj = CreatePanel("Btn_Coins", topBar.transform, new Vector2(178f, 0f), new Vector2(284f, 112f),
                GemSpriteManager.GetHomeSceneSprite("coins"), preserveAspect: true);
            _coinsBtn = coinsObj.AddComponent<Button>();
            _coinsBtn.targetGraphic = coinsObj.GetComponent<Image>();
            _coinsBtn.onClick.AddListener(OnCoinsPillClicked);

            _coinsCountText = CreateStyledText("CoinsCountText", coinsObj.transform, DefaultCoins.ToString(), font, 36,
                new Color(0.153f, 0.094f, 0.329f), new Vector2(46f, 3f), new Vector2(156f, 54f),
                new Color(1f, 1f, 1f, 0.55f), new Vector2(0f, -1f));

            // Top-right Settings Button (UI_BG1 + UI_setting)
            GameObject gearObj = CreatePanel("Btn_Settings", topBar.transform, new Vector2(390f, 2f), new Vector2(98f, 108f),
                GemSpriteManager.GetHomeSceneSprite("UI_BG1"), preserveAspect: true);
            _settingsBtn = gearObj.AddComponent<Button>();
            _settingsBtn.targetGraphic = gearObj.GetComponent<Image>();
            _settingsBtn.onClick.AddListener(OnSettingsClicked);

            CreateImage("SettingsIcon", gearObj.transform, Vector2.zero, new Vector2(88f, 98f),
                GemSpriteManager.GetHomeSceneSprite("UI_setting"), Color.white, preserveAspect: true);
        }

        private void BuildHomeContent(Font font)
        {
            GameObject root = CreateContainer("HomeContentRoot", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _homeContentRoot = root;

            // Left Quick Action: Facebook +20
            GameObject fbObj = CreatePanel("Btn_Facebook", root.transform, new Vector2(-364f, -342f), new Vector2(174f, 190f),
                GemSpriteManager.GetHomeSceneSprite("UI_BG1"), preserveAspect: true,
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            _fbBtn = fbObj.AddComponent<Button>();
            _fbBtn.targetGraphic = fbObj.GetComponent<Image>();
            _fbBtn.onClick.AddListener(OnFacebookClicked);

            Sprite fbIconSp = GemSpriteManager.GetHomeHelperSprite("home_fb_icon") ?? SpriteGenerator.GetHomeFacebookIconSprite();
            CreateImage("FbIcon", fbObj.transform, new Vector2(0f, 26f), new Vector2(86f, 86f), fbIconSp, Color.white, preserveAspect: true);

            Sprite badgePillSp = GemSpriteManager.GetHomeHelperSprite("home_badge_pill") ?? SpriteGenerator.GetHomeBadgePillSprite();
            GameObject fbPill = CreatePanel("RewardPill", fbObj.transform, new Vector2(0f, -48f), new Vector2(142f, 44f),
                badgePillSp, preserveAspect: false);
            Image fbPillImg = fbPill.GetComponent<Image>();
            fbPillImg.type = Image.Type.Sliced;
            fbPillImg.raycastTarget = false;
            _fbBadgeObj = fbPill;

            CreateImage("CoinIcon", fbPill.transform, new Vector2(-36f, 0f), new Vector2(32f, 32f),
                GemSpriteManager.GetWinSceneSprite("Coin"), Color.white, preserveAspect: true);
            CreateStyledText("AmountText", fbPill.transform, "+20", font, 26,
                new Color(0.153f, 0.094f, 0.329f), new Vector2(18f, 0f), new Vector2(78f, 36f),
                new Color(1f, 1f, 1f, 0.45f), new Vector2(0f, -1f));

            // Right Quick Action: Remove Ads (No ads.png)
            GameObject noAdsObj = CreatePanel("Btn_RemoveAds", root.transform, new Vector2(364f, -342f), new Vector2(186f, 186f),
                GemSpriteManager.GetHomeSceneSprite("No ads"), preserveAspect: true,
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            _removeAdsBtn = noAdsObj.AddComponent<Button>();
            _removeAdsBtn.targetGraphic = noAdsObj.GetComponent<Image>();
            _removeAdsBtn.onClick.AddListener(OnRemoveAdsClicked);

            // Center Level Ladder + PLAY button
            GameObject ladderGroup = CreateContainer("LadderGroup", root.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 1400f));

            Sprite beamSp = GemSpriteManager.GetHomeHelperSprite("home_ladder_beam") ?? SpriteGenerator.GetHomeLadderBeamSprite();
            CreateImage("LadderBeam", ladderGroup.transform, Vector2.zero, new Vector2(44f, 940f),
                beamSp, Color.white, preserveAspect: false);

            // 4 Level Nodes from top (Node_3) to bottom (Node_0)
            Font levelFont = GetResolvedLevelNumberFont();
            FontStyle levelStyle = GetResolvedLevelNumberFontStyle(levelFont);
            float[] nodeYPositions = { -172f, 54f, 260f, 466f };
            for (int i = 3; i >= 0; i--)
            {
                int idx = i;
                HomeLevelDifficulty nodeDiff = i == 0 ? HomeLevelDifficulty.Easy : HomeLevelDifficulty.Easy;
                Vector2 nodeSize = i == 0 ? new Vector2(222f, 210f) : new Vector2(168f, 144f);
                GameObject nodeObj = CreatePanel("Node_" + i, ladderGroup.transform,
                    new Vector2(0f, nodeYPositions[i]), nodeSize,
                    GemSpriteManager.GetHomeSceneSprite(i == 0 ? "o easy" : "nomal"), preserveAspect: true);

                _nodeRects[i] = nodeObj.GetComponent<RectTransform>();
                _nodeBgImgs[i] = nodeObj.GetComponent<Image>();
                _nodeGroups[i] = nodeObj.AddComponent<CanvasGroup>();
                _nodeGroups[i].alpha = (i == 3) ? 0.76f : 1.0f;

                if (i == 0)
                {
                    Sprite glowSp = GemSpriteManager.GetWinHelperSprite("win_radial_glow") ?? SpriteGenerator.GetRadialGlowSprite();
                    Image glowImg = CreateImage("NodeGlow", nodeObj.transform, Vector2.zero, new Vector2(310f, 285f),
                        glowSp, EasyGlowColor, preserveAspect: false);
                    glowImg.transform.SetAsFirstSibling();
                    _activeNodeGlowImg = glowImg;
                    _activeNodeGlowRect = glowImg.rectTransform;
                }

                Button nodeBtn = nodeObj.AddComponent<Button>();
                nodeBtn.targetGraphic = _nodeBgImgs[i];
                nodeBtn.onClick.AddListener(() => OnLadderNodeClicked(idx));

                int fontSize = ComputeLevelFontSize(GetLadderNodeBaseFontSize(i), i + 1);
                Vector2 numSize = i == 0 ? new Vector2(180f, 120f) : new Vector2(148f, 100f);
                Vector2 shadowDist = i == 0 ? new Vector2(0f, -4.5f) : new Vector2(0f, -3.5f);
                _nodeNumberTexts[i] = CreateLevelNumberText("LevelNumText", nodeObj.transform, (i + 1).ToString(), levelFont, fontSize,
                    new Vector2(0f, _ladderNumberOffsetY), numSize, GetLevelNumberShadowColor(nodeDiff, i == 0), shadowDist, out _nodeNumberShadows[i]);
                _nodeNumberTexts[i].fontStyle = levelStyle;
            }

            // Dynamic PLAY Button below Node_0
            GameObject playContainer = CreateContainer("PlayButtonContainer", ladderGroup.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -476f), new Vector2(620f, 340f));
            _playContainerRect = playContainer.GetComponent<RectTransform>();

            Sprite playGlowSp = GemSpriteManager.GetWinHelperSprite("win_radial_glow") ?? SpriteGenerator.GetRadialGlowSprite();
            Image playAura = CreateImage("PlayAura", playContainer.transform, Vector2.zero, new Vector2(700f, 360f),
                playGlowSp, EasyGlowColor, preserveAspect: false);
            _playAuraImg = playAura;
            _playAuraRect = playAura.rectTransform;

            GameObject playBtnObj = CreatePanel("Btn_Play", playContainer.transform, new Vector2(0f, 16f), new Vector2(560f, 209f),
                GemSpriteManager.GetHomeSceneSprite("play easy"), preserveAspect: true);
            _playBtnRect = playBtnObj.GetComponent<RectTransform>();
            _playBtnImg = playBtnObj.GetComponent<Image>();
            _playBtn = playBtnObj.AddComponent<Button>();
            _playBtn.targetGraphic = _playBtnImg;
            _playBtn.onClick.AddListener(OnPlayClicked);

            GameObject shineClip = CreateContainer("ShineClip", playBtnObj.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 184f));
            shineClip.AddComponent<RectMask2D>();
            Sprite shineSp = GemSpriteManager.GetWinHelperSprite("win_shine_sweep") ?? SpriteGenerator.GetWinShineSweepSprite();
            Image shineImg = CreateImage("ShineSweep", shineClip.transform, new Vector2(-360f, 0f), new Vector2(140f, 260f),
                shineSp, new Color(1f, 1f, 1f, 0.34f), preserveAspect: false);
            _playShineRect = shineImg.rectTransform;
        }

        private void BuildShopPanel(Font font)
        {
            Font displayFont = GetResolvedLevelNumberFont() ?? font;
            FontStyle displayStyle = GetResolvedLevelNumberFontStyle(displayFont);

            GameObject shopRoot = CreateContainer("ShopPanel", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _shopPanel = shopRoot;

            // Scrollable viewport directly over the cosmic BackgroundLayer (between TopBar and BottomNavBar)
            GameObject scrollObj = CreateContainer("ShopScrollView", shopRoot.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.offsetMin = new Vector2(0f, 232f);
            scrollRt.offsetMax = new Vector2(0f, -200f);

            ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.1f;
            sr.inertia = true;
            sr.decelerationRate = 0.135f;
            sr.scrollSensitivity = 48f;
            _shopScrollRect = sr;

            GameObject viewportObj = CreateContainer("Viewport", scrollObj.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewportObj.AddComponent<RectMask2D>();
            Image vpImg = viewportObj.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0f);
            vpImg.raycastTarget = true;
            sr.viewport = viewportObj.GetComponent<RectTransform>();

            const float contentHeight = 2840f;
            GameObject contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.transform.SetParent(viewportObj.transform, false);
            RectTransform contentRt = contentObj.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0.5f, 1f);
            contentRt.anchorMax = new Vector2(0.5f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(1080f, contentHeight);
            sr.content = contentRt;

            Sprite dropPassSp = GemSpriteManager.GetShopSceneSprite("Group 404");
            Sprite removeAdsBgSp = GemSpriteManager.GetShopSceneSprite("Gemini_Generated_Image_ypzh9dypzh9dypzh-removebg-preview 1");
            Sprite coolerRemoveAdsSp = GemSpriteManager.GetShopSceneSprite("Group 403");
            Sprite starterCardSp = GemSpriteManager.GetShopSceneSprite("Group 405");
            Sprite tealBtnSp = GemSpriteManager.GetShopSceneSprite("Group 396");
            Sprite barBgSp = GemSpriteManager.GetShopSceneSprite("Group 415");

            Sprite freezeSp = GemSpriteManager.GetShopSceneSprite("Group 389-1") ?? GemSpriteManager.GetBoosterSprite("booster1");
            Sprite wandSp = GemSpriteManager.GetShopSceneSprite("Group 389-2") ?? GemSpriteManager.GetBoosterSprite("booster3");
            Sprite magnetSp = GemSpriteManager.GetShopSceneSprite("Group 389") ?? GemSpriteManager.GetBoosterSprite("booster2");
            Sprite noAdsCircleSp = GemSpriteManager.GetShopHelperSprite("shop_no_ads_circle") ?? SpriteGenerator.GetShopNoAdsCircleSprite();
            Sprite coinBagSp = GemSpriteManager.GetShopHelperSprite("shop_coin_bag") ?? GemSpriteManager.GetWinSceneSprite("Coins");

            Sprite starterCoinsSp = GemSpriteManager.GetShopSceneSprite("Group 410") ?? GemSpriteManager.GetWinSceneSprite("Coins");
            Sprite rowCoins1Sp = GemSpriteManager.GetShopSceneSprite("Group 409") ?? starterCoinsSp;
            Sprite rowCoins2Sp = GemSpriteManager.GetShopSceneSprite("Group 412") ?? GemSpriteManager.GetWinSceneSprite("Coins");
            Sprite rowCoins3Sp = GemSpriteManager.GetShopSceneSprite("Group 413") ?? rowCoins2Sp;

            Color cardOutline = new Color(0.10f, 0.04f, 0.28f, 0.98f);
            Color tealBtnOutline = new Color(0.05f, 0.25f, 0.30f, 0.98f);
            Color qtyOutline = new Color(0.05f, 0.02f, 0.16f, 0.98f);

            // 1. Card_DropPass (Top Hero Banner Card)
            GameObject dropCard = CreateShopPanelObj("Card_DropPass", contentRt, new Vector2(0f, -294f), new Vector2(1010f, 551f), dropPassSp, true);
            Text dropTitle = CreateOutlinedText("Title", dropCard.transform, "Drop Pass", displayFont, 54,
                Color.white, new Vector2(-132f, -168f), new Vector2(480f, 76f), cardOutline, new Vector2(2.8f, -2.8f), TextAnchor.MiddleCenter);
            dropTitle.fontStyle = displayStyle;

            GameObject dropBtnObj = CreateShopBuyButton("Btn_Buy", dropCard.transform, new Vector2(282f, -168f), new Vector2(284f, 125f),
                tealBtnSp, "₫263,000", displayFont, 42, displayStyle, tealBtnOutline, () => OnShopDropPassClicked(null));
            RebindButton(dropBtnObj.GetComponent<Button>(), () => OnShopDropPassClicked(dropBtnObj.transform));

            // 2. Row_RemoveAds (Side-by-side Remove Ads & Cooler Remove Ads)
            GameObject adsRow = CreateContainer("Row_RemoveAds", contentRt,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -836f), new Vector2(920f, 490f));

            // Left: Remove Ads
            GameObject leftCard = CreateShopPanelObj("Card_RemoveAds", adsRow.transform, new Vector2(-282f, 0f), new Vector2(292f, 490f),
                removeAdsBgSp, true, anchorMin: new Vector2(0.5f, 0.5f), anchorMax: new Vector2(0.5f, 0.5f));
            Text leftTitle = CreateOutlinedText("Title", leftCard.transform, "Remove Ads", displayFont, 32,
                Color.white, new Vector2(0f, 194f), new Vector2(264f, 52f), cardOutline, new Vector2(2.2f, -2.2f), TextAnchor.MiddleCenter);
            leftTitle.fontStyle = displayStyle;

            Image noAdsCircle = CreateImage("NoAdsIcon", leftCard.transform, new Vector2(0f, 14f), new Vector2(166f, 166f),
                noAdsCircleSp, Color.white, preserveAspect: true);
            Text adsLabel = CreateOutlinedText("AdsText", noAdsCircle.transform, "ADS", displayFont, 44,
                Color.white, new Vector2(0f, 1f), new Vector2(140f, 64f), new Color(0.58f, 0.03f, 0.06f, 0.98f), new Vector2(2.6f, -2.6f), TextAnchor.MiddleCenter);
            adsLabel.fontStyle = displayStyle;

            GameObject leftBtnObj = CreateShopBuyButton("Btn_Buy", leftCard.transform, new Vector2(0f, -156f), new Vector2(232f, 102f),
                tealBtnSp, "₫162,000", displayFont, 33, displayStyle, tealBtnOutline, () => OnShopRemoveAdsClicked(null));
            RebindButton(leftBtnObj.GetComponent<Button>(), () => OnShopRemoveAdsClicked(leftBtnObj.transform));

            // Right: Cooler Remove Ads (Group 403 already includes title, ADS icon, dark booster box, and teal button art)
            GameObject rightCard = CreateShopPanelObj("Card_CoolerRemoveAds", adsRow.transform, new Vector2(154f, 0f), new Vector2(531f, 490f),
                coolerRemoveAdsSp, true, anchorMin: new Vector2(0.5f, 0.5f), anchorMax: new Vector2(0.5f, 0.5f));

            BuildShopBoosterItem(rightCard.transform, "Item_Wand", new Vector2(40f, 96f), new Vector2(68f, 68f), wandSp,
                "x3", new Vector2(36f, -28f), displayFont, 26, displayStyle, qtyOutline);
            BuildShopBoosterItem(rightCard.transform, "Item_Magnet", new Vector2(172f, 96f), new Vector2(68f, 68f), magnetSp,
                "x1", new Vector2(36f, -28f), displayFont, 26, displayStyle, qtyOutline);
            BuildShopBoosterItem(rightCard.transform, "Item_Coins", new Vector2(40f, 2f), new Vector2(70f, 70f), coinBagSp,
                "x600", new Vector2(42f, -28f), displayFont, 25, displayStyle, qtyOutline);
            BuildShopBoosterItem(rightCard.transform, "Item_Freeze", new Vector2(172f, 2f), new Vector2(68f, 68f), freezeSp,
                "x3", new Vector2(36f, -28f), displayFont, 26, displayStyle, qtyOutline);

            GameObject rightBtnObj = CreateShopHitButton("Btn_Buy", rightCard.transform, new Vector2(0f, -156f), new Vector2(376f, 110f),
                "₫264,000", displayFont, 43, displayStyle, tealBtnOutline);
            RebindButton(rightBtnObj.GetComponent<Button>(), () => OnShopCoolerRemoveAdsClicked(rightBtnObj.transform));

            // 3. Card_StarterBrick (Best Offer! Card)
            GameObject starterCard = CreateShopPanelObj("Card_StarterBrick", contentRt, new Vector2(0f, -1372f), new Vector2(964f, 510f), starterCardSp, true);
            CreateImage("Icon_Coins", starterCard.transform, new Vector2(-240f, 60f), new Vector2(184f, 128f),
                starterCoinsSp, Color.white, preserveAspect: true);
            Text starterCoinsTxt = CreateOutlinedText("Txt_Coins", starterCard.transform, "450", displayFont, 44,
                Color.white, new Vector2(-240f, -22f), new Vector2(180f, 60f), qtyOutline, new Vector2(2.4f, -2.4f), TextAnchor.MiddleCenter);
            starterCoinsTxt.fontStyle = displayStyle;

            BuildShopBoosterItem(starterCard.transform, "Item_Freeze", new Vector2(82f, 76f), new Vector2(84f, 84f), freezeSp,
                "x1", new Vector2(32f, -34f), displayFont, 29, displayStyle, qtyOutline);
            BuildShopBoosterItem(starterCard.transform, "Item_Wand", new Vector2(196f, 76f), new Vector2(84f, 84f), wandSp,
                "x1", new Vector2(32f, -34f), displayFont, 29, displayStyle, qtyOutline);
            BuildShopBoosterItem(starterCard.transform, "Item_Magnet", new Vector2(310f, 76f), new Vector2(84f, 84f), magnetSp,
                "x1", new Vector2(32f, -34f), displayFont, 29, displayStyle, qtyOutline);

            Text starterTitle = CreateOutlinedText("Title", starterCard.transform, "Starter Brick!", displayFont, 46,
                Color.white, new Vector2(-176f, -138f), new Vector2(400f, 74f), qtyOutline, new Vector2(2.6f, -2.6f), TextAnchor.MiddleLeft);
            starterTitle.fontStyle = displayStyle;

            GameObject starterBtnObj = CreateShopBuyButton("Btn_Buy", starterCard.transform, new Vector2(216f, -138f), new Vector2(324f, 118f),
                tealBtnSp, "₫52,000", displayFont, 42, displayStyle, tealBtnOutline, () => OnShopStarterBrickClicked(null));
            RebindButton(starterBtnObj.GetComponent<Button>(), () => OnShopStarterBrickClicked(starterBtnObj.transform));

            // 4..9. Coin Pack Bars
            int[] coinAmounts = { 450, 2500, 5000, 12500, 25000, 50000 };
            string[] coinPrices = { "₫52,000", "₫213,000", "₫396,000", "₫788,000", "₫1,300,000", "₫2,650,000" };
            int[] priceFontSizes = { 38, 38, 38, 38, 33, 33 };
            Sprite[] coinRowIcons = { rowCoins1Sp, rowCoins2Sp, rowCoins3Sp, rowCoins3Sp, rowCoins3Sp, rowCoins3Sp };
            Vector2[] coinIconSizes = {
                new Vector2(134f, 94f), new Vector2(144f, 136f), new Vector2(148f, 140f),
                new Vector2(148f, 140f), new Vector2(148f, 140f), new Vector2(148f, 140f)
            };

            for (int i = 0; i < coinAmounts.Length; i++)
            {
                float posY = -1754f - i * 190f;
                int amount = coinAmounts[i];
                string rowName = "Row_Coins_" + amount;

                GameObject rowObj = CreateShopPanelObj(rowName, contentRt, new Vector2(0f, posY), new Vector2(896f, 174f), barBgSp, true);
                CreateImage("CoinsIcon", rowObj.transform, new Vector2(-336f, 4f), coinIconSizes[i], coinRowIcons[i], Color.white, preserveAspect: true);

                Text amtTxt = CreateOutlinedText("AmountLabel", rowObj.transform, amount.ToString(), displayFont, 52,
                    Color.white, new Vector2(-84f, 2f), new Vector2(320f, 76f), qtyOutline, new Vector2(2.6f, -2.6f), TextAnchor.MiddleLeft);
                amtTxt.fontStyle = displayStyle;

                GameObject buyObj = CreateShopBuyButton("Btn_Buy", rowObj.transform, new Vector2(282f, 2f), new Vector2(280f, 118f),
                    tealBtnSp, coinPrices[i], displayFont, priceFontSizes[i], displayStyle, tealBtnOutline, null);
                int capturedCoins = amount;
                string capturedTitle = $"{amount} Coins";
                RebindButton(buyObj.GetComponent<Button>(), () => OnShopOfferClicked(capturedTitle, capturedCoins, buyObj.transform));
            }

            shopRoot.SetActive(false);
        }

        private static GameObject CreateShopPanelObj(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta,
            Sprite sprite, bool preserveAspect, Vector2? anchorMin = null, Vector2? anchorMax = null)
        {
            GameObject obj = CreatePanel(name, parent, anchoredPos, sizeDelta, sprite, preserveAspect,
                anchorMin ?? new Vector2(0.5f, 1f), anchorMax ?? new Vector2(0.5f, 1f));
            Image img = obj.GetComponent<Image>();
            img.raycastTarget = false;
            return obj;
        }

        private static GameObject CreateShopBuyButton(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta,
            Sprite btnSprite, string priceText, Font displayFont, int fontSize, FontStyle displayStyle, Color outlineCol,
            UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = CreatePanel(name, parent, anchoredPos, sizeDelta, btnSprite, preserveAspect: true);
            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = btnObj.GetComponent<Image>();
            if (onClick != null) btn.onClick.AddListener(onClick);

            Text pTxt = CreateOutlinedText("PriceText", btnObj.transform, priceText, displayFont, fontSize,
                Color.white, new Vector2(0f, 3f), new Vector2(sizeDelta.x - 24f, sizeDelta.y - 20f),
                outlineCol, new Vector2(2.4f, -2.4f), TextAnchor.MiddleCenter);
            pTxt.fontStyle = displayStyle;
            pTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            pTxt.verticalOverflow = VerticalWrapMode.Overflow;
            return btnObj;
        }

        private static GameObject CreateShopHitButton(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta,
            string priceText, Font displayFont, int fontSize, FontStyle displayStyle, Color outlineCol)
        {
            GameObject btnObj = CreateContainer(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, sizeDelta);
            Image hitImg = btnObj.AddComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0f);
            hitImg.raycastTarget = true;
            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = hitImg;

            Text pTxt = CreateOutlinedText("PriceText", btnObj.transform, priceText, displayFont, fontSize,
                Color.white, new Vector2(0f, 3f), new Vector2(sizeDelta.x - 24f, sizeDelta.y - 20f),
                outlineCol, new Vector2(2.6f, -2.6f), TextAnchor.MiddleCenter);
            pTxt.fontStyle = displayStyle;
            pTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            pTxt.verticalOverflow = VerticalWrapMode.Overflow;
            return btnObj;
        }

        private static void BuildShopBoosterItem(Transform parent, string name, Vector2 pos, Vector2 iconSize, Sprite iconSp,
            string qtyText, Vector2 qtyOffset, Font displayFont, int qtySize, FontStyle displayStyle, Color outlineCol)
        {
            GameObject holder = CreateContainer(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, iconSize);
            CreateImage("Icon", holder.transform, Vector2.zero, iconSize, iconSp, Color.white, preserveAspect: true);
            Text qTxt = CreateOutlinedText("QtyText", holder.transform, qtyText, displayFont, qtySize,
                Color.white, qtyOffset, new Vector2(100f, 40f), outlineCol, new Vector2(2.0f, -2.0f), TextAnchor.MiddleCenter);
            qTxt.fontStyle = displayStyle;
            qTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            qTxt.verticalOverflow = VerticalWrapMode.Overflow;
        }

        public void RebuildShopPanel()
        {
            Transform existing = transform.Find("ShopPanel");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }
            _shopPanel = null;
            _shopScrollRect = null;

            Font fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fallbackFont == null) fallbackFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            BuildShopPanel(fallbackFont);

            Transform colTr = transform.Find("CollectionPanel");
            if (_shopPanel != null && colTr != null)
            {
                int colIdx = colTr.GetSiblingIndex();
                _shopPanel.transform.SetSiblingIndex(Mathf.Max(0, colIdx));
            }
        }

        public void SetShopScrollPosition(float normalizedY)
        {
            if (_shopScrollRect == null && _shopPanel != null)
            {
                _shopScrollRect = _shopPanel.transform.Find("ShopScrollView")?.GetComponent<ScrollRect>();
            }
            if (_shopScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                _shopScrollRect.verticalNormalizedPosition = Mathf.Clamp01(normalizedY);
            }
        }

        private void EnsureShopPanelSprites()
        {
            if (_shopPanel == null) return;
            Transform content = _shopPanel.transform.Find("ShopScrollView/Viewport/Content");
            if (content == null) return;

            Sprite dropPassSp = GemSpriteManager.GetShopSceneSprite("Group 404");
            Sprite removeAdsBgSp = GemSpriteManager.GetShopSceneSprite("Gemini_Generated_Image_ypzh9dypzh9dypzh-removebg-preview 1");
            Sprite coolerRemoveAdsSp = GemSpriteManager.GetShopSceneSprite("Group 403");
            Sprite starterCardSp = GemSpriteManager.GetShopSceneSprite("Group 405");
            Sprite tealBtnSp = GemSpriteManager.GetShopSceneSprite("Group 396");
            Sprite barBgSp = GemSpriteManager.GetShopSceneSprite("Group 415");

            Sprite freezeSp = GemSpriteManager.GetShopSceneSprite("Group 389-1") ?? GemSpriteManager.GetBoosterSprite("booster1");
            Sprite wandSp = GemSpriteManager.GetShopSceneSprite("Group 389-2") ?? GemSpriteManager.GetBoosterSprite("booster3");
            Sprite magnetSp = GemSpriteManager.GetShopSceneSprite("Group 389") ?? GemSpriteManager.GetBoosterSprite("booster2");
            Sprite noAdsCircleSp = GemSpriteManager.GetShopHelperSprite("shop_no_ads_circle") ?? SpriteGenerator.GetShopNoAdsCircleSprite();
            Sprite coinBagSp = GemSpriteManager.GetShopHelperSprite("shop_coin_bag") ?? GemSpriteManager.GetWinSceneSprite("Coins");

            Sprite starterCoinsSp = GemSpriteManager.GetShopSceneSprite("Group 410") ?? GemSpriteManager.GetWinSceneSprite("Coins");
            Sprite rowCoins1Sp = GemSpriteManager.GetShopSceneSprite("Group 409") ?? starterCoinsSp;
            Sprite rowCoins2Sp = GemSpriteManager.GetShopSceneSprite("Group 412") ?? GemSpriteManager.GetWinSceneSprite("Coins");
            Sprite rowCoins3Sp = GemSpriteManager.GetShopSceneSprite("Group 413") ?? rowCoins2Sp;

            SetImageSprite(content.Find("Card_DropPass"), dropPassSp);
            SetImageSprite(content.Find("Card_DropPass/Btn_Buy"), tealBtnSp);

            Transform adsRow = content.Find("Row_RemoveAds");
            if (adsRow != null)
            {
                SetImageSprite(adsRow.Find("Card_RemoveAds"), removeAdsBgSp);
                SetImageSprite(adsRow.Find("Card_RemoveAds/NoAdsIcon"), noAdsCircleSp);
                SetImageSprite(adsRow.Find("Card_RemoveAds/Btn_Buy"), tealBtnSp);

                Transform cooler = adsRow.Find("Card_CoolerRemoveAds");
                SetImageSprite(cooler, coolerRemoveAdsSp);
                if (cooler != null)
                {
                    SetImageSprite(cooler.Find("Item_Wand/Icon"), wandSp);
                    SetImageSprite(cooler.Find("Item_Magnet/Icon"), magnetSp);
                    SetImageSprite(cooler.Find("Item_Coins/Icon"), coinBagSp);
                    SetImageSprite(cooler.Find("Item_Freeze/Icon"), freezeSp);
                }
            }

            Transform starter = content.Find("Card_StarterBrick");
            if (starter != null)
            {
                SetImageSprite(starter, starterCardSp);
                SetImageSprite(starter.Find("Icon_Coins"), starterCoinsSp);
                SetImageSprite(starter.Find("Item_Freeze/Icon"), freezeSp);
                SetImageSprite(starter.Find("Item_Wand/Icon"), wandSp);
                SetImageSprite(starter.Find("Item_Magnet/Icon"), magnetSp);
                SetImageSprite(starter.Find("Btn_Buy"), tealBtnSp);
            }

            int[] coinAmounts = { 450, 2500, 5000, 12500, 25000, 50000 };
            Sprite[] coinRowIcons = { rowCoins1Sp, rowCoins2Sp, rowCoins3Sp, rowCoins3Sp, rowCoins3Sp, rowCoins3Sp };
            for (int i = 0; i < coinAmounts.Length; i++)
            {
                Transform rowTr = content.Find("Row_Coins_" + coinAmounts[i]);
                if (rowTr == null) continue;
                SetImageSprite(rowTr, barBgSp);
                SetImageSprite(rowTr.Find("CoinsIcon"), coinRowIcons[i]);
                SetImageSprite(rowTr.Find("Btn_Buy"), tealBtnSp);
            }
        }

        private void BindShopPanel(Transform shopRoot)
        {
            Transform content = shopRoot.Find("ShopScrollView/Viewport/Content");
            if (content == null || content.Find("Card_DropPass") == null)
            {
                RebuildShopPanel();
                return;
            }

            _shopScrollRect = shopRoot.Find("ShopScrollView")?.GetComponent<ScrollRect>();

            Transform dropBtnTr = content.Find("Card_DropPass/Btn_Buy");
            RebindButton(dropBtnTr?.GetComponent<Button>(), () => OnShopDropPassClicked(dropBtnTr));

            Transform adsRow = content.Find("Row_RemoveAds");
            if (adsRow != null)
            {
                Transform leftBtnTr = adsRow.Find("Card_RemoveAds/Btn_Buy");
                RebindButton(leftBtnTr?.GetComponent<Button>(), () => OnShopRemoveAdsClicked(leftBtnTr));

                Transform rightBtnTr = adsRow.Find("Card_CoolerRemoveAds/Btn_Buy");
                RebindButton(rightBtnTr?.GetComponent<Button>(), () => OnShopCoolerRemoveAdsClicked(rightBtnTr));
            }

            Transform starterBtnTr = content.Find("Card_StarterBrick/Btn_Buy");
            RebindButton(starterBtnTr?.GetComponent<Button>(), () => OnShopStarterBrickClicked(starterBtnTr));

            int[] coinAmounts = { 450, 2500, 5000, 12500, 25000, 50000 };
            for (int i = 0; i < coinAmounts.Length; i++)
            {
                int amt = coinAmounts[i];
                Transform btnTr = content.Find($"Row_Coins_{amt}/Btn_Buy");
                RebindButton(btnTr?.GetComponent<Button>(), () => OnShopOfferClicked($"{amt} Coins", amt, btnTr));
            }

            EnsureShopPanelSprites();
        }

        private void BuildCollectionPanel(Font font)
        {
            GameObject colRoot = CreateContainer("CollectionPanel", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _collectionPanel = colRoot;

            GameObject cardObj = CreatePanel("CollectionCard", colRoot.transform, new Vector2(0f, 32f), new Vector2(820f, 960f),
                GemSpriteManager.GetLoseHelperSprite("lose_card_frame") ?? SpriteGenerator.GetLoseCardFrameSprite(), preserveAspect: false);
            cardObj.GetComponent<Image>().type = Image.Type.Sliced;

            GameObject headerObj = CreatePanel("CollectionHeader", cardObj.transform, new Vector2(0f, 466f), new Vector2(640f, 120f),
                GemSpriteManager.GetLoseHelperSprite("lose_header_banner") ?? SpriteGenerator.GetLoseHeaderBannerSprite(), preserveAspect: false);
            headerObj.GetComponent<Image>().type = Image.Type.Sliced;
            CreateOutlinedText("Title", headerObj.transform, "LEVELS", font, 48,
                Color.white, new Vector2(0f, 2f), new Vector2(540f, 84f),
                new Color(0.125f, 0.031f, 0.259f, 0.98f), new Vector2(3f, -3f), TextAnchor.MiddleCenter);

            CreateStyledText("Legend", cardObj.transform, "Green: Easy  |  Orange: Hard  |  Purple: Super Hard", font, 23,
                new Color(0.92f, 0.87f, 1.00f), new Vector2(0f, 356f), new Vector2(740f, 42f),
                new Color(0.08f, 0.02f, 0.18f, 0.9f), new Vector2(0f, -1.5f));

            EnsureCollectionTiles(cardObj.transform);

            colRoot.SetActive(false);
        }

        private void BindCollectionPanel(Transform colRoot)
        {
            Transform cardTr = colRoot.Find("CollectionCard");
            if (cardTr == null) return;
            EnsureCollectionTiles(cardTr);
        }

        private void EnsureCollectionTiles(Transform cardTr)
        {
            if (cardTr == null) return;
            int totalLevels = Mathf.Max(MaxPlayableLevel, CustomLevelRepository.GetMaxLevelNumber());

            if (totalLevels <= MaxPlayableLevel && cardTr.Find("LevelsScrollView") == null)
            {
                bool allExist = true;
                for (int lvl = 1; lvl <= totalLevels; lvl++)
                {
                    if (cardTr.Find("ColLevel_" + lvl) == null)
                    {
                        allExist = false;
                        break;
                    }
                }

                if (allExist)
                {
                    _collectionTileRects = new RectTransform[totalLevels];
                    _collectionTileImgs = new Image[totalLevels];
                    _collectionNumberTexts = new Text[totalLevels];
                    for (int lvl = 1; lvl <= totalLevels; lvl++)
                    {
                        Transform tTr = cardTr.Find("ColLevel_" + lvl);
                        int idx = lvl - 1;
                        _collectionTileRects[idx] = tTr as RectTransform;
                        _collectionTileImgs[idx] = tTr.GetComponent<Image>();
                        _collectionNumberTexts[idx] = tTr.Find("NumText")?.GetComponent<Text>();
                        int capturedLvl = lvl;
                        RebindButton(tTr.GetComponent<Button>(), () => OnCollectionLevelSelected(capturedLvl));
                    }
                    return;
                }
            }

            // Clear existing static tiles or previous scroll view before rebuilding dynamically
            for (int i = cardTr.childCount - 1; i >= 0; i--)
            {
                Transform child = cardTr.GetChild(i);
                if (child.name.StartsWith("ColLevel_") || child.name == "LevelsScrollView")
                {
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }

            _collectionTileRects = new RectTransform[totalLevels];
            _collectionTileImgs = new Image[totalLevels];
            _collectionNumberTexts = new Text[totalLevels];

            Font levelFont = GetResolvedLevelNumberFont();
            FontStyle levelStyle = GetResolvedLevelNumberFontStyle(levelFont);

            // ScrollRect container inside CollectionCard below the legend
            GameObject scrollObj = CreateContainer("LevelsScrollView", cardTr,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -66f), new Vector2(760f, 740f));
            ScrollRect scrollRect = scrollObj.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 36f;

            GameObject viewportObj = CreateContainer("Viewport", scrollObj.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewportObj.AddComponent<RectMask2D>();
            Image vpImg = viewportObj.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0f);
            scrollRect.viewport = viewportObj.GetComponent<RectTransform>();

            int totalRows = Mathf.CeilToInt(totalLevels / 3f);
            float contentH = Mathf.Max(740f, totalRows * 172f + 40f);

            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(viewportObj.transform, false);
            RectTransform contentRect = contentObj.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.5f, 1f);
            contentRect.anchorMax = new Vector2(0.5f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(760f, contentH);
            scrollRect.content = contentRect;

            for (int lvl = 1; lvl <= totalLevels; lvl++)
            {
                int idx = lvl - 1;
                int row = idx / 3;
                int col = idx % 3;
                bool isLastAlone = (lvl == totalLevels) && (totalLevels % 3 == 1);
                float x = isLastAlone ? 0f : (col - 1) * 224f;
                float y = -94f - row * 172f;

                HomeLevelDifficulty diff = GetLevelDifficulty(lvl);
                Sprite tileSp = GetNodeDifficultySprite(diff, isActive: true);

                GameObject tileObj = CreatePanel("ColLevel_" + lvl, contentObj.transform, new Vector2(x, y), new Vector2(168f, 146f),
                    tileSp, preserveAspect: true,
                    anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
                _collectionTileRects[idx] = tileObj.GetComponent<RectTransform>();
                _collectionTileImgs[idx] = tileObj.GetComponent<Image>();

                Button btn = tileObj.AddComponent<Button>();
                btn.targetGraphic = _collectionTileImgs[idx];
                int capturedLvl = lvl;
                btn.onClick.AddListener(() => OnCollectionLevelSelected(capturedLvl));

                int colFontSize = ComputeLevelFontSize(_collectionLevelFontSize, lvl);
                _collectionNumberTexts[idx] = CreateLevelNumberText("NumText", tileObj.transform, lvl.ToString(), levelFont, colFontSize,
                    new Vector2(0f, _collectionNumberOffsetY), new Vector2(140f, 88f),
                    GetLevelNumberShadowColor(diff, isActive: true), new Vector2(0f, -3.5f), out _);
                _collectionNumberTexts[idx].fontStyle = levelStyle;
            }
        }

        private void BuildBottomNavBar(Font font)
        {
            GameObject navBar = CreateContainer("BottomNavBar", transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 142f), new Vector2(936f, 250f));

            string[] tabNames = { "Tab_Shop", "Tab_Home", "Tab_Collection" };
            string[] tabIcons = { "shop", "home", "collection" };
            string[] tabLabels = { "SHOP", "HOME", "CARDS" };
            float[] tabX = { -304f, 0f, 304f };

            Sprite activeSp = GemSpriteManager.GetHomeSceneSprite("Group 320");
            Sprite inactiveSp = GemSpriteManager.GetHomeSceneSprite("banner");
            Sprite glowSp = GemSpriteManager.GetWinHelperSprite("win_radial_glow") ?? SpriteGenerator.GetRadialGlowSprite();

            for (int i = 0; i < 3; i++)
            {
                int tabIdx = i;
                bool isHome = (i == 1);
                GameObject tabObj = CreatePanel(tabNames[i], navBar.transform,
                    new Vector2(tabX[i], isHome ? 6f : -18f),
                    isHome ? new Vector2(316f, 278f) : new Vector2(290f, 212f),
                    isHome ? activeSp : inactiveSp, preserveAspect: true);

                _tabRects[i] = tabObj.GetComponent<RectTransform>();
                _tabBgImgs[i] = tabObj.GetComponent<Image>();

                Image glowImg = CreateImage("TabGlow", tabObj.transform, Vector2.zero, new Vector2(360f, 310f),
                    glowSp, new Color(0.68f, 0.42f, 1.00f, 0.55f), preserveAspect: false);
                glowImg.transform.SetAsFirstSibling();
                glowImg.enabled = isHome;
                _tabGlowImgs[i] = glowImg;

                Image iconImg = CreateImage("TabIcon", tabObj.transform,
                    isHome ? new Vector2(0f, 26f) : new Vector2(0f, 4f),
                    isHome ? new Vector2(138f, 124f) : new Vector2(130f, 114f),
                    GemSpriteManager.GetHomeSceneSprite(tabIcons[i]), Color.white, preserveAspect: true);
                _tabIconRects[i] = iconImg.rectTransform;
                _tabIconImgs[i] = iconImg;

                Text lbl = CreateOutlinedText("TabLabel", tabObj.transform, tabLabels[i], font, 34,
                    Color.white, new Vector2(0f, -74f), new Vector2(230f, 48f),
                    new Color(0.10f, 0.03f, 0.24f, 0.96f), new Vector2(2f, -2f), TextAnchor.MiddleCenter);
                lbl.gameObject.SetActive(isHome);
                _tabLabelTexts[i] = lbl;

                Button btn = tabObj.AddComponent<Button>();
                btn.targetGraphic = _tabBgImgs[i];
                btn.onClick.AddListener(() => SetActiveTab(tabIdx, playSound: true));
            }
        }

        [ContextMenu("Rebuild Settings Panel")]
        public void RebuildSettingsPanel()
        {
            Transform oldSettings = transform.Find("SettingsPanel");
            int siblingIdx = oldSettings != null ? oldSettings.GetSiblingIndex() : -1;
            if (oldSettings != null)
            {
                if (Application.isPlaying) Destroy(oldSettings.gameObject);
                else DestroyImmediate(oldSettings.gameObject);
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            BuildSettingsPanel(font);

            if (_settingsPanel != null && siblingIdx >= 0)
            {
                _settingsPanel.transform.SetSiblingIndex(Mathf.Min(siblingIdx, transform.childCount - 1));
            }
        }

        private void BuildSettingsPanel(Font font)
        {
            _settingsPanel = CreateContainer("SettingsPanel", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image bgOverlay = _settingsPanel.AddComponent<Image>();
            bgOverlay.color = new Color(0.02f, 0.015f, 0.06f, 0.80f);
            Button backdropBtn = _settingsPanel.AddComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(() => SetSettingsOpen(false));

            Sprite settingFrame = GemSpriteManager.GetSettingSprite("Group 331");
            GameObject dialog = CreatePanel("DialogBox", _settingsPanel.transform, Vector2.zero, new Vector2(880f, 756f),
                settingFrame, preserveAspect: true);

            GameObject closeObj = CreatePanel("Btn_Close", dialog.transform, new Vector2(-34f, -64f), new Vector2(88f, 88f),
                GemSpriteManager.GetSettingSprite("X (1)"), preserveAspect: true,
                anchorMin: new Vector2(1f, 1f), anchorMax: new Vector2(1f, 1f));
            Button closeBtn = closeObj.AddComponent<Button>();
            closeBtn.targetGraphic = closeObj.GetComponent<Image>();
            closeBtn.onClick.AddListener(() => SetSettingsOpen(false));

            GameObject cardObj = CreateContainer("SettingsCard", dialog.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -45f), new Vector2(740f, 500f));

            BuildVolumeCard(cardObj.transform, 148f, font);
            BuildMuteRow(cardObj.transform, -22f, font);
            BuildChannelsRow(cardObj.transform, -156f, font);

            UpdateSettingViews();
            _settingsPanel.SetActive(false);
        }

        private void BuildVolumeCard(Transform parent, float posY, Font font)
        {
            GameObject card = CreatePanel("VolumeCard", parent, new Vector2(0f, posY), new Vector2(720f, 186f),
                SpriteGenerator.GetSettingRowSprite(), preserveAspect: false);
            Image cardBg = card.GetComponent<Image>();
            cardBg.type = Image.Type.Sliced;
            cardBg.raycastTarget = false;

            // Header row: icon + title + percentage readout
            GameObject iconObj = CreatePanel("Icon", card.transform, new Vector2(58f, 46f), new Vector2(54f, 52f),
                null, preserveAspect: true, anchorMin: new Vector2(0f, 0.5f), anchorMax: new Vector2(0f, 0.5f));
            _volumeIconImg = iconObj.GetComponent<Image>();
            _volumeIconImg.raycastTarget = false;

            Text lbl = CreateStyledText("Label", card.transform, "Volume", font, 38,
                new Color(0.95f, 0.91f, 1.0f), new Vector2(108f, 46f), new Vector2(280f, 58f),
                new Color(0.10f, 0.04f, 0.22f, 0.60f), new Vector2(1.5f, -1.5f));
            RectTransform lblRt = lbl.rectTransform;
            lblRt.anchorMin = new Vector2(0f, 0.5f);
            lblRt.anchorMax = new Vector2(0f, 0.5f);
            lblRt.pivot = new Vector2(0f, 0.5f);
            lblRt.anchoredPosition = new Vector2(108f, 46f);
            lbl.alignment = TextAnchor.MiddleLeft;

            _volumePercentText = CreateStyledText("PercentText", card.transform, "100%", font, 36,
                new Color(0.84f, 0.94f, 1.0f), new Vector2(-46f, 46f), new Vector2(190f, 58f),
                new Color(0.10f, 0.04f, 0.22f, 0.65f), new Vector2(1.5f, -1.5f));
            RectTransform pctRt = _volumePercentText.rectTransform;
            pctRt.anchorMin = new Vector2(1f, 0.5f);
            pctRt.anchorMax = new Vector2(1f, 0.5f);
            pctRt.pivot = new Vector2(1f, 0.5f);
            pctRt.anchoredPosition = new Vector2(-46f, 46f);
            _volumePercentText.alignment = TextAnchor.MiddleRight;

            // Bottom row: [-] button, slider, [+] button
            _volumeDownBtn = BuildVolumeStepButton(card.transform, "Btn_VolumeDown",
                new Vector2(64f, -34f), new Vector2(0f, 0.5f), "-", 46, font, DecreaseVolume);
            _volumeUpBtn = BuildVolumeStepButton(card.transform, "Btn_VolumeUp",
                new Vector2(-64f, -34f), new Vector2(1f, 0.5f), "+", 44, font, IncreaseVolume);

            GameObject sliderObj = CreateContainer("VolumeSlider", card.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(460f, 56f));
            _volumeSlider = sliderObj.AddComponent<Slider>();
            _volumeSlider.minValue = 0f;
            _volumeSlider.maxValue = 1f;
            _volumeSlider.wholeNumbers = false;
            _volumeSlider.direction = Slider.Direction.LeftToRight;
            _volumeSlider.transition = Selectable.Transition.None;

            GameObject trackObj = CreateContainer("Background", sliderObj.transform,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 24f));
            _volumeSliderTrackImg = trackObj.AddComponent<Image>();
            _volumeSliderTrackImg.sprite = SpriteGenerator.GetVolumeSliderTrackSprite();
            _volumeSliderTrackImg.type = Image.Type.Sliced;
            _volumeSliderTrackImg.color = Color.white;

            GameObject fillArea = CreateContainer("Fill Area", sliderObj.transform,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(-12f, 24f));
            GameObject fillObj = CreateContainer("Fill", fillArea.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _volumeSliderFillImg = fillObj.AddComponent<Image>();
            _volumeSliderFillImg.sprite = SpriteGenerator.GetVolumeSliderFillSprite();
            _volumeSliderFillImg.type = Image.Type.Sliced;
            _volumeSliderFillImg.color = Color.white;
            _volumeSliderFillImg.raycastTarget = false;

            GameObject handleArea = CreateContainer("Handle Slide Area", sliderObj.transform,
                Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-44f, 0f));
            GameObject handleObj = CreatePanel("Handle", handleArea.transform, Vector2.zero, new Vector2(52f, 52f),
                SpriteGenerator.GetVolumeSliderKnobSprite(), preserveAspect: true);
            _volumeSliderHandleImg = handleObj.GetComponent<Image>();

            _volumeSlider.fillRect = fillObj.GetComponent<RectTransform>();
            _volumeSlider.handleRect = handleObj.GetComponent<RectTransform>();
            _volumeSlider.targetGraphic = _volumeSliderHandleImg;
            _volumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);
        }

        private Button BuildVolumeStepButton(Transform parent, string name, Vector2 anchoredPos, Vector2 anchor,
            string symbol, int fontSize, Font font, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = CreatePanel(name, parent, anchoredPos, new Vector2(72f, 62f),
                SpriteGenerator.GetVolumeStepButtonSprite(), preserveAspect: false,
                anchorMin: anchor, anchorMax: anchor);
            Image btnImg = btnObj.GetComponent<Image>();
            btnImg.type = Image.Type.Sliced;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            btn.onClick.AddListener(onClick);

            Text txt = CreateStyledText("Symbol", btnObj.transform, symbol, font, fontSize,
                Color.white, new Vector2(0f, 2f), new Vector2(64f, 56f),
                new Color(0.10f, 0.04f, 0.22f, 0.70f), new Vector2(1.5f, -1.5f));
            txt.alignment = TextAnchor.MiddleCenter;
            return btn;
        }

        private void BuildMuteRow(Transform parent, float posY, Font font)
        {
            GameObject rowObj = CreatePanel("MuteRow", parent, new Vector2(0f, posY), new Vector2(720f, 114f),
                SpriteGenerator.GetSettingRowSprite(), preserveAspect: false);
            Image rowBg = rowObj.GetComponent<Image>();
            rowBg.type = Image.Type.Sliced;
            rowBg.raycastTarget = false;

            GameObject iconObj = CreatePanel("Icon", rowObj.transform, new Vector2(58f, 0f), new Vector2(56f, 54f),
                null, preserveAspect: true, anchorMin: new Vector2(0f, 0.5f), anchorMax: new Vector2(0f, 0.5f));
            _muteIconImg = iconObj.GetComponent<Image>();
            _muteIconImg.raycastTarget = false;

            Text lbl = CreateStyledText("Label", rowObj.transform, "Mute Audio", font, 38,
                new Color(0.95f, 0.91f, 1.0f), new Vector2(108f, 0f), new Vector2(320f, 62f),
                new Color(0.10f, 0.04f, 0.22f, 0.60f), new Vector2(1.5f, -1.5f));
            RectTransform lblRt = lbl.rectTransform;
            lblRt.anchorMin = new Vector2(0f, 0.5f);
            lblRt.anchorMax = new Vector2(0f, 0.5f);
            lblRt.pivot = new Vector2(0f, 0.5f);
            lblRt.anchoredPosition = new Vector2(108f, 0f);
            lbl.alignment = TextAnchor.MiddleLeft;

            GameObject btnObj = CreatePanel("Btn_MuteToggle", rowObj.transform, new Vector2(-126f, 0f), new Vector2(196f, 66f),
                SpriteGenerator.GetMutePillButtonSprite(_isMuted), preserveAspect: false,
                anchorMin: new Vector2(1f, 0.5f), anchorMax: new Vector2(1f, 0.5f));
            _muteBtnImg = btnObj.GetComponent<Image>();
            _muteBtnImg.type = Image.Type.Sliced;

            _muteToggleBtn = btnObj.AddComponent<Button>();
            _muteToggleBtn.targetGraphic = _muteBtnImg;
            _muteToggleBtn.onClick.AddListener(ToggleMuteAudio);

            _muteBtnLabel = CreateStyledText("Label", btnObj.transform, _isMuted ? "UNMUTE" : "MUTE", font, 30,
                Color.white, Vector2.zero, new Vector2(180f, 54f),
                new Color(0.10f, 0.04f, 0.22f, 0.70f), new Vector2(1.5f, -1.5f));
        }

        private void BuildChannelsRow(Transform parent, float posY, Font font)
        {
            GameObject rowContainer = CreateContainer("ChannelsRow", parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, posY), new Vector2(720f, 114f));

            BuildCompactChannelTile(rowContainer.transform, "SoundTile", -186f, "Sound", font,
                ref _soundIconImg, ref _soundToggleImg, ToggleSound);
            BuildCompactChannelTile(rowContainer.transform, "MusicTile", 186f, "Music", font,
                ref _musicIconImg, ref _musicToggleImg, ToggleMusic);
        }

        private void BuildCompactChannelTile(Transform parent, string tileName, float posX, string title, Font font,
            ref Image iconImgRef, ref Image toggleImgRef, UnityEngine.Events.UnityAction onToggle)
        {
            GameObject tileObj = CreatePanel(tileName, parent, new Vector2(posX, 0f), new Vector2(348f, 114f),
                SpriteGenerator.GetSettingRowSprite(), preserveAspect: false);
            Image tileBg = tileObj.GetComponent<Image>();
            tileBg.type = Image.Type.Sliced;
            tileBg.raycastTarget = false;

            GameObject iconObj = CreatePanel("Icon", tileObj.transform, new Vector2(46f, 0f), new Vector2(46f, 44f),
                null, preserveAspect: true, anchorMin: new Vector2(0f, 0.5f), anchorMax: new Vector2(0f, 0.5f));
            iconImgRef = iconObj.GetComponent<Image>();
            iconImgRef.raycastTarget = false;

            Text lbl = CreateStyledText("Label", tileObj.transform, title, font, 31,
                new Color(0.95f, 0.91f, 1.0f), new Vector2(82f, 0f), new Vector2(132f, 56f),
                new Color(0.10f, 0.04f, 0.22f, 0.60f), new Vector2(1.5f, -1.5f));
            RectTransform lblRt = lbl.rectTransform;
            lblRt.anchorMin = new Vector2(0f, 0.5f);
            lblRt.anchorMax = new Vector2(0f, 0.5f);
            lblRt.pivot = new Vector2(0f, 0.5f);
            lblRt.anchoredPosition = new Vector2(82f, 0f);
            lbl.alignment = TextAnchor.MiddleLeft;

            GameObject swObj = CreatePanel("Switch", tileObj.transform, new Vector2(-68f, 0f), new Vector2(116f, 54f),
                null, preserveAspect: true, anchorMin: new Vector2(1f, 0.5f), anchorMax: new Vector2(1f, 0.5f));
            toggleImgRef = swObj.GetComponent<Image>();
            Button swBtn = swObj.AddComponent<Button>();
            swBtn.targetGraphic = toggleImgRef;
            swBtn.onClick.AddListener(onToggle);
        }

        private void BindSettingsPanel(Transform settingsTr)
        {
            Button backdropBtn = settingsTr.GetComponent<Button>();
            RebindButton(backdropBtn, () => SetSettingsOpen(false));

            Transform dialog = settingsTr.Find("DialogBox");
            Transform card = dialog != null ? dialog.Find("SettingsCard") : null;
            if (dialog == null || card == null ||
                card.Find("VolumeCard/VolumeSlider") == null ||
                card.Find("MuteRow/Btn_MuteToggle") == null ||
                card.Find("ChannelsRow/SoundTile") == null ||
                card.Find("ChannelsRow/MusicTile") == null)
            {
                RebuildSettingsPanel();
                return;
            }

            SetImageSprite(dialog, GemSpriteManager.GetSettingSprite("Group 331"));
            Transform closeTr = dialog.Find("Btn_Close");
            SetImageSprite(closeTr, GemSpriteManager.GetSettingSprite("X (1)"));
            RebindButton(closeTr?.GetComponent<Button>(), () => SetSettingsOpen(false));

            // Volume Card
            Transform volCard = card.Find("VolumeCard");
            SetImageSprite(volCard, SpriteGenerator.GetSettingRowSprite(), Image.Type.Sliced);
            _volumeIconImg = volCard.Find("Icon")?.GetComponent<Image>();
            _volumePercentText = volCard.Find("PercentText")?.GetComponent<Text>();

            Transform downTr = volCard.Find("Btn_VolumeDown");
            SetImageSprite(downTr, SpriteGenerator.GetVolumeStepButtonSprite(), Image.Type.Sliced);
            _volumeDownBtn = downTr?.GetComponent<Button>();
            RebindButton(_volumeDownBtn, DecreaseVolume);

            Transform upTr = volCard.Find("Btn_VolumeUp");
            SetImageSprite(upTr, SpriteGenerator.GetVolumeStepButtonSprite(), Image.Type.Sliced);
            _volumeUpBtn = upTr?.GetComponent<Button>();
            RebindButton(_volumeUpBtn, IncreaseVolume);

            Transform sliderTr = volCard.Find("VolumeSlider");
            _volumeSlider = sliderTr?.GetComponent<Slider>();
            if (_volumeSlider != null)
            {
                Transform bgTr = sliderTr.Find("Background");
                _volumeSliderTrackImg = bgTr?.GetComponent<Image>();
                SetImageSprite(bgTr, SpriteGenerator.GetVolumeSliderTrackSprite(), Image.Type.Sliced);

                Transform fillTr = sliderTr.Find("Fill Area/Fill");
                _volumeSliderFillImg = fillTr?.GetComponent<Image>();
                SetImageSprite(fillTr, SpriteGenerator.GetVolumeSliderFillSprite(), Image.Type.Sliced);

                Transform handleTr = sliderTr.Find("Handle Slide Area/Handle");
                _volumeSliderHandleImg = handleTr?.GetComponent<Image>();
                SetImageSprite(handleTr, SpriteGenerator.GetVolumeSliderKnobSprite(), Image.Type.Simple);

                _volumeSlider.onValueChanged.RemoveAllListeners();
                _volumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);
            }

            // Mute Row
            Transform muteRow = card.Find("MuteRow");
            SetImageSprite(muteRow, SpriteGenerator.GetSettingRowSprite(), Image.Type.Sliced);
            _muteIconImg = muteRow.Find("Icon")?.GetComponent<Image>();
            Transform muteBtnTr = muteRow.Find("Btn_MuteToggle");
            _muteBtnImg = muteBtnTr?.GetComponent<Image>();
            _muteBtnLabel = muteBtnTr?.Find("Label")?.GetComponent<Text>();
            _muteToggleBtn = muteBtnTr?.GetComponent<Button>();
            RebindButton(_muteToggleBtn, ToggleMuteAudio);

            // Channels Row
            Transform channelsRow = card.Find("ChannelsRow");
            Transform soundTile = channelsRow.Find("SoundTile");
            SetImageSprite(soundTile, SpriteGenerator.GetSettingRowSprite(), Image.Type.Sliced);
            BindSettingRow(soundTile, ref _soundIconImg, ref _soundToggleImg, ToggleSound);

            Transform musicTile = channelsRow.Find("MusicTile");
            SetImageSprite(musicTile, SpriteGenerator.GetSettingRowSprite(), Image.Type.Sliced);
            BindSettingRow(musicTile, ref _musicIconImg, ref _musicToggleImg, ToggleMusic);

            UpdateSettingViews();
            _settingsPanel.SetActive(false);
        }

        private void BindSettingRow(Transform rowTr, ref Image iconRef, ref Image toggleRef, UnityEngine.Events.UnityAction onToggle)
        {
            if (rowTr == null) return;
            iconRef = rowTr.Find("Icon")?.GetComponent<Image>();
            Transform swTr = rowTr.Find("Switch");
            toggleRef = swTr?.GetComponent<Image>();
            RebindButton(swTr?.GetComponent<Button>(), onToggle);
        }

        private void BuildFeedbackBanner(Font font)
        {
            GameObject fbObj = CreatePanel("FeedbackBanner", transform, new Vector2(0f, 292f), new Vector2(820f, 92f),
                GemSpriteManager.GetLoseHelperSprite("lose_resource_pill") ?? SpriteGenerator.GetLoseResourcePillSprite(),
                preserveAspect: false, anchorMin: new Vector2(0.5f, 0f), anchorMax: new Vector2(0.5f, 0f));
            Image fbImg = fbObj.GetComponent<Image>();
            fbImg.type = Image.Type.Sliced;
            fbImg.raycastTarget = false;

            _feedbackCanvasGroup = fbObj.AddComponent<CanvasGroup>();
            _feedbackCanvasGroup.alpha = 0f;
            _feedbackCanvasGroup.blocksRaycasts = false;

            _feedbackText = CreateOutlinedText("FeedbackText", fbObj.transform, "", font, 30,
                new Color(1.0f, 0.96f, 0.78f), Vector2.zero, new Vector2(760f, 68f),
                new Color(0.08f, 0.02f, 0.22f, 0.96f), new Vector2(2f, -2f), TextAnchor.MiddleCenter);

            _feedbackBanner = fbObj;
            _feedbackBanner.transform.SetAsLastSibling();
        }

        public void RefreshHomeDisplay()
        {
            int activeLevel = GetActiveLevelNumber();
            int lives = PlayerPrefs.HasKey(PrefLivesKey) ? PlayerPrefs.GetInt(PrefLivesKey, DefaultLives) : DefaultLives;
            int coins = PlayerPrefs.HasKey(PrefCoinsKey) ? PlayerPrefs.GetInt(PrefCoinsKey, DefaultCoins) : DefaultCoins;

            if (_livesCountText != null) _livesCountText.text = Mathf.Clamp(lives, 0, MaxLives).ToString();
            if (_livesStatusText != null)
            {
                _livesStatusText.text = lives >= MaxLives ? "Full" : FormatTimeMMSS(_lifeRegenTimer);
            }
            if (_coinsCountText != null) _coinsCountText.text = coins.ToString();

            if (_fbBadgeObj != null)
            {
                bool fbClaimed = PlayerPrefs.GetInt(PrefFbClaimedKey, 0) == 1;
                _fbBadgeObj.SetActive(!fbClaimed);
            }
            if (_removeAdsBtn != null)
            {
                _removeAdsBtn.interactable = true;
                Image noAdsImg = _removeAdsBtn.GetComponent<Image>();
                if (noAdsImg != null)
                {
                    noAdsImg.color = Color.white;
                }
            }

            if (_removeAdsPriceLabel != null)
            {
                _removeAdsPriceLabel.text = _removeAdsPriceText;
            }

            // Update 4 Ladder Nodes
            Font levelFont = GetResolvedLevelNumberFont();
            FontStyle levelStyle = GetResolvedLevelNumberFontStyle(levelFont);

            for (int i = 0; i < 4; i++)
            {
                int nodeLevel = activeLevel + i;
                bool isActiveNode = (i == 0);
                bool isTopFaded = (i == 3);
                HomeLevelDifficulty diff = GetLevelDifficulty(nodeLevel);

                if (_nodeNumberTexts[i] != null)
                {
                    if (levelFont != null) _nodeNumberTexts[i].font = levelFont;
                    _nodeNumberTexts[i].fontStyle = levelStyle;
                    _nodeNumberTexts[i].fontSize = ComputeLevelFontSize(GetLadderNodeBaseFontSize(i), nodeLevel);
                    _nodeNumberTexts[i].rectTransform.anchoredPosition = new Vector2(0f, _ladderNumberOffsetY);
                    _nodeNumberTexts[i].text = nodeLevel.ToString();
                    _nodeNumberTexts[i].color = isTopFaded
                        ? GetTopFadedNumberColor(diff)
                        : new Color(1.0f, 0.996f, 0.988f, 1.0f);

                    Shadow sh = _nodeNumberShadows[i] ?? _nodeNumberTexts[i].GetComponent<Shadow>();
                    _nodeNumberShadows[i] = sh;
                    if (sh != null)
                    {
                        if (isTopFaded)
                        {
                            sh.effectColor = new Color(0.72f, 0.68f, 0.96f, 0.24f);
                            sh.effectDistance = new Vector2(0f, -2.0f);
                        }
                        else
                        {
                            sh.effectColor = GetLevelNumberShadowColor(diff, isActiveNode);
                            sh.effectDistance = isActiveNode ? new Vector2(0f, -4.5f) : new Vector2(0f, -3.5f);
                        }
                    }
                }

                if (_nodeBgImgs[i] != null)
                {
                    _nodeBgImgs[i].sprite = GetNodeDifficultySprite(diff, isActiveNode);
                    _nodeBgImgs[i].preserveAspect = true;
                    _nodeBgImgs[i].color = isTopFaded ? GetTopFadedTileTint(diff) : Color.white;
                }

                if (_nodeRects[i] != null)
                {
                    if (isActiveNode)
                    {
                        _nodeRects[i].sizeDelta = diff == HomeLevelDifficulty.Easy
                            ? new Vector2(222f, 210f)
                            : new Vector2(214f, 186f);
                    }
                    else
                    {
                        _nodeRects[i].sizeDelta = new Vector2(168f, 144f);
                    }
                }

                if (_nodeGroups[i] != null)
                {
                    _nodeGroups[i].alpha = isTopFaded ? 0.76f : 1.0f;
                }
            }

            // Update Collection level tiles font sizes & difficulty visuals
            if (_collectionNumberTexts != null)
            {
                for (int idx = 0; idx < _collectionNumberTexts.Length; idx++)
                {
                    int lvl = idx + 1;
                    HomeLevelDifficulty colDiff = GetLevelDifficulty(lvl);
                    if (_collectionTileImgs != null && idx < _collectionTileImgs.Length && _collectionTileImgs[idx] != null)
                    {
                        _collectionTileImgs[idx].sprite = GetNodeDifficultySprite(colDiff, isActive: true);
                        _collectionTileImgs[idx].preserveAspect = true;
                    }
                    Text colTxt = _collectionNumberTexts[idx];
                    if (colTxt == null) continue;
                    if (levelFont != null) colTxt.font = levelFont;
                    colTxt.fontStyle = levelStyle;
                    colTxt.fontSize = ComputeLevelFontSize(_collectionLevelFontSize, lvl);
                    colTxt.rectTransform.anchoredPosition = new Vector2(0f, _collectionNumberOffsetY);
                    Shadow colShadow = colTxt.GetComponent<Shadow>();
                    if (colShadow != null) colShadow.effectColor = GetLevelNumberShadowColor(colDiff, isActive: true);
                }
            }

            // Update active difficulty aura & dynamic PLAY button
            HomeLevelDifficulty activeDiff = GetLevelDifficulty(activeLevel);
            Color glowCol = GetDifficultyGlowColor(activeDiff);

            if (_activeNodeGlowImg != null) _activeNodeGlowImg.color = glowCol;
            if (_playAuraImg != null) _playAuraImg.color = glowCol;

            if (_playBtnImg != null && _playBtnRect != null)
            {
                switch (activeDiff)
                {
                    case HomeLevelDifficulty.Hard:
                        _playBtnImg.sprite = GemSpriteManager.GetHomeSceneSprite("Play hard");
                        _playBtnRect.sizeDelta = new Vector2(566f, 290f);
                        _playBtnRect.anchoredPosition = new Vector2(0f, 42f);
                        break;
                    case HomeLevelDifficulty.SuperHard:
                        _playBtnImg.sprite = GemSpriteManager.GetHomeSceneSprite("play super hard");
                        _playBtnRect.sizeDelta = new Vector2(552f, 310f);
                        _playBtnRect.anchoredPosition = new Vector2(0f, 44f);
                        break;
                    default:
                        _playBtnImg.sprite = GemSpriteManager.GetHomeSceneSprite("play easy");
                        _playBtnRect.sizeDelta = new Vector2(560f, 209f);
                        _playBtnRect.anchoredPosition = new Vector2(0f, 16f);
                        break;
                }
                _playBtnImg.preserveAspect = true;
            }
        }

        private Sprite GetNodeDifficultySprite(HomeLevelDifficulty diff, bool isActive)
        {
            switch (diff)
            {
                case HomeLevelDifficulty.Hard:
                    return GemSpriteManager.GetHomeSceneSprite("o hard");
                case HomeLevelDifficulty.SuperHard:
                    return GemSpriteManager.GetHomeSceneSprite("o super hard");
                default:
                    return GemSpriteManager.GetHomeSceneSprite(isActive ? "o easy" : "nomal");
            }
        }

        private static Color GetDifficultyGlowColor(HomeLevelDifficulty diff)
        {
            switch (diff)
            {
                case HomeLevelDifficulty.Hard: return HardGlowColor;
                case HomeLevelDifficulty.SuperHard: return SuperHardGlowColor;
                default: return EasyGlowColor;
            }
        }

        public void SetActiveTab(int tabIndex, bool playSound = true)
        {
            tabIndex = Mathf.Clamp(tabIndex, 0, 2);
            if (playSound && SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            _activeTabIndex = tabIndex;

            if (_homeContentRoot != null) _homeContentRoot.SetActive(tabIndex == 1);
            if (_shopPanel != null)
            {
                _shopPanel.SetActive(tabIndex == 0);
                if (tabIndex == 0) SetShopScrollPosition(1f);
            }
            if (_collectionPanel != null) _collectionPanel.SetActive(tabIndex == 2);

            Sprite activeSp = GemSpriteManager.GetHomeSceneSprite("Group 320");
            Sprite inactiveSp = GemSpriteManager.GetHomeSceneSprite("banner");
            float[] tabX = { -304f, 0f, 304f };

            for (int i = 0; i < 3; i++)
            {
                bool isActive = (i == tabIndex);
                if (_tabBgImgs[i] != null)
                {
                    _tabBgImgs[i].sprite = isActive ? activeSp : inactiveSp;
                    _tabBgImgs[i].preserveAspect = true;
                }
                if (_tabRects[i] != null)
                {
                    _tabRects[i].anchoredPosition = new Vector2(tabX[i], isActive ? 6f : -18f);
                    _tabRects[i].sizeDelta = isActive ? new Vector2(316f, 278f) : new Vector2(290f, 212f);
                }
                if (_tabGlowImgs[i] != null)
                {
                    _tabGlowImgs[i].enabled = isActive;
                }
                if (_tabIconRects[i] != null)
                {
                    _tabIconRects[i].anchoredPosition = isActive ? new Vector2(0f, 26f) : new Vector2(0f, 4f);
                    _tabIconRects[i].sizeDelta = isActive ? new Vector2(138f, 124f) : new Vector2(130f, 114f);
                }
                if (_tabLabelTexts[i] != null)
                {
                    _tabLabelTexts[i].gameObject.SetActive(isActive);
                }
            }

            if (Application.isPlaying && _tabRects[tabIndex] != null)
            {
                StartCoroutine(CoPunch(_tabRects[tabIndex]));
            }
        }

        public void OnPlayClicked()
        {
            if (_isLoadingLevel || LevelLoadingTransition.IsTransitioning) return;
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            if (_playBtnRect != null && Application.isPlaying) StartCoroutine(CoPunch(_playBtnRect));

            int activeLevel = GetActiveLevelNumber();
            int maxPlayable = CustomLevelRepository.GetMaxLevelNumber();
            int targetLevel = activeLevel > maxPlayable ? (((activeLevel - 1) % maxPlayable) + 1) : activeLevel;
            PlayerPrefs.SetInt(PrefCurrentLevelKey, activeLevel);
            PlayerPrefs.Save();

            string targetScene = "Level" + targetLevel;
            if (Application.CanStreamedLevelBeLoaded(targetScene))
            {
                CustomLevelRepository.PendingRuntimeLevelNumber = 0;
                _isLoadingLevel = true;
                LevelLoadingTransition.LoadScene(targetScene);
            }
            else if (CustomLevelRepository.HasLevel(targetLevel) && Application.CanStreamedLevelBeLoaded("MainScene"))
            {
                CustomLevelRepository.PendingRuntimeLevelNumber = targetLevel;
                _isLoadingLevel = true;
                LevelLoadingTransition.LoadScene("MainScene");
            }
            else if (Application.CanStreamedLevelBeLoaded("MainScene"))
            {
                CustomLevelRepository.PendingRuntimeLevelNumber = 0;
                _isLoadingLevel = true;
                LevelLoadingTransition.LoadScene("MainScene");
            }
            else
            {
                ShowToast($"Level {targetLevel} chưa có trong Build Settings!");
            }
        }

        private void OnLadderNodeClicked(int nodeIndex)
        {
            if (nodeIndex == 0)
            {
                OnPlayClicked();
                return;
            }

            if (SoundManager.Instance != null) SoundManager.Instance.PlayError();
            if (_nodeRects[nodeIndex] != null && Application.isPlaying)
            {
                StartCoroutine(CoShake(_nodeRects[nodeIndex]));
            }
            int activeLevel = GetActiveLevelNumber();
            ShowToast($"Hoàn thành Level {activeLevel} để mở khóa!");
        }

        private void OnLivesPillClicked()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            Transform livesBtnTr = transform.Find("TopBar/Btn_Lives");
            if (livesBtnTr != null && Application.isPlaying && gameObject.activeInHierarchy)
            {
                StartCoroutine(CoPunchAddLivesRect(livesBtnTr as RectTransform, 1.08f, 0.14f));
            }
            SetAddLivesOpen(true, animate: Application.isPlaying);
        }

        #region Add More Lives Popup

        public void RebuildAddLivesPanel()
        {
            Transform existing = transform.Find("AddLivesPanel");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }
            _addLivesPanel = null;
            _addLivesAnimCoroutine = null;

            Font fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fallbackFont == null) fallbackFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            BuildAddLivesPanel(fallbackFont);

            Transform feedbackTr = transform.Find("FeedbackBanner");
            if (_addLivesPanel != null && feedbackTr != null)
            {
                int targetIdx = feedbackTr.GetSiblingIndex();
                _addLivesPanel.transform.SetSiblingIndex(Mathf.Max(0, targetIdx));
                feedbackTr.SetAsLastSibling();
            }
        }

        public void SetAddLivesOpen(bool open, bool animate = true)
        {
            if (_addLivesPanel == null)
            {
                Transform existing = transform.Find("AddLivesPanel");
                if (existing != null)
                {
                    BindAddLivesPanel(existing);
                }
                else
                {
                    Font fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (fallbackFont == null) fallbackFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    BuildAddLivesPanel(fallbackFont);
                }
            }

            if (_addLivesPanel == null) return;

            if (_addLivesAnimCoroutine != null)
            {
                StopCoroutine(_addLivesAnimCoroutine);
                _addLivesAnimCoroutine = null;
            }

            if (open)
            {
                EnsureAddLivesPanelSprites();
                RefreshAddLivesPanelContent();
                _addLivesPanel.SetActive(true);

                Transform feedbackTr = transform.Find("FeedbackBanner");
                if (feedbackTr != null)
                {
                    int targetIdx = feedbackTr.GetSiblingIndex();
                    if (_addLivesPanel.transform.GetSiblingIndex() > targetIdx)
                    {
                        _addLivesPanel.transform.SetSiblingIndex(targetIdx);
                    }
                    else
                    {
                        _addLivesPanel.transform.SetSiblingIndex(Mathf.Max(0, targetIdx - 1));
                    }
                    feedbackTr.SetAsLastSibling();
                }
                else
                {
                    _addLivesPanel.transform.SetAsLastSibling();
                }

                if (animate && Application.isPlaying && gameObject.activeInHierarchy)
                {
                    _addLivesAnimCoroutine = StartCoroutine(CoAnimateAddLivesOpen());
                }
                else
                {
                    if (_addLivesCanvasGroup != null)
                    {
                        _addLivesCanvasGroup.alpha = 1f;
                        _addLivesCanvasGroup.interactable = true;
                        _addLivesCanvasGroup.blocksRaycasts = true;
                    }
                    if (_addLivesDialogRect != null)
                    {
                        _addLivesDialogRect.localScale = Vector3.one;
                    }
                }
            }
            else
            {
                if (_addLivesCanvasGroup != null)
                {
                    _addLivesCanvasGroup.alpha = 0f;
                    _addLivesCanvasGroup.interactable = false;
                    _addLivesCanvasGroup.blocksRaycasts = false;
                }
                _addLivesPanel.SetActive(false);
            }
        }

        private IEnumerator CoAnimateAddLivesOpen()
        {
            if (_addLivesCanvasGroup != null)
            {
                _addLivesCanvasGroup.alpha = 0f;
                _addLivesCanvasGroup.interactable = true;
                _addLivesCanvasGroup.blocksRaycasts = true;
            }
            if (_addLivesDialogRect != null)
            {
                _addLivesDialogRect.localScale = Vector3.one * 0.86f;
            }

            const float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOutBack = 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * Mathf.Pow(t - 1f, 2f);
                if (_addLivesCanvasGroup != null)
                {
                    _addLivesCanvasGroup.alpha = Mathf.Clamp01(t * 1.4f);
                }
                if (_addLivesDialogRect != null)
                {
                    float s = Mathf.LerpUnclamped(0.86f, 1.0f, easeOutBack);
                    _addLivesDialogRect.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }

            if (_addLivesCanvasGroup != null) _addLivesCanvasGroup.alpha = 1f;
            if (_addLivesDialogRect != null) _addLivesDialogRect.localScale = Vector3.one;
            _addLivesAnimCoroutine = null;
        }

        private IEnumerator CoPunchAddLivesRect(RectTransform rect, float peakScale, float duration)
        {
            if (rect == null) yield break;
            float half = duration * 0.5f;
            float t = 0f;
            while (t < half && rect != null)
            {
                t += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(1f, peakScale, Mathf.Clamp01(t / half));
                rect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            t = 0f;
            while (t < half && rect != null)
            {
                t += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(peakScale, 1f, Mathf.Clamp01(t / half));
                rect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (rect != null) rect.localScale = Vector3.one;
        }

        private void UpdateAddLivesDynamicLabels()
        {
            int lives = Mathf.Clamp(PlayerPrefs.GetInt(PrefLivesKey, DefaultLives), 0, MaxLives);
            string livesStr = (_livesCountText != null && !string.IsNullOrEmpty(_livesCountText.text))
                ? _livesCountText.text
                : lives.ToString();
            if (_addLivesHeartCountText != null && _addLivesHeartCountText.text != livesStr)
            {
                _addLivesHeartCountText.text = livesStr;
            }

            string timerStr = (_livesStatusText != null && !string.IsNullOrEmpty(_livesStatusText.text))
                ? _livesStatusText.text
                : (lives >= MaxLives ? "FULL" : "19:40");
            if (lives >= MaxLives && string.Equals(timerStr, "Full", StringComparison.OrdinalIgnoreCase))
            {
                timerStr = "FULL";
            }
            if (_addLivesTimerText != null && _addLivesTimerText.text != timerStr)
            {
                _addLivesTimerText.text = timerStr;
            }
        }

        private void RefreshAddLivesPanelContent()
        {
            UpdateAddLivesDynamicLabels();

            if (_addLivesRefillCostText != null) _addLivesRefillCostText.text = _refillLivesCoinCost.ToString();
            if (_addLivesStarterCoinsText != null) _addLivesStarterCoinsText.text = _starterBrickCoins.ToString();
            if (_addLivesDiscountTagText != null) _addLivesDiscountTagText.text = _starterBrickDiscountText;
            if (_addLivesStarterPriceText != null) _addLivesStarterPriceText.text = _starterBrickPriceText;

            string qtyText = "x" + Mathf.Max(1, _starterBrickBoosterCount);
            if (_addLivesBooster1CountText != null) _addLivesBooster1CountText.text = qtyText;
            if (_addLivesBooster2CountText != null) _addLivesBooster2CountText.text = qtyText;
            if (_addLivesBooster3CountText != null) _addLivesBooster3CountText.text = qtyText;
        }

        private void EnsureAddLivesPanelSprites()
        {
            if (_addLivesPanel == null) return;
            Transform root = _addLivesPanel.transform;
            Transform dialog = root.Find("Dialog");
            if (dialog == null) return;

            Image cardImg = dialog.GetComponent<Image>();
            if (cardImg != null)
            {
                cardImg.sprite = GemSpriteManager.GetAddLivesSprite("add_lives_card_frame")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetAddLivesCardFrameSprite();
                cardImg.type = Image.Type.Simple;
                cardImg.preserveAspect = true;
                cardImg.color = Color.white;
            }

            Image closeImg = dialog.Find("Btn_Close")?.GetComponent<Image>();
            if (closeImg != null)
            {
                closeImg.sprite = GemSpriteManager.GetSettingSprite("X (1)");
                closeImg.type = Image.Type.Simple;
                closeImg.preserveAspect = true;
                closeImg.color = Color.white;
            }

            Image glowImg = dialog.Find("HeroHeartGlow")?.GetComponent<Image>();
            if (glowImg != null)
            {
                glowImg.sprite = GemSpriteManager.GetWinHelperSprite("win_radial_glow")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetRadialGlowSprite();
                glowImg.type = Image.Type.Simple;
                glowImg.preserveAspect = false;
                glowImg.color = new Color(1.0f, 0.36f, 0.64f, 0.56f);
            }

            Image heartImg = dialog.Find("HeroHeart")?.GetComponent<Image>();
            if (heartImg != null)
            {
                heartImg.sprite = GemSpriteManager.GetAddLivesSprite("add_lives_hero_heart")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetAddLivesHeroHeartSprite();
                heartImg.type = Image.Type.Simple;
                heartImg.preserveAspect = true;
                heartImg.color = Color.white;
            }

            Image refillBg = dialog.Find("Btn_Refill")?.GetComponent<Image>();
            if (refillBg != null)
            {
                refillBg.sprite = GemSpriteManager.GetAddLivesSprite("add_lives_green_btn")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetAddLivesGreenButtonSprite();
                refillBg.type = Image.Type.Sliced;
                refillBg.color = Color.white;
            }

            Image refillCoin = dialog.Find("Btn_Refill/Icon_Coin")?.GetComponent<Image>();
            if (refillCoin != null)
            {
                refillCoin.sprite = GemSpriteManager.GetWinSceneSprite("Coin");
                refillCoin.type = Image.Type.Simple;
                refillCoin.preserveAspect = true;
                refillCoin.color = Color.white;
            }

            Image adBg = dialog.Find("Btn_AdFree")?.GetComponent<Image>();
            if (adBg != null)
            {
                adBg.sprite = GemSpriteManager.GetAddLivesSprite("add_lives_purple_btn")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetAddLivesPurpleButtonSprite();
                adBg.type = Image.Type.Sliced;
                adBg.color = Color.white;
            }

            Image adIcon = dialog.Find("Btn_AdFree/Icon_AdPlay")?.GetComponent<Image>();
            if (adIcon != null)
            {
                adIcon.sprite = GemSpriteManager.GetAddLivesSprite("add_lives_ad_play_icon")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetAddLivesAdPlayIconSprite();
                adIcon.type = Image.Type.Simple;
                adIcon.preserveAspect = true;
                adIcon.color = Color.white;
            }

            Image offerBoxBg = dialog.Find("OfferBox")?.GetComponent<Image>();
            if (offerBoxBg != null)
            {
                offerBoxBg.sprite = GemSpriteManager.GetAddLivesSprite("add_lives_offer_box")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetAddLivesOfferBoxSprite();
                offerBoxBg.type = Image.Type.Sliced;
                offerBoxBg.color = Color.white;
            }

            Image coinsStackImg = dialog.Find("OfferBox/Icon_Coins")?.GetComponent<Image>();
            if (coinsStackImg != null)
            {
                coinsStackImg.sprite = GemSpriteManager.GetWinSceneSprite("Coins");
                coinsStackImg.type = Image.Type.Simple;
                coinsStackImg.preserveAspect = true;
                coinsStackImg.color = Color.white;
            }

            Image trayBg = dialog.Find("OfferBox/BoosterTray")?.GetComponent<Image>();
            if (trayBg != null)
            {
                trayBg.sprite = GemSpriteManager.GetAddLivesSprite("add_lives_booster_tray")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetAddLivesBoosterTraySprite();
                trayBg.type = Image.Type.Sliced;
                trayBg.color = Color.white;
            }

            Image b1Img = dialog.Find("OfferBox/BoosterTray/Icon_Booster1")?.GetComponent<Image>();
            if (b1Img != null)
            {
                b1Img.sprite = GemSpriteManager.GetBoosterSprite("booster1");
                b1Img.type = Image.Type.Simple;
                b1Img.preserveAspect = true;
                b1Img.color = Color.white;
            }

            Image b2Img = dialog.Find("OfferBox/BoosterTray/Icon_Booster2")?.GetComponent<Image>();
            if (b2Img != null)
            {
                b2Img.sprite = GemSpriteManager.GetBoosterSprite("booster2");
                b2Img.type = Image.Type.Simple;
                b2Img.preserveAspect = true;
                b2Img.color = Color.white;
            }

            Image b3Img = dialog.Find("OfferBox/BoosterTray/Icon_Booster3")?.GetComponent<Image>();
            if (b3Img != null)
            {
                b3Img.sprite = GemSpriteManager.GetBoosterSprite("booster3");
                b3Img.type = Image.Type.Simple;
                b3Img.preserveAspect = true;
                b3Img.color = Color.white;
            }

            Image discountBg = dialog.Find("OfferBox/DiscountTag")?.GetComponent<Image>();
            if (discountBg != null)
            {
                discountBg.sprite = GemSpriteManager.GetAddLivesSprite("add_lives_discount_tag")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetAddLivesDiscountTagSprite();
                discountBg.type = Image.Type.Simple;
                discountBg.preserveAspect = true;
                discountBg.color = Color.white;
            }

            Image starterBg = dialog.Find("Btn_StarterBrick")?.GetComponent<Image>();
            if (starterBg != null)
            {
                starterBg.sprite = GemSpriteManager.GetAddLivesSprite("add_lives_starter_bar")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetAddLivesStarterBarSprite();
                starterBg.type = Image.Type.Sliced;
                starterBg.color = Color.white;
            }

            Image pricePillBg = dialog.Find("Btn_StarterBrick/PricePill")?.GetComponent<Image>();
            if (pricePillBg != null)
            {
                pricePillBg.sprite = GemSpriteManager.GetAddLivesSprite("add_lives_price_pill")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetAddLivesPricePillSprite();
                pricePillBg.type = Image.Type.Sliced;
                pricePillBg.color = Color.white;
            }

            Image shineImg = (dialog.Find("Btn_StarterBrick/ShineClip/ShineSweep") ?? dialog.Find("Btn_StarterBrick/ShineSweep"))?.GetComponent<Image>();
            if (shineImg != null)
            {
                shineImg.sprite = GemSpriteManager.GetWinHelperSprite("win_shine_sweep")
                    ?? BlockMergePuzzle.Utils.SpriteGenerator.GetWinShineSweepSprite();
                shineImg.type = Image.Type.Simple;
                shineImg.color = new Color(1f, 1f, 1f, 0.24f);
            }
        }

        private void BindAddLivesPanel(Transform panelTr)
        {
            if (panelTr == null) return;
            _addLivesPanel = panelTr.gameObject;
            _addLivesCanvasGroup = _addLivesPanel.GetComponent<CanvasGroup>();
            if (_addLivesCanvasGroup == null) _addLivesCanvasGroup = _addLivesPanel.AddComponent<CanvasGroup>();

            Transform dialog = panelTr.Find("Dialog");
            if (dialog == null || dialog.Find("Btn_StarterBrick/ShineClip/ShineSweep") == null || dialog.Find("HeroHeartGlow") == null)
            {
                RebuildAddLivesPanel();
                return;
            }

            _addLivesDialogRect = dialog.GetComponent<RectTransform>();
            _addLivesHeroHeartRect = dialog.Find("HeroHeart")?.GetComponent<RectTransform>();
            _addLivesStarterShineRect = dialog.Find("Btn_StarterBrick/ShineClip/ShineSweep")?.GetComponent<RectTransform>();

            _addLivesHeartCountText = dialog.Find("HeroHeart/Txt_LivesCount")?.GetComponent<Text>();
            _addLivesTimerText = dialog.Find("Txt_Timer")?.GetComponent<Text>();
            _addLivesRefillCostText = dialog.Find("Btn_Refill/Txt_Cost")?.GetComponent<Text>();
            _addLivesStarterCoinsText = dialog.Find("OfferBox/Txt_CoinsCount")?.GetComponent<Text>();
            _addLivesDiscountTagText = dialog.Find("OfferBox/DiscountTag/Txt_Discount")?.GetComponent<Text>();
            _addLivesStarterPriceText = dialog.Find("Btn_StarterBrick/PricePill/Txt_Price")?.GetComponent<Text>();

            _addLivesBooster1CountText = dialog.Find("OfferBox/BoosterTray/Txt_Count1")?.GetComponent<Text>();
            _addLivesBooster2CountText = dialog.Find("OfferBox/BoosterTray/Txt_Count2")?.GetComponent<Text>();
            _addLivesBooster3CountText = dialog.Find("OfferBox/BoosterTray/Txt_Count3")?.GetComponent<Text>();

            Button backdropBtn = panelTr.GetComponent<Button>();
            if (backdropBtn != null)
            {
                backdropBtn.onClick.RemoveAllListeners();
                backdropBtn.onClick.AddListener(OnAddLivesCloseClicked);
            }

            Button closeBtn = dialog.Find("Btn_Close")?.GetComponent<Button>();
            if (closeBtn != null)
            {
                closeBtn.onClick.RemoveAllListeners();
                closeBtn.onClick.AddListener(OnAddLivesCloseClicked);
            }

            _addLivesRefillBtn = dialog.Find("Btn_Refill")?.GetComponent<Button>();
            if (_addLivesRefillBtn != null)
            {
                _addLivesRefillBtn.onClick.RemoveAllListeners();
                _addLivesRefillBtn.onClick.AddListener(OnRefillLivesCoinsClicked);
            }

            _addLivesAdBtn = dialog.Find("Btn_AdFree")?.GetComponent<Button>();
            if (_addLivesAdBtn != null)
            {
                _addLivesAdBtn.onClick.RemoveAllListeners();
                _addLivesAdBtn.onClick.AddListener(OnFreeAdLifeClicked);
            }

            _addLivesStarterBtn = dialog.Find("Btn_StarterBrick")?.GetComponent<Button>();
            if (_addLivesStarterBtn != null)
            {
                _addLivesStarterBtn.onClick.RemoveAllListeners();
                _addLivesStarterBtn.onClick.AddListener(OnBuyStarterBrickClicked);
            }

            EnsureAddLivesPanelSprites();
            RefreshAddLivesPanelContent();
            _addLivesPanel.SetActive(false);
        }

        private void BuildAddLivesPanel(Font fallbackFont)
        {
            if (fallbackFont == null)
            {
                fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (fallbackFont == null) fallbackFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            Font displayFont = GetResolvedLevelNumberFont();
            if (displayFont == null) displayFont = fallbackFont;
            FontStyle displayStyle = GetResolvedLevelNumberFontStyle(displayFont);

            // Full-screen cosmic dark overlay
            GameObject panelGo = new GameObject("AddLivesPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
            panelGo.transform.SetParent(transform, false);
            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;

            Image backdropImg = panelGo.GetComponent<Image>();
            backdropImg.color = new Color(0.05f, 0.03f, 0.14f, 0.80f);
            backdropImg.raycastTarget = true;

            Button backdropBtn = panelGo.GetComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(OnAddLivesCloseClicked);

            _addLivesPanel = panelGo;
            _addLivesCanvasGroup = panelGo.GetComponent<CanvasGroup>();

            // Faceted purple crystal dialog container (aspect-preserving sculpted card with top plaque)
            RectTransform dialog = CreateAddLivesRect("Dialog", panelRt, new Vector2(0f, 12f), new Vector2(860f, 1110f));
            Image dialogBg = dialog.gameObject.AddComponent<Image>();
            dialogBg.raycastTarget = true;
            _addLivesDialogRect = dialog;

            // Header title container positioned directly over the sculpted top plaque
            RectTransform headerRt = CreateAddLivesRect("HeaderBanner", dialog, new Vector2(0f, 476f), new Vector2(560f, 96f));
            Text headerTxt = CreateAddLivesText("Txt_Title", headerRt, "ADD MORE LIVES", displayFont, 48, displayStyle, Color.white, TextAnchor.MiddleCenter);
            headerTxt.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            headerTxt.rectTransform.sizeDelta = new Vector2(520f, 82f);
            AddLivesTextShadow(headerTxt, new Color(0.16f, 0.05f, 0.36f, 0.88f), new Vector2(0f, -3f));

            // Top-right octagonal close button
            RectTransform closeRt = CreateAddLivesRect("Btn_Close", dialog, new Vector2(352f, 438f), new Vector2(108f, 108f));
            Image closeImg = closeRt.gameObject.AddComponent<Image>();
            closeImg.raycastTarget = true;
            Button closeBtn = closeRt.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            closeBtn.onClick.AddListener(OnAddLivesCloseClicked);

            // Soft rose-pink halo behind Hero Heart
            RectTransform glowRt = CreateAddLivesRect("HeroHeartGlow", dialog, new Vector2(0f, 250f), new Vector2(380f, 330f));
            Image glowImg = glowRt.gameObject.AddComponent<Image>();
            glowImg.raycastTarget = false;

            // Hero Heart with orbit ring
            RectTransform heartRt = CreateAddLivesRect("HeroHeart", dialog, new Vector2(0f, 250f), new Vector2(436f, 332f));
            Image heartImg = heartRt.gameObject.AddComponent<Image>();
            heartImg.raycastTarget = false;
            _addLivesHeroHeartRect = heartRt;

            _addLivesHeartCountText = CreateAddLivesText("Txt_LivesCount", heartRt, "5", displayFont, 110, displayStyle, Color.white, TextAnchor.MiddleCenter);
            _addLivesHeartCountText.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            _addLivesHeartCountText.rectTransform.sizeDelta = new Vector2(210f, 136f);
            AddLivesTextShadow(_addLivesHeartCountText, new Color(0.55f, 0.05f, 0.22f, 0.55f), new Vector2(0f, -4f));

            // Live regen countdown label under heart
            _addLivesTimerText = CreateAddLivesText("Txt_Timer", dialog, "FULL", displayFont, 38, displayStyle, new Color(0.75f, 0.66f, 0.99f, 1f), TextAnchor.MiddleCenter);
            _addLivesTimerText.rectTransform.anchoredPosition = new Vector2(0f, 84f);
            _addLivesTimerText.rectTransform.sizeDelta = new Vector2(340f, 52f);
            AddLivesTextShadow(_addLivesTimerText, new Color(0.10f, 0.04f, 0.28f, 0.65f), new Vector2(0f, -2f));

            // Left green REFILL 900 button
            RectTransform refillRt = CreateAddLivesRect("Btn_Refill", dialog, new Vector2(-178f, -36f), new Vector2(336f, 128f));
            Image refillImg = refillRt.gameObject.AddComponent<Image>();
            refillImg.raycastTarget = true;
            _addLivesRefillBtn = refillRt.gameObject.AddComponent<Button>();
            _addLivesRefillBtn.targetGraphic = refillImg;
            _addLivesRefillBtn.onClick.AddListener(OnRefillLivesCoinsClicked);

            RectTransform refillCoinRt = CreateAddLivesRect("Icon_Coin", refillRt, new Vector2(-86f, 3f), new Vector2(76f, 76f));
            Image refillCoinImg = refillCoinRt.gameObject.AddComponent<Image>();
            refillCoinImg.raycastTarget = false;

            Text refillTitle = CreateAddLivesText("Txt_Refill", refillRt, "REFILL", displayFont, 34, displayStyle, Color.white, TextAnchor.MiddleCenter);
            refillTitle.rectTransform.anchoredPosition = new Vector2(36f, 22f);
            refillTitle.rectTransform.sizeDelta = new Vector2(200f, 48f);
            AddLivesTextShadow(refillTitle, new Color(0.08f, 0.34f, 0.08f, 0.80f), new Vector2(0f, -3f));

            _addLivesRefillCostText = CreateAddLivesText("Txt_Cost", refillRt, _refillLivesCoinCost.ToString(), displayFont, 42, displayStyle, Color.white, TextAnchor.MiddleCenter);
            _addLivesRefillCostText.rectTransform.anchoredPosition = new Vector2(36f, -20f);
            _addLivesRefillCostText.rectTransform.sizeDelta = new Vector2(200f, 48f);
            AddLivesTextShadow(_addLivesRefillCostText, new Color(0.08f, 0.34f, 0.08f, 0.80f), new Vector2(0f, -3f));

            // Right purple AD FREE button
            RectTransform adRt = CreateAddLivesRect("Btn_AdFree", dialog, new Vector2(178f, -36f), new Vector2(336f, 128f));
            Image adImg = adRt.gameObject.AddComponent<Image>();
            adImg.raycastTarget = true;
            _addLivesAdBtn = adRt.gameObject.AddComponent<Button>();
            _addLivesAdBtn.targetGraphic = adImg;
            _addLivesAdBtn.onClick.AddListener(OnFreeAdLifeClicked);

            RectTransform adIconRt = CreateAddLivesRect("Icon_AdPlay", adRt, new Vector2(-74f, 2f), new Vector2(108f, 92f));
            Image adIconImg = adIconRt.gameObject.AddComponent<Image>();
            adIconImg.raycastTarget = false;

            Text adBadgeTxt = CreateAddLivesText("Txt_AdBadge", adIconRt, "AD", displayFont, 18, displayStyle, new Color(0.353f, 0.176f, 0.761f, 1f), TextAnchor.MiddleCenter);
            adBadgeTxt.rectTransform.anchoredPosition = new Vector2(21.5f, 17.5f);
            adBadgeTxt.rectTransform.sizeDelta = new Vector2(44f, 26f);

            Text adFreeTxt = CreateAddLivesText("Txt_Free", adRt, "FREE", displayFont, 42, displayStyle, Color.white, TextAnchor.MiddleCenter);
            adFreeTxt.rectTransform.anchoredPosition = new Vector2(54f, 3f);
            adFreeTxt.rectTransform.sizeDelta = new Vector2(168f, 64f);
            AddLivesTextShadow(adFreeTxt, new Color(0.22f, 0.08f, 0.48f, 0.80f), new Vector2(0f, -3f));

            // Subtle horizontal divider
            RectTransform dividerRt = CreateAddLivesRect("Divider", dialog, new Vector2(0f, -138f), new Vector2(694f, 3f));
            Image dividerImg = dividerRt.gameObject.AddComponent<Image>();
            dividerImg.color = new Color(0.56f, 0.44f, 0.90f, 0.36f);
            dividerImg.raycastTarget = false;

            // Offer Box
            RectTransform offerRt = CreateAddLivesRect("OfferBox", dialog, new Vector2(0f, -258f), new Vector2(694f, 188f));
            Image offerImg = offerRt.gameObject.AddComponent<Image>();
            offerImg.raycastTarget = false;

            RectTransform coinsIconRt = CreateAddLivesRect("Icon_Coins", offerRt, new Vector2(-234f, 18f), new Vector2(112f, 88f));
            Image coinsIconImg = coinsIconRt.gameObject.AddComponent<Image>();
            coinsIconImg.raycastTarget = false;

            _addLivesStarterCoinsText = CreateAddLivesText("Txt_CoinsCount", offerRt, _starterBrickCoins.ToString(), displayFont, 38, displayStyle, Color.white, TextAnchor.MiddleCenter);
            _addLivesStarterCoinsText.rectTransform.anchoredPosition = new Vector2(-234f, -46f);
            _addLivesStarterCoinsText.rectTransform.sizeDelta = new Vector2(150f, 46f);
            AddLivesTextShadow(_addLivesStarterCoinsText, new Color(0.08f, 0.03f, 0.22f, 0.80f), new Vector2(0f, -2f));

            Text plusTxt = CreateAddLivesText("Txt_Plus", offerRt, "+", displayFont, 48, displayStyle, new Color(0.75f, 0.66f, 0.99f, 1f), TextAnchor.MiddleCenter);
            plusTxt.rectTransform.anchoredPosition = new Vector2(-122f, 4f);
            plusTxt.rectTransform.sizeDelta = new Vector2(52f, 56f);

            // Nested Booster Tray holding THIS GAME'S 3 boosters
            RectTransform trayRt = CreateAddLivesRect("BoosterTray", offerRt, new Vector2(124f, 0f), new Vector2(398f, 136f));
            Image trayImg = trayRt.gameObject.AddComponent<Image>();
            trayImg.raycastTarget = false;

            float[] slotX = { -118f, 0f, 118f };
            Text[] countTexts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform bRt = CreateAddLivesRect($"Icon_Booster{i + 1}", trayRt, new Vector2(slotX[i], 10f), new Vector2(86f, 86f));
                Image bImg = bRt.gameObject.AddComponent<Image>();
                bImg.raycastTarget = false;

                Text qtyTxt = CreateAddLivesText($"Txt_Count{i + 1}", trayRt, "x1", displayFont, 28, displayStyle, Color.white, TextAnchor.MiddleCenter);
                qtyTxt.rectTransform.anchoredPosition = new Vector2(slotX[i] + 24f, -34f);
                qtyTxt.rectTransform.sizeDelta = new Vector2(56f, 34f);
                AddLivesTextShadow(qtyTxt, new Color(0.08f, 0.03f, 0.24f, 0.90f), new Vector2(0f, -2f));
                countTexts[i] = qtyTxt;
            }
            _addLivesBooster1CountText = countTexts[0];
            _addLivesBooster2CountText = countTexts[1];
            _addLivesBooster3CountText = countTexts[2];

            // Floating -75% discount tag on top-left corner of OfferBox
            RectTransform discountRt = CreateAddLivesRect("DiscountTag", offerRt, new Vector2(-292f, 84f), new Vector2(154f, 76f));
            discountRt.localEulerAngles = new Vector3(0f, 0f, 14f);
            Image discountImg = discountRt.gameObject.AddComponent<Image>();
            discountImg.raycastTarget = false;

            _addLivesDiscountTagText = CreateAddLivesText("Txt_Discount", discountRt, _starterBrickDiscountText, displayFont, 34, displayStyle, Color.white, TextAnchor.MiddleCenter);
            _addLivesDiscountTagText.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            _addLivesDiscountTagText.rectTransform.sizeDelta = new Vector2(132f, 54f);
            AddLivesTextShadow(_addLivesDiscountTagText, new Color(0.45f, 0.04f, 0.14f, 0.70f), new Vector2(0f, -2f));

            // Bottom Starter Brick CTA Bar (uses dedicated ShineClip RectMask2D instead of Mask on button root)
            RectTransform starterRt = CreateAddLivesRect("Btn_StarterBrick", dialog, new Vector2(0f, -412f), new Vector2(694f, 118f));
            Image starterImg = starterRt.gameObject.AddComponent<Image>();
            starterImg.raycastTarget = true;
            _addLivesStarterBtn = starterRt.gameObject.AddComponent<Button>();
            _addLivesStarterBtn.targetGraphic = starterImg;
            _addLivesStarterBtn.onClick.AddListener(OnBuyStarterBrickClicked);

            RectTransform shineClipRt = CreateAddLivesRect("ShineClip", starterRt, new Vector2(0f, 2f), new Vector2(674f, 102f));
            shineClipRt.gameObject.AddComponent<RectMask2D>();

            RectTransform shineRt = CreateAddLivesRect("ShineSweep", shineClipRt, new Vector2(-420f, 0f), new Vector2(160f, 140f));
            Image shineImg = shineRt.gameObject.AddComponent<Image>();
            shineImg.raycastTarget = false;
            _addLivesStarterShineRect = shineRt;

            Text starterLabel = CreateAddLivesText("Txt_StarterLabel", starterRt, "Starter Brick!", displayFont, 43, displayStyle, Color.white, TextAnchor.MiddleLeft);
            starterLabel.rectTransform.anchoredPosition = new Vector2(-128f, 3f);
            starterLabel.rectTransform.sizeDelta = new Vector2(340f, 64f);
            AddLivesTextShadow(starterLabel, new Color(0.24f, 0.05f, 0.48f, 0.75f), new Vector2(0f, -3f));

            RectTransform pricePillRt = CreateAddLivesRect("PricePill", starterRt, new Vector2(178f, 3f), new Vector2(268f, 74f));
            Image pricePillImg = pricePillRt.gameObject.AddComponent<Image>();
            pricePillImg.raycastTarget = false;

            _addLivesStarterPriceText = CreateAddLivesText("Txt_Price", pricePillRt, _starterBrickPriceText, displayFont, 36, displayStyle, new Color(0.278f, 0.161f, 0.580f, 1f), TextAnchor.MiddleCenter);
            _addLivesStarterPriceText.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            _addLivesStarterPriceText.rectTransform.sizeDelta = new Vector2(246f, 60f);

            EnsureAddLivesPanelSprites();
            RefreshAddLivesPanelContent();
            _addLivesPanel.SetActive(false);
        }

        private static RectTransform CreateAddLivesRect(string objName, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        private static Text CreateAddLivesText(string objName, Transform parent, string content, Font font, int fontSize, FontStyle style, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            Text txt = go.GetComponent<Text>();
            txt.text = content;
            if (font != null) txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static void AddLivesTextShadow(Text txt, Color shadowCol, Vector2 distance)
        {
            if (txt == null) return;
            Shadow s = txt.gameObject.AddComponent<Shadow>();
            s.effectColor = shadowCol;
            s.effectDistance = distance;
        }

        private void OnAddLivesCloseClicked()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            SetAddLivesOpen(false, animate: false);
        }

        private void OnRefillLivesCoinsClicked()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            if (_addLivesRefillBtn != null && Application.isPlaying && gameObject.activeInHierarchy)
            {
                StartCoroutine(CoPunchAddLivesRect(_addLivesRefillBtn.GetComponent<RectTransform>(), 0.94f, 0.12f));
            }

            int lives = Mathf.Clamp(PlayerPrefs.GetInt(PrefLivesKey, DefaultLives), 0, MaxLives);
            if (lives >= MaxLives)
            {
                ShowToast("Tim đã đầy!");
                return;
            }

            int coins = PlayerPrefs.HasKey(PrefCoinsKey) ? PlayerPrefs.GetInt(PrefCoinsKey, DefaultCoins) : DefaultCoins;
            if (coins < _refillLivesCoinCost)
            {
                ShowToast($"Không đủ xu! Cần {_refillLivesCoinCost} xu.");
                return;
            }

            PlayerPrefs.SetInt(PrefCoinsKey, coins - _refillLivesCoinCost);
            PlayerPrefs.SetInt(PrefLivesKey, MaxLives);
            PlayerPrefs.Save();
            Analytics.PlaytestTelemetryManager.Instance?.TrackCoins(
                PlayerPrefs.GetInt(PrefCurrentLevelKey, 1), 0, _refillLivesCoinCost, "refill_lives");

            RefreshHomeDisplay();
            RefreshAddLivesPanelContent();
            ShowToast("Đã nạp đầy tim!");
        }

        private void OnFreeAdLifeClicked()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            if (_addLivesAdBtn != null && Application.isPlaying && gameObject.activeInHierarchy)
            {
                StartCoroutine(CoPunchAddLivesRect(_addLivesAdBtn.GetComponent<RectTransform>(), 0.94f, 0.12f));
            }

            int lives = Mathf.Clamp(PlayerPrefs.GetInt(PrefLivesKey, DefaultLives), 0, MaxLives);
            if (lives >= MaxLives)
            {
                ShowToast("Tim đã đầy!");
                return;
            }

            PlayerPrefs.SetInt(PrefLivesKey, Mathf.Min(MaxLives, lives + 1));
            PlayerPrefs.Save();
            Analytics.PlaytestTelemetryManager.Instance?.TrackAdReward(
                PlayerPrefs.GetInt(PrefCurrentLevelKey, 1), "free_ad_life");

            RefreshHomeDisplay();
            RefreshAddLivesPanelContent();
            ShowToast("+1 Tim miễn phí!");
        }

        private void OnBuyStarterBrickClicked()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            if (_addLivesStarterBtn != null && Application.isPlaying && gameObject.activeInHierarchy)
            {
                StartCoroutine(CoPunchAddLivesRect(_addLivesStarterBtn.GetComponent<RectTransform>(), 0.95f, 0.12f));
            }

            int coins = (PlayerPrefs.HasKey(PrefCoinsKey) ? PlayerPrefs.GetInt(PrefCoinsKey, DefaultCoins) : DefaultCoins) + _starterBrickCoins;
            PlayerPrefs.SetInt(PrefCoinsKey, coins);

            int addB = Mathf.Max(1, _starterBrickBoosterCount);
            int freeze = (PlayerPrefs.HasKey(PrefBoosterFreezeKey) ? PlayerPrefs.GetInt(PrefBoosterFreezeKey, 3) : 3) + addB;
            int magnet = (PlayerPrefs.HasKey(PrefBoosterMagnetKey) ? PlayerPrefs.GetInt(PrefBoosterMagnetKey, 2) : 2) + addB;
            int wand = (PlayerPrefs.HasKey(PrefBoosterWandKey) ? PlayerPrefs.GetInt(PrefBoosterWandKey, 1) : 1) + addB;
            PlayerPrefs.SetInt(PrefBoosterFreezeKey, freeze);
            PlayerPrefs.SetInt(PrefBoosterMagnetKey, magnet);
            PlayerPrefs.SetInt(PrefBoosterWandKey, wand);

            int lives = Mathf.Clamp(PlayerPrefs.GetInt(PrefLivesKey, DefaultLives), 0, MaxLives);
            if (lives < MaxLives)
            {
                PlayerPrefs.SetInt(PrefLivesKey, Mathf.Min(MaxLives, lives + 1));
            }

            PlayerPrefs.Save();
            int curLvl = PlayerPrefs.GetInt(PrefCurrentLevelKey, 1);
            Analytics.PlaytestTelemetryManager.Instance?.TrackCoins(curLvl, _starterBrickCoins, 0, "add_lives_starter_brick");
            Analytics.PlaytestTelemetryManager.Instance?.TrackBoosterIn(curLvl, "add_lives_starter_brick", addB * 3);

            RefreshHomeDisplay();
            RefreshAddLivesPanelContent();
            ShowToast($"Đã nhận Starter Brick (+{_starterBrickCoins} xu, +{addB} mỗi Booster)!");
        }

        #endregion

        private void OnCoinsPillClicked()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            SetActiveTab(0, playSound: false);
        }

        private void OnFacebookClicked()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            if (_fbBtn != null && Application.isPlaying) StartCoroutine(CoPunch(_fbBtn.transform));

            if (PlayerPrefs.GetInt(PrefFbClaimedKey, 0) == 1)
            {
                ShowToast("Bạn đã nhận phần thưởng +20 Xu rồi!");
                return;
            }

            int coins = PlayerPrefs.GetInt(PrefCoinsKey, DefaultCoins) + 20;
            PlayerPrefs.SetInt(PrefCoinsKey, coins);
            PlayerPrefs.SetInt(PrefFbClaimedKey, 1);
            PlayerPrefs.Save();
            Analytics.PlaytestTelemetryManager.Instance?.TrackCoins(
                PlayerPrefs.GetInt(PrefCurrentLevelKey, 1), 20, 0, "facebook_reward");
            RefreshHomeDisplay();
            ShowToast("Đã nhận +20 Xu thưởng kết nối!");
        }

        private void OnRemoveAdsClicked()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            if (_removeAdsBtn != null && Application.isPlaying) StartCoroutine(CoPunch(_removeAdsBtn.transform));
            SetRemoveAdsOpen(true, animate: Application.isPlaying);
        }

        public void SetRemoveAdsOpen(bool open, bool animate = true)
        {
            if (open)
            {
                if (_removeAdsPanel == null)
                {
                    Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    BuildRemoveAdsPanel(font);
                }
                if (_removeAdsPanel == null) return;

                EnsureRemoveAdsPanelSprites();
                if (_removeAdsPriceLabel != null) _removeAdsPriceLabel.text = _removeAdsPriceText;
                Transform dialog = _removeAdsPanel.transform.Find("DialogRoot");
                if (dialog != null)
                {
                    UpdateRemoveAdsRewardLabels(dialog.Find("RewardBar"));
                }

                if (_removeAdsAnimCoroutine != null)
                {
                    StopCoroutine(_removeAdsAnimCoroutine);
                    _removeAdsAnimCoroutine = null;
                }

                _removeAdsPanel.SetActive(true);
                _removeAdsPanel.transform.SetAsLastSibling();
                if (_feedbackBanner != null) _feedbackBanner.transform.SetAsLastSibling();

                if (animate && Application.isPlaying)
                {
                    _removeAdsAnimCoroutine = StartCoroutine(CoAnimateRemoveAdsOpen());
                }
                else
                {
                    if (_removeAdsCanvasGroup != null) _removeAdsCanvasGroup.alpha = 1f;
                    if (_removeAdsDialogRect != null) _removeAdsDialogRect.localScale = Vector3.one;
                    if (_removeAdsTapContinueGroup != null) _removeAdsTapContinueGroup.alpha = 1f;
                }
            }
            else
            {
                if (_removeAdsAnimCoroutine != null)
                {
                    StopCoroutine(_removeAdsAnimCoroutine);
                    _removeAdsAnimCoroutine = null;
                }
                if (_removeAdsPanel != null) _removeAdsPanel.SetActive(false);
            }
        }

        private IEnumerator CoAnimateRemoveAdsOpen()
        {
            if (_removeAdsCanvasGroup != null) _removeAdsCanvasGroup.alpha = 0f;
            if (_removeAdsDialogRect != null) _removeAdsDialogRect.localScale = new Vector3(0.76f, 0.76f, 1f);
            if (_removeAdsTapContinueGroup != null) _removeAdsTapContinueGroup.alpha = 0f;

            float elapsed = 0f;
            const float dur = 0.28f;
            while (elapsed < dur && _removeAdsPanel != null && _removeAdsPanel.activeSelf)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                if (_removeAdsCanvasGroup != null)
                {
                    _removeAdsCanvasGroup.alpha = Mathf.Clamp01(t / 0.55f);
                }
                if (_removeAdsDialogRect != null)
                {
                    float s = t < 0.65f
                        ? Mathf.Lerp(0.76f, 1.05f, Mathf.Sin((t / 0.65f) * Mathf.PI * 0.5f))
                        : Mathf.Lerp(1.05f, 1.0f, (t - 0.65f) / 0.35f);
                    _removeAdsDialogRect.localScale = new Vector3(s, s, 1f);
                }
                if (_removeAdsTapContinueGroup != null && t >= 0.45f)
                {
                    _removeAdsTapContinueGroup.alpha = Mathf.Clamp01((t - 0.45f) / 0.55f);
                }
                yield return null;
            }

            if (_removeAdsCanvasGroup != null) _removeAdsCanvasGroup.alpha = 1f;
            if (_removeAdsDialogRect != null) _removeAdsDialogRect.localScale = Vector3.one;
            if (_removeAdsTapContinueGroup != null) _removeAdsTapContinueGroup.alpha = 1f;
            _removeAdsAnimCoroutine = null;
        }

        public void OnConfirmBuyRemoveAdsClicked()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayCoinReward();
            if (_removeAdsBuyBtnRect != null && Application.isPlaying) StartCoroutine(CoPunch(_removeAdsBuyBtnRect));

            PlayerPrefs.SetInt(PrefNoAdsKey, 1);

            int newCoins = (PlayerPrefs.HasKey(PrefCoinsKey) ? PlayerPrefs.GetInt(PrefCoinsKey, DefaultCoins) : DefaultCoins) + _removeAdsBonusCoins;
            PlayerPrefs.SetInt(PrefCoinsKey, newCoins);

            int freeze = (PlayerPrefs.HasKey(PrefBoosterFreezeKey) ? PlayerPrefs.GetInt(PrefBoosterFreezeKey, 3) : 3) + _removeAdsBonusBoosterCount;
            int magnet = (PlayerPrefs.HasKey(PrefBoosterMagnetKey) ? PlayerPrefs.GetInt(PrefBoosterMagnetKey, 2) : 2) + _removeAdsBonusBoosterCount;
            int wand = (PlayerPrefs.HasKey(PrefBoosterWandKey) ? PlayerPrefs.GetInt(PrefBoosterWandKey, 1) : 1) + _removeAdsBonusBoosterCount;
            PlayerPrefs.SetInt(PrefBoosterFreezeKey, freeze);
            PlayerPrefs.SetInt(PrefBoosterMagnetKey, magnet);
            PlayerPrefs.SetInt(PrefBoosterWandKey, wand);
            PlayerPrefs.Save();

            RefreshHomeDisplay();
            SetRemoveAdsOpen(false, animate: false);
            ShowToast($"Đã mở khóa Remove Ads! +{_removeAdsBonusCoins} Xu & +{_removeAdsBonusBoosterCount} mỗi Booster!");
        }

        private void BuildRemoveAdsPanel(Font fallbackFont)
        {
            Font displayFont = GetResolvedLevelNumberFont() ?? fallbackFont;
            FontStyle displayStyle = GetResolvedLevelNumberFontStyle(displayFont);

            _removeAdsPanel = CreateContainer("RemoveAdsPanel", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _removeAdsCanvasGroup = _removeAdsPanel.AddComponent<CanvasGroup>();
            _removeAdsCanvasGroup.alpha = 1f;

            Image bgOverlay = _removeAdsPanel.AddComponent<Image>();
            bgOverlay.color = new Color(0.03f, 0.02f, 0.12f, 0.78f);
            Button backdropBtn = _removeAdsPanel.AddComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(() => SetRemoveAdsOpen(false));

            GameObject dialog = CreateContainer("DialogRoot", _removeAdsPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 44f), new Vector2(860f, 1146f));
            _removeAdsDialogRect = dialog.GetComponent<RectTransform>();

            Sprite glowSp = GemSpriteManager.GetWinHelperSprite("win_radial_glow") ?? SpriteGenerator.GetRadialGlowSprite();
            Sprite flareSp = GemSpriteManager.GetWinHelperSprite("win_star_flare") ?? SpriteGenerator.GetStarFlareSprite();
            Sprite shineSp = GemSpriteManager.GetWinHelperSprite("win_shine_sweep") ?? SpriteGenerator.GetWinShineSweepSprite();
            Sprite cardSp = GemSpriteManager.GetRemoveAdsSprite("remove_ads_card_bg")
                ?? GemSpriteManager.GetLoseHelperSprite("lose_card_frame")
                ?? SpriteGenerator.GetLoseCardFrameSprite();
            Sprite shadowSp = GemSpriteManager.GetRemoveAdsSprite("remove_ads_shadow_blob") ?? SpriteGenerator.GetRemoveAdsShadowBlobSprite();
            Sprite rewardBarSp = GemSpriteManager.GetRemoveAdsSprite("remove_ads_reward_bar") ?? SpriteGenerator.GetRemoveAdsRewardBarSprite();
            Sprite miniBadgeSp = GemSpriteManager.GetRemoveAdsSprite("remove_ads_badge") ?? SpriteGenerator.GetRemoveAdsMiniBadgeSprite();
            Sprite goldBtnSp = GemSpriteManager.GetRemoveAdsSprite("remove_ads_gold_btn") ?? SpriteGenerator.GetRemoveAdsGoldButtonSprite();

            Sprite freezeSp = GemSpriteManager.GetBoosterSprite("booster1");
            Sprite magnetSp = GemSpriteManager.GetBoosterSprite("booster2");
            Sprite wandSp = GemSpriteManager.GetBoosterSprite("booster3");
            Sprite coinsSp = GemSpriteManager.GetWinSceneSprite("Coins");

            Image bottomGlow = CreateImage("BottomGlow", dialog.transform, new Vector2(0f, -536f), new Vector2(380f, 120f),
                glowSp, new Color(0.84f, 0.36f, 1.0f, 0.65f), preserveAspect: false);
            _removeAdsBottomGlowRect = bottomGlow.rectTransform;

            GameObject cardBgObj = CreatePanel("CardBg", dialog.transform, Vector2.zero, Vector2.zero, cardSp, preserveAspect: true,
                anchorMin: Vector2.zero, anchorMax: Vector2.one);
            Image cardBgImg = cardBgObj.GetComponent<Image>();
            cardBgImg.raycastTarget = true;

            // Top-right close X button
            GameObject closeObj = CreatePanel("Btn_Close", dialog.transform, new Vector2(354f, 412f), new Vector2(96f, 96f),
                GemSpriteManager.GetSettingSprite("X (1)"), preserveAspect: true);
            Button closeBtn = closeObj.AddComponent<Button>();
            closeBtn.targetGraphic = closeObj.GetComponent<Image>();
            closeBtn.onClick.AddListener(() => SetRemoveAdsOpen(false));

            // Hero Boosters standing on the rock pedestal (replacing the 3 old boosters)
            GameObject heroRoot = CreateContainer("HeroBoostersRoot", dialog.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 1146f));

            CreateImage("Shadow_Freeze", heroRoot.transform, new Vector2(-186f, 8f), new Vector2(142f, 42f), shadowSp, Color.white, preserveAspect: false);
            Image heroFreeze = CreateImage("HeroBooster_Freeze", heroRoot.transform, new Vector2(-186f, 88f), new Vector2(158f, 158f), freezeSp, Color.white, preserveAspect: true);
            heroFreeze.rectTransform.localEulerAngles = new Vector3(0f, 0f, 8f);
            _removeAdsHeroFreezeRect = heroFreeze.rectTransform;

            CreateImage("Shadow_Wand", heroRoot.transform, new Vector2(204f, 174f), new Vector2(110f, 34f), shadowSp, Color.white, preserveAspect: false);
            Image heroWand = CreateImage("HeroBooster_Wand", heroRoot.transform, new Vector2(204f, 242f), new Vector2(146f, 146f), wandSp, Color.white, preserveAspect: true);
            heroWand.rectTransform.localEulerAngles = new Vector3(0f, 0f, -14f);
            _removeAdsHeroWandRect = heroWand.rectTransform;

            CreateImage("Shadow_Magnet", heroRoot.transform, new Vector2(184f, 6f), new Vector2(148f, 44f), shadowSp, Color.white, preserveAspect: false);
            Image heroMagnet = CreateImage("HeroBooster_Magnet", heroRoot.transform, new Vector2(184f, 88f), new Vector2(156f, 156f), magnetSp, Color.white, preserveAspect: true);
            heroMagnet.rectTransform.localEulerAngles = new Vector3(0f, 0f, -4f);
            _removeAdsHeroMagnetRect = heroMagnet.rectTransform;

            CreateImage("Sparkle_0", heroRoot.transform, new Vector2(-210f, 250f), new Vector2(30f, 30f), flareSp, new Color(1.0f, 0.84f, 1.0f, 0.90f), preserveAspect: true);
            CreateImage("Sparkle_1", heroRoot.transform, new Vector2(165f, 305f), new Vector2(28f, 28f), flareSp, new Color(1.0f, 0.92f, 0.72f, 0.90f), preserveAspect: true);
            CreateImage("Sparkle_2", heroRoot.transform, new Vector2(-285f, -385f), new Vector2(32f, 32f), flareSp, new Color(1.0f, 0.65f, 0.98f, 0.85f), preserveAspect: true);
            CreateImage("Sparkle_3", heroRoot.transform, new Vector2(285f, -385f), new Vector2(32f, 32f), flareSp, new Color(1.0f, 0.65f, 0.98f, 0.85f), preserveAspect: true);

            // Dark-indigo Reward Capsule Bar
            GameObject rewardBarObj = CreatePanel("RewardBar", dialog.transform, new Vector2(0f, -124f), new Vector2(676f, 174f),
                rewardBarSp, preserveAspect: false);
            Image rewardBarImg = rewardBarObj.GetComponent<Image>();
            rewardBarImg.type = Image.Type.Sliced;
            rewardBarImg.raycastTarget = false;

            Image miniBadge = CreateImage("NoAdsMiniBadge", rewardBarObj.transform, new Vector2(-252f, 0f), new Vector2(108f, 108f),
                miniBadgeSp, Color.white, preserveAspect: true);
            Text miniAdsTxt = CreateStyledText("AdsText", miniBadge.transform, "ADS", displayFont, 32,
                Color.white, new Vector2(0f, -1f), new Vector2(100f, 52f),
                new Color(0.18f, 0.02f, 0.08f, 0.94f), new Vector2(0f, -2f));
            miniAdsTxt.fontStyle = displayStyle;
            miniAdsTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            miniAdsTxt.verticalOverflow = VerticalWrapMode.Overflow;

            Image divider = CreateImage("VerticalDivider", rewardBarObj.transform, new Vector2(-176f, 0f), new Vector2(3f, 106f),
                null, new Color(0.58f, 0.50f, 0.90f, 0.55f), preserveAspect: false);
            divider.raycastTarget = false;

            string qtyBooster = "x" + _removeAdsBonusBoosterCount;
            string qtyCoins = "x" + _removeAdsBonusCoins;
            BuildRemoveAdsRewardSlot(rewardBarObj.transform, "Item_Wand", -104f, wandSp, new Vector2(82f, 82f), qtyBooster, displayFont, displayStyle);
            BuildRemoveAdsRewardSlot(rewardBarObj.transform, "Item_Freeze", 10f, freezeSp, new Vector2(80f, 80f), qtyBooster, displayFont, displayStyle);
            BuildRemoveAdsRewardSlot(rewardBarObj.transform, "Item_Magnet", 124f, magnetSp, new Vector2(80f, 80f), qtyBooster, displayFont, displayStyle);
            BuildRemoveAdsRewardSlot(rewardBarObj.transform, "Item_Coins", 248f, coinsSp, new Vector2(100f, 82f), qtyCoins, displayFont, displayStyle);

            // "No forced Ads Forever" subtitle row with thin flanking lines
            GameObject subRow = CreateContainer("SubtitleRow", dialog.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -242f), new Vector2(650f, 46f));
            CreateImage("LineLeft", subRow.transform, new Vector2(-238f, 0f), new Vector2(84f, 2.5f),
                null, new Color(0.56f, 0.50f, 0.88f, 0.58f), preserveAspect: false);
            CreateImage("LineRight", subRow.transform, new Vector2(238f, 0f), new Vector2(84f, 2.5f),
                null, new Color(0.56f, 0.50f, 0.88f, 0.58f), preserveAspect: false);
            Text subTxt = CreateStyledText("SubtitleText", subRow.transform, "No forced Ads <color=#FFD63E>Forever</color>", displayFont, 29,
                Color.white, Vector2.zero, new Vector2(460f, 48f),
                new Color(0.06f, 0.02f, 0.18f, 0.92f), new Vector2(0f, -2f));
            subTxt.fontStyle = displayStyle;
            subTxt.supportRichText = true;
            subTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            subTxt.verticalOverflow = VerticalWrapMode.Overflow;

            // Golden octagonal Buy button: ₫264,000
            GameObject buyObj = CreatePanel("Btn_BuyRemoveAds", dialog.transform, new Vector2(0f, -346f), new Vector2(512f, 134f),
                goldBtnSp, preserveAspect: false);
            Image buyImg = buyObj.GetComponent<Image>();
            buyImg.type = Image.Type.Sliced;
            _removeAdsBuyBtnRect = buyObj.GetComponent<RectTransform>();
            Button buyBtn = buyObj.AddComponent<Button>();
            buyBtn.targetGraphic = buyImg;
            buyBtn.onClick.AddListener(OnConfirmBuyRemoveAdsClicked);

            GameObject buyShineClip = CreateContainer("ShineClip", buyObj.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(470f, 120f));
            buyShineClip.AddComponent<RectMask2D>();
            Image buyShine = CreateImage("ShineSweep", buyShineClip.transform, new Vector2(-340f, 0f), new Vector2(140f, 200f),
                shineSp, new Color(1f, 1f, 1f, 0.36f), preserveAspect: false);
            _removeAdsBuyShineRect = buyShine.rectTransform;

            _removeAdsPriceLabel = CreateStyledText("PriceText", buyObj.transform, _removeAdsPriceText, displayFont, 54,
                new Color(0.357f, 0.165f, 0.016f, 1f), new Vector2(0f, 5f), new Vector2(450f, 88f),
                new Color(1f, 0.90f, 0.45f, 0.55f), new Vector2(0f, -2f));
            _removeAdsPriceLabel.fontStyle = displayStyle;
            _removeAdsPriceLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _removeAdsPriceLabel.verticalOverflow = VerticalWrapMode.Overflow;

            // TAP TO CONTINUE below modal frame
            GameObject tapObj = CreateContainer("Btn_TapToContinue", _removeAdsPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -622f), new Vector2(660f, 64f));
            Image tapHit = tapObj.AddComponent<Image>();
            tapHit.color = new Color(0f, 0f, 0f, 0f);
            Button tapBtn = tapObj.AddComponent<Button>();
            tapBtn.transition = Selectable.Transition.None;
            tapBtn.onClick.AddListener(() => SetRemoveAdsOpen(false));
            _removeAdsTapContinueGroup = tapObj.AddComponent<CanvasGroup>();

            CreateImage("LineLeft", tapObj.transform, new Vector2(-242f, 0f), new Vector2(96f, 2.5f),
                null, new Color(0.55f, 0.50f, 0.88f, 0.50f), preserveAspect: false);
            CreateImage("LineRight", tapObj.transform, new Vector2(242f, 0f), new Vector2(96f, 2.5f),
                null, new Color(0.55f, 0.50f, 0.88f, 0.50f), preserveAspect: false);
            Text tapTxt = CreateStyledText("TapLabel", tapObj.transform, "TAP TO CONTINUE", displayFont, 31,
                new Color(0.635f, 0.600f, 0.910f, 1f), Vector2.zero, new Vector2(360f, 52f),
                new Color(0.04f, 0.01f, 0.14f, 0.85f), new Vector2(0f, -2f));
            tapTxt.fontStyle = displayStyle;
            tapTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            tapTxt.verticalOverflow = VerticalWrapMode.Overflow;

            _removeAdsPanel.SetActive(false);
        }

        private static void BuildRemoveAdsRewardSlot(Transform barParent, string name, float posX, Sprite iconSp, Vector2 iconSize,
            string qtyText, Font displayFont, FontStyle displayStyle)
        {
            GameObject slot = CreateContainer(name, barParent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(posX, 0f), new Vector2(114f, 160f));
            CreateImage("Icon", slot.transform, new Vector2(0f, 22f), iconSize, iconSp, Color.white, preserveAspect: true);
            Text qty = CreateStyledText("QtyText", slot.transform, qtyText, displayFont, 32,
                Color.white, new Vector2(0f, -48f), new Vector2(124f, 56f),
                new Color(0.06f, 0.02f, 0.16f, 0.92f), new Vector2(0f, -2.5f));
            qty.fontStyle = displayStyle;
            qty.horizontalOverflow = HorizontalWrapMode.Overflow;
            qty.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private void UpdateRemoveAdsRewardLabels(Transform rewardBar)
        {
            if (rewardBar == null) return;
            string qtyB = "x" + _removeAdsBonusBoosterCount;
            Text wandQty = rewardBar.Find("Item_Wand/QtyText")?.GetComponent<Text>();
            if (wandQty != null) wandQty.text = qtyB;
            Text freezeQty = rewardBar.Find("Item_Freeze/QtyText")?.GetComponent<Text>();
            if (freezeQty != null) freezeQty.text = qtyB;
            Text magnetQty = rewardBar.Find("Item_Magnet/QtyText")?.GetComponent<Text>();
            if (magnetQty != null) magnetQty.text = qtyB;
            Text coinsQty = rewardBar.Find("Item_Coins/QtyText")?.GetComponent<Text>();
            if (coinsQty != null) coinsQty.text = "x" + _removeAdsBonusCoins;
        }

        private void BindRemoveAdsPanel(Transform panelTr)
        {
            if (panelTr == null) return;
            _removeAdsCanvasGroup = panelTr.GetComponent<CanvasGroup>();
            RebindButton(panelTr.GetComponent<Button>(), () => SetRemoveAdsOpen(false));

            Transform dialog = panelTr.Find("DialogRoot");
            _removeAdsDialogRect = dialog as RectTransform;
            if (dialog != null)
            {
                _removeAdsBottomGlowRect = dialog.Find("BottomGlow") as RectTransform;
                RebindButton(dialog.Find("Btn_Close")?.GetComponent<Button>(), () => SetRemoveAdsOpen(false));

                Transform heroRoot = dialog.Find("HeroBoostersRoot");
                if (heroRoot != null)
                {
                    _removeAdsHeroFreezeRect = heroRoot.Find("HeroBooster_Freeze") as RectTransform;
                    _removeAdsHeroWandRect = heroRoot.Find("HeroBooster_Wand") as RectTransform;
                    _removeAdsHeroMagnetRect = heroRoot.Find("HeroBooster_Magnet") as RectTransform;
                }

                Transform buyTr = dialog.Find("Btn_BuyRemoveAds");
                _removeAdsBuyBtnRect = buyTr as RectTransform;
                _removeAdsBuyShineRect = buyTr?.Find("ShineClip/ShineSweep") as RectTransform;
                _removeAdsPriceLabel = buyTr?.Find("PriceText")?.GetComponent<Text>();
                RebindButton(buyTr?.GetComponent<Button>(), OnConfirmBuyRemoveAdsClicked);
            }

            Transform tapTr = panelTr.Find("Btn_TapToContinue");
            _removeAdsTapContinueGroup = tapTr?.GetComponent<CanvasGroup>();
            RebindButton(tapTr?.GetComponent<Button>(), () => SetRemoveAdsOpen(false));

            EnsureRemoveAdsPanelSprites();
            _removeAdsPanel.SetActive(false);
        }

        private void EnsureRemoveAdsPanelSprites()
        {
            if (_removeAdsPanel == null) return;
            Transform dialog = _removeAdsPanel.transform.Find("DialogRoot");
            if (dialog == null) return;

            Sprite glowSp = GemSpriteManager.GetWinHelperSprite("win_radial_glow") ?? SpriteGenerator.GetRadialGlowSprite();
            Sprite flareSp = GemSpriteManager.GetWinHelperSprite("win_star_flare") ?? SpriteGenerator.GetStarFlareSprite();
            Sprite shineSp = GemSpriteManager.GetWinHelperSprite("win_shine_sweep") ?? SpriteGenerator.GetWinShineSweepSprite();
            Sprite cardSp = GemSpriteManager.GetRemoveAdsSprite("remove_ads_card_bg")
                ?? GemSpriteManager.GetLoseHelperSprite("lose_card_frame")
                ?? SpriteGenerator.GetLoseCardFrameSprite();
            Sprite shadowSp = GemSpriteManager.GetRemoveAdsSprite("remove_ads_shadow_blob") ?? SpriteGenerator.GetRemoveAdsShadowBlobSprite();
            Sprite rewardBarSp = GemSpriteManager.GetRemoveAdsSprite("remove_ads_reward_bar") ?? SpriteGenerator.GetRemoveAdsRewardBarSprite();
            Sprite miniBadgeSp = GemSpriteManager.GetRemoveAdsSprite("remove_ads_badge") ?? SpriteGenerator.GetRemoveAdsMiniBadgeSprite();
            Sprite goldBtnSp = GemSpriteManager.GetRemoveAdsSprite("remove_ads_gold_btn") ?? SpriteGenerator.GetRemoveAdsGoldButtonSprite();

            Sprite freezeSp = GemSpriteManager.GetBoosterSprite("booster1");
            Sprite magnetSp = GemSpriteManager.GetBoosterSprite("booster2");
            Sprite wandSp = GemSpriteManager.GetBoosterSprite("booster3");
            Sprite coinsSp = GemSpriteManager.GetWinSceneSprite("Coins");

            SetImageSprite(dialog.Find("BottomGlow"), glowSp);
            SetImageSprite(dialog.Find("CardBg"), cardSp);
            SetImageSprite(dialog.Find("Btn_Close"), GemSpriteManager.GetSettingSprite("X (1)"));

            Transform heroRoot = dialog.Find("HeroBoostersRoot");
            if (heroRoot != null)
            {
                SetImageSprite(heroRoot.Find("Shadow_Freeze"), shadowSp);
                SetImageSprite(heroRoot.Find("HeroBooster_Freeze"), freezeSp);
                SetImageSprite(heroRoot.Find("Shadow_Wand"), shadowSp);
                SetImageSprite(heroRoot.Find("HeroBooster_Wand"), wandSp);
                SetImageSprite(heroRoot.Find("Shadow_Magnet"), shadowSp);
                SetImageSprite(heroRoot.Find("HeroBooster_Magnet"), magnetSp);
                for (int i = 0; i < 4; i++)
                {
                    SetImageSprite(heroRoot.Find("Sparkle_" + i), flareSp);
                }
            }

            Transform rewardBar = dialog.Find("RewardBar");
            if (rewardBar != null)
            {
                SetImageSprite(rewardBar, rewardBarSp, Image.Type.Sliced);
                SetImageSprite(rewardBar.Find("NoAdsMiniBadge"), miniBadgeSp);
                SetImageSprite(rewardBar.Find("Item_Wand/Icon"), wandSp);
                SetImageSprite(rewardBar.Find("Item_Freeze/Icon"), freezeSp);
                SetImageSprite(rewardBar.Find("Item_Magnet/Icon"), magnetSp);
                SetImageSprite(rewardBar.Find("Item_Coins/Icon"), coinsSp);
            }

            SetImageSprite(dialog.Find("Btn_BuyRemoveAds"), goldBtnSp, Image.Type.Sliced);
            SetImageSprite(dialog.Find("Btn_BuyRemoveAds/ShineClip/ShineSweep"), shineSp);
        }

        private void OnShopDropPassClicked(Transform btnTr)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayCoinReward();
            if (btnTr != null && Application.isPlaying) StartCoroutine(CoPunch(btnTr));

            int coins = (PlayerPrefs.HasKey(PrefCoinsKey) ? PlayerPrefs.GetInt(PrefCoinsKey, DefaultCoins) : DefaultCoins) + 1000;
            PlayerPrefs.SetInt(PrefCoinsKey, coins);
            PlayerPrefs.SetInt(PrefLivesKey, MaxLives);

            int freeze = (PlayerPrefs.HasKey(PrefBoosterFreezeKey) ? PlayerPrefs.GetInt(PrefBoosterFreezeKey, 3) : 3) + 2;
            int magnet = (PlayerPrefs.HasKey(PrefBoosterMagnetKey) ? PlayerPrefs.GetInt(PrefBoosterMagnetKey, 2) : 2) + 2;
            int wand = (PlayerPrefs.HasKey(PrefBoosterWandKey) ? PlayerPrefs.GetInt(PrefBoosterWandKey, 1) : 1) + 2;
            PlayerPrefs.SetInt(PrefBoosterFreezeKey, freeze);
            PlayerPrefs.SetInt(PrefBoosterMagnetKey, magnet);
            PlayerPrefs.SetInt(PrefBoosterWandKey, wand);
            PlayerPrefs.Save();
            int curLvl = PlayerPrefs.GetInt(PrefCurrentLevelKey, 1);
            Analytics.PlaytestTelemetryManager.Instance?.TrackCoins(curLvl, 1000, 0, "shop_drop_pass");
            Analytics.PlaytestTelemetryManager.Instance?.TrackBoosterIn(curLvl, "shop_drop_pass", 6);

            RefreshHomeDisplay();
            ShowToast("Đã kích hoạt Drop Pass! +1000 Xu & Đầy Tim!");
        }

        private void OnShopRemoveAdsClicked(Transform btnTr)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayCoinReward();
            if (btnTr != null && Application.isPlaying) StartCoroutine(CoPunch(btnTr));

            PlayerPrefs.SetInt(PrefNoAdsKey, 1);
            PlayerPrefs.Save();

            RefreshHomeDisplay();
            ShowToast("Đã mở khóa Remove Ads!");
        }

        private void OnShopCoolerRemoveAdsClicked(Transform btnTr)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayCoinReward();
            if (btnTr != null && Application.isPlaying) StartCoroutine(CoPunch(btnTr));

            PlayerPrefs.SetInt(PrefNoAdsKey, 1);
            int coins = (PlayerPrefs.HasKey(PrefCoinsKey) ? PlayerPrefs.GetInt(PrefCoinsKey, DefaultCoins) : DefaultCoins) + 600;
            PlayerPrefs.SetInt(PrefCoinsKey, coins);

            int freeze = (PlayerPrefs.HasKey(PrefBoosterFreezeKey) ? PlayerPrefs.GetInt(PrefBoosterFreezeKey, 3) : 3) + 3;
            int magnet = (PlayerPrefs.HasKey(PrefBoosterMagnetKey) ? PlayerPrefs.GetInt(PrefBoosterMagnetKey, 2) : 2) + 1;
            int wand = (PlayerPrefs.HasKey(PrefBoosterWandKey) ? PlayerPrefs.GetInt(PrefBoosterWandKey, 1) : 1) + 3;
            PlayerPrefs.SetInt(PrefBoosterFreezeKey, freeze);
            PlayerPrefs.SetInt(PrefBoosterMagnetKey, magnet);
            PlayerPrefs.SetInt(PrefBoosterWandKey, wand);
            PlayerPrefs.Save();
            int curLvl = PlayerPrefs.GetInt(PrefCurrentLevelKey, 1);
            Analytics.PlaytestTelemetryManager.Instance?.TrackCoins(curLvl, 600, 0, "shop_cooler_remove_ads");
            Analytics.PlaytestTelemetryManager.Instance?.TrackBoosterIn(curLvl, "shop_cooler_remove_ads", 7);

            RefreshHomeDisplay();
            ShowToast("Đã nhận Cooler Remove Ads! +600 Xu & Booster!");
        }

        private void OnShopStarterBrickClicked(Transform btnTr)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayCoinReward();
            if (btnTr != null && Application.isPlaying) StartCoroutine(CoPunch(btnTr));

            int coins = (PlayerPrefs.HasKey(PrefCoinsKey) ? PlayerPrefs.GetInt(PrefCoinsKey, DefaultCoins) : DefaultCoins) + 450;
            PlayerPrefs.SetInt(PrefCoinsKey, coins);

            int freeze = (PlayerPrefs.HasKey(PrefBoosterFreezeKey) ? PlayerPrefs.GetInt(PrefBoosterFreezeKey, 3) : 3) + 1;
            int magnet = (PlayerPrefs.HasKey(PrefBoosterMagnetKey) ? PlayerPrefs.GetInt(PrefBoosterMagnetKey, 2) : 2) + 1;
            int wand = (PlayerPrefs.HasKey(PrefBoosterWandKey) ? PlayerPrefs.GetInt(PrefBoosterWandKey, 1) : 1) + 1;
            PlayerPrefs.SetInt(PrefBoosterFreezeKey, freeze);
            PlayerPrefs.SetInt(PrefBoosterMagnetKey, magnet);
            PlayerPrefs.SetInt(PrefBoosterWandKey, wand);
            PlayerPrefs.Save();
            int curLvl = PlayerPrefs.GetInt(PrefCurrentLevelKey, 1);
            Analytics.PlaytestTelemetryManager.Instance?.TrackCoins(curLvl, 450, 0, "shop_starter_brick");
            Analytics.PlaytestTelemetryManager.Instance?.TrackBoosterIn(curLvl, "shop_starter_brick", 3);

            RefreshHomeDisplay();
            ShowToast("Đã nhận Starter Brick! +450 Xu & +1 mỗi Booster!");
        }

        private void OnShopOfferClicked(string title, int coinGrant, Transform btnTr)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayCoinReward();
            if (btnTr != null && Application.isPlaying) StartCoroutine(CoPunch(btnTr));

            int coins = (PlayerPrefs.HasKey(PrefCoinsKey) ? PlayerPrefs.GetInt(PrefCoinsKey, DefaultCoins) : DefaultCoins) + coinGrant;
            PlayerPrefs.SetInt(PrefCoinsKey, coins);
            PlayerPrefs.Save();
            Analytics.PlaytestTelemetryManager.Instance?.TrackCoins(
                PlayerPrefs.GetInt(PrefCurrentLevelKey, 1), coinGrant, 0, "shop_offer_" + title);
            RefreshHomeDisplay();
            ShowToast($"{title}: +{coinGrant} Xu!");
        }

        private void OnCollectionLevelSelected(int levelNumber)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            _previewLevelOverride = 0;
            PlayerPrefs.SetInt(PrefCurrentLevelKey, levelNumber);
            PlayerPrefs.Save();
            SetActiveTab(1, playSound: false);
            RefreshHomeDisplay();
            ShowToast($"Đã chọn Level {levelNumber}!");
        }

        private void OnSettingsClicked()
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayButton();
            if (_settingsBtn != null && Application.isPlaying) StartCoroutine(CoPunch(_settingsBtn.transform));
            SetSettingsOpen(true);
        }

        public void SetSettingsOpen(bool open)
        {
            if (open)
            {
                SyncAudioStateFromManager();
                UpdateSettingViews();
                if (_settingsPanel != null && _feedbackBanner != null)
                {
                    int targetIdx = Mathf.Max(0, _feedbackBanner.transform.GetSiblingIndex() - 1);
                    _settingsPanel.transform.SetSiblingIndex(targetIdx);
                }
            }
            if (_settingsPanel != null) _settingsPanel.SetActive(open);
        }

        private void SyncAudioStateFromManager()
        {
            if (SoundManager.Instance != null)
            {
                _soundEnabled = SoundManager.Instance.SoundEnabled;
                _musicEnabled = SoundManager.Instance.MusicEnabled;
                _masterVolume = SoundManager.Instance.MasterVolume;
                _isMuted = SoundManager.Instance.IsMuted;
            }
            else
            {
                _soundEnabled = PlayerPrefs.GetInt(PrefSoundKey, 1) == 1;
                _musicEnabled = PlayerPrefs.GetInt(PrefMusicKey, 1) == 1;
                _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolumeKey, 1.0f));
                _isMuted = PlayerPrefs.GetInt(PrefAudioMutedKey, 0) == 1;
            }
        }

        private void OnVolumeSliderChanged(float value)
        {
            if (_isUpdatingVolumeSlider) return;
            float clamped = Mathf.Clamp01(value);
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetMasterVolume(clamped, unmuteIfPositive: true);
                _masterVolume = SoundManager.Instance.MasterVolume;
                _isMuted = SoundManager.Instance.IsMuted;
            }
            else
            {
                _masterVolume = clamped;
                if (_masterVolume > 0.0001f) _isMuted = false;
                PlayerPrefs.SetFloat(PrefMasterVolumeKey, _masterVolume);
                PlayerPrefs.SetInt(PrefAudioMutedKey, _isMuted ? 1 : 0);
                PlayerPrefs.Save();
            }
            UpdateSettingViews();
        }

        private void IncreaseVolume()
        {
            AdjustVolumeBy(0.1f, _volumeUpBtn != null ? _volumeUpBtn.transform : null);
        }

        private void DecreaseVolume()
        {
            AdjustVolumeBy(-0.1f, _volumeDownBtn != null ? _volumeDownBtn.transform : null);
        }

        private void AdjustVolumeBy(float delta, Transform btnTransform)
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.AdjustMasterVolume(delta);
                _masterVolume = SoundManager.Instance.MasterVolume;
                _isMuted = SoundManager.Instance.IsMuted;
                if (!_isMuted && _soundEnabled) SoundManager.Instance.PlayButton();
            }
            else
            {
                float baseVol = (_isMuted && delta > 0f) ? 0f : _masterVolume;
                _masterVolume = Mathf.Clamp01(Mathf.Round((baseVol + delta) * 20f) / 20f);
                if (delta > 0f && _masterVolume > 0.0001f) _isMuted = false;
                PlayerPrefs.SetFloat(PrefMasterVolumeKey, _masterVolume);
                PlayerPrefs.SetInt(PrefAudioMutedKey, _isMuted ? 1 : 0);
                PlayerPrefs.Save();
            }

            if (btnTransform != null && Application.isPlaying) StartCoroutine(CoPunch(btnTransform));
            UpdateSettingViews();
        }

        private void ToggleMuteAudio()
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetMuted(!_isMuted);
                _masterVolume = SoundManager.Instance.MasterVolume;
                _isMuted = SoundManager.Instance.IsMuted;
                if (!_isMuted && _soundEnabled) SoundManager.Instance.PlayButton();
            }
            else
            {
                _isMuted = !_isMuted;
                if (!_isMuted && _masterVolume <= 0.0001f)
                {
                    _masterVolume = 0.7f;
                    PlayerPrefs.SetFloat(PrefMasterVolumeKey, _masterVolume);
                }
                PlayerPrefs.SetInt(PrefAudioMutedKey, _isMuted ? 1 : 0);
                PlayerPrefs.Save();
            }

            if (_muteToggleBtn != null && Application.isPlaying) StartCoroutine(CoPunch(_muteToggleBtn.transform));
            UpdateSettingViews();
        }

        private void ToggleSound()
        {
            _soundEnabled = !_soundEnabled;
            PlayerPrefs.SetInt(PrefSoundKey, _soundEnabled ? 1 : 0);
            PlayerPrefs.Save();
            if (SoundManager.Instance != null)
            {
                if (_soundEnabled)
                {
                    SoundManager.Instance.EnsureAudibleForChannelEnable();
                    _masterVolume = SoundManager.Instance.MasterVolume;
                    _isMuted = SoundManager.Instance.IsMuted;
                }
                SoundManager.Instance.SoundEnabled = _soundEnabled;
                if (_soundEnabled) SoundManager.Instance.PlayButton();
            }
            if (_soundToggleImg != null && Application.isPlaying) StartCoroutine(CoPunch(_soundToggleImg.transform));
            UpdateSettingViews();
        }

        private void ToggleMusic()
        {
            _musicEnabled = !_musicEnabled;
            PlayerPrefs.SetInt(PrefMusicKey, _musicEnabled ? 1 : 0);
            PlayerPrefs.Save();
            if (SoundManager.Instance != null)
            {
                if (_musicEnabled)
                {
                    SoundManager.Instance.EnsureAudibleForChannelEnable();
                    _masterVolume = SoundManager.Instance.MasterVolume;
                    _isMuted = SoundManager.Instance.IsMuted;
                }
                SoundManager.Instance.MusicEnabled = _musicEnabled;
                if (_soundEnabled) SoundManager.Instance.PlayButton();
            }
            if (_musicToggleImg != null && Application.isPlaying) StartCoroutine(CoPunch(_musicToggleImg.transform));
            UpdateSettingViews();
        }

        private void UpdateSettingViews()
        {
            bool effectiveMuted = _isMuted || _masterVolume <= 0.0001f;
            int volPercent = Mathf.RoundToInt(_masterVolume * 100f);

            if (_volumeSlider != null)
            {
                _isUpdatingVolumeSlider = true;
                _volumeSlider.SetValueWithoutNotify(_isMuted ? 0f : _masterVolume);
                _isUpdatingVolumeSlider = false;
            }
            if (_volumeSliderFillImg != null)
            {
                _volumeSliderFillImg.color = _isMuted ? new Color(0.55f, 0.50f, 0.70f, 0.55f) : Color.white;
            }
            if (_volumeIconImg != null)
            {
                _volumeIconImg.sprite = GemSpriteManager.GetSettingSprite(effectiveMuted ? "Vector 390" : "Vector 389");
                _volumeIconImg.preserveAspect = true;
            }
            if (_volumePercentText != null)
            {
                _volumePercentText.text = _isMuted ? "MUTED" : $"{volPercent}%";
                _volumePercentText.color = _isMuted
                    ? new Color(1.00f, 0.52f, 0.68f)
                    : new Color(0.84f, 0.94f, 1.00f);
            }
            if (_muteIconImg != null)
            {
                _muteIconImg.sprite = GemSpriteManager.GetSettingSprite(_isMuted ? "Vector 390" : "Vector 389");
                _muteIconImg.preserveAspect = true;
            }
            if (_muteBtnImg != null)
            {
                _muteBtnImg.sprite = SpriteGenerator.GetMutePillButtonSprite(_isMuted);
                _muteBtnImg.type = Image.Type.Sliced;
            }
            if (_muteBtnLabel != null)
            {
                _muteBtnLabel.text = _isMuted ? "UNMUTE" : "MUTE";
            }

            if (_soundIconImg != null)
            {
                _soundIconImg.sprite = GemSpriteManager.GetSettingSprite(_soundEnabled ? "Vector 389" : "Vector 390");
                _soundIconImg.preserveAspect = true;
            }
            if (_soundToggleImg != null)
            {
                _soundToggleImg.sprite = GemSpriteManager.GetSettingSprite(_soundEnabled ? "Group 334" : "Group 333");
                _soundToggleImg.preserveAspect = true;
            }
            if (_musicIconImg != null)
            {
                _musicIconImg.sprite = GemSpriteManager.GetSettingSprite(_musicEnabled ? "Vector 392" : "Group 332");
                _musicIconImg.preserveAspect = true;
            }
            if (_musicToggleImg != null)
            {
                _musicToggleImg.sprite = GemSpriteManager.GetSettingSprite(_musicEnabled ? "Group 334" : "Group 333");
                _musicToggleImg.preserveAspect = true;
            }
        }

        public void ShowToast(string message)
        {
            if (_feedbackBanner == null || _feedbackText == null || _feedbackCanvasGroup == null) return;
            _feedbackText.text = message;
            if (!Application.isPlaying) return;
            if (_feedbackCoroutine != null) StopCoroutine(_feedbackCoroutine);
            _feedbackCoroutine = StartCoroutine(CoToast());
        }

        private IEnumerator CoToast()
        {
            _feedbackBanner.transform.SetAsLastSibling();
            _feedbackCanvasGroup.alpha = 1f;
            float elapsed = 0f;
            while (elapsed < 0.20f)
            {
                elapsed += Time.unscaledDeltaTime;
                float s = 1f + Mathf.Sin((elapsed / 0.20f) * Mathf.PI) * 0.08f;
                _feedbackBanner.transform.localScale = Vector3.one * s;
                yield return null;
            }
            _feedbackBanner.transform.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(1.8f);

            float fade = 0f;
            while (fade < 0.30f)
            {
                fade += Time.unscaledDeltaTime;
                _feedbackCanvasGroup.alpha = Mathf.Lerp(1f, 0f, fade / 0.30f);
                yield return null;
            }
            _feedbackCanvasGroup.alpha = 0f;
            _feedbackCoroutine = null;
        }

        private IEnumerator CoPunch(Transform tr)
        {
            if (tr == null) yield break;
            float elapsed = 0f;
            const float dur = 0.14f;
            while (elapsed < dur && tr != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float s = 1f - Mathf.Sin((elapsed / dur) * Mathf.PI) * 0.10f;
                tr.localScale = Vector3.one * s;
                yield return null;
            }
            if (tr != null) tr.localScale = Vector3.one;
        }

        private IEnumerator CoShake(RectTransform rt)
        {
            if (rt == null) yield break;
            Vector2 orig = rt.anchoredPosition;
            float elapsed = 0f;
            const float dur = 0.26f;
            while (elapsed < dur && rt != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / dur;
                rt.anchoredPosition = orig + new Vector2(Mathf.Sin(t * Mathf.PI * 6f) * 14f * (1f - t), 0f);
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = orig;
        }

        private static string FormatTimeMMSS(float seconds)
        {
            float clamped = Mathf.Max(0f, seconds);
            int mins = Mathf.FloorToInt(clamped / 60f);
            int secs = Mathf.FloorToInt(clamped % 60f);
            return string.Format("{0:D2}:{1:D2}", mins, secs);
        }

        private static void RebindButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null || action == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        private static void SetImageSprite(Transform tr, Sprite sprite, Image.Type imgType = Image.Type.Simple)
        {
            if (tr == null || sprite == null) return;
            Image img = tr.GetComponent<Image>();
            if (img == null) return;
            img.sprite = sprite;
            img.type = imgType;
        }

        private static GameObject CreateContainer(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return obj;
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta,
            Sprite sprite, bool preserveAspect,
            Vector2? anchorMin = null, Vector2? anchorMax = null)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin ?? new Vector2(0.5f, 0.5f);
            rt.anchorMax = anchorMax ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.preserveAspect = preserveAspect;
            return obj;
        }

        private static Image CreateImage(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta,
            Sprite sprite, Color color, bool preserveAspect)
        {
            GameObject obj = CreatePanel(name, parent, anchoredPos, sizeDelta, sprite, preserveAspect);
            Image img = obj.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateStyledText(string name, Transform parent, string content, Font font, int fontSize,
            Color color, Vector2 anchoredPos, Vector2 sizeDelta, Color shadowColor, Vector2 shadowDist)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Text txt = obj.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;

            Shadow sh = obj.AddComponent<Shadow>();
            sh.effectColor = shadowColor;
            sh.effectDistance = shadowDist;
            return txt;
        }

        private static Text CreateOutlinedText(string name, Transform parent, string content, Font font, int fontSize,
            Color color, Vector2 anchoredPos, Vector2 sizeDelta, Color outlineColor, Vector2 outlineDist, TextAnchor alignment)
        {
            Text txt = CreateStyledText(name, parent, content, font, fontSize, color, anchoredPos, sizeDelta,
                new Color(outlineColor.r * 0.5f, outlineColor.g * 0.5f, outlineColor.b * 0.5f, 0.90f),
                new Vector2(0f, -Mathf.Max(2f, Mathf.Abs(outlineDist.y) * 1.4f)));
            txt.alignment = alignment;

            Outline ol = txt.gameObject.AddComponent<Outline>();
            ol.effectColor = outlineColor;
            ol.effectDistance = outlineDist;
            return txt;
        }

        private Font GetResolvedLevelNumberFont()
        {
            return _levelNumberFontOverride != null ? _levelNumberFontOverride : GetLevelNumberFont();
        }

        private FontStyle GetResolvedLevelNumberFontStyle(Font font)
        {
            if (font != null &&
                (font.name.IndexOf("LegacyRuntime", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 font.name.IndexOf("Arial", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return FontStyle.Bold;
            }
            return _levelNumberFontStyle;
        }

        private int GetLadderNodeBaseFontSize(int nodeIndex)
        {
            switch (nodeIndex)
            {
                case 0: return _activeNodeFontSize;
                case 1: return _node1FontSize;
                case 2: return _node2FontSize;
                default: return _node3FontSize;
            }
        }

        private int ComputeLevelFontSize(int baseSize, int levelNumber)
        {
            float digitFactor = 1f;
            if (levelNumber >= 100) digitFactor = _multiDigitScale * _multiDigitScale;
            else if (levelNumber >= 10) digitFactor = _multiDigitScale;
            return Mathf.Clamp(Mathf.RoundToInt(baseSize * _allLevelNumbersScale * digitFactor), 12, 220);
        }

        private static Font GetLevelNumberFont()
        {
            Font custom = Resources.Load<Font>("Fonts/HomeLevelFont");
#if UNITY_EDITOR
            if (custom == null)
            {
                custom = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/HomeLevelFont.ttf");
            }
#endif
            if (custom != null) return custom;

            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fallback != null ? fallback : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Text CreateLevelNumberText(string name, Transform parent, string content, Font font, int fontSize,
            Vector2 anchoredPos, Vector2 sizeDelta, Color shadowColor, Vector2 shadowDist, out Shadow shadowOut)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Text txt = obj.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            bool isCustomDisplay = font != null && font.name.IndexOf("HomeLevelFont", StringComparison.OrdinalIgnoreCase) >= 0;
            txt.fontStyle = isCustomDisplay ? FontStyle.Normal : FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.color = new Color(1.0f, 0.996f, 0.988f, 1.0f);
            txt.raycastTarget = false;

            Shadow sh = obj.AddComponent<Shadow>();
            sh.effectColor = shadowColor;
            sh.effectDistance = shadowDist;
            sh.useGraphicAlpha = true;
            shadowOut = sh;
            return txt;
        }

        private static Color GetLevelNumberShadowColor(HomeLevelDifficulty diff, bool isActive)
        {
            switch (diff)
            {
                case HomeLevelDifficulty.Hard:
                    return new Color(0.55f, 0.14f, 0.04f, 0.72f);
                case HomeLevelDifficulty.SuperHard:
                    return new Color(0.24f, 0.06f, 0.46f, 0.74f);
                default:
                    return isActive
                        ? new Color(0.11f, 0.40f, 0.06f, 0.72f)
                        : new Color(0.22f, 0.17f, 0.48f, 0.65f);
            }
        }

        private static Color GetTopFadedNumberColor(HomeLevelDifficulty diff)
        {
            switch (diff)
            {
                case HomeLevelDifficulty.Hard:
                    return new Color(0.38f, 0.12f, 0.09f, 0.88f);
                case HomeLevelDifficulty.SuperHard:
                    return new Color(0.22f, 0.08f, 0.38f, 0.88f);
                default:
                    return new Color(0.20f, 0.15f, 0.42f, 0.92f);
            }
        }

        private static Color GetTopFadedTileTint(HomeLevelDifficulty diff)
        {
            switch (diff)
            {
                case HomeLevelDifficulty.Hard:
                    return new Color(0.76f, 0.62f, 0.72f, 1.0f);
                case HomeLevelDifficulty.SuperHard:
                    return new Color(0.68f, 0.56f, 0.86f, 1.0f);
                default:
                    return new Color(0.68f, 0.62f, 0.86f, 1.0f);
            }
        }
    }
}
