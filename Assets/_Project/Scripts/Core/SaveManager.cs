using UnityEngine;

namespace Istanbul1
{
    /// PlayerPrefs tabanlı kayıt: hikaye aşaması, ses ve grafik kalitesi.
    public static class SaveManager
    {
        const string StageKey = "pi.stage", VolumeKey = "pi.volume", QualityKey = "pi.quality";

        public static StoryStage Stage => (StoryStage)Mathf.Clamp(
            PlayerPrefs.GetInt(StageKey, 0), 0, (int)StoryStage.FreeRoam);

        public static bool HasProgress => Stage != StoryStage.Prolog;

        public static void SaveStage(StoryStage stage)
        {
            PlayerPrefs.SetInt(StageKey, (int)stage);
            PlayerPrefs.Save();
        }

        public static float Volume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.8f));
            set => PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
        }

        /// 0: Düşük, 1: Orta, 2: Yüksek
        public static int Quality
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, 1), 0, 2);
            set => PlayerPrefs.SetInt(QualityKey, Mathf.Clamp(value, 0, 2));
        }

        public static void Flush() => PlayerPrefs.Save();

        public static string Describe(StoryStage stage)
        {
            switch (stage)
            {
                case StoryStage.CarRide: return "Siyah araba";
                case StoryStage.Mission1: return "Görev 1: İlk Adım";
                case StoryStage.Mission2: return "Görev 2: Emanet";
                case StoryStage.Mission3: return "Görev 3: Refleks";
                case StoryStage.FreeRoam: return "Serbest dolaşım";
                default: return "Prolog";
            }
        }
    }
}
