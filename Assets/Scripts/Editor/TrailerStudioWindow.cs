using System;
using System.Collections.Generic;
using System.IO;
using BlockMergePuzzle.Debugging;
using BlockMergePuzzle.UI;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlockMergePuzzle.Editor
{
    /// <summary>
    /// Unity Editor studio for recording clean 1080x1920 @ 60fps MP4 trailer clips
    /// and driving Play-Mode shortcuts without adding any visual overlay to Game View.
    /// </summary>
    [InitializeOnLoad]
    public sealed class TrailerStudioWindow : EditorWindow
    {
        private struct ShotPreset
        {
            public string FilePrefix;
            public string Title;
            public string SceneName;
            public string DurationHint;
            public string Notes;
            public bool ResetIceIntro;

            public ShotPreset(string filePrefix, string title, string sceneName, string durationHint, string notes, bool resetIceIntro = false)
            {
                FilePrefix = filePrefix;
                Title = title;
                SceneName = sceneName;
                DurationHint = durationHint;
                Notes = notes;
                ResetIceIntro = resetIceIntro;
            }
        }

        private static readonly ShotPreset[] Shots =
        {
            new ShotPreset("01_Intro_Loading", "1. Intro & Logo mới", "LoadingScene", "~4s",
                "Quay màn LoadingScene hiện logo Merge Block Out - GAME BY HUY + thanh tải."),
            new ShotPreset("02_Home_Shop_Settings", "2. Home, Shop & Settings", "HomeScene", "~6s",
                "Lướt map 20 Level, bấm Shift+S xem Shop/Collection, Shift+G mở Settings."),
            new ShotPreset("03_Gameplay_Core_Lv1", "3. Gameplay ghép khối (Lv 1)", "Level1", "~7s",
                "Kéo trượt khối màu vào cổng thoát, ghi hiệu ứng nổ khối mượt mà."),
            new ShotPreset("03b_MergeRule_Lv9", "3b. Luật Merge đa hình (Lv 9)", "Level9", "~7s",
                "Quay màn Level 9: kéo ghép 2 khối cùng màu, cùng số, cùng hình dạng (1x2 hoặc 1x1) đủ điều kiện rồi đưa ra đúng cổng!"),
            new ShotPreset("04_IceBlocks_Lv6", "4. Cơ chế Khối Băng (Lv 6)", "Level6", "~6s",
                "Hiện intro Khối Băng (Ice Blocks) và ghép phá lớp băng trên bàn cờ.", resetIceIntro: true),
            new ShotPreset("05_SuperHard_Lv10", "5. Màn Super Hard (Lv 10)", "Level10", "~5s",
                "Banner cảnh báo Super Hard Level! + kéo vài nước đi kịch tính."),
            new ShotPreset("06_Showcase_Lv14", "6. Màn tạo hình đẹp (Lv 14)", "Level14", "~6s",
                "Quay tạo hình bàn cờ đẹp mắt ở Level 14 và kéo vài nước mượt."),
            new ShotPreset("07_Boosters_Lv16", "7. 3 Booster Vũ Trụ (Lv 16)", "Level16", "~8s",
                "Cả 3 Booster mở khóa sẵn (99 lần): Freeze -> Magnet -> Magic Wand."),
            new ShotPreset("08_Win_And_TimeOut", "8. Time Out & Victory", "Level1", "~6s",
                "Bấm Shift+T hiện Time Out (+20s), rồi Shift+V để chốt màn Victory!")
        };

        private static readonly string[] BackupIntKeys =
        {
            "BMP_CurrentLevel",
            "BMP_TotalCoins",
            "BMP_Lives",
            "BMP_BoosterFreeze",
            "BMP_BoosterMagnet",
            "BMP_BoosterWand",
            "BMP_FreezeTutorialSeen",
            "BMP_MagnetTutorialSeen",
            "BMP_WandTutorialSeen",
            "BMP_IceBlocksIntroSeen",
            "BMP_IceGateIntroSeen"
        };

        private const string BackupActivePrefKey = "BMP_TrailerBackup_Active";
        private const string BackupExistedPrefix = "BMP_TrailerBackup_Existed_";
        private const string BackupValuePrefix = "BMP_TrailerBackup_Val_";
        private const string SelectedShotPrefKey = "BMP_TrailerSelectedShotIndex";
        private const string SavedGameViewIndexPrefKey = "BMP_TrailerSavedGameViewIndex";

        private static RecorderController _recorderController;
        private static RecorderControllerSettings _controllerSettings;
        private static MovieRecorderSettings _videoRecorder;
        private static string _activeShotName;
        private static string _pendingShotToRecord;
        private static double _recordStartEditorTime;
        private static double _lastWindowRepaintTime;

        private Vector2 _scrollPos;

        static TrailerStudioWindow()
        {
            TrailerHotkeysRuntime.OnToggleRecordingRequested -= HandleToggleRecordingRequested;
            TrailerHotkeysRuntime.OnToggleRecordingRequested += HandleToggleRecordingRequested;

            TrailerHotkeysRuntime.OnNextShotRequested -= HandleNextShotRequested;
            TrailerHotkeysRuntime.OnNextShotRequested += HandleNextShotRequested;

            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;

            EditorApplication.update -= HandleEditorUpdate;
            EditorApplication.update += HandleEditorUpdate;
        }

        [MenuItem("Tools/Block Merge Puzzle/Trailer Studio (9:16)")]
        public static void ShowWindow()
        {
            TrailerStudioWindow win = GetWindow<TrailerStudioWindow>("Trailer Studio 9:16");
            win.minSize = new Vector2(460f, 680f);
            win.Show();
        }

        public static bool IsRecording => _recorderController != null && _recorderController.IsRecording();

        public static int SelectedShotIndex
        {
            get => Mathf.Clamp(EditorPrefs.GetInt(SelectedShotPrefKey, 0), 0, Shots.Length - 1);
            set => EditorPrefs.SetInt(SelectedShotPrefKey, Mathf.Clamp(value, 0, Shots.Length - 1));
        }

        public static bool IsTrailerModeEnabled => EditorPrefs.GetBool(TrailerHotkeysRuntime.TrailerModePrefKey, false);

        public static string GetOutputDirectory()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings", "TrailerClips"));
        }

        public static string[] ListRecordedClips()
        {
            string dir = GetOutputDirectory();
            if (!Directory.Exists(dir)) return Array.Empty<string>();
            string[] files = Directory.GetFiles(dir, "*.mp4", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            return files;
        }

        public static bool DeleteClipFile(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return false;
            string safeName = Path.GetFileName(fileName);
            if (!safeName.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)) return false;

            string dir = GetOutputDirectory();
            string fullPath = Path.GetFullPath(Path.Combine(dir, safeName));
            if (!fullPath.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) return false;

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                return true;
            }
            return false;
        }

        public static void EnableTrailerMode()
        {
            if (!EditorPrefs.GetBool(BackupActivePrefKey, false))
            {
                foreach (string key in BackupIntKeys)
                {
                    bool existed = PlayerPrefs.HasKey(key);
                    EditorPrefs.SetBool(BackupExistedPrefix + key, existed);
                    if (existed)
                    {
                        EditorPrefs.SetInt(BackupValuePrefix + key, PlayerPrefs.GetInt(key, 0));
                    }
                }
                EditorPrefs.SetBool(BackupActivePrefKey, true);
            }

            EditorPrefs.SetBool(TrailerHotkeysRuntime.TrailerModePrefKey, true);

            PlayerPrefs.SetInt("BMP_CurrentLevel", 20);
            PlayerPrefs.SetInt("BMP_TotalCoins", 9999);
            PlayerPrefs.SetInt("BMP_Lives", 5);
            PlayerPrefs.SetInt("BMP_BoosterFreeze", 99);
            PlayerPrefs.SetInt("BMP_BoosterMagnet", 99);
            PlayerPrefs.SetInt("BMP_BoosterWand", 99);
            PlayerPrefs.SetInt("BMP_FreezeTutorialSeen", 1);
            PlayerPrefs.SetInt("BMP_MagnetTutorialSeen", 1);
            PlayerPrefs.SetInt("BMP_WandTutorialSeen", 1);
            PlayerPrefs.Save();

            if (Application.isPlaying)
            {
                TrailerHotkeysRuntime.EnsureActiveIfEnabled();
                TrailerHotkeysRuntime.RefillTrailerResources(resetBoosterTutorials: false);
            }

            Debug.Log("[TrailerStudio] Trailer Mode ENABLED (save backed up, 20 levels unlocked, 99 boosters, 9999 coins).");
        }

        public static void RestoreOriginalSaveAndDisableTrailerMode()
        {
            if (IsRecording)
            {
                StopRecording();
            }

            if (EditorPrefs.GetBool(BackupActivePrefKey, false))
            {
                foreach (string key in BackupIntKeys)
                {
                    bool existed = EditorPrefs.GetBool(BackupExistedPrefix + key, false);
                    if (existed)
                    {
                        PlayerPrefs.SetInt(key, EditorPrefs.GetInt(BackupValuePrefix + key, 0));
                    }
                    else
                    {
                        PlayerPrefs.DeleteKey(key);
                    }
                    EditorPrefs.DeleteKey(BackupExistedPrefix + key);
                    EditorPrefs.DeleteKey(BackupValuePrefix + key);
                }
                EditorPrefs.DeleteKey(BackupActivePrefKey);
                PlayerPrefs.Save();
            }

            EditorPrefs.SetBool(TrailerHotkeysRuntime.TrailerModePrefKey, false);

            if (Application.isPlaying)
            {
                if (GameUI.Instance != null) GameUI.Instance.UpdateBoosterUnlockStates();
                if (HomeUI.Instance != null) HomeUI.Instance.RefreshHomeDisplay();
            }

            Debug.Log("[TrailerStudio] Restored original PlayerPrefs and DISABLED Trailer Mode.");
        }

        public static bool StartRecordingCurrentShot()
        {
            ShotPreset preset = Shots[SelectedShotIndex];
            return StartRecordingShot(preset.FilePrefix);
        }

        public static bool StartRecordingShot(string shotName)
        {
            if (string.IsNullOrWhiteSpace(shotName))
            {
                shotName = "TrailerClip";
            }

            if (IsRecording)
            {
                Debug.LogWarning("[TrailerStudio] Already recording.");
                return false;
            }

            if (!Application.isPlaying)
            {
                if (!IsTrailerModeEnabled)
                {
                    EnableTrailerMode();
                }
                _pendingShotToRecord = shotName;
                EditorApplication.isPlaying = true;
                Debug.Log($"[TrailerStudio] Entering Play Mode to record '{shotName}'...");
                return true;
            }

            string outputDir = GetOutputDirectory();
            Directory.CreateDirectory(outputDir);

            if (EditorPrefs.GetInt(SavedGameViewIndexPrefKey, -1) < 0)
            {
                int currentGvIdx = GetCurrentGameViewSizeIndex();
                if (currentGvIdx >= 0)
                {
                    EditorPrefs.SetInt(SavedGameViewIndexPrefKey, currentGvIdx);
                }
            }

            CleanupRecorderAssets();

            int takeNum = GetNextTakeNumber(outputDir, shotName);
            GetCurrentGameViewResolution(out int gvW, out int gvH);
            ComputeRecordingResolution(gvW, gvH, 3200, out int recW, out int recH);

            _controllerSettings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            _videoRecorder = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            _videoRecorder.name = $"Trailer MP4 ({recW}x{recH})";
            _videoRecorder.Enabled = true;
            _videoRecorder.ImageInputSettings = new GameViewInputSettings
            {
                OutputWidth = recW,
                OutputHeight = recH
            };
            _videoRecorder.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
            };
            _videoRecorder.CaptureAudio = true;
            if (_videoRecorder.AudioInputSettings != null)
            {
                _videoRecorder.AudioInputSettings.PreserveAudio = true;
            }
            _videoRecorder.Take = takeNum;
            _videoRecorder.OutputFile = outputDir.TrimEnd('\\', '/') + "/" + shotName + "_" + DefaultWildcard.Take;

            _controllerSettings.AddRecorderSettings(_videoRecorder);
            _controllerSettings.SetRecordModeToManual();
            _controllerSettings.FrameRate = 60.0f;
            _controllerSettings.FrameRatePlayback = FrameRatePlayback.Constant;
            _controllerSettings.CapFrameRate = true;
            _controllerSettings.ExitPlayMode = false;

            _recorderController = new RecorderController(_controllerSettings);
            _recorderController.PrepareRecording();
            bool started = _recorderController.StartRecording();
            if (started)
            {
                _activeShotName = shotName;
                _recordStartEditorTime = EditorApplication.timeSinceStartup;
                Debug.Log($"[TrailerStudio] RECORDING STARTED -> {shotName} (Take {takeNum}, {recW}x{recH} @ 60fps)");
            }
            else
            {
                Debug.LogError($"[TrailerStudio] Failed to start recording for '{shotName}'.");
                CleanupRecorderAssets();
            }

            RepaintOpenWindow();
            return started;
        }

        public static void StopRecording()
        {
            if (_recorderController != null)
            {
                if (_recorderController.IsRecording())
                {
                    _recorderController.StopRecording();
                    double dur = EditorApplication.timeSinceStartup - _recordStartEditorTime;
                    Debug.Log($"[TrailerStudio] RECORDING STOPPED -> {_activeShotName} ({dur:0.0}s). Saved in {GetOutputDirectory()}");
                }
                _recorderController = null;
            }

            _activeShotName = null;
            CleanupRecorderAssets();

            int savedGvIdx = EditorPrefs.GetInt(SavedGameViewIndexPrefKey, -1);
            if (savedGvIdx >= 0)
            {
                EditorPrefs.DeleteKey(SavedGameViewIndexPrefKey);
                EditorApplication.delayCall += () => SetGameViewSizeIndex(savedGvIdx);
            }

            RepaintOpenWindow();
        }

        [MenuItem("Tools/Block Merge Puzzle/Restore Game View (1440x3200)")]
        public static bool RestoreOriginalGameViewResolution()
        {
            const int targetWidth = 1440;
            const int targetHeight = 3200;

            try
            {
                var editorAsm = typeof(EditorWindow).Assembly;
                Type sizesType = editorAsm.GetType("UnityEditor.GameViewSizes");
                if (sizesType == null) return false;

                object instance = sizesType.BaseType?
                    .GetProperty("instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?
                    .GetValue(null, null);
                object currentGroup = sizesType.GetProperty("currentGroup")?.GetValue(instance, null);
                if (currentGroup == null) return false;

                Type groupType = currentGroup.GetType();
                var getTotalCount = groupType.GetMethod("GetTotalCount");
                var getGameViewSize = groupType.GetMethod("GetGameViewSize");
                if (getTotalCount == null || getGameViewSize == null) return false;

                int total = (int)getTotalCount.Invoke(currentGroup, null);
                int matchIdx = -1;
                for (int i = 0; i < total; i++)
                {
                    object sz = getGameViewSize.Invoke(currentGroup, new object[] { i });
                    if (sz == null) continue;
                    Type szType = sz.GetType();
                    int w = (int)(szType.GetProperty("width")?.GetValue(sz, null) ?? -1);
                    int h = (int)(szType.GetProperty("height")?.GetValue(sz, null) ?? -1);
                    if (w == targetWidth && h == targetHeight)
                    {
                        matchIdx = i;
                        break;
                    }
                }

                if (matchIdx < 0)
                {
                    Type gvSizeType = editorAsm.GetType("UnityEditor.GameViewSize");
                    Type gvSizeTypeEnum = editorAsm.GetType("UnityEditor.GameViewSizeType");
                    var addCustomSize = groupType.GetMethod("AddCustomSize");
                    if (gvSizeType != null && gvSizeTypeEnum != null && addCustomSize != null)
                    {
                        object fixedEnum = Enum.ToObject(gvSizeTypeEnum, 1); // FixedResolution
                        object customSize = Activator.CreateInstance(gvSizeType, fixedEnum, targetWidth, targetHeight, "1440x3200 Portrait");
                        addCustomSize.Invoke(currentGroup, new object[] { customSize });
                        matchIdx = (int)getTotalCount.Invoke(currentGroup, null) - 1;
                    }
                }

                if (matchIdx >= 0 && SetGameViewSizeIndex(matchIdx))
                {
                    EditorPrefs.DeleteKey(SavedGameViewIndexPrefKey);
                    Debug.Log($"[TrailerStudio] Restored Game View resolution to {targetWidth}x{targetHeight} (index {matchIdx}).");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TrailerStudio] Could not restore Game View resolution automatically: {ex.Message}");
            }

            return false;
        }

        private static void GetCurrentGameViewResolution(out int width, out int height)
        {
            width = 1440;
            height = 3200;

            try
            {
                int idx = GetCurrentGameViewSizeIndex();
                if (idx < 0) return;

                var editorAsm = typeof(EditorWindow).Assembly;
                Type sizesType = editorAsm.GetType("UnityEditor.GameViewSizes");
                if (sizesType == null) return;

                object instance = sizesType.BaseType?
                    .GetProperty("instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?
                    .GetValue(null, null);
                object currentGroup = sizesType.GetProperty("currentGroup")?.GetValue(instance, null);
                if (currentGroup == null) return;

                Type groupType = currentGroup.GetType();
                int total = (int)(groupType.GetMethod("GetTotalCount")?.Invoke(currentGroup, null) ?? 0);
                if (idx >= total) return;

                object sz = groupType.GetMethod("GetGameViewSize")?.Invoke(currentGroup, new object[] { idx });
                if (sz == null) return;

                Type szType = sz.GetType();
                int w = (int)(szType.GetProperty("width")?.GetValue(sz, null) ?? 0);
                int h = (int)(szType.GetProperty("height")?.GetValue(sz, null) ?? 0);
                if (w > 0 && h > 0)
                {
                    width = w;
                    height = h;
                }
            }
            catch
            {
                width = 1440;
                height = 3200;
            }
        }

        private static void ComputeRecordingResolution(int srcWidth, int srcHeight, int maxHeight, out int outWidth, out int outHeight)
        {
            if (srcWidth <= 0 || srcHeight <= 0)
            {
                srcWidth = 1440;
                srcHeight = 3200;
            }

            if (srcHeight <= maxHeight)
            {
                outWidth = Mathf.Max(2, Mathf.RoundToInt(srcWidth / 2f) * 2);
                outHeight = Mathf.Max(2, Mathf.RoundToInt(srcHeight / 2f) * 2);
                return;
            }

            outHeight = Mathf.Max(2, Mathf.RoundToInt(maxHeight / 2f) * 2);
            float ratio = outHeight / (float)srcHeight;
            outWidth = Mathf.Max(2, Mathf.RoundToInt((srcWidth * ratio) / 2f) * 2);
        }

        private static int GetCurrentGameViewSizeIndex()
        {
            try
            {
                Type gvType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                if (gvType == null) return -1;

                UnityEngine.Object[] gvs = Resources.FindObjectsOfTypeAll(gvType);
                if (gvs == null || gvs.Length == 0) return -1;

                var selProp = gvType.GetProperty("selectedSizeIndex",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                return selProp != null ? (int)selProp.GetValue(gvs[0], null) : -1;
            }
            catch
            {
                return -1;
            }
        }

        private static bool SetGameViewSizeIndex(int index)
        {
            if (index < 0) return false;

            try
            {
                Type gvType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                if (gvType == null) return false;

                UnityEngine.Object[] gvs = Resources.FindObjectsOfTypeAll(gvType);
                if (gvs == null || gvs.Length == 0) return false;

                var cbMethod = gvType.GetMethod("SizeSelectionCallback",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var selProp = gvType.GetProperty("selectedSizeIndex",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                bool updated = false;
                foreach (UnityEngine.Object obj in gvs)
                {
                    EditorWindow gv = obj as EditorWindow;
                    if (gv == null) continue;

                    if (cbMethod != null)
                    {
                        cbMethod.Invoke(gv, new object[] { index, null });
                        updated = true;
                    }
                    else if (selProp != null && selProp.CanWrite)
                    {
                        selProp.SetValue(gv, index, null);
                        updated = true;
                    }

                    gv.Repaint();
                }

                return updated;
            }
            catch
            {
                return false;
            }
        }

        private static void CleanupRecorderAssets()
        {
            if (_videoRecorder != null)
            {
                DestroyImmediate(_videoRecorder);
                _videoRecorder = null;
            }
            if (_controllerSettings != null)
            {
                DestroyImmediate(_controllerSettings);
                _controllerSettings = null;
            }
        }

        private static int GetNextTakeNumber(string outputDir, string shotPrefix)
        {
            if (!Directory.Exists(outputDir)) return 1;
            int maxTake = 0;
            string search = shotPrefix + "_*.mp4";
            foreach (string file in Directory.GetFiles(outputDir, search, SearchOption.TopDirectoryOnly))
            {
                string nameNoExt = Path.GetFileNameWithoutExtension(file);
                if (nameNoExt.Length > shotPrefix.Length + 1)
                {
                    string tail = nameNoExt.Substring(shotPrefix.Length + 1);
                    if (int.TryParse(tail, out int parsed) && parsed > maxTake)
                    {
                        maxTake = parsed;
                    }
                }
            }
            return maxTake + 1;
        }

        private static void HandleToggleRecordingRequested()
        {
            if (IsRecording) StopRecording();
            else StartRecordingCurrentShot();
        }

        private static void HandleNextShotRequested()
        {
            int next = (SelectedShotIndex + 1) % Shots.Length;
            SelectedShotIndex = next;
            OpenSceneForShot(Shots[next]);
            RepaintOpenWindow();
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && !string.IsNullOrEmpty(_pendingShotToRecord))
            {
                string shot = _pendingShotToRecord;
                _pendingShotToRecord = null;
                EditorApplication.delayCall += () =>
                {
                    if (Application.isPlaying)
                    {
                        StartRecordingShot(shot);
                    }
                };
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                _pendingShotToRecord = null;
                if (IsRecording)
                {
                    StopRecording();
                }
            }
            RepaintOpenWindow();
        }

        private static void HandleEditorUpdate()
        {
            if (!IsRecording) return;
            double now = EditorApplication.timeSinceStartup;
            if (now - _lastWindowRepaintTime >= 0.2)
            {
                _lastWindowRepaintTime = now;
                RepaintOpenWindow();
            }
        }

        private static void RepaintOpenWindow()
        {
            if (HasOpenInstances<TrailerStudioWindow>())
            {
                GetWindow<TrailerStudioWindow>(false, "Trailer Studio 9:16", false).Repaint();
            }
        }

        private static void OpenSceneForShot(ShotPreset shot)
        {
            if (Application.isPlaying)
            {
                TrailerHotkeysRuntime.LoadSceneForTrailer(shot.SceneName, shot.ResetIceIntro);
            }
            else
            {
                if (shot.ResetIceIntro)
                {
                    PlayerPrefs.SetInt("BMP_IceBlocksIntroSeen", 0);
                    PlayerPrefs.Save();
                }
                string scenePath = $"Assets/Scenes/{shot.SceneName}.unity";
                if (File.Exists(scenePath))
                {
                    if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    {
                        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    }
                }
                else
                {
                    Debug.LogWarning($"[TrailerStudio] Scene not found at {scenePath}");
                }
            }
        }

        private void OnGUI()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            GUILayout.Space(6f);

            DrawHeaderAndModeBanner();
            GUILayout.Space(8f);
            DrawRecordingControls();
            GUILayout.Space(8f);
            DrawShotList();
            GUILayout.Space(8f);
            DrawQuickPlayTriggers();
            GUILayout.Space(8f);
            DrawHotkeysCheatSheet();
            GUILayout.Space(8f);
            DrawRecordedClipsList();

            GUILayout.Space(12f);
            EditorGUILayout.EndScrollView();

            if (Event.current != null && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F9)
            {
                HandleToggleRecordingRequested();
                Event.current.Use();
            }
        }

        private void DrawHeaderAndModeBanner()
        {
            GetCurrentGameViewResolution(out int gvW, out int gvH);
            ComputeRecordingResolution(gvW, gvH, 3200, out int recW, out int recH);
            EditorGUILayout.LabelField($"MERGE BLOCK OUT - TRAILER STUDIO (Theo tỉ lệ Game View: {recW}x{recH} @ 60fps MP4)", EditorStyles.boldLabel);

            bool trailerOn = IsTrailerModeEnabled;
            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = trailerOn ? new Color(0.55f, 0.95f, 0.65f) : new Color(1f, 0.85f, 0.55f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.backgroundColor = prevBg;

            EditorGUILayout.LabelField(
                trailerOn
                    ? "Trạng thái: TRAILER MODE ĐANG BẬT (Mở khóa 20 Level, 9999 Xu, 99 Booster, phím tắt F1-F9)"
                    : "Trạng thái: TẮT (Bật Trailer Mode để mở full đồ quay trailer mà không mất save gốc)",
                EditorStyles.wordWrappedLabel);

            EditorGUILayout.BeginHorizontal();
            if (!trailerOn)
            {
                if (GUILayout.Button("Bật Trailer Mode (Backup Save Gốc)", GUILayout.Height(28f)))
                {
                    EnableTrailerMode();
                }
            }
            else
            {
                if (GUILayout.Button("Nạp lại 99 Booster & 9999 Xu (F8)", GUILayout.Height(26f)))
                {
                    TrailerHotkeysRuntime.RefillTrailerResources(resetBoosterTutorials: false);
                }
                if (GUILayout.Button("Khôi phục Save Gốc & Tắt Mode", GUILayout.Height(26f)))
                {
                    RestoreOriginalSaveAndDisableTrailerMode();
                }
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawRecordingControls()
        {
            bool recording = IsRecording;
            ShotPreset selected = Shots[SelectedShotIndex];

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"Shot đang chọn: {selected.Title} ({selected.SceneName}, {selected.DurationHint})", EditorStyles.boldLabel);

            if (recording)
            {
                double elapsed = EditorApplication.timeSinceStartup - _recordStartEditorTime;
                Color oldBg = GUI.backgroundColor;
                GUI.backgroundColor = new Color(1f, 0.42f, 0.42f);
                if (GUILayout.Button($"● ĐANG QUAY [{_activeShotName}] ({elapsed:0.0}s) — BẤM ĐỂ DỪNG (F9)", GUILayout.Height(36f)))
                {
                    StopRecording();
                }
                GUI.backgroundColor = oldBg;
            }
            else
            {
                Color oldBg = GUI.backgroundColor;
                GUI.backgroundColor = new Color(0.48f, 0.85f, 1f);
                string label = Application.isPlaying
                    ? $"● BẮT ĐẦU QUAY SHOT NÀY (F9) -> {selected.FilePrefix}"
                    : $"▶ VÀO PLAY MODE & QUAY SHOT NÀY -> {selected.FilePrefix}";
                if (GUILayout.Button(label, GUILayout.Height(36f)))
                {
                    StartRecordingCurrentShot();
                }
                GUI.backgroundColor = oldBg;
            }
            GUILayout.Space(4f);
            if (GUILayout.Button("Khôi phục Game View gốc (1440x3200)", GUILayout.Height(24f)))
            {
                RestoreOriginalGameViewResolution();
            }
            EditorGUILayout.EndVertical();
        }

        private void DrawShotList()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Kịch bản 8 Shot Trailer Ngắn (~40 giây)", EditorStyles.boldLabel);

            int currentIdx = SelectedShotIndex;
            for (int i = 0; i < Shots.Length; i++)
            {
                ShotPreset shot = Shots[i];
                bool isSel = (i == currentIdx);

                Color oldBg = GUI.backgroundColor;
                if (isSel) GUI.backgroundColor = new Color(0.75f, 0.90f, 1f);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                GUI.backgroundColor = oldBg;

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Toggle(isSel, $"{shot.Title}  [{shot.DurationHint}]", EditorStyles.radioButton) && !isSel)
                {
                    SelectedShotIndex = i;
                }
                if (GUILayout.Button("Mở Scene", GUILayout.Width(86f)))
                {
                    SelectedShotIndex = i;
                    OpenSceneForShot(shot);
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.LabelField($"   Scene: {shot.SceneName} — {shot.Notes}", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawQuickPlayTriggers()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Kích hoạt nhanh trong Play Mode (không dính UI thừa)", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Victory (Shift+V)")) TrailerHotkeysRuntime.TriggerVictoryPopup();
                if (GUILayout.Button("Time Out (Shift+T)")) TrailerHotkeysRuntime.TriggerTimeOutPopup();
                if (GUILayout.Button("Failed (Shift+F)")) TrailerHotkeysRuntime.TriggerLevelFailedPopup();
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Shop/Home/Pause (Shift+S)")) TrailerHotkeysRuntime.CycleHomeTabOrTogglePause();
                if (GUILayout.Button("Settings (Shift+G)")) TrailerHotkeysRuntime.ToggleHomeSettings();
                EditorGUILayout.EndHorizontal();
            }

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Hãy bấm Play (hoặc bấm nút Quay màu xanh ở trên) để dùng các nút kích hoạt & phím tắt.", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawHotkeysCheatSheet()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Phím tắt khi đang chạy Play Mode (click vào Game View để nhận phím)", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "• F9: Bắt đầu / Dừng quay MP4 (Shot đang chọn)     • F10: Chuyển sang Shot tiếp theo\n" +
                "• F1: LoadingScene     • F2: HomeScene     • F3: Level 1 (Core)     • F4: Level 6 (Ice Blocks)\n" +
                "• F5: Level 10 (Super Hard!)     • F6: Level 16 (Full 3 Booster)     • F7: Level 5 (Hard!)     • F8: Nạp 99 Booster\n" +
                "• F11: Level 14 (Tạo hình đẹp)     • F12: Level 9 (Luật Merge đa hình)\n" +
                "• Shift+V: Victory!     • Shift+T: Time Out! (+20s)     • Shift+F: Level Failed\n" +
                "• Shift+S: Đổi tab Shop/Home/Collection (hoặc Pause)     • Shift+G: Mở/Đóng Settings (HomeScene)",
                EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndVertical();
        }

        private void DrawRecordedClipsList()
        {
            string outDir = GetOutputDirectory();
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Clip đã quay (Recordings/TrailerClips)", EditorStyles.boldLabel);
            if (GUILayout.Button("Mở thư mục", GUILayout.Width(100f)))
            {
                Directory.CreateDirectory(outDir);
                EditorUtility.RevealInFinder(outDir);
            }
            EditorGUILayout.EndHorizontal();

            string[] clips = ListRecordedClips();
            if (clips.Length == 0)
            {
                EditorGUILayout.LabelField("Chưa có clip nào. Chọn Shot rồi nhấn F9 trong Play Mode để quay.", EditorStyles.miniLabel);
            }
            else
            {
                foreach (string fullPath in clips)
                {
                    FileInfo info = new FileInfo(fullPath);
                    double mb = info.Length / (1024.0 * 1024.0);
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"{info.Name}  ({mb:0.00} MB)", EditorStyles.miniLabel);
                    if (GUILayout.Button("Xóa", GUILayout.Width(48f)))
                    {
                        DeleteClipFile(info.Name);
                        GUIUtility.ExitGUI();
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }
            EditorGUILayout.EndVertical();
        }
    }
}
