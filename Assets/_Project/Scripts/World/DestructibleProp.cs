using System;
using UnityEngine;
using MafiaHero.Core;
using MafiaHero.FX;

namespace MafiaHero.World
{
    /// <summary>Breakable prop (crates, barriers, hydrants). Explodes when its Health reaches 0.</summary>
    [RequireComponent(typeof(Health))]
    public class DestructibleProp : MonoBehaviour
    {
        [SerializeField] private Color explosionColor = new Color(1f, 0.55f, 0.2f);
        [SerializeField] private float explosionScale = 1f;

        /// <summary>Global hook: property destroyed (WantedManager uses this in Phase 4).</summary>
        public static event Action<DestructibleProp, GameObject> AnyDestroyed;

        private Health health;
        private GameObject lastAttacker;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => AnyDestroyed = null;

        private void Awake()
        {
            health = GetComponent<Health>();
            health.Damaged += (_, src) => lastAttacker = src;
            health.Died += OnDied;
        }

        private void OnDied()
        {
            FxFactory.Explosion(transform.position, explosionColor, explosionScale);
            AnyDestroyed?.Invoke(this, lastAttacker);
            Destroy(gameObject);
        }
    }
}
