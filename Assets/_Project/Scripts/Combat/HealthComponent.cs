using System;
using UnityEngine;

namespace Istanbul1
{
    public class HealthComponent : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float regenPerSecond = 0f;
        public float regenDelay = 6f;
        public bool respawn = false;
        public float respawnDelay = 3.5f;

        public event Action<Transform> Damaged;   // parametre: saldıran
        public event Action Died;
        public event Action Revived;

        public float Current { get; private set; }
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
        public bool IsDead { get; private set; }

        Vector3 spawnPosition;
        Quaternion spawnRotation;
        float lastHit, diedAt;

        void Awake()
        {
            Current = maxHealth;
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
        }

        public void TakeDamage(float amount, Transform attacker)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Max(0f, Current - amount);
            lastHit = Time.time;
            Damaged?.Invoke(attacker);
            if (Current > 0f) return;
            IsDead = true;
            diedAt = Time.time;
            Died?.Invoke();
        }

        void Update()
        {
            if (IsDead)
            {
                if (respawn && Time.time - diedAt >= respawnDelay) Revive();
                return;
            }
            if (regenPerSecond > 0f && Current < maxHealth && Time.time - lastHit > regenDelay)
                Current = Mathf.Min(maxHealth, Current + regenPerSecond * Time.deltaTime);
        }

        /// Görev kontrol noktası
        public void SetSpawn(Vector3 position, Quaternion rotation)
        {
            spawnPosition = position;
            spawnRotation = rotation;
        }

        public void Revive()
        {
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            if (cc != null) cc.enabled = true;
            Current = maxHealth;
            IsDead = false;
            Revived?.Invoke();
        }
    }
}
