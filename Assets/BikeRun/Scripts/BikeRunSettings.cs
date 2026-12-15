using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Persistent Player Settings Manager (100% Vietnamese labels, instant runtime application):
    /// - SFX Volume (0..5 steps -> 0%..100%)
    /// - Engine & Wind Loop Volume (0..5 steps -> 0%..100%)
    /// - 1-Thumb Steering Sensitivity (0 = ĐẦM CHẮC, 1 = CÂN BẰNG, 2 = NHẠY BÉN)
    /// - Graphics & Frame Rate (0 = TIẾT KIỆM 30 FPS, 1 = MƯỢT MÀ 60 FPS, 2 = SIÊU NÉT 60 FPS)
    /// - Camera Shake & Impact Hit-Stop (BẬT / TẮT)
    /// - On-Screen Steer Guide Bar (BẬT / TẮT)
    /// </summary>
    public static class BikeRunSettings
    {
        public const int MaxVolumeSteps = 5;

        private const string KeyMigratedMute = "BR_Set_MigratedMute_v1";
        private const string KeyLanguage     = "BR_Set_Language";
        private const string KeySfxStep      = "BR_Set_SfxStep";
        private const string KeyAmbientStep  = "BR_Set_AmbientStep";
        private const string KeySteerSens    = "BR_Set_SteerSens";
        private const string KeyGraphics     = "BR_Set_Graphics";
        private const string KeyCamShake     = "BR_Set_CamShake";
        private const string KeySteerGuide   = "BR_Set_SteerGuide";
        private const string KeyAutoDrive    = "BR_Set_AutoDrive_v1";

        private static bool _loaded;
        private static BikeRunLanguage _language = BikeRunLanguage.Vietnamese;
        private static int _sfxStep = 5;
        private static int _ambientStep = 4;
        private static int _steerSensIdx = 1;
        private static int _graphicsIdx = 1;
        private static bool _camShake = true;
        private static bool _showSteerGuide = true;
        private static bool _autoDriveMode = true; // Default ON: Asphalt TouchDrive Auto-Steer + Drift / ATK / Nitro!

        private static readonly string[] SteerLabelsVi = { "ĐẦM CHẮC", "CÂN BẰNG", "NHẠY BÉN" };
        private static readonly string[] SteerLabelsEn = { "STEADY",   "BALANCED", "SNAPPY" };

        private static readonly string[] GraphicsLabelsVi = { "30 FPS • TIẾT KIỆM", "60 FPS • MƯỢT MÀ", "60 FPS • SIÊU NÉT" };
        private static readonly string[] GraphicsLabelsEn = { "30 FPS • SAVER",     "60 FPS • SMOOTH",  "60 FPS • ULTRA" };

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            if (PlayerPrefs.GetInt(KeyMigratedMute, 0) == 0)
            {
                PlayerPrefs.SetInt(KeyMigratedMute, 1);
                if (PlayerPrefs.GetInt("BR_Muted", 0) == 1)
                {
                    PlayerPrefs.SetInt(KeySfxStep, 0);
                    PlayerPrefs.SetInt(KeyAmbientStep, 0);
                }
                PlayerPrefs.Save();
            }

            _language       = (BikeRunLanguage)Mathf.Clamp(PlayerPrefs.GetInt(KeyLanguage, (int)BikeRunLanguage.Vietnamese), 0, 1);
            _sfxStep        = Mathf.Clamp(PlayerPrefs.GetInt(KeySfxStep, 5), 0, MaxVolumeSteps);
            _ambientStep    = Mathf.Clamp(PlayerPrefs.GetInt(KeyAmbientStep, 4), 0, MaxVolumeSteps);
            _steerSensIdx   = Mathf.Clamp(PlayerPrefs.GetInt(KeySteerSens, 1), 0, 2);
            _graphicsIdx    = Mathf.Clamp(PlayerPrefs.GetInt(KeyGraphics, 1), 0, 2);
            _camShake       = PlayerPrefs.GetInt(KeyCamShake, 1) == 1;
            _showSteerGuide = PlayerPrefs.GetInt(KeySteerGuide, 1) == 1;
            _autoDriveMode  = PlayerPrefs.GetInt(KeyAutoDrive, 1) == 1;
        }

        public static BikeRunLanguage Language
        {
            get { EnsureLoaded(); return _language; }
            set
            {
                EnsureLoaded();
                if (_language == value) return;
                _language = value;
                PlayerPrefs.SetInt(KeyLanguage, (int)_language);
                PlayerPrefs.Save();
                BikeRunLocalization.NotifyLanguageChanged();
            }
        }

        public static string LanguageDisplayLabel => Language == BikeRunLanguage.Vietnamese ? "TIẾNG VIỆT" : "ENGLISH";

        public static void ToggleLanguage()
        {
            Language = (Language == BikeRunLanguage.Vietnamese) ? BikeRunLanguage.English : BikeRunLanguage.Vietnamese;
        }

        public static int SfxVolumeStep
        {
            get { EnsureLoaded(); return _sfxStep; }
            set
            {
                EnsureLoaded();
                _sfxStep = Mathf.Clamp(value, 0, MaxVolumeSteps);
                PlayerPrefs.SetInt(KeySfxStep, _sfxStep);
                PlayerPrefs.Save();
            }
        }

        public static int AmbientVolumeStep
        {
            get { EnsureLoaded(); return _ambientStep; }
            set
            {
                EnsureLoaded();
                _ambientStep = Mathf.Clamp(value, 0, MaxVolumeSteps);
                PlayerPrefs.SetInt(KeyAmbientStep, _ambientStep);
                PlayerPrefs.Save();
            }
        }

        public static float SfxVolume01 => SfxVolumeStep / (float)MaxVolumeSteps;
        public static float AmbientVolume01 => AmbientVolumeStep / (float)MaxVolumeSteps;
        public static bool IsAllAudioMuted => SfxVolumeStep == 0 && AmbientVolumeStep == 0;

        public static int SteerSensitivityIndex
        {
            get { EnsureLoaded(); return _steerSensIdx; }
            set
            {
                EnsureLoaded();
                _steerSensIdx = ((value % 3) + 3) % 3;
                PlayerPrefs.SetInt(KeySteerSens, _steerSensIdx);
                PlayerPrefs.Save();
            }
        }

        public static string SteerSensitivityLabel => _language == BikeRunLanguage.Vietnamese
            ? SteerLabelsVi[SteerSensitivityIndex]
            : SteerLabelsEn[SteerSensitivityIndex];

        public static float GetThumbSteerScreenFraction()
        {
            switch (SteerSensitivityIndex)
            {
                case 0: return 0.34f; // Wider drag span -> calmer, steadier cornering
                case 2: return 0.20f; // Shorter drag span -> quick twitch steering
                default: return 0.27f;
            }
        }

        public static float GetTurnRateMultiplier()
        {
            switch (SteerSensitivityIndex)
            {
                case 0: return 0.90f;
                case 2: return 1.14f;
                default: return 1.00f;
            }
        }

        public static int GraphicsQualityIndex
        {
            get { EnsureLoaded(); return _graphicsIdx; }
            set
            {
                EnsureLoaded();
                _graphicsIdx = ((value % 3) + 3) % 3;
                PlayerPrefs.SetInt(KeyGraphics, _graphicsIdx);
                PlayerPrefs.Save();
                ApplyGraphicsSettings(BikeRunGameManager.Instance != null ? BikeRunGameManager.Instance.mainSunLight : null);
            }
        }

        public static string GraphicsQualityLabel => _language == BikeRunLanguage.Vietnamese
            ? GraphicsLabelsVi[GraphicsQualityIndex]
            : GraphicsLabelsEn[GraphicsQualityIndex];

        public static bool CameraShakeEnabled
        {
            get { EnsureLoaded(); return _camShake; }
            set
            {
                EnsureLoaded();
                _camShake = value;
                PlayerPrefs.SetInt(KeyCamShake, _camShake ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool ShowSteerGuideEnabled
        {
            get { EnsureLoaded(); return _showSteerGuide; }
            set
            {
                EnsureLoaded();
                _showSteerGuide = value;
                PlayerPrefs.SetInt(KeySteerGuide, _showSteerGuide ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Asphalt TouchDrive Control Mode (Default = true):
        /// - true  = TỰ LÁI ASPHALT (Auto-Steer & Auto-Cruise + 3-Lane Swipe/Buttons + Brake/Drift + ATK + Shockwave Nitro)
        /// - false = LÁI THỦ CÔNG (1-Thumb Hold-to-Throttle & Manual Drag Steering)
        /// </summary>
        public static bool AutoDriveEnabled
        {
            get { EnsureLoaded(); return _autoDriveMode; }
            set
            {
                EnsureLoaded();
                _autoDriveMode = value;
                PlayerPrefs.SetInt(KeyAutoDrive, _autoDriveMode ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void ApplyGraphicsSettings(Light sunLight = null)
        {
            EnsureLoaded();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = (_graphicsIdx == 0) ? 30 : 60;

            if (_graphicsIdx == 0)
            {
                QualitySettings.shadowDistance = 35f;
                if (sunLight != null) sunLight.shadows = LightShadows.None;
            }
            else if (_graphicsIdx == 1)
            {
                QualitySettings.shadowDistance = 75f;
                if (sunLight != null) sunLight.shadows = LightShadows.Soft;
            }
            else
            {
                QualitySettings.shadowDistance = 125f;
                if (sunLight != null) sunLight.shadows = LightShadows.Soft;
            }
        }

        /// <summary>
        /// Wipes player campaign/coin/garage progression cleanly while preserving the player's chosen Settings!
        /// </summary>
        public static void ResetGameProgressKeepSettings()
        {
            EnsureLoaded();
            int lng = (int)_language;
            int sfx = _sfxStep;
            int amb = _ambientStep;
            int str = _steerSensIdx;
            int gfx = _graphicsIdx;
            bool shk = _camShake;
            bool gde = _showSteerGuide;
            bool autoDrv = _autoDriveMode;

            PlayerPrefs.DeleteAll();

            PlayerPrefs.SetInt(KeyMigratedMute, 1);
            PlayerPrefs.SetInt(KeyLanguage, lng);
            PlayerPrefs.SetInt(KeySfxStep, sfx);
            PlayerPrefs.SetInt(KeyAmbientStep, amb);
            PlayerPrefs.SetInt(KeySteerSens, str);
            PlayerPrefs.SetInt(KeyGraphics, gfx);
            PlayerPrefs.SetInt(KeyCamShake, shk ? 1 : 0);
            PlayerPrefs.SetInt(KeySteerGuide, gde ? 1 : 0);
            PlayerPrefs.SetInt(KeyAutoDrive, autoDrv ? 1 : 0);
            PlayerPrefs.SetInt("BR2_PerBikeMigrated_v1", 1);
            PlayerPrefs.SetInt("BR3_EconV3_Ready", 1);
            PlayerPrefs.Save();

            BikeRunScenarioDirector.GrudgeRivalName = "";
            BikeRunTutorialDirector.ResetInteractiveTutorials();
        }
    }
}
