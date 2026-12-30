using System;
using UnityEngine;

namespace Istanbul1
{
    public static class CombatEvents
    {
        public static event Action<Vector3> GunShot;   // oyuncunun silah sesi
        public static event Action<float> Crime;       // aranma "ısısı"

        public static void RaiseGunShot(Vector3 position) => GunShot?.Invoke(position);
        public static void RaiseCrime(float heat) => Crime?.Invoke(heat);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { GunShot = null; Crime = null; }
    }

    public static class PlayerRef
    {
        public static HealthComponent Health;
        public static Transform Vehicle;     // araçtayken dolu

        public static bool Alive => Health != null && !Health.IsDead;
        public static Transform Body => Vehicle != null ? Vehicle : Health.transform;
        public static Vector3 AimPoint => Body.position + Vector3.up * 1.15f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Health = null; Vehicle = null; }
    }

    /// Tahsissiz ışın sorguları
    public static class Ballistics
    {
        static readonly RaycastHit[] hits = new RaycastHit[32];

        /// 'ignore' hiyerarşisini atlayarak en yakın çarpışmayı bulur
        public static bool Cast(Vector3 origin, Vector3 dir, float range, Transform ignore, out RaycastHit result)
        {
            int n = Physics.RaycastNonAlloc(origin, dir, hits, range, Physics.DefaultRaycastLayers,
                                            QueryTriggerInteraction.Ignore);
            result = default;
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (ignore != null && hits[i].collider.transform.IsChildOf(ignore)) continue;
                if (hits[i].distance >= best) continue;
                best = hits[i].distance;
                result = hits[i];
            }
            return best < float.MaxValue;
        }

        public static bool CanSee(Vector3 from, Vector3 to, Transform self, Transform target)
        {
            Vector3 d = to - from;
            return !Cast(from, d.normalized, d.magnitude, self, out var hit) || hit.collider.transform.IsChildOf(target);
        }
    }
}
