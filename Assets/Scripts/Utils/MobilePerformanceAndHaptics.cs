using UnityEngine;

namespace BlockMergePuzzle.Utils
{
    public static class MobilePerformanceBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureRuntimePerformance()
        {
            QualitySettings.vSyncCount = 0;

#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;
#elif UNITY_ANDROID || UNITY_IOS
            double hz = Screen.currentResolution.refreshRateRatio.value;
            int targetFps = hz >= 110.0 ? 120 : (hz >= 85.0 ? 90 : 60);
            Application.targetFrameRate = targetFps;
#else
            Application.targetFrameRate = 120;
#endif

            Input.multiTouchEnabled = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

#if UNITY_ANDROID && !UNITY_EDITOR
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
#endif
        }
    }

    public static class HapticFeedback
    {
        private const string PrefAudioMutedKey = "BMP_AudioMuted";
        private const float MinCooldown = 0.025f;
        private static float _lastHapticTime = -10f;

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static AndroidJavaClass _vibrationEffectClass;
        private static int _sdkInt = -1;
        private static bool _initialized = false;
        private static bool _hasVibrator = false;
#endif

        public static void LightTick() => Vibrate(10, 45);
        public static void MediumImpact() => Vibrate(18, 110);
        public static void HeavyImpact() => Vibrate(28, 170);
        public static void ErrorBump() => Vibrate(14, 85);

        private static void Vibrate(long ms, int amplitude)
        {
            if (PlayerPrefs.GetInt(PrefAudioMutedKey, 0) == 1) return;

            float now = Time.unscaledTime;
            if (now - _lastHapticTime < MinCooldown) return;
            _lastHapticTime = now;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                EnsureAndroidVibrator();
                if (!_hasVibrator || _vibrator == null) return;

                if (_sdkInt >= 26 && _vibrationEffectClass != null)
                {
                    using (AndroidJavaObject effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>(
                        "createOneShot", ms, Mathf.Clamp(amplitude, 1, 255)))
                    {
                        if (effect != null)
                        {
                            _vibrator.Call("vibrate", effect);
                        }
                    }
                }
                else
                {
                    _vibrator.Call("vibrate", ms);
                }
            }
            catch
            {
                // Ignore on emulators or devices without vibrator support
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void EnsureAndroidVibrator()
        {
            if (_initialized) return;
            _initialized = true;

            try
            {
                using (AndroidJavaClass versionClass = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    _sdkInt = versionClass.GetStatic<int>("SDK_INT");
                }

                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity != null)
                    {
                        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                        if (_vibrator != null)
                        {
                            _hasVibrator = _vibrator.Call<bool>("hasVibrator");
                        }
                    }
                }

                if (_sdkInt >= 26)
                {
                    _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                }
            }
            catch
            {
                _hasVibrator = false;
                _vibrator = null;
            }
        }

        // Kept solely so Unity's Android manifest merger adds android.permission.VIBRATE automatically
        [System.Diagnostics.Conditional("UNITY_ANDROID_NEVER_DEFINED")]
        private static void EnsureVibratePermissionForManifest()
        {
            Handheld.Vibrate();
        }
#endif
    }
}
