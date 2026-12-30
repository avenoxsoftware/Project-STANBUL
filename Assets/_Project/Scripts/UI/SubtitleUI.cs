using UnityEngine;
using UnityEngine.UI;

namespace Istanbul1
{
    public class SubtitleUI : MonoBehaviour
    {
        public GameObject box;
        public Text text;
        float until;

        public static SubtitleUI Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            box.SetActive(false);
        }

        public void Show(string line, float seconds, string speaker = null)
        {
            text.text = string.IsNullOrEmpty(speaker) ? line : "<color=#FFC857>" + speaker + ":</color> " + line;
            box.SetActive(true);
            until = Time.time + seconds;
        }

        public void Hide() => box.SetActive(false);

        void Update()
        {
            if (box.activeSelf && Time.time > until) box.SetActive(false);
        }
    }
}
