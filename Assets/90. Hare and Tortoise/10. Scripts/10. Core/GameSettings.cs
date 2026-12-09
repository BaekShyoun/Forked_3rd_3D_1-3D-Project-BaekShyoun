using UnityEngine;

namespace HareAndTortoise
{
    // 스테이지와 관계 없는 설정을 저장
    public static class GameSettings
    {
        private const string Key = "HareAndTortoise.Settings.";
        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3.0f;

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(Key + "MouseSensitivity", 1f);
            set => 
                PlayerPrefs.SetFloat(Key + "MouseSensitivity", 
                    Mathf.Clamp(value, MinSensitivity, MaxSensitivity));
        }
        
        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(Key + "MasterVolume", 1f);
            set => 
                PlayerPrefs.SetFloat(Key + "MasterVolume", 
                    Mathf.Clamp01(value));
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(Key + "MusicVolume", 1f);
            set => 
                PlayerPrefs.SetFloat(Key + "MusicVolume", 
                    Mathf.Clamp01(value));
        }

        public static float EffectsVolume
        {
            get => PlayerPrefs.GetFloat(Key + "EffectsVolume", 1f);
            set => 
                PlayerPrefs.SetFloat(Key + "EffectsVolume", 
                    Mathf.Clamp01(value));
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }
    }
}