using UnityEngine;
using UnityEngine.SceneManagement;
using FMODUnity;
using FMOD.Studio;

namespace BlockMergePuzzle.Audio
{
    public class SoundManager : MonoBehaviour
    {
        private static SoundManager _instance;
        public static SoundManager Instance
        {
            get
            {
                if (_instance == null)
                {
#if UNITY_2023_1_OR_NEWER
                    _instance = FindAnyObjectByType<SoundManager>();
#else
                    _instance = FindObjectOfType<SoundManager>();
#endif
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("SoundManager");
                        _instance = go.AddComponent<SoundManager>();
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        private AudioSource _effectsSource;
        private AudioSource _lowTimeLoopSource;
        private AudioSource _fallbackBgmSource;
        private AudioListener _cachedAudioListener;
        private StudioListener _cachedFmodListener;

        [Header("FMOD Toggles")]
        [SerializeField] private bool useFmodBlockMove = true;
        [SerializeField] private bool useFmodMergeBlock = false;
        [SerializeField] private bool useFmodBlockVanish = false;
        [SerializeField] private bool useFmodIceCrack = false;
        [SerializeField] private bool useFmodClockTick = false;
        [SerializeField] private bool useFmodCollectCoin = false;
        [SerializeField] private bool useFmodCoinSingle = false;
        [SerializeField] private bool useFmodCoinReward = false;
        [SerializeField] private bool useFmodButtonClick = true;
        [SerializeField] private bool useFmodVictory = true;
        [SerializeField] private bool useFmodWarning = true;

        [Header("FMOD Events")]
        [SerializeField] private EventReference fmodBlockMove;
        [SerializeField] private EventReference fmodMergeBlock;
        [SerializeField] private EventReference fmodBlockVanish;
        [SerializeField] private EventReference fmodIceCrack;
        [SerializeField] private EventReference fmodClockTick;
        [SerializeField] private EventReference fmodCollectCoin;
        [SerializeField] private EventReference fmodCoinSingle;
        [SerializeField] private EventReference fmodCoinReward;
        [SerializeField] private EventReference fmodButtonClick;
        [SerializeField] private EventReference fmodVictory;
        [SerializeField] private EventReference fmodWarning;

        private EventInstance _fmodClockLoopInstance;
        private EventInstance _fmodBgmInstance;
        private bool _fmodBgmLoadFailed = false;
        private bool _fmodUnavailable = false;
        private float _fmodWaitElapsed = 0f;
        private float _lastAppliedBgmVolume = -1f;

        [Header("FMOD Background Music")]
        [SerializeField] private bool useFmodBgm = true;
        [SerializeField] private EventReference fmodBgmEvent;
        [SerializeField, Range(0f, 1.5f)] private float fmodBgmVolume = 1.0f;

        private AudioClip _bgmFallbackClip;
        private AudioClip _buttonAssetClip;
        private AudioClip _victoryAssetClip;

        private AudioClip _moveBlockClip;
        private AudioClip _mergeBlockClip;
        private AudioClip _dropClip;
        private AudioClip _mergeBaseClip;
        private AudioClip _gameOverClip;
        private AudioClip _buttonClip;
        private AudioClip _errorClip;
        private AudioClip _escapeClip;
        private AudioClip _vanishClip;
        private AudioClip _iceCrackClip;
        private AudioClip _iceFractureClip;
        private AudioClip _victoryClip;
        private AudioClip _timeOutClip;
        private AudioClip _heartBreakClip;
        private AudioClip _reviveClip;
        private AudioClip _coinTickClip;
        private AudioClip _coinSingleSourceClip;
        private AudioClip[] _coinTingClips;
        private AudioClip _coinRewardClip;
        private AudioClip _freezeTimeClip;
        private AudioClip _magnetPullClip;
        private AudioClip _wandCastClip;
        private AudioClip _hardWarningClip;
        private AudioClip _superHardWarningClip;
        private AudioClip _lowTimeTickClip;
        private AudioClip _lowTimeUrgentTickClip;
        private AudioClip _transitionInClip;
        private AudioClip _transitionPopClip;

        // Combo merge settings: max 4 levels, 1.5s timeout reset
        private int _mergeComboCount = 0;
        private float _lastMergeTime = -999f;
        private const float MergeComboTimeout = 1.5f;
        private const int MaxMergeCombo = 4;

        // Coin "ting" tracking
        private int _coinTingStepIndex = 0;
        private float _lastCoinTickTime = -999f;

        // Cooldown deduplication when multiple frozen pieces/gates crack or shatter from one block escape
        private float _lastIceFractureTime = -999f;
        private float _lastIceCrackTime = -999f;
        private const float IceAudioCooldown = 0.07f;

        public int CurrentMergeCombo => (Time.time - _lastMergeTime <= MergeComboTimeout) ? _mergeComboCount : 0;

        public const string PrefSoundKey = "BMP_SoundEnabled";
        public const string PrefMusicKey = "BMP_MusicEnabled";
        public const string PrefMasterVolumeKey = "BMP_MasterVolume";
        public const string PrefAudioMutedKey = "BMP_AudioMuted";

        private bool _soundEnabled = true;
        private bool _musicEnabled = true;
        private float _masterVolume = 1.0f;
        private bool _isMuted = false;
        private bool _fmodBusNeedsSync = true;
        private bool _fmodMasterBusControlSucceeded = false;

        public float EffectiveMasterVolume => _isMuted ? 0f : Mathf.Clamp01(_masterVolume);
        public bool IsEffectivelySfxAudible => !_isMuted && _soundEnabled && _masterVolume > 0.0001f;
        public bool IsEffectivelyMusicAudible => !_isMuted && _musicEnabled && _masterVolume > 0.0001f;

        public bool SoundEnabled
        {
            get => _soundEnabled;
            set
            {
                _soundEnabled = value;
                PlayerPrefs.SetInt(PrefSoundKey, _soundEnabled ? 1 : 0);
                PlayerPrefs.Save();
                if (!_soundEnabled)
                {
                    StopLowTimeTickLoop();
                    if (_effectsSource != null && _effectsSource.isPlaying)
                    {
                        _effectsSource.Stop();
                    }
                }
            }
        }

        public bool MusicEnabled
        {
            get => _musicEnabled;
            set
            {
                _musicEnabled = value;
                PlayerPrefs.SetInt(PrefMusicKey, _musicEnabled ? 1 : 0);
                PlayerPrefs.Save();
                ApplyAudioState();
            }
        }

        public float MasterVolume
        {
            get => _masterVolume;
            set => SetMasterVolume(value, unmuteIfPositive: false);
        }

        public bool IsMuted
        {
            get => _isMuted;
            set
            {
                _isMuted = value;
                PlayerPrefs.SetInt(PrefAudioMutedKey, _isMuted ? 1 : 0);
                PlayerPrefs.Save();
                if (_isMuted)
                {
                    StopLowTimeTickLoop();
                    if (_effectsSource != null && _effectsSource.isPlaying)
                    {
                        _effectsSource.Stop();
                    }
                }
                ApplyAudioState();
            }
        }

        public void SetMasterVolume(float volume, bool unmuteIfPositive = true)
        {
            _masterVolume = Mathf.Clamp01(volume);
            if (unmuteIfPositive && _masterVolume > 0.0001f && _isMuted)
            {
                _isMuted = false;
                PlayerPrefs.SetInt(PrefAudioMutedKey, 0);
            }
            PlayerPrefs.SetFloat(PrefMasterVolumeKey, _masterVolume);
            PlayerPrefs.Save();
            ApplyAudioState();
        }

        public void AdjustMasterVolume(float delta)
        {
            float baseVol = (_isMuted && delta > 0f) ? 0f : _masterVolume;
            float snapped = Mathf.Clamp01(Mathf.Round((baseVol + delta) * 20f) / 20f);
            SetMasterVolume(snapped, unmuteIfPositive: delta > 0f);
        }

        public void SetMuted(bool muted)
        {
            if (!muted && _masterVolume <= 0.0001f)
            {
                _masterVolume = 0.7f;
                PlayerPrefs.SetFloat(PrefMasterVolumeKey, _masterVolume);
            }
            IsMuted = muted;
        }

        public void EnsureAudibleForChannelEnable()
        {
            bool changed = false;
            if (_isMuted)
            {
                _isMuted = false;
                PlayerPrefs.SetInt(PrefAudioMutedKey, 0);
                changed = true;
            }
            if (_masterVolume <= 0.0001f)
            {
                _masterVolume = 0.7f;
                PlayerPrefs.SetFloat(PrefMasterVolumeKey, _masterVolume);
                changed = true;
            }
            if (changed)
            {
                PlayerPrefs.Save();
                ApplyAudioState();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureSoundManagerOnBoot()
        {
            _ = Instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            _soundEnabled = PlayerPrefs.GetInt(PrefSoundKey, 1) == 1;
            _musicEnabled = PlayerPrefs.GetInt(PrefMusicKey, 1) == 1;
            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolumeKey, 1.0f));
            _isMuted = PlayerPrefs.GetInt(PrefAudioMutedKey, 0) == 1;
            _fmodBusNeedsSync = true;

            EnsureAudioSourceAndListener();
            LoadAudioClips();
            GenerateProceduralAudio();
            ApplyAudioState();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _cachedAudioListener = null;
            EnsureAudioSourceAndListener();
        }

        private bool IsFmodReady()
        {
            if (_fmodUnavailable) return false;
            try
            {
                return RuntimeManager.IsInitialized && RuntimeManager.HaveAllBanksLoaded;
            }
            catch (System.Exception e)
            {
                _fmodUnavailable = true;
                Debug.LogWarning($"[FMOD] Unavailable, using Unity Audio fallback: {e.Message}");
                return false;
            }
        }

        private void Start()
        {
            ApplyAudioState();
        }

        private void Update()
        {
            _fmodWaitElapsed += Time.unscaledDeltaTime;
            bool fmodReady = IsFmodReady();

            if (_fmodBusNeedsSync && fmodReady)
            {
                ApplyAudioState();
            }

            if (useFmodBgm && _musicEnabled)
            {
                if (IsEffectivelyMusicAudible)
                {
                    if (!_fmodBgmInstance.isValid() && !_fmodBgmLoadFailed && fmodReady)
                    {
                        StartBackgroundMusic();
                    }

                    bool fmodBgmPlaying = false;
                    if (_fmodBgmInstance.isValid())
                    {
                        _fmodBgmInstance.getPaused(out bool isPaused);
                        if (isPaused) _fmodBgmInstance.setPaused(false);

                        float targetBgmVol = _fmodMasterBusControlSucceeded ? fmodBgmVolume : (fmodBgmVolume * EffectiveMasterVolume);
                        if (!Mathf.Approximately(_lastAppliedBgmVolume, targetBgmVol))
                        {
                            _fmodBgmInstance.setVolume(targetBgmVol);
                            _lastAppliedBgmVolume = targetBgmVol;
                        }
                        _fmodBgmInstance.getPlaybackState(out PLAYBACK_STATE pbState);
                        fmodBgmPlaying = pbState == PLAYBACK_STATE.PLAYING || pbState == PLAYBACK_STATE.STARTING;
                    }

                    if (!fmodBgmPlaying && (_fmodUnavailable || _fmodBgmLoadFailed || (!fmodReady && _fmodWaitElapsed >= 2.0f)))
                    {
                        StartOrUpdateFallbackBgm();
                    }
                    else if (fmodBgmPlaying)
                    {
                        StopFallbackBgm();
                    }
                }
                else
                {
                    if (_fmodBgmInstance.isValid())
                    {
                        _fmodBgmInstance.setPaused(true);
                        if (!Mathf.Approximately(_lastAppliedBgmVolume, 0f))
                        {
                            _fmodBgmInstance.setVolume(0f);
                            _lastAppliedBgmVolume = 0f;
                        }
                    }
                    StopFallbackBgm();
                }
            }
            else
            {
                _fmodBgmLoadFailed = false;
                if (_fmodBgmInstance.isValid())
                {
                    StopBackgroundMusic(immediate: true);
                }
                StopFallbackBgm();
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            StopLowTimeTickLoop();
            StopBackgroundMusic(immediate: true);
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void ApplyAudioState()
        {
            float effectiveVol = EffectiveMasterVolume;
            AudioListener.volume = effectiveVol;
            AudioListener.pause = false;

            _fmodMasterBusControlSucceeded = false;
            bool fmodReady = IsFmodReady();
            if (fmodReady)
            {
                try
                {
                    Bus masterBus = RuntimeManager.GetBus("bus:/");
                    if (masterBus.isValid())
                    {
                        FMOD.RESULT r1 = masterBus.setMute(_isMuted || _masterVolume <= 0.0001f);
                        FMOD.RESULT r2 = masterBus.setVolume(effectiveVol);
                        _fmodMasterBusControlSucceeded = (r1 == FMOD.RESULT.OK && r2 == FMOD.RESULT.OK);
                        _fmodBusNeedsSync = !_fmodMasterBusControlSucceeded;
                    }
                    else
                    {
                        _fmodBusNeedsSync = true;
                    }
                }
                catch
                {
                    _fmodBusNeedsSync = true;
                }
            }
            else
            {
                _fmodBusNeedsSync = !_fmodUnavailable;
            }

            if (!useFmodBgm || !_musicEnabled)
            {
                StopBackgroundMusic(immediate: true);
            }
            else if (_isMuted || _masterVolume <= 0.0001f)
            {
                if (_fmodBgmInstance.isValid())
                {
                    _fmodBgmInstance.setPaused(true);
                    _fmodBgmInstance.setVolume(0f);
                    _lastAppliedBgmVolume = 0f;
                }
                StopFallbackBgm();
            }
            else if (fmodReady)
            {
                if (!_fmodBgmInstance.isValid() && !_fmodBgmLoadFailed)
                {
                    StartBackgroundMusic();
                }
                if (_fmodBgmInstance.isValid())
                {
                    _fmodBgmInstance.setPaused(false);
                    float targetBgmVol = _fmodMasterBusControlSucceeded ? fmodBgmVolume : (fmodBgmVolume * effectiveVol);
                    _fmodBgmInstance.setVolume(targetBgmVol);
                    _lastAppliedBgmVolume = targetBgmVol;
                    _fmodBgmInstance.getPlaybackState(out PLAYBACK_STATE state);
                    if (state != PLAYBACK_STATE.PLAYING && state != PLAYBACK_STATE.STARTING)
                    {
                        FMOD.RESULT rStart = _fmodBgmInstance.start();
                        if (rStart != FMOD.RESULT.OK)
                        {
                            _fmodBgmLoadFailed = true;
                            StartOrUpdateFallbackBgm();
                        }
                    }
                }
                else if (_fmodBgmLoadFailed)
                {
                    StartOrUpdateFallbackBgm();
                }
            }
            else if (_fmodUnavailable || _fmodBgmLoadFailed || _fmodWaitElapsed >= 2.0f)
            {
                StartOrUpdateFallbackBgm();
            }
        }

        public void StartBackgroundMusic()
        {
            if (!useFmodBgm || !_musicEnabled) return;
            if (!IsFmodReady())
            {
                if (IsEffectivelyMusicAudible && (_fmodUnavailable || _fmodWaitElapsed >= 2.0f))
                {
                    StartOrUpdateFallbackBgm();
                }
                return;
            }

            EnsureAudioSourceAndListener();

            if (!_fmodBgmInstance.isValid())
            {
                try
                {
                    _fmodBgmInstance = !fmodBgmEvent.IsNull
                        ? RuntimeManager.CreateInstance(fmodBgmEvent)
                        : RuntimeManager.CreateInstance("event:/music/BGM_Planet");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[FMOD] Failed to start BGM 'event:/music/BGM_Planet': {e.Message}");
                    _fmodBgmLoadFailed = true;
                    if (IsEffectivelyMusicAudible) StartOrUpdateFallbackBgm();
                    return;
                }
            }

            bool mutedOrZero = _isMuted || _masterVolume <= 0.0001f;
            float targetBgmVol = mutedOrZero
                ? 0f
                : (_fmodMasterBusControlSucceeded ? fmodBgmVolume : (fmodBgmVolume * EffectiveMasterVolume));
            _fmodBgmInstance.setVolume(targetBgmVol);
            _lastAppliedBgmVolume = targetBgmVol;
            _fmodBgmInstance.setPaused(mutedOrZero);
            if (!mutedOrZero)
            {
                _fmodBgmInstance.getPlaybackState(out PLAYBACK_STATE state);
                if (state != PLAYBACK_STATE.PLAYING && state != PLAYBACK_STATE.STARTING)
                {
                    FMOD.RESULT startRes = _fmodBgmInstance.start();
                    if (startRes != FMOD.RESULT.OK)
                    {
                        _fmodBgmLoadFailed = true;
                        StartOrUpdateFallbackBgm();
                        return;
                    }
                }
                StopFallbackBgm();
            }
            else
            {
                StopFallbackBgm();
            }
        }

        public void StopBackgroundMusic(bool immediate = false)
        {
            if (_fmodBgmInstance.isValid())
            {
                _fmodBgmInstance.stop(immediate ? FMOD.Studio.STOP_MODE.IMMEDIATE : FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                _fmodBgmInstance.release();
                _fmodBgmInstance.clearHandle();
            }
            _lastAppliedBgmVolume = -1f;
            StopFallbackBgm();
        }

        private void StartOrUpdateFallbackBgm()
        {
            if (!IsEffectivelyMusicAudible) return;
            EnsureAudioSourceAndListener();
            if (_bgmFallbackClip == null)
            {
                _bgmFallbackClip = Resources.Load<AudioClip>("Sound/bgm_planet");
                EnsureClipLoaded(_bgmFallbackClip);
            }
            if (_fallbackBgmSource == null || _bgmFallbackClip == null) return;

            _fallbackBgmSource.clip = _bgmFallbackClip;
            _fallbackBgmSource.loop = true;
            _fallbackBgmSource.volume = Mathf.Clamp01(fmodBgmVolume * 0.55f);
            if (!_fallbackBgmSource.isPlaying)
            {
                _fallbackBgmSource.Play();
            }
        }

        private void StopFallbackBgm()
        {
            if (_fallbackBgmSource != null && _fallbackBgmSource.isPlaying)
            {
                _fallbackBgmSource.Stop();
            }
        }

        private void EnsureAudioSourceAndListener()
        {
            bool fmodReady = IsFmodReady();
            if (_effectsSource != null && _lowTimeLoopSource != null && _fallbackBgmSource != null
                && _cachedAudioListener != null && _cachedAudioListener.enabled
                && (!fmodReady || _cachedFmodListener != null))
            {
                return;
            }

            AudioSource[] sources = (_effectsSource == null || _lowTimeLoopSource == null || _fallbackBgmSource == null)
                ? GetComponents<AudioSource>()
                : null;

            if (_effectsSource == null)
            {
                _effectsSource = (sources != null && sources.Length > 0) ? sources[0] : gameObject.AddComponent<AudioSource>();
            }
            _effectsSource.playOnAwake = false;
            _effectsSource.loop = false;
            _effectsSource.mute = false;
            _effectsSource.volume = 1f;
            _effectsSource.spatialBlend = 0f; // Force 2D audio so distance from camera never mutes sound
            _effectsSource.bypassEffects = true;
            _effectsSource.bypassListenerEffects = true;
            _effectsSource.bypassReverbZones = true;

            if (_lowTimeLoopSource == null)
            {
                sources = GetComponents<AudioSource>();
                for (int i = 0; i < sources.Length; i++)
                {
                    if (sources[i] != null && sources[i] != _effectsSource)
                    {
                        _lowTimeLoopSource = sources[i];
                        break;
                    }
                }
                if (_lowTimeLoopSource == null)
                {
                    _lowTimeLoopSource = gameObject.AddComponent<AudioSource>();
                }
            }
            _lowTimeLoopSource.playOnAwake = false;
            _lowTimeLoopSource.loop = true;
            _lowTimeLoopSource.mute = false;
            _lowTimeLoopSource.spatialBlend = 0f;
            _lowTimeLoopSource.bypassEffects = true;
            _lowTimeLoopSource.bypassListenerEffects = true;
            _lowTimeLoopSource.bypassReverbZones = true;

            if (_fallbackBgmSource == null)
            {
                sources = GetComponents<AudioSource>();
                for (int i = 0; i < sources.Length; i++)
                {
                    if (sources[i] != null && sources[i] != _effectsSource && sources[i] != _lowTimeLoopSource)
                    {
                        _fallbackBgmSource = sources[i];
                        break;
                    }
                }
                if (_fallbackBgmSource == null)
                {
                    _fallbackBgmSource = gameObject.AddComponent<AudioSource>();
                }
            }
            _fallbackBgmSource.playOnAwake = false;
            _fallbackBgmSource.loop = true;
            _fallbackBgmSource.mute = false;
            _fallbackBgmSource.spatialBlend = 0f;
            _fallbackBgmSource.bypassEffects = true;
            _fallbackBgmSource.bypassListenerEffects = true;
            _fallbackBgmSource.bypassReverbZones = true;

            AudioListener.volume = EffectiveMasterVolume;
            AudioListener.pause = false;

            if (_cachedAudioListener == null)
            {
#if UNITY_2023_1_OR_NEWER
                _cachedAudioListener = FindAnyObjectByType<AudioListener>();
#else
                _cachedAudioListener = FindObjectOfType<AudioListener>();
#endif
                if (_cachedAudioListener == null)
                {
                    Camera cam = Camera.main;
                    _cachedAudioListener = cam != null
                        ? cam.gameObject.AddComponent<AudioListener>()
                        : gameObject.AddComponent<AudioListener>();
                }
            }
            if (!_cachedAudioListener.enabled)
            {
                _cachedAudioListener.enabled = true;
            }

            if (fmodReady && _cachedFmodListener == null)
            {
                try
                {
#if UNITY_2023_1_OR_NEWER
                    _cachedFmodListener = FindAnyObjectByType<StudioListener>();
#else
                    _cachedFmodListener = FindObjectOfType<StudioListener>();
#endif
                    if (_cachedFmodListener == null)
                    {
                        _cachedFmodListener = gameObject.AddComponent<StudioListener>();
                    }
                }
                catch (System.Exception e)
                {
                    _fmodUnavailable = true;
                    Debug.LogWarning($"[FMOD] StudioListener init failed, continuing with Unity Audio: {e.Message}");
                }
            }
        }

        private void LoadAudioClips()
        {
            _moveBlockClip = Resources.Load<AudioClip>("Sound/block_move")
                ?? Resources.Load<AudioClip>("Sound/moveblock");
            _mergeBlockClip = Resources.Load<AudioClip>("Sound/merge_block")
                ?? Resources.Load<AudioClip>("Sound/mergeblock");
            _vanishClip = Resources.Load<AudioClip>("Sound/block_vanish")
                ?? Resources.Load<AudioClip>("Sound/Block_Vanish");
            _iceCrackClip = Resources.Load<AudioClip>("Sound/icecrak")
                ?? Resources.Load<AudioClip>("Sound/ice_crack");
            _iceFractureClip = Resources.Load<AudioClip>("Sound/ice_fracture")
                ?? Resources.Load<AudioClip>("Sound/ice_chip");
            _lowTimeTickClip = Resources.Load<AudioClip>("Sound/clock_tick");
            _coinSingleSourceClip = Resources.Load<AudioClip>("Sound/collect_coin")
                ?? Resources.Load<AudioClip>("Sound/coin_single");
            _bgmFallbackClip = Resources.Load<AudioClip>("Sound/bgm_planet");
            _buttonAssetClip = Resources.Load<AudioClip>("Sound/button_click");
            _victoryAssetClip = Resources.Load<AudioClip>("Sound/win_jingle");

#if UNITY_EDITOR
            if (_moveBlockClip == null)
            {
                _moveBlockClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sound/block_move.wav")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/moveblock.wav");
            }
            if (_mergeBlockClip == null)
            {
                _mergeBlockClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sound/merge_block.wav")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/mergeblock.wav");
            }
            if (_vanishClip == null)
            {
                _vanishClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sound/block_vanish.mp3")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/Block_Vanish.mp3");
            }
            if (_iceCrackClip == null)
            {
                _iceCrackClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/icecrak.wav")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sound/icecrak.wav");
            }
            if (_iceFractureClip == null)
            {
                _iceFractureClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sound/ice_fracture.wav")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/ice_fracture.wav");
            }
            if (_lowTimeTickClip == null)
            {
                _lowTimeTickClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sound/clock_tick.wav")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/clock_tick.wav");
            }
            if (_coinSingleSourceClip == null)
            {
                _coinSingleSourceClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sound/collect_coin.wav")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/collect_coin.wav")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sound/coin_single.wav")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/coin_single.wav");
            }
#endif

            EnsureClipLoaded(_moveBlockClip);
            EnsureClipLoaded(_mergeBlockClip);
            EnsureClipLoaded(_vanishClip);
            EnsureClipLoaded(_iceCrackClip);
            EnsureClipLoaded(_iceFractureClip);
            EnsureClipLoaded(_lowTimeTickClip);
            EnsureClipLoaded(_coinSingleSourceClip);
            EnsureClipLoaded(_bgmFallbackClip);
            EnsureClipLoaded(_buttonAssetClip);
            EnsureClipLoaded(_victoryAssetClip);
        }

        private static void EnsureClipLoaded(AudioClip clip)
        {
            if (clip != null && clip.loadState != AudioDataLoadState.Loaded)
            {
                clip.LoadAudioData();
            }
        }

        private void PlayClip(AudioClip clip, float volume, float pitch = 1f)
        {
            if (!IsEffectivelySfxAudible || clip == null) return;
            EnsureAudioSourceAndListener();
            EnsureClipLoaded(clip);
            _effectsSource.pitch = pitch;
            _effectsSource.PlayOneShot(clip, volume);
        }

        private bool TryPlayFmod(bool useFmod, EventReference eventRef, string defaultPath, float volume = 1f, float pitch = 1f)
        {
            if (!useFmod) return false;
            if (!IsEffectivelySfxAudible) return true;
            if (!IsFmodReady()) return false;

            try
            {
                EnsureAudioSourceAndListener();
                EventInstance instance = !eventRef.IsNull
                    ? RuntimeManager.CreateInstance(eventRef)
                    : RuntimeManager.CreateInstance(defaultPath);

                float finalVolume = _fmodMasterBusControlSucceeded ? volume : (volume * EffectiveMasterVolume);
                instance.setVolume(finalVolume);
                instance.setPitch(pitch);
                FMOD.RESULT res = instance.start();
                instance.release();
                return res == FMOD.RESULT.OK;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[FMOD] Failed to play '{defaultPath}', falling back to Unity Audio: {e.Message}");
                return false;
            }
        }

        private void GenerateProceduralAudio()
        {
            _dropClip = GenerateTone(0.08f, 220f, 110f, 0.4f);
            _mergeBaseClip = GenerateBellTone(0.35f, 440f, 0.6f);
            _gameOverClip = GenerateGameOverTone();
            _buttonClip = GenerateTone(0.05f, 800f, 600f, 0.3f);
            _errorClip = GenerateErrorTone();
            _escapeClip = GenerateEscapeTone();
            _victoryClip = GenerateVictoryFanfare();
            _timeOutClip = GenerateTimeOutTone();
            _heartBreakClip = GenerateHeartBreakTone();
            _reviveClip = GenerateReviveTone();
            EnsureCoinTingClips();
            _coinRewardClip = CreateCoinCascadeFromClip(_coinSingleSourceClip) ?? GenerateCoinRewardTingCascade();
            _freezeTimeClip = GenerateFreezeTimeTone();
            _magnetPullClip = GenerateMagnetPullTone();
            _wandCastClip = GenerateWandCastTone();
            _hardWarningClip = GenerateHardWarningTone(false);
            _superHardWarningClip = GenerateHardWarningTone(true);
            if (_lowTimeTickClip == null)
            {
                _lowTimeTickClip = GenerateLowTimeTickTone(false);
            }
            _lowTimeUrgentTickClip = GenerateLowTimeTickTone(true);
            if (_iceFractureClip == null)
            {
                _iceFractureClip = CreateSoftIceCrackFromClip(_iceCrackClip) ?? GenerateIceFractureTone();
            }
            _transitionInClip = GenerateTransitionInTone();
            _transitionPopClip = GenerateTransitionPopTone();
        }

        public void PlayDrop()
        {
            float pitch = Random.Range(0.92f, 1.02f);
            if (TryPlayFmod(useFmodBlockMove, fmodBlockMove, "event:/SFX/block_move", 0.85f, pitch)) return;
            PlayClip(_moveBlockClip != null ? _moveBlockClip : _dropClip, 0.85f, pitch);
        }

        public void ResetMergeCombo()
        {
            _mergeComboCount = 0;
            _lastMergeTime = -999f;
        }

        public void PlayMerge(int value = 1)
        {
            if (!IsEffectivelySfxAudible) return;

            float now = Time.time;
            if (now - _lastMergeTime <= MergeComboTimeout)
            {
                _mergeComboCount = Mathf.Min(_mergeComboCount + 1, MaxMergeCombo);
            }
            else
            {
                _mergeComboCount = 1;
            }
            _lastMergeTime = now;

            // 4 ascending volume steps: 0.40 -> 0.60 -> 0.80 -> 1.00
            float volume = Mathf.Lerp(0.40f, 1.00f, (_mergeComboCount - 1) / (float)(MaxMergeCombo - 1));

            if (TryPlayFmod(useFmodMergeBlock, fmodMergeBlock, "event:/SFX/merge_block", volume, 1.0f)) return;

            if (_mergeBlockClip != null)
            {
                PlayClip(_mergeBlockClip, volume, 1.0f);
            }
            else
            {
                float[] pentatonic = { 1.0f, 1.189f, 1.335f, 1.498f, 1.682f, 2.0f, 2.378f };
                int index = Mathf.Clamp(value - 1, 0, pentatonic.Length - 1);
                PlayClip(_mergeBaseClip, volume, pentatonic[index]);
            }
        }

        public void PlayError()
        {
            PlayClip(_errorClip, 0.7f, 1.0f);
        }

        public void PlayEscape()
        {
            PlayVanish();
        }

        public void PlayVanish()
        {
            if (TryPlayFmod(useFmodBlockVanish, fmodBlockVanish, "event:/SFX/block_vanish", 0.90f, 1.0f)) return;
            AudioClip clip = _vanishClip != null ? _vanishClip : _escapeClip;
            PlayClip(clip, 0.90f, 1.0f);
        }

        public void PlayGameOver()
        {
            PlayClip(_gameOverClip, 0.8f, 1.0f);
        }

        public void PlayVictory()
        {
            if (TryPlayFmod(useFmodVictory, fmodVictory, "event:/SFX/victory", 0.90f, 1.0f)) return;
            PlayClip(_victoryAssetClip != null ? _victoryAssetClip : _victoryClip, 0.85f, 1.0f);
        }

        public void PlayTimeOut()
        {
            PlayClip(_timeOutClip, 0.85f, 1.0f);
        }

        public void PlayHeartBreak()
        {
            if (!IsEffectivelySfxAudible) return;
            if (!TryPlayFmod(useFmodIceCrack, fmodIceCrack, "event:/SFX/icecrak", 0.55f, 0.85f))
            {
                if (_iceCrackClip == null) LoadAudioClips();
                if (_iceCrackClip != null) PlayClip(_iceCrackClip, 0.55f, 0.85f);
            }
            PlayClip(_heartBreakClip, 0.85f, 1.0f);
        }

        public void PlayRevive()
        {
            PlayClip(_reviveClip, 0.85f, 1.0f);
        }

        public void PlayTransitionIn()
        {
            if (_transitionInClip == null) _transitionInClip = GenerateTransitionInTone();
            PlayClip(_transitionInClip, 0.72f, 1.0f);
        }

        public void PlayTransitionPop()
        {
            if (_transitionPopClip == null) _transitionPopClip = GenerateTransitionPopTone();
            PlayClip(_transitionPopClip, 0.82f, 1.0f);
        }

        public void PlayCoinTick(float pitch = 1f)
        {
            if (!IsEffectivelySfxAudible) return;
            float now = Time.unscaledTime;
            bool isFinalCoin = pitch >= 1.27f;
            if (!isFinalCoin && now - _lastCoinTickTime < 0.032f) return;
            _lastCoinTickTime = now;

            if (useFmodCollectCoin && TryPlayFmod(true, fmodCollectCoin, "event:/SFX/collect_coin", isFinalCoin ? 0.74f : 0.58f, pitch)) return;
            if (useFmodCoinSingle && TryPlayFmod(true, fmodCoinSingle, "event:/SFX/coin_single", isFinalCoin ? 0.74f : 0.58f, pitch)) return;

            EnsureCoinTingClips();
            if (_coinTingClips == null || _coinTingClips.Length == 0) return;

            int idx;
            if (Mathf.Abs(pitch - 1f) > 0.01f)
            {
                float norm = Mathf.InverseLerp(0.94f, 1.28f, pitch);
                idx = Mathf.Clamp(Mathf.RoundToInt(norm * (_coinTingClips.Length - 1)), 0, _coinTingClips.Length - 1);
            }
            else
            {
                idx = _coinTingStepIndex % _coinTingClips.Length;
                _coinTingStepIndex++;
            }

            float volume = (idx == _coinTingClips.Length - 1) ? 0.74f : 0.58f;
            PlayClip(_coinTingClips[idx], volume, 1.0f);
        }

        public void PlayCoinReward()
        {
            if (!IsEffectivelySfxAudible) return;
            if (TryPlayFmod(useFmodCoinReward, fmodCoinReward, "event:/SFX/coin_reward_burst", 0.84f, 1.0f)) return;
            if (_coinRewardClip == null)
            {
                if (_coinSingleSourceClip == null) LoadAudioClips();
                _coinRewardClip = CreateCoinCascadeFromClip(_coinSingleSourceClip) ?? GenerateCoinRewardTingCascade();
            }
            PlayClip(_coinRewardClip, 0.84f, 1.0f);
        }

        private void EnsureCoinTingClips()
        {
            if (_coinTingClips != null && _coinTingClips.Length == 8 && _coinTingClips[0] != null) return;
            if (_coinSingleSourceClip == null) LoadAudioClips();

            if (_coinSingleSourceClip != null)
            {
                float[] speeds = { 0.96f, 1.00f, 1.05f, 1.10f, 1.16f, 1.22f, 1.29f, 1.37f };
                _coinTingClips = new AudioClip[speeds.Length];
                for (int i = 0; i < speeds.Length; i++)
                {
                    AudioClip shifted = CreatePitchShiftedClip(_coinSingleSourceClip, speeds[i], $"CoinCollect_{i}");
                    _coinTingClips[i] = shifted != null ? shifted : _coinSingleSourceClip;
                }
            }
            else
            {
                _coinTingClips = new AudioClip[]
                {
                    GenerateCoinTingClip(1760.00f, "CoinTing_0"),
                    GenerateCoinTingClip(1864.66f, "CoinTing_1"),
                    GenerateCoinTingClip(1975.53f, "CoinTing_2"),
                    GenerateCoinTingClip(2093.00f, "CoinTing_3"),
                    GenerateCoinTingClip(2217.46f, "CoinTing_4"),
                    GenerateCoinTingClip(2349.32f, "CoinTing_5"),
                    GenerateCoinTingClip(2489.02f, "CoinTing_6"),
                    GenerateCoinTingClip(2637.02f, "CoinTing_7")
                };
            }

            _coinTickClip = _coinTingClips[0];
        }

        private static AudioClip CreateCoinCascadeFromClip(AudioClip sourceClip)
        {
            if (sourceClip == null || sourceClip.samples <= 1 || sourceClip.loadType == AudioClipLoadType.Streaming)
            {
                return null;
            }

            try
            {
                EnsureClipLoaded(sourceClip);
                int srcFrames = sourceClip.samples;
                int channels = Mathf.Max(1, sourceClip.channels);
                int sr = sourceClip.frequency;
                float[] src = new float[srcFrames * channels];
                if (!sourceClip.GetData(src, 0)) return null;

                float[] offsetsSec = { 0.000f, 0.075f, 0.155f };
                float[] speeds = { 1.00f, 1.12f, 1.26f };
                float[] gains = { 0.78f, 0.86f, 0.95f };

                int totalOutFrames = 1;
                for (int h = 0; h < offsetsSec.Length; h++)
                {
                    int startFrame = Mathf.RoundToInt(offsetsSec[h] * sr);
                    int lenFrames = Mathf.FloorToInt((srcFrames - 1) / speeds[h]);
                    totalOutFrames = Mathf.Max(totalOutFrames, startFrame + lenFrames);
                }

                float[] mix = new float[totalOutFrames * channels];
                for (int h = 0; h < offsetsSec.Length; h++)
                {
                    int startFrame = Mathf.RoundToInt(offsetsSec[h] * sr);
                    int lenFrames = Mathf.FloorToInt((srcFrames - 1) / speeds[h]);
                    float spd = speeds[h];
                    float gain = gains[h];
                    for (int f = 0; f < lenFrames; f++)
                    {
                        float pos = f * spd;
                        int f0 = Mathf.Clamp((int)pos, 0, srcFrames - 1);
                        int f1 = Mathf.Min(f0 + 1, srcFrames - 1);
                        float frac = pos - f0;
                        int outF = startFrame + f;
                        if (outF >= totalOutFrames) break;
                        for (int c = 0; c < channels; c++)
                        {
                            float s = Mathf.Lerp(src[f0 * channels + c], src[f1 * channels + c], frac);
                            mix[outF * channels + c] += s * gain;
                        }
                    }
                }

                float maxAbs = 0f;
                for (int i = 0; i < mix.Length; i++)
                {
                    float a = Mathf.Abs(mix[i]);
                    if (a > maxAbs) maxAbs = a;
                }
                if (maxAbs > 0.0001f)
                {
                    float norm = 0.84f / maxAbs;
                    for (int i = 0; i < mix.Length; i++)
                    {
                        mix[i] = Mathf.Clamp(mix[i] * norm, -0.90f, 0.90f);
                    }
                }

                AudioClip clip = AudioClip.Create("CollectCoinCascade", totalOutFrames, channels, sr, false);
                clip.SetData(mix, 0);
                return clip;
            }
            catch
            {
                return null;
            }
        }

        private static AudioClip CreatePitchShiftedClip(AudioClip sourceClip, float speed, string clipName)
        {
            if (sourceClip == null || sourceClip.samples <= 1 || sourceClip.loadType == AudioClipLoadType.Streaming || speed <= 0.05f)
            {
                return null;
            }

            try
            {
                EnsureClipLoaded(sourceClip);
                int srcFrames = sourceClip.samples;
                int channels = Mathf.Max(1, sourceClip.channels);
                int sr = sourceClip.frequency;
                float[] src = new float[srcFrames * channels];
                if (!sourceClip.GetData(src, 0)) return null;

                int outFrames = Mathf.Max(1, Mathf.FloorToInt((srcFrames - 1) / speed));
                float[] dst = new float[outFrames * channels];
                for (int f = 0; f < outFrames; f++)
                {
                    float pos = f * speed;
                    int f0 = Mathf.Clamp((int)pos, 0, srcFrames - 1);
                    int f1 = Mathf.Min(f0 + 1, srcFrames - 1);
                    float frac = pos - f0;
                    for (int c = 0; c < channels; c++)
                    {
                        float s0 = src[f0 * channels + c];
                        float s1 = src[f1 * channels + c];
                        dst[f * channels + c] = Mathf.Lerp(s0, s1, frac);
                    }
                }

                AudioClip clip = AudioClip.Create(clipName, outFrames, channels, sr, false);
                clip.SetData(dst, 0);
                return clip;
            }
            catch
            {
                return null;
            }
        }

        public void PlayFreezeTime()
        {
            if (_freezeTimeClip == null) _freezeTimeClip = GenerateFreezeTimeTone();
            PlayClip(_freezeTimeClip, 0.85f, 1.0f);
        }

        public void PlayMagnetPull()
        {
            if (_magnetPullClip == null) _magnetPullClip = GenerateMagnetPullTone();
            PlayClip(_magnetPullClip, 0.85f, 1.0f);
        }

        public void PlayWandCast()
        {
            if (_wandCastClip == null) _wandCastClip = GenerateWandCastTone();
            PlayClip(_wandCastClip, 0.85f, 1.0f);
        }

        public void PlayHardWarning(bool isSuperHard = false)
        {
            if (TryPlayFmod(useFmodWarning, fmodWarning, "event:/SFX/warning", isSuperHard ? 0.95f : 0.85f, isSuperHard ? 1.05f : 1.0f)) return;
            if (isSuperHard)
            {
                if (_superHardWarningClip == null) _superHardWarningClip = GenerateHardWarningTone(true);
                PlayClip(_superHardWarningClip, 0.82f, 1.0f);
            }
            else
            {
                if (_hardWarningClip == null) _hardWarningClip = GenerateHardWarningTone(false);
                PlayClip(_hardWarningClip, 0.82f, 1.0f);
            }
        }

        public void PlayLowTimeTick(bool isUrgent = false)
        {
            if (!IsEffectivelySfxAudible) return;
            if (isUrgent)
            {
                if (_lowTimeUrgentTickClip == null) _lowTimeUrgentTickClip = GenerateLowTimeTickTone(true);
                PlayClip(_lowTimeUrgentTickClip, 0.78f, 1.0f);
            }
            else
            {
                if (TryPlayFmod(useFmodClockTick, fmodClockTick, "event:/SFX/clock_tick", 0.66f, 1.0f)) return;
                if (_lowTimeTickClip == null) LoadAudioClips();
                if (_lowTimeTickClip == null) _lowTimeTickClip = GenerateLowTimeTickTone(false);
                PlayClip(_lowTimeTickClip, 0.66f, 1.0f);
            }
        }

        public void SetLowTimeTickLoop(bool active, bool isUrgent = false)
        {
            if (!active || !IsEffectivelySfxAudible)
            {
                StopLowTimeTickLoop();
                return;
            }

            EnsureAudioSourceAndListener();
            if (useFmodClockTick && IsFmodReady())
            {
                if (_lowTimeLoopSource != null && _lowTimeLoopSource.isPlaying)
                {
                    _lowTimeLoopSource.Stop();
                }
                try
                {
                    if (!_fmodClockLoopInstance.isValid())
                    {
                        _fmodClockLoopInstance = !fmodClockTick.IsNull
                            ? RuntimeManager.CreateInstance(fmodClockTick)
                            : RuntimeManager.CreateInstance("event:/SFX/clock_tick");
                    }
                    float clockVol = isUrgent ? 0.92f : 0.78f;
                    if (!_fmodMasterBusControlSucceeded) clockVol *= EffectiveMasterVolume;
                    _fmodClockLoopInstance.setVolume(clockVol);
                    _fmodClockLoopInstance.getPlaybackState(out PLAYBACK_STATE state);
                    if (state != PLAYBACK_STATE.PLAYING && state != PLAYBACK_STATE.STARTING)
                    {
                        FMOD.RESULT startRes = _fmodClockLoopInstance.start();
                        if (startRes != FMOD.RESULT.OK)
                        {
                            throw new System.Exception($"FMOD clock loop start failed: {startRes}");
                        }
                    }
                    return;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[FMOD] Failed to loop 'event:/SFX/clock_tick', falling back to Unity Audio: {e.Message}");
                }
            }

            if (_lowTimeTickClip == null) LoadAudioClips();
            if (_lowTimeTickClip == null) _lowTimeTickClip = GenerateLowTimeTickTone(false);
            if (_lowTimeLoopSource == null || _lowTimeTickClip == null) return;

            EnsureClipLoaded(_lowTimeTickClip);
            _lowTimeLoopSource.clip = _lowTimeTickClip;
            _lowTimeLoopSource.loop = true;
            _lowTimeLoopSource.pitch = 1.0f;
            _lowTimeLoopSource.volume = isUrgent ? 0.92f : 0.78f;

            if (!_lowTimeLoopSource.isPlaying)
            {
                _lowTimeLoopSource.Play();
            }
        }

        public void StopLowTimeTickLoop()
        {
            if (_fmodClockLoopInstance.isValid())
            {
                _fmodClockLoopInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                _fmodClockLoopInstance.release();
                _fmodClockLoopInstance.clearHandle();
            }
            if (_lowTimeLoopSource != null && _lowTimeLoopSource.isPlaying)
            {
                _lowTimeLoopSource.Stop();
            }
        }

        public void PlayButton()
        {
            if (TryPlayFmod(useFmodButtonClick, fmodButtonClick, "event:/SFX/click", 0.85f, 1.0f)) return;
            PlayClip(_buttonAssetClip != null ? _buttonAssetClip : _buttonClip, 0.5f, 1.0f);
        }

        public void PlayPickup()
        {
            float pitch = Random.Range(1.15f, 1.25f);
            if (TryPlayFmod(useFmodBlockMove, fmodBlockMove, "event:/SFX/block_move", 0.70f, pitch)) return;
            PlayClip(_moveBlockClip != null ? _moveBlockClip : _buttonClip, 0.70f, pitch);
        }

        public void PlayIceCrack(float volume = 1.0f, float pitch = 1.0f)
        {
            if (!IsEffectivelySfxAudible) return;
            if (Time.unscaledTime - _lastIceCrackTime < IceAudioCooldown) return;
            _lastIceCrackTime = Time.unscaledTime;

            if (TryPlayFmod(useFmodIceCrack, fmodIceCrack, "event:/SFX/icecrak", volume, pitch)) return;

            if (_iceCrackClip == null)
            {
                LoadAudioClips();
            }
            PlayClip(_iceCrackClip != null ? _iceCrackClip : _mergeBaseClip, volume, pitch);
        }

        public void PlayIceFracture(float volume = 0.65f, float pitch = 1.0f)
        {
            if (!IsEffectivelySfxAudible) return;
            if (Time.unscaledTime - _lastIceFractureTime < IceAudioCooldown) return;
            _lastIceFractureTime = Time.unscaledTime;

            if (_iceFractureClip == null)
            {
                if (_iceCrackClip == null) LoadAudioClips();
                _iceFractureClip = CreateSoftIceCrackFromClip(_iceCrackClip) ?? GenerateIceFractureTone();
            }
            PlayClip(_iceFractureClip, volume, pitch);
        }

        private AudioClip GenerateTone(float duration, float startFreq, float endFreq, float volume)
        {
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / samplesCount;
                float currentFreq = Mathf.Lerp(startFreq, endFreq, t);
                float env = 1f - t;
                float sample = Mathf.Sin(2f * Mathf.PI * currentFreq * i / sampleRate) * env * volume;
                data[i] = sample;
            }

            AudioClip clip = AudioClip.Create("Tone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateErrorTone()
        {
            // Two-tone descending rejection buzz
            float duration = 0.24f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float freq = t < 0.12f ? 280f : 190f;
                float env = 1f - (float)i / samplesCount;
                // Square-ish wave for buzz feeling
                float raw = Mathf.Sin(2f * Mathf.PI * freq * t);
                float buzz = Mathf.Sign(raw) * 0.45f * env;
                data[i] = buzz;
            }

            AudioClip clip = AudioClip.Create("ErrorTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateEscapeTone()
        {
            // Ascending resonant portal shimmer
            float duration = 0.45f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float freq = Mathf.Lerp(380f, 920f, (float)i / samplesCount);
                float env = Mathf.Sin(Mathf.PI * (float)i / samplesCount);
                float s1 = Mathf.Sin(2f * Mathf.PI * freq * t);
                float s2 = Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) * 0.5f;
                data[i] = (s1 + s2) * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create("EscapeTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateBellTone(float duration, float freq, float volume)
        {
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 6f);
                float h1 = Mathf.Sin(2f * Mathf.PI * freq * t);
                float h2 = Mathf.Sin(2f * Mathf.PI * freq * 2.01f * t) * 0.4f;
                float h3 = Mathf.Sin(2f * Mathf.PI * freq * 3.02f * t) * 0.2f;
                data[i] = (h1 + h2 + h3) * env * volume;
            }

            AudioClip clip = AudioClip.Create("Bell", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateGameOverTone()
        {
            float duration = 0.8f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float freq = Mathf.Lerp(520f, 260f, (float)i / samplesCount);
                float env = 1f - (float)i / samplesCount;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create("GameOver", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateVictoryFanfare()
        {
            float duration = 0.78f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5, E5, G5, C6
            float[] starts = { 0.00f, 0.11f, 0.22f, 0.34f };

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float sample = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - starts[n];
                    if (nt < 0f) continue;
                    float decay = n == notes.Length - 1 ? 4.5f : 8.5f;
                    float env = Mathf.Min(1f, nt / 0.012f) * Mathf.Exp(-nt * decay);
                    float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * nt)
                               + Mathf.Sin(4f * Mathf.PI * notes[n] * nt) * 0.32f;
                    sample += wave * env * 0.28f;
                }
                data[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("VictoryFanfare", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateTimeOutTone()
        {
            float duration = 0.56f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];
            float[] notes = { 587.33f, 440.00f }; // D5 -> A4 cosmic alert chime
            float[] starts = { 0.00f, 0.18f };

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float sample = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - starts[n];
                    if (nt < 0f) continue;
                    float env = Mathf.Min(1f, nt / 0.015f) * Mathf.Exp(-nt * 6.5f);
                    float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * nt)
                               + Mathf.Sin(3f * Mathf.PI * notes[n] * nt) * 0.25f;
                    sample += wave * env * 0.36f;
                }
                data[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("TimeOutTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateHeartBreakTone()
        {
            float duration = 0.65f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = (float)i / samplesCount;
                float freq1 = Mathf.Lerp(340f, 155f, progress);
                float freq2 = Mathf.Lerp(405f, 185f, progress); // minor third descent
                float env = Mathf.Min(1f, t / 0.012f) * Mathf.Exp(-t * 4.5f);
                float shatter = Mathf.Sin(2f * Mathf.PI * freq1 * t) * 0.55f
                              + Mathf.Sin(2f * Mathf.PI * freq2 * t) * 0.40f;
                data[i] = Mathf.Clamp(shatter * env * 0.55f, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("HeartBreakTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateReviveTone()
        {
            float duration = 0.55f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];
            float[] notes = { 659.25f, 830.61f, 987.77f, 1318.51f }; // E5, G#5, B5, E6
            float[] starts = { 0.00f, 0.08f, 0.16f, 0.25f };

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float sample = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - starts[n];
                    if (nt < 0f) continue;
                    float decay = n == notes.Length - 1 ? 5.5f : 9.0f;
                    float env = Mathf.Min(1f, nt / 0.010f) * Mathf.Exp(-nt * decay);
                    float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * nt)
                               + Mathf.Sin(4f * Mathf.PI * notes[n] * nt) * 0.28f;
                    sample += wave * env * 0.28f;
                }
                data[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("ReviveTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float EvaluateMetallicCoinPing(float baseFreq, float dt, float bodyDecay)
        {
            if (dt < 0f) return 0f;
            float attack = Mathf.Min(1f, dt / 0.002f);
            float strike = Mathf.Sin(2f * Mathf.PI * baseFreq * 2.76f * dt) * Mathf.Exp(-dt * 240f) * 0.30f;
            float body =
                Mathf.Sin(2f * Mathf.PI * baseFreq * dt) * Mathf.Exp(-dt * bodyDecay) * 0.62f +
                Mathf.Sin(2f * Mathf.PI * (baseFreq * 2.0f) * dt) * Mathf.Exp(-dt * (bodyDecay + 6f)) * 0.26f +
                Mathf.Sin(2f * Mathf.PI * (baseFreq * 3.01f) * dt) * Mathf.Exp(-dt * (bodyDecay + 14f)) * 0.12f +
                Mathf.Sin(2f * Mathf.PI * (baseFreq * 1.498f) * dt) * Mathf.Exp(-dt * (bodyDecay + 4f)) * 0.16f;
            return attack * (strike + body);
        }

        private AudioClip GenerateCoinTingClip(float baseFreq, string clipName)
        {
            const float duration = 0.24f;
            const int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            float maxAbs = 0f;
            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float sample = EvaluateMetallicCoinPing(baseFreq, t, 14f);

                float tailRemain = duration - t;
                if (tailRemain < 0.020f)
                {
                    sample *= Mathf.Clamp01(tailRemain / 0.020f);
                }

                data[i] = sample;
                float abs = Mathf.Abs(sample);
                if (abs > maxAbs) maxAbs = abs;
            }

            if (maxAbs > 0.0001f)
            {
                float norm = 0.84f / maxAbs;
                for (int i = 0; i < samplesCount; i++)
                {
                    data[i] = Mathf.Clamp(data[i] * norm, -0.88f, 0.88f);
                }
            }

            AudioClip clip = AudioClip.Create(clipName, samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateCoinRewardTingCascade()
        {
            const float duration = 0.50f;
            const int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            float[] notes = { 1760.00f, 2093.00f, 2637.02f }; // A6 -> C7 -> E7 ("ting - ting - TING!")
            float[] starts = { 0.000f, 0.095f, 0.190f };
            float[] decays = { 18f, 18f, 11f };
            float[] gains = { 0.88f, 0.94f, 1.00f };

            float maxAbs = 0f;
            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float sample = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - starts[n];
                    if (nt >= 0f)
                    {
                        sample += EvaluateMetallicCoinPing(notes[n], nt, decays[n]) * gains[n];
                    }
                }

                float tailRemain = duration - t;
                if (tailRemain < 0.030f)
                {
                    sample *= Mathf.Clamp01(tailRemain / 0.030f);
                }

                data[i] = sample;
                float abs = Mathf.Abs(sample);
                if (abs > maxAbs) maxAbs = abs;
            }

            if (maxAbs > 0.0001f)
            {
                float norm = 0.85f / maxAbs;
                for (int i = 0; i < samplesCount; i++)
                {
                    data[i] = Mathf.Clamp(data[i] * norm, -0.88f, 0.88f);
                }
            }

            AudioClip clip = AudioClip.Create("CoinRewardTingCascade", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateFreezeTimeTone()
        {
            float duration = 0.72f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            // Ascending crystalline frost chime: C6, E6, G6, B6, D7
            float[] notes = { 1046.50f, 1318.51f, 1567.98f, 1975.53f, 2349.32f };
            float[] starts = { 0.00f, 0.06f, 0.13f, 0.21f, 0.30f };

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float sample = 0f;

                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - starts[n];
                    if (nt < 0f) continue;
                    float decay = n == notes.Length - 1 ? 5.2f : 8.5f;
                    float env = Mathf.Min(1f, nt / 0.008f) * Mathf.Exp(-nt * decay);
                    float glass = Mathf.Sin(2f * Mathf.PI * notes[n] * nt) * 0.65f
                                + Mathf.Sin(4f * Mathf.PI * notes[n] * nt) * 0.25f
                                + Mathf.Sin(6f * Mathf.PI * notes[n] * nt) * 0.10f;
                    sample += glass * env * 0.24f;
                }

                // Subtle icy shimmer tail
                float shimmerEnv = Mathf.Exp(-t * 4.5f) * Mathf.Min(1f, t / 0.04f);
                float shimmer = Mathf.Sin(2f * Mathf.PI * 3135.96f * t) * 0.08f
                              + Mathf.Sin(2f * Mathf.PI * 4186.01f * t) * 0.06f;
                sample += shimmer * shimmerEnv;

                data[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("FreezeTimeTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateMagnetPullTone()
        {
            float duration = 0.34f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float norm = (float)i / samplesCount;
                float freq = Mathf.Lerp(320f, 880f, norm * norm);
                float env = Mathf.Min(1f, t / 0.015f) * Mathf.Exp(-t * 5.2f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2.5f * t) * 0.25f;
                data[i] = Mathf.Clamp(wave * env * 0.55f, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("MagnetPullTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateWandCastTone()
        {
            float duration = 0.68f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            // Ascending magical harp/chime glissando: A5, C#6, E6, G#6, B6, E7
            float[] notes = { 880.00f, 1108.73f, 1318.51f, 1661.22f, 1975.53f, 2637.02f };
            float[] starts = { 0.00f, 0.055f, 0.11f, 0.17f, 0.23f, 0.30f };

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float sample = 0f;

                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - starts[n];
                    if (nt < 0f) continue;
                    float decay = n == notes.Length - 1 ? 5.0f : 8.8f;
                    float env = Mathf.Min(1f, nt / 0.007f) * Mathf.Exp(-nt * decay);
                    float chime = Mathf.Sin(2f * Mathf.PI * notes[n] * nt) * 0.65f
                                + Mathf.Sin(4f * Mathf.PI * notes[n] * nt) * 0.25f
                                + Mathf.Sin(6f * Mathf.PI * notes[n] * nt) * 0.10f;
                    sample += chime * env * 0.22f;
                }

                float shimmerEnv = Mathf.Exp(-Mathf.Max(0f, t - 0.18f) * 4.8f) * Mathf.Min(1f, t / 0.05f);
                float shimmer = Mathf.Sin(2f * Mathf.PI * 3520.00f * t) * 0.07f
                              + Mathf.Sin(2f * Mathf.PI * 4434.92f * t) * 0.05f;
                sample += shimmer * shimmerEnv;

                data[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("WandCastTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateHardWarningTone(bool isSuperHard)
        {
            float duration = 0.48f;
            int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            // Punchy impact + urgent two-note warning chime
            float f1 = isSuperHard ? 392.00f : 440.00f; // G4 or A4
            float f2 = isSuperHard ? 523.25f : 587.33f; // C5 or D5

            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;

                // Warm low impact thump at start
                float thumpFreq = Mathf.Lerp(150f, 58f, Mathf.Clamp01(t / 0.14f));
                float thumpEnv = Mathf.Min(1f, t / 0.006f) * Mathf.Exp(-t * 18f);
                float thump = Mathf.Sin(2f * Mathf.PI * thumpFreq * t) * thumpEnv * 0.42f;

                // First chime pulse (0.00s)
                float e1 = Mathf.Min(1f, t / 0.008f) * Mathf.Exp(-t * 9.5f);
                float c1 = (Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.65f
                          + Mathf.Sin(4f * Mathf.PI * f1 * t) * 0.25f) * e1 * 0.30f;

                // Second urgent chime pulse (0.14s)
                float t2 = t - 0.14f;
                float c2 = 0f;
                if (t2 >= 0f)
                {
                    float e2 = Mathf.Min(1f, t2 / 0.008f) * Mathf.Exp(-t2 * 7.2f);
                    c2 = (Mathf.Sin(2f * Mathf.PI * f2 * t2) * 0.65f
                        + Mathf.Sin(4f * Mathf.PI * f2 * t2) * 0.25f
                        + (isSuperHard ? Mathf.Sin(8f * Mathf.PI * f2 * t2) * 0.12f : 0f)) * e2 * 0.34f;
                }

                data[i] = Mathf.Clamp(thump + c1 + c2, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(isSuperHard ? "SuperHardWarningTone" : "HardWarningTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateSoftIceCrackFromClip(AudioClip sourceClip)
        {
            if (sourceClip == null || sourceClip.samples <= 0 || sourceClip.loadType == AudioClipLoadType.Streaming)
            {
                return null;
            }

            try
            {
                EnsureClipLoaded(sourceClip);
                int sr = sourceClip.frequency;
                int channels = Mathf.Max(1, sourceClip.channels);
                int totalFrames = sourceClip.samples;
                float[] src = new float[totalFrames * channels];
                if (!sourceClip.GetData(src, 0))
                {
                    return null;
                }

                // Keep opening 0.30s (crisp crack burst + brief settle) and bake a 1.24x pitch/speed shift (~0.242s)
                int maxSrcFrames = Mathf.Min(totalFrames, Mathf.Max(2, Mathf.RoundToInt(0.30f * sr)));
                const float speed = 1.24f;
                int outFrames = Mathf.Max(1, Mathf.FloorToInt((maxSrcFrames - 1) / speed));
                float[] dst = new float[outFrames * channels];
                float[] prevRaw = new float[channels];
                float[] hpState = new float[channels];
                float dt = 1f / Mathf.Max(1, sr);
                float rcHp = 1f / (2f * Mathf.PI * 1400f);
                float hpAlpha = rcHp / (rcHp + dt);

                float maxAbs = 0f;
                for (int f = 0; f < outFrames; f++)
                {
                    float srcPos = f * speed;
                    int f0 = Mathf.Clamp((int)srcPos, 0, maxSrcFrames - 1);
                    int f1 = Mathf.Min(f0 + 1, maxSrcFrames - 1);
                    float frac = srcPos - f0;

                    float tNorm = outFrames > 1 ? (float)f / (outFrames - 1) : 1f;
                    float env = 1f;
                    if (tNorm >= 0.58f)
                    {
                        float ft = Mathf.Clamp01((tNorm - 0.58f) / 0.42f);
                        env = 0.5f * (1f + Mathf.Cos(Mathf.PI * ft));
                    }

                    for (int c = 0; c < channels; c++)
                    {
                        float s0 = src[f0 * channels + c];
                        float s1 = src[f1 * channels + c];
                        float raw = Mathf.Lerp(s0, s1, frac);

                        hpState[c] = hpAlpha * (hpState[c] + raw - prevRaw[c]);
                        prevRaw[c] = raw;

                        float val = (raw * 0.85f + hpState[c] * 0.15f) * env;
                        dst[f * channels + c] = val;

                        float a = Mathf.Abs(val);
                        if (a > maxAbs) maxAbs = a;
                    }
                }

                if (maxAbs < 0.0001f) return null;

                float norm = 0.86f / maxAbs;
                for (int i = 0; i < dst.Length; i++)
                {
                    dst[i] = Mathf.Clamp(dst[i] * norm, -0.90f, 0.90f);
                }

                AudioClip clip = AudioClip.Create("SoftIceCrack", outFrames, channels, sr, false);
                clip.SetData(dst, 0);
                return clip;
            }
            catch
            {
                return null;
            }
        }

        private AudioClip GenerateIceFractureTone()
        {
            const float duration = 0.26f;
            const int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];
            System.Random rng = new System.Random(42071);

            // 1-pole high-pass + 2-pole resonant bandpass (~4200 Hz) for crisp, non-muddy icy crackle
            float dtStep = 1f / sampleRate;
            float rcHp = 1f / (2f * Mathf.PI * 2600f);
            float hpAlpha = rcHp / (rcHp + dtStep);
            float svfFreq = 2f * Mathf.Sin(Mathf.PI * 4200f / sampleRate);
            const float svfDamp = 0.45f;

            float prevWhite = 0f;
            float hpState = 0f;
            float svfLow = 0f;
            float svfBand = 0f;

            float maxAbs = 0f;

            for (int i = 0; i < samplesCount; i++)
            {
                float t = i * dtStep;

                // Filtered crisp ice-brittle noise source
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                hpState = hpAlpha * (hpState + white - prevWhite);
                prevWhite = white;

                svfLow += svfFreq * svfBand;
                float svfHigh = hpState - svfLow - svfDamp * svfBand;
                svfBand += svfFreq * svfHigh;
                float crispNoise = Mathf.Clamp(svfBand, -1.5f, 1.5f);

                float sample = 0f;

                // Snap 1 (t = 0.014s, gain 0.48): delicate initial hairline tick
                float nt1 = t - 0.014f;
                if (nt1 >= 0f)
                {
                    float atk1 = Mathf.Min(1f, nt1 / 0.0012f);
                    float crack1 = crispNoise * Mathf.Exp(-nt1 * 210f) * 0.42f;
                    float modes1 =
                        Mathf.Sin(2f * Mathf.PI * 2780f * nt1) * Mathf.Exp(-nt1 * 95f) * 0.36f +
                        Mathf.Sin(2f * Mathf.PI * 4310f * nt1) * Mathf.Exp(-nt1 * 120f) * 0.28f +
                        Mathf.Sin(2f * Mathf.PI * 6420f * nt1) * Mathf.Exp(-nt1 * 140f) * 0.18f;
                    sample += atk1 * (crack1 + modes1) * 0.48f;
                }

                // Snap 2 (t = 0.056s, gain 0.85): main delicate spreading fissure + subtle tension glide
                float nt2 = t - 0.056f;
                if (nt2 >= 0f)
                {
                    float atk2 = Mathf.Min(1f, nt2 / 0.0015f);
                    float crack2 = crispNoise * Mathf.Exp(-nt2 * 155f) * 0.50f;
                    float glideT = Mathf.Clamp01(nt2 / 0.014f);
                    float glideFreq = Mathf.Lerp(1650f, 2480f, glideT);
                    float glide2 = Mathf.Sin(2f * Mathf.PI * glideFreq * nt2) * Mathf.Exp(-nt2 * 72f) * 0.22f;
                    float modes2 =
                        Mathf.Sin(2f * Mathf.PI * 2140f * nt2) * Mathf.Exp(-nt2 * 60f) * 0.34f +
                        Mathf.Sin(2f * Mathf.PI * 3560f * nt2) * Mathf.Exp(-nt2 * 82f) * 0.28f +
                        Mathf.Sin(2f * Mathf.PI * 5480f * nt2) * Mathf.Exp(-nt2 * 100f) * 0.20f +
                        Mathf.Sin(2f * Mathf.PI * 7620f * nt2) * Mathf.Exp(-nt2 * 115f) * 0.12f;
                    sample += atk2 * (crack2 + glide2 + modes2) * 0.85f;
                }

                // Snap 3 (t = 0.118s, gain 0.42): secondary hairline micro-fissure
                float nt3 = t - 0.118f;
                if (nt3 >= 0f)
                {
                    float atk3 = Mathf.Min(1f, nt3 / 0.0012f);
                    float crack3 = crispNoise * Mathf.Exp(-nt3 * 195f) * 0.36f;
                    float modes3 =
                        Mathf.Sin(2f * Mathf.PI * 3120f * nt3) * Mathf.Exp(-nt3 * 85f) * 0.32f +
                        Mathf.Sin(2f * Mathf.PI * 5040f * nt3) * Mathf.Exp(-nt3 * 110f) * 0.22f +
                        Mathf.Sin(2f * Mathf.PI * 7180f * nt3) * Mathf.Exp(-nt3 * 135f) * 0.14f;
                    sample += atk3 * (crack3 + modes3) * 0.42f;
                }

                // Tail tick (t = 0.162s, gain 0.22): faint lingering crystal stress click
                float nt4 = t - 0.162f;
                if (nt4 >= 0f)
                {
                    float atk4 = Mathf.Min(1f, nt4 / 0.001f);
                    float crack4 = crispNoise * Mathf.Exp(-nt4 * 230f) * 0.30f;
                    float modes4 =
                        Mathf.Sin(2f * Mathf.PI * 3890f * nt4) * Mathf.Exp(-nt4 * 105f) * 0.26f +
                        Mathf.Sin(2f * Mathf.PI * 6120f * nt4) * Mathf.Exp(-nt4 * 135f) * 0.16f;
                    sample += atk4 * (crack4 + modes4) * 0.22f;
                }

                // Clean fade-out over the final 0.025s to prevent clicks
                float tailRemain = duration - t;
                if (tailRemain < 0.025f)
                {
                    sample *= Mathf.Clamp01(tailRemain / 0.025f);
                }

                data[i] = sample;
                float abs = Mathf.Abs(sample);
                if (abs > maxAbs) maxAbs = abs;
            }

            if (maxAbs > 0.0001f)
            {
                float norm = 0.72f / maxAbs;
                for (int i = 0; i < samplesCount; i++)
                {
                    data[i] = Mathf.Clamp(data[i] * norm, -0.75f, 0.75f);
                }
            }

            AudioClip clip = AudioClip.Create("IceFractureTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateLowTimeTickTone(bool isUrgent)
        {
            float duration = isUrgent ? 0.23f : 0.25f;
            const int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            // Crisp double metallic time-bomb "ting-ting"
            float f1 = isUrgent ? 1975.53f : 1760.00f; // B6 or A6
            float f2 = isUrgent ? 2349.32f : 2093.00f; // D7 or C7
            float secondStart = isUrgent ? 0.095f : 0.110f;
            float decay1 = isUrgent ? 26f : 22f;
            float decay2 = isUrgent ? 24f : 20f;

            float maxAbs = 0f;
            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float sample = 0f;

                // First ping (0.000s)
                float e1 = Mathf.Min(1f, t / 0.0025f) * Mathf.Exp(-t * decay1);
                float body1 = Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.68f
                            + Mathf.Sin(4f * Mathf.PI * f1 * t) * 0.24f
                            + Mathf.Sin(6f * Mathf.PI * f1 * t) * 0.08f;
                float click1 = Mathf.Sin(2f * Mathf.PI * f1 * 2.75f * t) * Mathf.Exp(-t * 220f) * 0.25f;
                sample += (body1 * e1 + click1);

                // Second ping (+95ms or +110ms)
                float t2 = t - secondStart;
                if (t2 >= 0f)
                {
                    float e2 = Mathf.Min(1f, t2 / 0.0025f) * Mathf.Exp(-t2 * decay2);
                    float body2 = Mathf.Sin(2f * Mathf.PI * f2 * t2) * 0.68f
                                + Mathf.Sin(4f * Mathf.PI * f2 * t2) * 0.24f
                                + Mathf.Sin(6f * Mathf.PI * f2 * t2) * 0.08f;
                    float click2 = Mathf.Sin(2f * Mathf.PI * f2 * 2.75f * t2) * Mathf.Exp(-t2 * 220f) * 0.25f;
                    sample += (body2 * e2 + click2) * 0.88f;
                }

                float tailRemain = duration - t;
                if (tailRemain < 0.015f)
                {
                    sample *= Mathf.Clamp01(tailRemain / 0.015f);
                }

                data[i] = sample;
                float abs = Mathf.Abs(sample);
                if (abs > maxAbs) maxAbs = abs;
            }

            if (maxAbs > 0.0001f)
            {
                float norm = 0.78f / maxAbs;
                for (int i = 0; i < samplesCount; i++)
                {
                    data[i] = Mathf.Clamp(data[i] * norm, -0.85f, 0.85f);
                }
            }

            AudioClip clip = AudioClip.Create(isUrgent ? "LowTimeUrgentTickTone" : "LowTimeTickTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateTransitionInTone()
        {
            const float duration = 0.24f;
            const int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            // Playful two-note marimba/bell bounce chime (C6 -> G6)
            const float f1 = 1046.50f;
            const float f2 = 1567.98f;
            const float note2Start = 0.095f;

            float maxAbs = 0f;
            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float sample = 0f;

                float env1 = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t * 20f);
                sample += (Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.72f + Mathf.Sin(4f * Mathf.PI * f1 * t) * 0.18f) * env1;

                float t2 = t - note2Start;
                if (t2 >= 0f)
                {
                    float env2 = Mathf.Min(1f, t2 / 0.004f) * Mathf.Exp(-t2 * 18f);
                    sample += (Mathf.Sin(2f * Mathf.PI * f2 * t2) * 0.78f + Mathf.Sin(4f * Mathf.PI * f2 * t2) * 0.20f) * env2;
                }

                float tail = duration - t;
                if (tail < 0.02f) sample *= Mathf.Clamp01(tail / 0.02f);

                data[i] = sample;
                float a = Mathf.Abs(sample);
                if (a > maxAbs) maxAbs = a;
            }

            if (maxAbs > 0.0001f)
            {
                float norm = 0.75f / maxAbs;
                for (int i = 0; i < samplesCount; i++) data[i] = Mathf.Clamp(data[i] * norm, -0.85f, 0.85f);
            }

            AudioClip clip = AudioClip.Create("TransitionInTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateTransitionPopTone()
        {
            const float duration = 0.13f;
            const int sampleRate = 44100;
            int samplesCount = (int)(duration * sampleRate);
            float[] data = new float[samplesCount];

            // Crisp snappy bubble-pop SFX (fast upward pitch sweep 380 -> 1180 Hz + click transient)
            float phase = 0f;
            float maxAbs = 0f;
            for (int i = 0; i < samplesCount; i++)
            {
                float t = (float)i / sampleRate;
                float k = Mathf.Clamp01(t / 0.055f);
                float freq = Mathf.Lerp(380f, 1180f, k * (2f - k));
                phase += 2f * Mathf.PI * freq / sampleRate;

                float env = Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-t * 36f);
                float click = Mathf.Sin(2f * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 160f) * 0.25f;
                float sample = Mathf.Sin(phase) * env + click;

                float tail = duration - t;
                if (tail < 0.015f) sample *= Mathf.Clamp01(tail / 0.015f);

                data[i] = sample;
                float a = Mathf.Abs(sample);
                if (a > maxAbs) maxAbs = a;
            }

            if (maxAbs > 0.0001f)
            {
                float norm = 0.80f / maxAbs;
                for (int i = 0; i < samplesCount; i++) data[i] = Mathf.Clamp(data[i] * norm, -0.88f, 0.88f);
            }

            AudioClip clip = AudioClip.Create("TransitionPopTone", samplesCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
