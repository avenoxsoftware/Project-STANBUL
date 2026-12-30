using UnityEngine;
using UnityEngine.UI;

namespace Istanbul1
{
    public enum StoryStage { Prolog, CarRide, Mission1, Mission2, Mission3, FreeRoam }

    /// Aktif görev metni ve hedef işareti (dünyada ışık sütunu + ekranda yön oku).
    [DefaultExecutionOrder(100)]   // kameradan sonra: ekran oku titremesin
    public class MissionManager : MonoBehaviour
    {
        [Tooltip("Test için hikayeyi belirli bir noktadan başlatır")]
        public StoryStage startStage = StoryStage.Prolog;

        [Header("Görev paneli")]
        public GameObject objectivePanel;
        public Text titleText, descriptionText;

        [Header("Hedef işareti")]
        public Transform beacon, gem;
        public RectTransform marker, markerTip;
        public Text distanceText;
        public float edgeMargin = 90f;

        public static MissionManager Instance { get; private set; }

        Transform follow;
        Vector3 point;
        bool hasTarget, hidden;
        int shownDistance = -1;

        void Awake()
        {
            Instance = this;
            SetObjective(null, null);
            ClearTarget();
        }

        public void SetObjective(string title, string description)
        {
            bool show = !string.IsNullOrEmpty(title);
            objectivePanel.SetActive(show && !hidden);
            titleText.text = show ? title : string.Empty;
            descriptionText.text = show ? description : string.Empty;
        }

        public void SetTarget(Vector3 worldPoint)
        {
            follow = null;
            point = worldPoint;
            hasTarget = true;
            shownDistance = -1;
        }

        public void SetTarget(Transform target)
        {
            SetTarget(target.position);
            follow = target;
        }

        public void ClearTarget()
        {
            hasTarget = false;
            follow = null;
            beacon.gameObject.SetActive(false);
            marker.gameObject.SetActive(false);
        }

        /// Sinematik sırasında paneli ve işareti gizler
        public void SetHidden(bool value)
        {
            hidden = value;
            objectivePanel.SetActive(!value && titleText.text.Length > 0);
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (!hasTarget || hidden || cam == null || !PlayerRef.Health)
            {
                if (beacon.gameObject.activeSelf) beacon.gameObject.SetActive(false);
                if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
                return;
            }
            if (follow != null) point = follow.position;
            float distance = Vector3.Distance(PlayerRef.Body.position, point);

            beacon.gameObject.SetActive(distance > 4f);
            beacon.position = point;
            gem.localPosition = new Vector3(0f, 3f + Mathf.Sin(Time.time * 3f) * 0.3f, 0f);
            gem.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);

            marker.gameObject.SetActive(true);
            Vector3 screen = cam.WorldToScreenPoint(point + Vector3.up * 2f);
            Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
            Vector2 offset = (Vector2)screen - center;
            if (screen.z < 0f) offset = -offset;
            float margin = edgeMargin * Screen.height / 1080f;
            Vector2 half = center - Vector2.one * margin;
            bool outside = screen.z < 0f || Mathf.Abs(offset.x) > half.x || Mathf.Abs(offset.y) > half.y;
            if (outside)
            {
                if (screen.z < 0f && offset.sqrMagnitude < 1f) offset = Vector2.down;
                float scale = Mathf.Min(half.x / Mathf.Max(0.01f, Mathf.Abs(offset.x)),
                                        half.y / Mathf.Max(0.01f, Mathf.Abs(offset.y)));
                offset *= scale;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)marker.parent, center + offset,
                                                                    null, out Vector2 local);
            marker.localPosition = local;
            markerTip.gameObject.SetActive(outside);
            if (outside) markerTip.anchoredPosition = offset.normalized * 42f;

            int meters = Mathf.RoundToInt(distance);
            if (meters == shownDistance) return;
            shownDistance = meters;
            distanceText.text = meters + " m";
        }
    }
}
