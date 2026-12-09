using System;
using UnityEngine;

namespace MafiaHero.Core
{
    /// <summary>
    /// Generic health component used by the player now and by NPCs / police / vehicles in later phases.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;

        [Tooltip("0 = full damage, 0.7 = takes only 30% damage (Robot form will use this in Phase 2).")]
        [Range(0f, 0.95f)] public float damageResistance = 0f;

        public bool invulnerable;

        public float Current { get; private set; }
        public float Max => maxHealth;
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
        public bool IsDead { get; private set; }

        /// <summary>Fires with the normalized (0..1) health value.</summary>
        public event Action<float> HealthChanged;
        /// <summary>Fires with (final damage amount, source object).</summary>
        public event Action<float, GameObject> Damaged;
        public event Action Died;

        private void Awake()
        {
            Current = maxHealth;
        }

        public void TakeDamage(float amount, GameObject source = null)
        {
            if (IsDead || invulnerable || amount <= 0f) return;

            float finalDamage = amount * (1f - damageResistance);
            Current = Mathf.Max(0f, Current - finalDamage);

            Damaged?.Invoke(finalDamage, source);
            HealthChanged?.Invoke(Normalized);

            if (Current <= 0f)
            {
                IsDead = true;
                Died?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            HealthChanged?.Invoke(Normalized);
        }

        public void ResetHealth()
        {
            IsDead = false;
            Current = maxHealth;
            HealthChanged?.Invoke(Normalized);
        }

        [ContextMenu("Debug/Take 10 Damage")]
        private void DebugDamage() => TakeDamage(10f);

        [ContextMenu("Debug/Reset Health")]
        private void DebugReset() => ResetHealth();
    }
}
