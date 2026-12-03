#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using BlockMergePuzzle.UI;

namespace BlockMergePuzzle.Debugging
{
    /// <summary>
    /// Editor-only Play-Mode hotkey helper for capturing clean 9:16 trailer footage.
    /// Draws no on-screen UI so Game View recordings remain completely unobstructed.
    /// </summary>
    public sealed class TrailerHotkeysRuntime : MonoBehaviour
    {
        public const string TrailerModePrefKey = "BMP_TrailerModeEnabled";

        public static event Action OnToggleRecordingRequested;
        public static event Action OnNextShotRequested;

        private static TrailerHotkeysRuntime _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            EnsureActiveIfEnabled();
        }

        public static void EnsureActiveIfEnabled()
        {
            if (!Application.isPlaying) return;
            if (!EditorPrefs.GetBool(TrailerModePrefKey, false)) return;

            if (_instance == null)
            {
                GameObject go = new GameObject("[TrailerHotkeysRuntime]");
                go.hideFlags = HideFlags.HideInHierarchy;
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<TrailerHotkeysRuntime>();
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
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (!EditorPrefs.GetBool(TrailerModePrefKey, false)) return;

            if (Input.GetKeyDown(KeyCode.F9))
            {
                OnToggleRecordingRequested?.Invoke();
                return;
            }

            if (Input.GetKeyDown(KeyCode.F10))
            {
                OnNextShotRequested?.Invoke();
                return;
            }

            if (Input.GetKeyDown(KeyCode.F1))
            {
                LoadSceneForTrailer("LoadingScene");
            }
            else if (Input.GetKeyDown(KeyCode.F2))
            {
                LoadSceneForTrailer("HomeScene");
            }
            else if (Input.GetKeyDown(KeyCode.F3))
            {
                LoadSceneForTrailer("Level1");
            }
            else if (Input.GetKeyDown(KeyCode.F4))
            {
                LoadSceneForTrailer("Level6", resetIceIntro: true);
            }
            else if (Input.GetKeyDown(KeyCode.F5))
            {
                LoadSceneForTrailer("Level10");
            }
            else if (Input.GetKeyDown(KeyCode.F6))
            {
                RefillTrailerResources(resetBoosterTutorials: false);
                LoadSceneForTrailer("Level16");
            }
            else if (Input.GetKeyDown(KeyCode.F7))
            {
                LoadSceneForTrailer("Level5");
            }
            else if (Input.GetKeyDown(KeyCode.F8))
            {
                RefillTrailerResources(resetBoosterTutorials: false);
            }
            else if (Input.GetKeyDown(KeyCode.F11))
            {
                LoadSceneForTrailer("Level14");
            }
            else if (Input.GetKeyDown(KeyCode.F12))
            {
                LoadSceneForTrailer("Level9");
            }

            bool shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (!shiftHeld) return;

            if (Input.GetKeyDown(KeyCode.V))
            {
                TriggerVictoryPopup();
            }
            else if (Input.GetKeyDown(KeyCode.T))
            {
                TriggerTimeOutPopup();
            }
            else if (Input.GetKeyDown(KeyCode.F))
            {
                TriggerLevelFailedPopup();
            }
            else if (Input.GetKeyDown(KeyCode.S))
            {
                CycleHomeTabOrTogglePause();
            }
            else if (Input.GetKeyDown(KeyCode.G))
            {
                ToggleHomeSettings();
            }
        }

        public static void LoadSceneForTrailer(string sceneName, bool resetIceIntro = false)
        {
            if (string.IsNullOrEmpty(sceneName)) return;

            if (resetIceIntro)
            {
                PlayerPrefs.SetInt("BMP_IceBlocksIntroSeen", 0);
                PlayerPrefs.Save();
            }

            Debug.Log($"[TrailerStudio] Loading scene: {sceneName}");
            if (Application.isPlaying)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(sceneName);
            }
        }

        public static void RefillTrailerResources(bool resetBoosterTutorials = false)
        {
            PlayerPrefs.SetInt("BMP_TotalCoins", 9999);
            PlayerPrefs.SetInt("BMP_Lives", 5);
            PlayerPrefs.SetInt("BMP_BoosterFreeze", 99);
            PlayerPrefs.SetInt("BMP_BoosterMagnet", 99);
            PlayerPrefs.SetInt("BMP_BoosterWand", 99);

            if (resetBoosterTutorials)
            {
                PlayerPrefs.SetInt("BMP_FreezeTutorialSeen", 0);
                PlayerPrefs.SetInt("BMP_MagnetTutorialSeen", 0);
                PlayerPrefs.SetInt("BMP_WandTutorialSeen", 0);
            }

            PlayerPrefs.Save();

            if (GameUI.Instance != null)
            {
                GameUI.Instance.UpdateBoosterUnlockStates();
            }

            if (HomeUI.Instance != null)
            {
                HomeUI.Instance.RefreshHomeDisplay();
            }

            Debug.Log("[TrailerStudio] Refilled trailer resources (9999 Coins, 5 Lives, 99 Boosters).");
        }

        public static void TriggerVictoryPopup()
        {
            if (GameUI.Instance == null)
            {
                Debug.LogWarning("[TrailerStudio] GameUI.Instance is null (open a gameplay level first).");
                return;
            }
            GameUI.Instance.ShowVictoryPopup();
            Debug.Log("[TrailerStudio] Triggered Victory Popup.");
        }

        public static void TriggerTimeOutPopup()
        {
            if (GameUI.Instance == null)
            {
                Debug.LogWarning("[TrailerStudio] GameUI.Instance is null (open a gameplay level first).");
                return;
            }
            GameUI.Instance.ShowTimeOutPopup();
            Debug.Log("[TrailerStudio] Triggered Time Out Popup.");
        }

        public static void TriggerLevelFailedPopup()
        {
            if (GameUI.Instance == null)
            {
                Debug.LogWarning("[TrailerStudio] GameUI.Instance is null (open a gameplay level first).");
                return;
            }
            GameUI.Instance.SetTimeOutPreviewActive(true, true);
            Debug.Log("[TrailerStudio] Triggered Level Failed Popup.");
        }

        public static void CycleHomeTabOrTogglePause()
        {
            if (HomeUI.Instance != null)
            {
                Transform shopTr = HomeUI.Instance.transform.Find("ShopPanel");
                Transform collTr = HomeUI.Instance.transform.Find("CollectionPanel");
                bool isShop = shopTr != null && shopTr.gameObject.activeSelf;
                bool isCollection = collTr != null && collTr.gameObject.activeSelf;

                // Cycle Home (1) -> Shop (0) -> Collection (2) -> Home (1)
                int nextTab = !isShop && !isCollection ? 0 : (isShop ? 2 : 1);
                HomeUI.Instance.SetActiveTab(nextTab, true);
                Debug.Log($"[TrailerStudio] Switched Home tab -> {nextTab}");
                return;
            }

            if (GameUI.Instance != null)
            {
                GameUI.Instance.TogglePause();
                Debug.Log("[TrailerStudio] Toggled Pause Menu.");
            }
        }

        public static void ToggleHomeSettings()
        {
            if (HomeUI.Instance == null)
            {
                Debug.LogWarning("[TrailerStudio] HomeUI.Instance is null (open HomeScene first).");
                return;
            }

            Transform settingsTr = HomeUI.Instance.transform.Find("SettingsPanel");
            bool nextOpen = settingsTr == null || !settingsTr.gameObject.activeSelf;
            HomeUI.Instance.SetSettingsOpen(nextOpen);
            Debug.Log($"[TrailerStudio] Home Settings -> {(nextOpen ? "Open" : "Closed")}");
        }
    }
}
#endif
