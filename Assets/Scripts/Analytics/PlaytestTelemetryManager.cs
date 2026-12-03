using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BlockMergePuzzle.Analytics
{
    /// <summary>
    /// Lightweight, offline-safe playtest telemetry manager that logs gameplay, booster,
    /// revive, ad, and currency events locally (.jsonl) and batches them via UnityWebRequest
    /// to a Google Sheets Apps Script Web App.
    /// </summary>
    public sealed class PlaytestTelemetryManager : MonoBehaviour
    {
        private const string PrefUserIdKey = "BMP_TelemetryUserId";
        private const string PrefCoinsKey = "BMP_TotalCoins";
        private const int DefaultStartingCoins = 356;
        private const string QueueFileName = "bmp_telemetry_queue.jsonl";
        private const string ArchiveFileName = "bmp_telemetry_archive.jsonl";

        [Serializable]
        public sealed class TelemetryConfig
        {
            public bool enabled = true;
            public string webhookUrl = "";
            public bool logInEditor = true;
            public bool treatCoinsAsHardCurrency = false;
            public int flushBatchSize = 10;
            public float flushIntervalSeconds = 15f;
        }

        [Serializable]
        public sealed class TelemetryEvent
        {
            public string timestamp_utc;
            public string user_id;
            public string session_id;
            public string app_version;
            public string device_model;
            public string platform;
            public int level;
            public string attempt_id;
            public string event_type;
            public float playtime_sec;
            public int ad_reward;
            public int ad_inter;
            public int revive_count;
            public int booster_in;
            public int booster_out;
            public int hard_in;
            public int hard_out;
            public int hard_balance;
            public int soft_in;
            public int soft_out;
            public int soft_balance;
            public string detail;
        }

        [Serializable]
        private sealed class TelemetryBatchPayload
        {
            public List<TelemetryEvent> events = new List<TelemetryEvent>();
        }

        private static PlaytestTelemetryManager _instance;
        public static PlaytestTelemetryManager Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
                    EnsureInitialized();
                }
                return _instance;
            }
        }

        private TelemetryConfig _config = new TelemetryConfig();
        private string _userId;
        private string _sessionId;
        private string _appVersion;
        private string _deviceModel;
        private string _platform;

        private string _queuePath;
        private string _archivePath;

        private readonly List<TelemetryEvent> _pendingQueue = new List<TelemetryEvent>();
        private bool _isFlushing = false;
        private float _flushTimer = 0f;

        private int _activeLevel = 0;
        private string _activeAttemptId = "";
        private float _activeAttemptPlaytime = 0f;
        private bool _attemptActive = false;
        private bool _attemptEnded = false;
        private bool _isPaused = false;
        private int _hardBalance = 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInit()
        {
            EnsureInitialized();
        }

        public static void EnsureInitialized()
        {
            if (_instance != null || !Application.isPlaying) return;

#if UNITY_2023_1_OR_NEWER
            _instance = FindAnyObjectByType<PlaytestTelemetryManager>();
#else
            _instance = FindObjectOfType<PlaytestTelemetryManager>();
#endif
            if (_instance == null)
            {
                GameObject go = new GameObject("[PlaytestTelemetryManager]");
                _instance = go.AddComponent<PlaytestTelemetryManager>();
                DontDestroyOnLoad(go);
            }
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

            LoadConfig();
            InitIdentity();
            InitStoragePaths();
            LoadPendingQueueFromDisk();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (_attemptActive && !_attemptEnded && !_isPaused)
            {
                _activeAttemptPlaytime += Mathf.Min(Time.unscaledDeltaTime, 0.25f);
            }

            if (_pendingQueue.Count > 0 && !_isFlushing)
            {
                _flushTimer += Time.unscaledDeltaTime;
                float interval = _config != null && _config.flushIntervalSeconds > 1f
                    ? _config.flushIntervalSeconds
                    : 15f;
                if (_flushTimer >= interval)
                {
                    _flushTimer = 0f;
                    FlushNow();
                }
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SavePendingQueueToDisk();
                FlushNow();
            }
        }

        private void OnApplicationQuit()
        {
            SavePendingQueueToDisk();
            FlushNow();
        }

        private void LoadConfig()
        {
            _config = new TelemetryConfig();
            TextAsset asset = Resources.Load<TextAsset>("TelemetryConfig");
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                try
                {
                    TelemetryConfig parsed = JsonUtility.FromJson<TelemetryConfig>(asset.text);
                    if (parsed != null)
                    {
                        _config = parsed;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Telemetry] Failed to parse TelemetryConfig.json: {ex.Message}");
                }
            }
        }

        private void InitIdentity()
        {
            _userId = PlayerPrefs.GetString(PrefUserIdKey, string.Empty);
            if (string.IsNullOrEmpty(_userId))
            {
                _userId = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(PrefUserIdKey, _userId);
                PlayerPrefs.Save();
            }

            _sessionId = Guid.NewGuid().ToString("N").Substring(0, 12);
            _appVersion = string.IsNullOrEmpty(Application.version) ? "1.0" : Application.version;
            _deviceModel = string.IsNullOrEmpty(SystemInfo.deviceModel) ? "Unknown" : SystemInfo.deviceModel;
            _platform = Application.platform.ToString();
        }

        private void InitStoragePaths()
        {
            string dir = Application.persistentDataPath;
            _queuePath = Path.Combine(dir, QueueFileName);
            _archivePath = Path.Combine(dir, ArchiveFileName);
        }

        private bool ShouldRecord()
        {
            if (_config == null || !_config.enabled) return false;
#if UNITY_EDITOR
            if (!_config.logInEditor) return false;
#endif
            return true;
        }

        private int GetCurrentCoinsBalance()
        {
            return PlayerPrefs.HasKey(PrefCoinsKey)
                ? PlayerPrefs.GetInt(PrefCoinsKey, DefaultStartingCoins)
                : DefaultStartingCoins;
        }

        private TelemetryEvent CreateBaseEvent(int level, string eventType, string detail)
        {
            int effectiveLevel = level > 0 ? level : (_activeLevel > 0 ? _activeLevel : PlayerPrefs.GetInt("BMP_CurrentLevel", 1));
            string attemptId = string.IsNullOrEmpty(_activeAttemptId) ? _sessionId : _activeAttemptId;
            return new TelemetryEvent
            {
                timestamp_utc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture),
                user_id = _userId,
                session_id = _sessionId,
                app_version = _appVersion,
                device_model = _deviceModel,
                platform = _platform,
                level = effectiveLevel,
                attempt_id = attemptId,
                event_type = eventType,
                playtime_sec = 0f,
                ad_reward = 0,
                ad_inter = 0,
                revive_count = 0,
                booster_in = 0,
                booster_out = 0,
                hard_in = 0,
                hard_out = 0,
                hard_balance = _hardBalance,
                soft_in = 0,
                soft_out = 0,
                soft_balance = GetCurrentCoinsBalance(),
                detail = detail ?? string.Empty
            };
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
        }

        public void TrackLevelStart(int level)
        {
            if (!ShouldRecord()) return;

            _activeLevel = Mathf.Max(1, level);
            _activeAttemptId = Guid.NewGuid().ToString("N").Substring(0, 12);
            _activeAttemptPlaytime = 0f;
            _attemptActive = true;
            _attemptEnded = false;
            _isPaused = false;

            TelemetryEvent evt = CreateBaseEvent(_activeLevel, "level_start", "start");
            EnqueueEvent(evt, flushImmediately: false);
        }

        public void TrackLevelWin(int level)
        {
            if (!ShouldRecord()) return;
            if (_attemptActive && _attemptEnded) return;

            _attemptEnded = true;
            _attemptActive = false;
            _isPaused = false;

            TelemetryEvent evt = CreateBaseEvent(level, "level_win", "win");
            evt.playtime_sec = (float)Math.Round(Mathf.Max(0f, _activeAttemptPlaytime), 2);
            EnqueueEvent(evt, flushImmediately: true);
        }

        public void TrackLevelLose(int level, string reason = "timeout")
        {
            if (!ShouldRecord()) return;
            if (_attemptActive && _attemptEnded) return;

            _attemptEnded = true;
            _attemptActive = false;
            _isPaused = false;

            TelemetryEvent evt = CreateBaseEvent(level, "level_lose", reason);
            evt.playtime_sec = (float)Math.Round(Mathf.Max(0f, _activeAttemptPlaytime), 2);
            EnqueueEvent(evt, flushImmediately: true);
        }

        public void TrackLevelQuit(int level, string mode)
        {
            if (!ShouldRecord()) return;
            if (_attemptActive && _attemptEnded) return;

            _attemptEnded = true;
            _attemptActive = false;
            _isPaused = false;

            TelemetryEvent evt = CreateBaseEvent(level, "level_quit", mode);
            evt.playtime_sec = (float)Math.Round(Mathf.Max(0f, _activeAttemptPlaytime), 2);
            EnqueueEvent(evt, flushImmediately: true);
        }

        public void TrackRevive(int level, string source, int coinCost = 0, bool isRewardedAd = false)
        {
            if (!ShouldRecord()) return;

            TelemetryEvent evt = CreateBaseEvent(level, "revive", source);
            evt.revive_count = 1;
            evt.ad_reward = isRewardedAd ? 1 : 0;
            if (coinCost > 0)
            {
                ApplyCoinsDelta(evt, 0, coinCost);
            }
            EnqueueEvent(evt, flushImmediately: false);
        }

        public void TrackAdReward(int level, string placement)
        {
            if (!ShouldRecord()) return;

            TelemetryEvent evt = CreateBaseEvent(level, "ad_reward", placement);
            evt.ad_reward = 1;
            EnqueueEvent(evt, flushImmediately: false);
        }

        public void TrackAdInter(int level, string placement)
        {
            if (!ShouldRecord()) return;

            TelemetryEvent evt = CreateBaseEvent(level, "ad_inter", placement);
            evt.ad_inter = 1;
            EnqueueEvent(evt, flushImmediately: false);
        }

        public void TrackBoosterOut(int level, string boosterType, int amount = 1)
        {
            if (!ShouldRecord()) return;

            TelemetryEvent evt = CreateBaseEvent(level, "booster_out", boosterType);
            evt.booster_out = Mathf.Max(1, amount);
            EnqueueEvent(evt, flushImmediately: false);
        }

        public void TrackBoosterIn(int level, string source, int amount)
        {
            if (!ShouldRecord() || amount <= 0) return;

            TelemetryEvent evt = CreateBaseEvent(level, "booster_in", source);
            evt.booster_in = amount;
            EnqueueEvent(evt, flushImmediately: false);
        }

        public void TrackCoins(int level, int amountIn, int amountOut, string source)
        {
            if (!ShouldRecord()) return;
            if (amountIn <= 0 && amountOut <= 0) return;

            TelemetryEvent evt = CreateBaseEvent(level, "currency", source);
            ApplyCoinsDelta(evt, Mathf.Max(0, amountIn), Mathf.Max(0, amountOut));
            EnqueueEvent(evt, flushImmediately: false);
        }

        public void TrackHardCurrency(int level, int amountIn, int amountOut, int balanceAfter, string source)
        {
            if (!ShouldRecord()) return;
            if (amountIn <= 0 && amountOut <= 0) return;

            _hardBalance = Mathf.Max(0, balanceAfter);
            TelemetryEvent evt = CreateBaseEvent(level, "hard_currency", source);
            evt.hard_in = Mathf.Max(0, amountIn);
            evt.hard_out = Mathf.Max(0, amountOut);
            evt.hard_balance = _hardBalance;
            EnqueueEvent(evt, flushImmediately: false);
        }

        private void ApplyCoinsDelta(TelemetryEvent evt, int amountIn, int amountOut)
        {
            int balance = GetCurrentCoinsBalance();
            if (_config != null && _config.treatCoinsAsHardCurrency)
            {
                evt.hard_in = amountIn;
                evt.hard_out = amountOut;
                evt.hard_balance = balance;
            }
            else
            {
                evt.soft_in = amountIn;
                evt.soft_out = amountOut;
                evt.soft_balance = balance;
            }
        }

        private void EnqueueEvent(TelemetryEvent evt, bool flushImmediately)
        {
            if (evt == null) return;
            _pendingQueue.Add(evt);
            AppendLineSafe(_archivePath, JsonUtility.ToJson(evt));
            SavePendingQueueToDisk();

            int batchSize = _config != null && _config.flushBatchSize > 0 ? _config.flushBatchSize : 10;
            if (flushImmediately || _pendingQueue.Count >= batchSize)
            {
                FlushNow();
            }
        }

        public void FlushNow()
        {
            if (_isFlushing || _pendingQueue.Count == 0) return;
            if (_config == null || !_config.enabled || string.IsNullOrWhiteSpace(_config.webhookUrl)) return;
            if (Application.internetReachability == NetworkReachability.NotReachable) return;

            StartCoroutine(CoFlushQueue());
        }

        private IEnumerator CoFlushQueue()
        {
            _isFlushing = true;
            _flushTimer = 0f;

            while (_pendingQueue.Count > 0)
            {
                int takeCount = Mathf.Min(25, _pendingQueue.Count);
                TelemetryBatchPayload payload = new TelemetryBatchPayload();
                for (int i = 0; i < takeCount; i++)
                {
                    payload.events.Add(_pendingQueue[i]);
                }

                string json = JsonUtility.ToJson(payload);
                byte[] bodyBytes = Encoding.UTF8.GetBytes(json);

                using (UnityWebRequest req = new UnityWebRequest(_config.webhookUrl.Trim(), UnityWebRequest.kHttpVerbPOST))
                {
                    req.uploadHandler = new UploadHandlerRaw(bodyBytes);
                    req.downloadHandler = new DownloadHandlerBuffer();
                    req.SetRequestHeader("Content-Type", "text/plain;charset=utf-8");
                    req.timeout = 12;

                    yield return req.SendWebRequest();

                    bool ok = req.result == UnityWebRequest.Result.Success &&
                              req.responseCode >= 200 && req.responseCode < 300;
                    if (!ok)
                    {
                        Debug.LogWarning($"[Telemetry] Flush deferred ({req.responseCode} / {req.error})");
                        break;
                    }
                }

                _pendingQueue.RemoveRange(0, Mathf.Min(takeCount, _pendingQueue.Count));
                SavePendingQueueToDisk();
            }

            _isFlushing = false;
        }

        private void LoadPendingQueueFromDisk()
        {
            _pendingQueue.Clear();
            if (string.IsNullOrEmpty(_queuePath) || !File.Exists(_queuePath)) return;

            try
            {
                string[] lines = File.ReadAllLines(_queuePath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    TelemetryEvent evt = JsonUtility.FromJson<TelemetryEvent>(line);
                    if (evt != null && !string.IsNullOrEmpty(evt.event_type))
                    {
                        _pendingQueue.Add(evt);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Telemetry] Could not load pending queue: {ex.Message}");
            }
        }

        private void SavePendingQueueToDisk()
        {
            if (string.IsNullOrEmpty(_queuePath)) return;
            try
            {
                if (_pendingQueue.Count == 0)
                {
                    if (File.Exists(_queuePath)) File.Delete(_queuePath);
                    return;
                }

                StringBuilder sb = new StringBuilder(_pendingQueue.Count * 220);
                for (int i = 0; i < _pendingQueue.Count; i++)
                {
                    sb.AppendLine(JsonUtility.ToJson(_pendingQueue[i]));
                }
                File.WriteAllText(_queuePath, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Telemetry] Could not persist queue: {ex.Message}");
            }
        }

        private static void AppendLineSafe(string path, string line)
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(line)) return;
            try
            {
                File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
            }
            catch (Exception)
            {
                // Ignore disk write failure on restricted environments
            }
        }

#if UNITY_EDITOR
        [MenuItem("Tools/Block Merge Puzzle/Telemetry/Open TelemetryConfig.json")]
        private static void EditorOpenConfig()
        {
            TextAsset asset = Resources.Load<TextAsset>("TelemetryConfig");
            if (asset != null)
            {
                Selection.activeObject = asset;
                AssetDatabase.OpenAsset(asset);
            }
            else
            {
                EditorUtility.DisplayDialog("Telemetry Config", "Không tìm thấy Assets/Resources/TelemetryConfig.json.", "OK");
            }
        }

        [MenuItem("Tools/Block Merge Puzzle/Telemetry/Open Local Log Folder")]
        private static void EditorOpenLogFolder()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        [MenuItem("Tools/Block Merge Puzzle/Telemetry/Send Test Event (Verify Google Sheet)")]
        private static void EditorSendTestEvent()
        {
            TextAsset asset = Resources.Load<TextAsset>("TelemetryConfig");
            if (asset == null)
            {
                Debug.LogError("[Telemetry] Thiếu Assets/Resources/TelemetryConfig.json");
                return;
            }

            TelemetryConfig cfg = JsonUtility.FromJson<TelemetryConfig>(asset.text);
            if (cfg == null || string.IsNullOrWhiteSpace(cfg.webhookUrl))
            {
                EditorUtility.DisplayDialog(
                    "Chưa cấu hình Webhook URL",
                    "Hãy dán link Web App Google Apps Script vào trường \"webhookUrl\" trong Assets/Resources/TelemetryConfig.json trước khi test.",
                    "OK");
                return;
            }

            string testUser = "editor_test_" + SystemInfo.deviceUniqueIdentifier.Substring(0, Math.Min(8, SystemInfo.deviceUniqueIdentifier.Length));
            string attemptId = Guid.NewGuid().ToString("N").Substring(0, 12);
            string now = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);

            TelemetryBatchPayload payload = new TelemetryBatchPayload();
            payload.events.Add(new TelemetryEvent
            {
                timestamp_utc = now,
                user_id = testUser,
                session_id = "editor_test",
                app_version = Application.version,
                device_model = SystemInfo.deviceModel,
                platform = Application.platform.ToString(),
                level = 1,
                attempt_id = attemptId,
                event_type = "level_start",
                soft_balance = 356,
                detail = "editor_verify"
            });
            payload.events.Add(new TelemetryEvent
            {
                timestamp_utc = now,
                user_id = testUser,
                session_id = "editor_test",
                app_version = Application.version,
                device_model = SystemInfo.deviceModel,
                platform = Application.platform.ToString(),
                level = 1,
                attempt_id = attemptId,
                event_type = "level_win",
                playtime_sec = 4.25f,
                soft_in = 40,
                soft_balance = 396,
                detail = "editor_verify"
            });

            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            UnityWebRequest req = new UnityWebRequest(cfg.webhookUrl.Trim(), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(bytes),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 15
            };
            req.SetRequestHeader("Content-Type", "text/plain;charset=utf-8");

            UnityWebRequestAsyncOperation op = req.SendWebRequest();
            op.completed += _ =>
            {
                if (req.result == UnityWebRequest.Result.Success && req.responseCode >= 200 && req.responseCode < 300)
                {
                    Debug.Log($"[Telemetry] Test event đã gửi thành công (HTTP {req.responseCode}): {req.downloadHandler.text}");
                    EditorUtility.DisplayDialog("Thành công", $"Đã gửi 2 test event lên Google Sheet!\nPhản hồi: {req.downloadHandler.text}", "OK");
                }
                else
                {
                    Debug.LogError($"[Telemetry] Gửi test event thất bại (HTTP {req.responseCode}): {req.error} | {req.downloadHandler.text}");
                    EditorUtility.DisplayDialog("Thất bại", $"HTTP {req.responseCode}: {req.error}", "OK");
                }
                req.Dispose();
            };
        }
#endif
    }
}
