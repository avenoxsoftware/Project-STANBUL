using System.Collections;
using UnityEngine;

namespace Istanbul1
{
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        CanvasGroup group;

        public static ScreenFader Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            group = GetComponent<CanvasGroup>();
            Set(0f);
        }

        public void Set(float alpha)
        {
            group.alpha = alpha;
            group.blocksRaycasts = alpha > 0.05f;
        }

        public IEnumerator Fade(float target, float duration)
        {
            float from = group.alpha;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                Set(Mathf.Lerp(from, target, t / duration));
                yield return null;
            }
            Set(target);
        }
    }
}
