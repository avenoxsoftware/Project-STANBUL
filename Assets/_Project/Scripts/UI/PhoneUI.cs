using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Istanbul1
{
    /// Karanlık temalı tuşlu telefon: buton, mesaj paneli, bildirim bandı, titreme.
    public class PhoneUI : MonoBehaviour
    {
        public Button phoneButton, closeButton;
        public Image buttonImage;
        public GameObject unreadDot, panel, banner;
        public Text bannerText;
        public ScrollRect scroll;
        public GameObject messageTemplate;   // kapalı duran balon örneği

        static readonly Color idle = new Color(0.08f, 0.09f, 0.11f, 0.92f);
        static readonly Color alert = new Color(0.2f, 0.75f, 0.35f, 1f);

        public static PhoneUI Instance { get; private set; }
        public bool IsOpen => panel.activeSelf;
        public bool HasUnread { get; private set; }
        public event Action MessagesRead;

        Vector2 home;
        Coroutine notify;
        bool available = true;

        void Awake()
        {
            Instance = this;
            home = ((RectTransform)phoneButton.transform).anchoredPosition;
            phoneButton.onClick.AddListener(Toggle);
            closeButton.onClick.AddListener(Close);
            panel.SetActive(false);
            banner.SetActive(false);
            unreadDot.SetActive(false);
        }

        void Update()
        {
            if (GameInput.Consume(GameAction.Phone) && available) Toggle();
        }

        public void SetAvailable(bool value)
        {
            available = value;
            if (!value)
            {
                panel.SetActive(false);
                StopNotify();
            }
            phoneButton.gameObject.SetActive(value);
        }

        public void Receive(string sender, string body)
        {
            var bubble = Instantiate(messageTemplate, scroll.content);
            bubble.SetActive(true);
            bubble.GetComponentInChildren<Text>().text =
                "<size=24><color=#7CDB8A>" + sender + "</color></size>\n" + body;

            if (AudioManager.Instance != null) AudioManager.Instance.PlayMessage();
            HasUnread = true;
            unreadDot.SetActive(true);
            bannerText.text = "YENİ MESAJ  •  " + sender;
            StopNotify();
            if (IsOpen) MarkRead();
            else if (available) notify = StartCoroutine(Notify());
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        public void Toggle()
        {
            if (IsOpen) { Close(); return; }
            panel.SetActive(true);
            StopNotify();
            MarkRead();
        }

        public void Close() => panel.SetActive(false);

        void MarkRead()
        {
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0f;   // en yeni mesaj altta
            if (!HasUnread) return;
            HasUnread = false;
            unreadDot.SetActive(false);
            MessagesRead?.Invoke();
        }

        IEnumerator Notify()
        {
            var rect = (RectTransform)phoneButton.transform;
            banner.SetActive(true);
            for (float t = 0f; t < 3.5f; t += Time.unscaledDeltaTime)
            {
                bool shaking = t < 1.8f;
                rect.anchoredPosition = home + (shaking ? new Vector2(Mathf.Sin(t * 70f) * 7f, 0f) : Vector2.zero);
                buttonImage.color = Mathf.Repeat(t * 3f, 1f) < 0.5f ? alert : idle;
                yield return null;
            }
            banner.SetActive(false);
            rect.anchoredPosition = home;
            buttonImage.color = alert;   // okunana kadar yeşil kalır
            notify = null;
        }

        void StopNotify()
        {
            if (notify != null) StopCoroutine(notify);
            notify = null;
            banner.SetActive(false);
            ((RectTransform)phoneButton.transform).anchoredPosition = home;
            buttonImage.color = idle;
        }
    }
}
