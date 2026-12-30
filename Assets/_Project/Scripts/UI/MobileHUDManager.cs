using UnityEngine;
using UnityEngine.UI;

namespace Istanbul1
{
    public class MobileHUDManager : MonoBehaviour
    {
        public GameObject footGroup, carGroup, interactButton;
        public Text speedText, messageText;
        public DayNightLighting dayNight;

        static readonly string[] speeds = BuildSpeedStrings();
        SimpleCarController car;
        int shownSpeed = -1;
        float messageUntil;
        Text interactText;

        public static MobileHUDManager Instance { get; private set; }

        static string[] BuildSpeedStrings()
        {
            var s = new string[401];
            for (int i = 0; i < s.Length; i++) s[i] = i + "\n<size=30>KM/S</size>";
            return s;
        }

        void Awake()
        {
            Instance = this;
            interactText = interactButton.GetComponentInChildren<Text>(true);
            SetVehicle(null);
            messageText.text = string.Empty;
        }

        public void SetVehicle(SimpleCarController vehicle)
        {
            car = vehicle;
            bool driving = car != null;
            footGroup.SetActive(!driving);
            carGroup.SetActive(driving);
            speedText.gameObject.SetActive(driving);
            interactButton.SetActive(false);
            shownSpeed = -1;
        }

        /// Sinematiklerde oynanış butonlarını ve bakış alanını gizler
        public void SetControlsVisible(bool visible)
        {
            interactButton.transform.parent.gameObject.SetActive(visible);
            var look = transform.Find("BakisAlani");
            if (look != null) look.gameObject.SetActive(visible);
        }

        public void ShowInteract(bool show, string label = "BİN")
        {
            if (show && interactText != null && interactText.text != label) interactText.text = label;
            if (interactButton.activeSelf != show) interactButton.SetActive(show);
        }

        public void ShowMessage(string text)
        {
            messageText.text = text;
            messageUntil = Time.unscaledTime + 2f;
        }

        void Update()
        {
            if (dayNight != null)
            {
                // Klavyedeki L/R tuşlarını DayNightLighting okur; burada yalnızca ekran butonları
                if (GameInput.Consume(GameAction.DayNight)) dayNight.Toggle();
                if (GameInput.Consume(GameAction.Rain))
                {
                    dayNight.isRaining = !dayNight.isRaining;
                    dayNight.Apply();
                }
            }
            if (messageUntil > 0f && Time.unscaledTime > messageUntil)
            {
                messageText.text = string.Empty;
                messageUntil = 0f;
            }
            if (car == null) return;
            int v = Mathf.Clamp(Mathf.RoundToInt(car.SpeedKmh), 0, 400);
            if (v == shownSpeed) return;
            shownSpeed = v;
            speedText.text = speeds[v];
        }
    }
}
