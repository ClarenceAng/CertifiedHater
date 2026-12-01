using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>Settings screen shared by the main menu and pause menu. Saves to PlayerPrefs on every change.</summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] Slider masterSlider;
        [SerializeField] Slider musicSlider;
        [SerializeField] Slider sfxSlider;
        [SerializeField] Slider sensitivitySlider;
        [SerializeField] TMP_Text masterValue;
        [SerializeField] TMP_Text musicValue;
        [SerializeField] TMP_Text sfxValue;
        [SerializeField] TMP_Text sensitivityValue;
        [SerializeField] OptionSelector invertYSelector;
        [SerializeField] OptionSelector qualitySelector;
        [SerializeField] OptionSelector fullscreenSelector;
        [SerializeField] Button backButton;

        static readonly string[] OffOn = { "OFF", "ON" };
        static readonly string[] WindowModes = { "WINDOWED", "FULLSCREEN" };

        Action onClosed;
        bool syncing;

        public bool IsOpen => root.activeSelf;

        void Awake()
        {
            masterSlider.onValueChanged.AddListener(v => { if (!syncing) GameSettings.SetMasterVolume(v); UpdateLabels(); });
            musicSlider.onValueChanged.AddListener(v => { if (!syncing) GameSettings.SetMusicVolume(v); UpdateLabels(); });
            sfxSlider.onValueChanged.AddListener(v => { if (!syncing) GameSettings.SetSfxVolume(v); UpdateLabels(); });
            sensitivitySlider.onValueChanged.AddListener(v => { if (!syncing) GameSettings.SetMouseSensitivity(v); UpdateLabels(); });
            invertYSelector.OnChanged += i => GameSettings.SetInvertY(i == 1);
            qualitySelector.OnChanged += i => GameSettings.SetQualityLevel(i);
            fullscreenSelector.OnChanged += i => GameSettings.SetFullscreen(i == 1);
            backButton.onClick.AddListener(Close);
            root.SetActive(false);
        }

        public void Open(Action closed = null)
        {
            onClosed = closed;
            Sync();
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            AudioManager.PlayUI(SfxId.UIBack);
            var cb = onClosed;
            onClosed = null;
            cb?.Invoke();
        }

        void Sync()
        {
            syncing = true;
            sensitivitySlider.minValue = GameSettings.MinSensitivity;
            sensitivitySlider.maxValue = GameSettings.MaxSensitivity;
            masterSlider.value = GameSettings.MasterVolume;
            musicSlider.value = GameSettings.MusicVolume;
            sfxSlider.value = GameSettings.SfxVolume;
            sensitivitySlider.value = GameSettings.MouseSensitivity;
            invertYSelector.SetOptions(OffOn, GameSettings.InvertY ? 1 : 0);
            qualitySelector.SetOptions(QualitySettings.names, Mathf.Clamp(GameSettings.QualityLevel, 0, QualitySettings.names.Length - 1));
            fullscreenSelector.SetOptions(WindowModes, GameSettings.Fullscreen ? 1 : 0);
            syncing = false;
            UpdateLabels();
        }

        void UpdateLabels()
        {
            masterValue.text = Mathf.RoundToInt(masterSlider.value * 100f) + "%";
            musicValue.text = Mathf.RoundToInt(musicSlider.value * 100f) + "%";
            sfxValue.text = Mathf.RoundToInt(sfxSlider.value * 100f) + "%";
            sensitivityValue.text = sensitivitySlider.value.ToString("0.0") + "x";
        }
    }
}
