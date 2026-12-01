using System;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// Player settings persisted with PlayerPrefs. Loaded automatically before the first scene.
    /// Audio volumes are read by AudioManager; mouse settings by PlayerController.
    /// </summary>
    public static class GameSettings
    {
        const string KMaster = "CH_MasterVolume";
        const string KMusic = "CH_MusicVolume";
        const string KSfx = "CH_SfxVolume";
        const string KSens = "CH_MouseSensitivity";
        const string KInvert = "CH_InvertY";
        const string KQuality = "CH_Quality";
        const string KFullscreen = "CH_Fullscreen";

        public static float MasterVolume { get; private set; } = 0.8f;
        public static float MusicVolume { get; private set; } = 0.5f;
        public static float SfxVolume { get; private set; } = 0.8f;
        public static float MouseSensitivity { get; private set; } = 1f;
        public static bool InvertY { get; private set; }
        public static int QualityLevel { get; private set; } = -1;
        public static bool Fullscreen { get; private set; } = true;

        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3f;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            Load();
            Apply();
        }

        public static void Load()
        {
            MasterVolume = PlayerPrefs.GetFloat(KMaster, 0.8f);
            MusicVolume = PlayerPrefs.GetFloat(KMusic, 0.5f);
            SfxVolume = PlayerPrefs.GetFloat(KSfx, 0.8f);
            MouseSensitivity = PlayerPrefs.GetFloat(KSens, 1f);
            InvertY = PlayerPrefs.GetInt(KInvert, 0) == 1;
            QualityLevel = PlayerPrefs.GetInt(KQuality, QualitySettings.GetQualityLevel());
            Fullscreen = PlayerPrefs.GetInt(KFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(KMaster, MasterVolume);
            PlayerPrefs.SetFloat(KMusic, MusicVolume);
            PlayerPrefs.SetFloat(KSfx, SfxVolume);
            PlayerPrefs.SetFloat(KSens, MouseSensitivity);
            PlayerPrefs.SetInt(KInvert, InvertY ? 1 : 0);
            PlayerPrefs.SetInt(KQuality, QualityLevel);
            PlayerPrefs.SetInt(KFullscreen, Fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
            int q = Mathf.Clamp(QualityLevel, 0, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != q) QualitySettings.SetQualityLevel(q, true);
            if (!Application.isEditor)
            {
                var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                if (Screen.fullScreenMode != mode) Screen.fullScreenMode = mode;
            }
            Changed?.Invoke();
        }

        public static void SetMasterVolume(float v) { MasterVolume = Mathf.Clamp01(v); Commit(); }
        public static void SetMusicVolume(float v) { MusicVolume = Mathf.Clamp01(v); Commit(); }
        public static void SetSfxVolume(float v) { SfxVolume = Mathf.Clamp01(v); Commit(); }
        public static void SetMouseSensitivity(float v) { MouseSensitivity = Mathf.Clamp(v, MinSensitivity, MaxSensitivity); Commit(); }
        public static void SetInvertY(bool v) { InvertY = v; Commit(); }
        public static void SetQualityLevel(int v) { QualityLevel = Mathf.Clamp(v, 0, QualitySettings.names.Length - 1); Commit(); }
        public static void SetFullscreen(bool v) { Fullscreen = v; Commit(); }

        static void Commit()
        {
            Save();
            Apply();
        }
    }
}
