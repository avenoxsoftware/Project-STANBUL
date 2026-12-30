using UnityEngine;

namespace Istanbul1
{
    [RequireComponent(typeof(ParticleSystem))]
    public class RainController : MonoBehaviour
    {
        public Material rainMaterial;
        [Range(500, 10000)] public float dropsPerSecond = 4500f;
        public float heightAboveCamera = 16f;
        public Vector2 wind = new Vector2(1.5f, 0.5f);
        bool raining;

        public bool IsRaining => raining;

        public void Configure()
        {
            var ps = GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 1.3f;
            main.startSpeed = 0f;
            main.startSize = 0.025f;
            main.startColor = new Color(0.65f, 0.72f, 0.85f, 0.35f);
            main.maxParticles = 14000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = dropsPerSecond;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(45f, 1f, 45f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(wind.x);
            vel.y = new ParticleSystem.MinMaxCurve(-22f);
            vel.z = new ParticleSystem.MinMaxCurve(wind.y);

            var r = GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.035f;
            r.lengthScale = 1f;
            r.sharedMaterial = rainMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void SetRaining(bool value)
        {
            raining = value;
            var ps = GetComponent<ParticleSystem>();
            if (value && Application.isPlaying) ps.Play();
            else ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void Start()
        {
            Configure();
            if (raining) GetComponent<ParticleSystem>().Play();
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 ahead = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up) * 10f;
            transform.position = cam.transform.position + ahead + Vector3.up * heightAboveCamera;
        }
    }
}
