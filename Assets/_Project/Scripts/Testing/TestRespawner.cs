using UnityEngine;
using MafiaHero.Combat;
using MafiaHero.Core;
using MafiaHero.FX;

namespace MafiaHero.Testing
{
    /// <summary>Phase 2 test helper: when Health hits 0, optionally explode, then respawn at the start pose.</summary>
    [RequireComponent(typeof(Health))]
    public class TestRespawner : MonoBehaviour
    {
        [SerializeField] private float respawnDelay = 6f;
        [SerializeField] private bool explodeAndHide = false;

        private Health health;
        private Vector3 startPos;
        private Quaternion startRot;
        private Renderer[] renderers;
        private Collider[] colliders;

        private void Awake()
        {
            health = GetComponent<Health>();
            startPos = transform.position;
            startRot = transform.rotation;
            renderers = GetComponentsInChildren<Renderer>();
            colliders = GetComponentsInChildren<Collider>();
            health.Died += OnDied;
        }

        private void OnDied()
        {
            if (explodeAndHide)
            {
                FxFactory.Explosion(transform.position + Vector3.up, new Color(1f, 0.5f, 0.15f), 1.8f);
                SetVisible(false);
            }
            Invoke(nameof(Respawn), respawnDelay);
        }

        private void Respawn()
        {
            var freezable = GetComponent<Freezable>();
            if (freezable) freezable.Thaw();
            var burn = GetComponent<BurnEffect>();
            if (burn) burn.Extinguish();

            var rb = GetComponent<Rigidbody>();
            if (rb && !rb.isKinematic)
            {
                PhysicsCompat.SetVelocity(rb, Vector3.zero);
                rb.angularVelocity = Vector3.zero;
            }
            if (rb) { rb.position = startPos; rb.rotation = startRot; }
            transform.SetPositionAndRotation(startPos, startRot);

            SetVisible(true);
            health.ResetHealth();
        }

        private void SetVisible(bool visible)
        {
            foreach (var r in renderers) if (r && !(r is ParticleSystemRenderer)) r.enabled = visible;
            foreach (var c in colliders) if (c) c.enabled = visible;
        }
    }
}
