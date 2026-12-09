using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HareAndTortoise
{
    // 설정 창 슬라이더를 GameSettings 값과 연결한다. 창이 열릴 때마다 저장된 값을 다시 읽어 온다.
    public class SettingsPanel : MonoBehaviour
    {
        [Header("Mouse")]
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text sensitivityText;

        [Header("Volume")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private TMP_Text masterVolumeText;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private TMP_Text musicVolumeText;
        [SerializeField] private Slider effectsVolumeSlider;
        [SerializeField] private TMP_Text effectsVolumeText;

        private void Awake()
        {
            // 감도 범위는 GameSettings 한곳에서만 정한다.
            sensitivitySlider.minValue = GameSettings.MinSensitivity;
            sensitivitySlider.maxValue = GameSettings.MaxSensitivity;

            sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
            masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
            musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            effectsVolumeSlider.onValueChanged.AddListener(OnEffectsVolumeChanged);
        }

        // 창이 켜질 때마다 저장된 값으로 슬라이더와 글자를 맞춘다.
        private void OnEnable()
        {
            sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            effectsVolumeSlider.SetValueWithoutNotify(GameSettings.EffectsVolume);

            ShowSensitivity(GameSettings.MouseSensitivity);
            ShowVolume(masterVolumeText, GameSettings.MasterVolume);
            ShowVolume(musicVolumeText, GameSettings.MusicVolume);
            ShowVolume(effectsVolumeText, GameSettings.EffectsVolume);
        }

        private void OnSensitivityChanged(float value)
        {
            GameSettings.MouseSensitivity = value;
            ShowSensitivity(value);
        }

        private void OnMasterVolumeChanged(float value)
        {
            GameSettings.MasterVolume = value;
            ShowVolume(masterVolumeText, value);
        }

        private void OnMusicVolumeChanged(float value)
        {
            GameSettings.MusicVolume = value;
            ShowVolume(musicVolumeText, value);
        }

        private void OnEffectsVolumeChanged(float value)
        {
            GameSettings.EffectsVolume = value;
            ShowVolume(effectsVolumeText, value);
        }

        private void ShowSensitivity(float value)
        {
            sensitivityText.text = value.ToString("0.0");
        }

        private static void ShowVolume(TMP_Text text, float value)
        {
            text.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }
    }
}
