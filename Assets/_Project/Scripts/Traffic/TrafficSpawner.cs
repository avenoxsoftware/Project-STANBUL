using UnityEngine;

namespace Istanbul1
{
    public class TrafficSpawner : MonoBehaviour
    {
        public TrafficVehicle template;          // sahnede kapalı duran örnek
        [Range(0, 6)] public int count = 6;
        public float eastboundZ = 3.5f;
        public float westboundZ = 10.5f;
        public Material[] paints;

        void Start()
        {
            for (int i = 0; i < count; i++)
            {
                TrafficVehicle car = Instantiate(template, transform);
                car.name = "Sivil_" + i;
                car.gameObject.SetActive(true);
                bool east = i % 2 == 0;
                // Her şeritte araçlar eşit aralıkla başlar
                float x = -120f + (i / 2) * 90f + (east ? 0f : 40f);
                car.Place(x, east ? eastboundZ : westboundZ, east ? 1 : -1);
                car.cruiseSpeed = east ? 9f : 10f;
                if (paints != null && paints.Length > 0) car.body.sharedMaterial = paints[i % paints.Length];
            }
        }
    }
}
