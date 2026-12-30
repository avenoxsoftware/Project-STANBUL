using UnityEngine;

namespace Istanbul1
{
    /// Havuz gerektirmeyen tek örnek namlu ateşi + mermi izi
    public class ShotEffect : MonoBehaviour
    {
        public LineRenderer tracer;
        public Light flashLight;
        public GameObject flashMesh;
        public float duration = 0.05f;
        float offAt;

        public void Play(Vector3 from, Vector3 to)
        {
            tracer.SetPosition(0, from);
            tracer.SetPosition(1, to);
            Show(true);
            offAt = Time.time + duration;
        }

        void OnEnable() => Show(false);

        void Update()
        {
            if (tracer.enabled && Time.time >= offAt) Show(false);
        }

        void Show(bool value)
        {
            if (tracer != null) tracer.enabled = value;
            if (flashLight != null) flashLight.enabled = value;
            if (flashMesh != null) flashMesh.SetActive(value);
        }
    }
}
