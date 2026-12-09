using UnityEngine;

namespace MafiaHero.Core
{
    /// <summary>Rigidbody velocity API differs between Unity 2022 (velocity) and Unity 6 (linearVelocity).</summary>
    public static class PhysicsCompat
    {
        public static Vector3 GetVelocity(Rigidbody rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(Rigidbody rb, Vector3 v)
        {
            if (rb.isKinematic) return;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }
    }
}
