using System;
using UnityEngine;

namespace Istanbul1
{
    /// Yalnızca kameraya en yakın N sokak lambasının gerçek ışığını açar.
    public class StreetLightCuller : MonoBehaviour
    {
        [Range(8, 200)] public int maxActive = 56;
        public float maxDistance = 140f;
        public float interval = 0.25f;

        Light[] lights = new Light[0];
        float[] distances = new float[0];
        bool night;
        float next;

        public void SetNight(bool value)
        {
            night = value;
            Refresh();
            foreach (var l in lights) l.enabled = night;
            next = 0f;
        }

        public void Refresh()
        {
            var lamps = GetComponentsInChildren<StreetLamp>(true);
            lights = new Light[lamps.Length];
            distances = new float[lamps.Length];
            for (int i = 0; i < lamps.Length; i++) lights[i] = lamps[i].GetComponent<Light>();
        }

        void Update()
        {
            if (!night || Time.unscaledTime < next) return;
            next = Time.unscaledTime + interval;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (lights.Length == 0 || lights[0] == null) Refresh();

            Vector3 p = cam.transform.position;
            for (int i = 0; i < lights.Length; i++)
                distances[i] = (lights[i].transform.position - p).sqrMagnitude;
            Array.Sort(distances, lights);
            float limit = maxDistance * maxDistance;
            for (int i = 0; i < lights.Length; i++)
                lights[i].enabled = i < maxActive && distances[i] < limit;
        }
    }
}
