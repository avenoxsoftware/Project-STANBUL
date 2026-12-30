using UnityEngine;

namespace Istanbul1
{
    [RequireComponent(typeof(Renderer))]
    public class WaterScroller : MonoBehaviour
    {
        public Vector2 speed = new Vector2(0.015f, 0.03f);
        Material instance;

        void Start() => instance = GetComponent<Renderer>().material;   // asset'i değiştirmemek için kopya

        void Update()
        {
            Vector2 o = speed * Time.time;
            instance.SetTextureOffset("_BaseMap", new Vector2(Mathf.Repeat(o.x, 1f), Mathf.Repeat(o.y, 1f)));
        }

        void OnDestroy()
        {
            if (instance != null) Destroy(instance);
        }
    }
}
