using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Istanbul1
{
    /// Ana menü, duraklatma ve ayarlar. "Ana Menü" sahneyi yeniden yükleyip her şeyi temizler.
    [DefaultExecutionOrder(-50)]
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Paneller")]
        public GameObject mainPanel, pausePanel, settingsPanel;
        public Button pauseButton;

        [Header("Ana menü")]
        public Button playButton, newGameButton, menuSettingsButton;
        public Text saveInfoText, newGameText;

        [Header("Duraklatma")]
        public Button resumeButton, pauseSettingsButton, toMenuButton;

        [Header("Ayarlar")]
        public Slider volumeSlider;
        public Button[] qualityButtons;
        public Button backButton;

        [Header("Arka plan kamerası")]
        public Vector3 orbitCenter = new Vector3(-95f, 32f, 150f);
        public float orbitRadius = 75f, orbitHeight = 24f, orbitSpeed = 3f;
        [Tooltip("Editörde menüyü atlayıp MissionManager.startStage ile başlar")]
        public bool skipMenuInEditor;
        public bool hideDebugButtons = true;

        static readonly Color selected = new Color(0.82f, 0.6f, 0.18f, 1f);
        static readonly Color normal = new Color(0.14f, 0.15f, 0.18f, 1f);

        public static MainMenuUI Instance { get; private set; }
        public bool GameStarted { get; private set; }

        ThirdPersonCamera follow;
        MobileThirdPersonController player;
        DayNightLighting dayNight;
        GameObject storyUi;
        bool inMenu, paused, wasNight, wasRain, confirmNew;
        float angle = 30f;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameInput.Blocked = false;

            playButton.onClick.AddListener(() => Play(SaveManager.Stage));
            newGameButton.onClick.AddListener(NewGame);
            menuSettingsButton.onClick.AddListener(OpenSettings);
            pauseButton.onClick.AddListener(Pause);
            resumeButton.onClick.AddListener(Resume);
            pauseSettingsButton.onClick.AddListener(OpenSettings);
            toMenuButton.onClick.AddListener(ReturnToMenu);
            backButton.onClick.AddListener(CloseSettings);
            volumeSlider.onValueChanged.AddListener(SetVolume);
            for (int i = 0; i < qualityButtons.Length; i++)
            {
                int level = i;
                qualityButtons[i].onClick.AddListener(() => SetQuality(level));
            }
            mainPanel.SetActive(false);
            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);
            pauseButton.gameObject.SetActive(false);
        }

        IEnumerator Start()
        {
            transform.SetAsLastSibling();   // karartma ve diğer arayüzlerin üstünde
            follow = FindAnyObjectByType<ThirdPersonCamera>();
            player = FindAnyObjectByType<MobileThirdPersonController>();
            dayNight = FindAnyObjectByType<DayNightLighting>();
            var ui = MobileHUDManager.Instance.transform.Find("P4_Arayuz/GuvenliAlan");
            storyUi = ui != null ? ui.gameObject : null;
            volumeSlider.SetValueWithoutNotify(SaveManager.Volume);
            SetQuality(SaveManager.Quality);
            if (hideDebugButtons) HideDebugButtons();

            bool skip = Application.isEditor && skipMenuInEditor;
            if (!skip) EnterMenu();
            yield return null;   // diğer Start'lar tamamlansın
            if (skip) BeginGameplay();
            else if (player != null) player.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            GameInput.Blocked = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void HideDebugButtons()
        {
            foreach (var button in MobileHUDManager.Instance.GetComponentsInChildren<HoldButton>(true))
                if (button.action == GameAction.DayNight || button.action == GameAction.Rain)
                    button.gameObject.SetActive(false);
        }

        void EnterMenu()
        {
            inMenu = true;
            GameInput.Blocked = true;
            follow.enabled = false;
            MobileHUDManager.Instance.SetControlsVisible(false);
            if (storyUi != null) storyUi.SetActive(false);
            if (dayNight != null)
            {
                wasNight = dayNight.isNight;
                wasRain = dayNight.isRaining;
                SetWeather(true, true);
            }
            var stage = SaveManager.Stage;
            saveInfoText.text = SaveManager.HasProgress ? "Kayıt: " + SaveManager.Describe(stage) : "Yeni hikaye";
            newGameText.text = "YENİ OYUN";
            confirmNew = false;
            mainPanel.SetActive(true);
            MoveMenuCamera();
        }

        void SetWeather(bool night, bool rain)
        {
            dayNight.isNight = night;
            dayNight.isRaining = rain;
            dayNight.Apply();
        }

        void NewGame()
        {
            if (SaveManager.HasProgress && !confirmNew)
            {
                confirmNew = true;   // kayıt yanlışlıkla silinmesin
                newGameText.text = "EMİN MİSİN? KAYIT SİLİNİR";
                return;
            }
            SaveManager.SaveStage(StoryStage.Prolog);
            Play(StoryStage.Prolog);
        }

        void Play(StoryStage stage)
        {
            if (!inMenu) return;
            MissionManager.Instance.startStage = stage;
            if (dayNight != null) SetWeather(wasNight, wasRain);
            player.gameObject.SetActive(true);
            follow.enabled = true;
            follow.SetTarget(player.transform, false, true);
            MobileHUDManager.Instance.SetControlsVisible(true);
            if (storyUi != null) storyUi.SetActive(true);
            BeginGameplay();
        }

        void BeginGameplay()
        {
            inMenu = false;
            GameInput.ResetAll();
            GameInput.Blocked = false;
            mainPanel.SetActive(false);
            pauseButton.gameObject.SetActive(true);
            GameStarted = true;
        }

        public void Pause()
        {
            if (inMenu || paused) return;
            paused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            GameInput.ResetAll();
            GameInput.Blocked = true;
            if (PhoneUI.Instance != null && PhoneUI.Instance.IsOpen) PhoneUI.Instance.Close();
            pausePanel.SetActive(true);
            pauseButton.gameObject.SetActive(false);
        }

        public void Resume()
        {
            paused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameInput.Blocked = false;
            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);
            pauseButton.gameObject.SetActive(true);
        }

        void ReturnToMenu()
        {
            SaveManager.Flush();
            GameInput.ResetAll();
            PlayerRef.Vehicle = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void OpenSettings()
        {
            settingsPanel.SetActive(true);
            mainPanel.SetActive(false);
            pausePanel.SetActive(false);
        }

        void CloseSettings()
        {
            SaveManager.Flush();
            settingsPanel.SetActive(false);
            mainPanel.SetActive(inMenu);
            pausePanel.SetActive(paused);
        }

        void SetVolume(float value)
        {
            SaveManager.Volume = value;
            AudioListener.volume = value;
        }

        void SetQuality(int level)
        {
            SaveManager.Quality = level;
            GraphicsQuality.Apply(level);
            for (int i = 0; i < qualityButtons.Length; i++)
                qualityButtons[i].targetGraphic.color = i == level ? selected : normal;
        }

        void Update()
        {
            bool back = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) back = Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            back = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (!back) return;   // Android geri tuşu da Escape'tir
            if (settingsPanel.activeSelf) CloseSettings();
            else if (paused) Resume();
            else Pause();
        }

        void LateUpdate()
        {
            if (inMenu) MoveMenuCamera();
        }

        void MoveMenuCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            angle += orbitSpeed * Time.unscaledDeltaTime;
            Vector3 position = orbitCenter + Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, orbitHeight, -orbitRadius);
            cam.transform.SetPositionAndRotation(position, Quaternion.LookRotation(orbitCenter - position));
        }

        void OnApplicationPause(bool away)
        {
            if (!away) return;
            SaveManager.Flush();
            if (GameStarted) Pause();
        }
    }
}
