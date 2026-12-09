using UnityEngine;

namespace MafiaHero.Combat
{
    /// <summary>Implement on NPC / police AI that should react to hits (stagger, ragdoll) without a dynamic Rigidbody.</summary>
    public interface IKnockbackReceiver
    {
        void ApplyKnockback(Vector3 velocityChange, Vector3 point);
    }

    public static class ImpactForce
    {
        /// <summary>Pushes dynamic rigidbodies and notifies knockback receivers (ragdoll hook).</summary>
        public static void Apply(Collider c, Vector3 velocityChange, Vector3 point)
        {
            if (!c) return;
            var rb = c.attachedRigidbody;
            if (rb && !rb.isKinematic)
                rb.AddForceAtPosition(velocityChange, point, ForceMode.VelocityChange);

            var receiver = c.GetComponentInParent<IKnockbackReceiver>();
            if (receiver != null) receiver.ApplyKnockback(velocityChange, point);
        }
    }
}
