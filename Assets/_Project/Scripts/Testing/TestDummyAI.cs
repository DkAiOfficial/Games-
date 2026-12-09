using UnityEngine;
using MafiaHero.Combat;
using MafiaHero.Core;

namespace MafiaHero.Testing
{
    /// <summary>
    /// Phase 2 test target (placeholder pedestrian): patrols left-right with a Rigidbody, staggers on hit,
    /// topples when killed. Freezable disables this script during Freeze / Time Stop.
    /// Real PedestrianAI comes in Phase 3.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Health))]
    public class TestDummyAI : MonoBehaviour, IKnockbackReceiver
    {
        [SerializeField] private float patrolDistance = 6f;
        [SerializeField] private float speed = 2.5f;
        [SerializeField] private float staggerTime = 1.2f;

        private Rigidbody rb;
        private Health health;
        private Vector3 start;
        private float dirSign = 1f;
        private float stagger;
        private bool dead;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            health = GetComponent<Health>();
            start = transform.position;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            health.Died += OnDied;
            health.Revived += OnRevived;
        }

        private void FixedUpdate()
        {
            if (dead || rb.isKinematic) return;
            if (stagger > 0f)
            {
                stagger -= Time.fixedDeltaTime;
                return;
            }

            Vector3 target = start + Vector3.right * patrolDistance * dirSign;
            Vector3 to = target - rb.position;
            to.y = 0f;
            if (to.magnitude < 0.3f) dirSign = -dirSign;

            Vector3 v = to.normalized * speed;
            Vector3 cur = PhysicsCompat.GetVelocity(rb);
            PhysicsCompat.SetVelocity(rb, new Vector3(v.x, cur.y, v.z));
            if (v.sqrMagnitude > 0.01f) rb.rotation = Quaternion.LookRotation(v);
        }

        public void ApplyKnockback(Vector3 velocityChange, Vector3 point)
        {
            if (dead) return;
            stagger = staggerTime;
            if (!rb.isKinematic) rb.AddForce(Vector3.up * 3f, ForceMode.VelocityChange);
        }

        private void OnDied()
        {
            dead = true;
            rb.constraints = RigidbodyConstraints.None; // ragdoll-ish topple
            if (!rb.isKinematic) rb.AddTorque(Random.onUnitSphere * 6f, ForceMode.VelocityChange);
        }

        private void OnRevived()
        {
            dead = false;
            stagger = 0f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
        }
    }
}
