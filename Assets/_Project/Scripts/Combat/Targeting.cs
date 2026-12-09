using UnityEngine;
using MafiaHero.Core;

namespace MafiaHero.Combat
{
    /// <summary>Mobile-friendly aim assist: picks the best target inside a cone in front of the camera.</summary>
    public static class Targeting
    {
        private static readonly Collider[] Buffer = new Collider[256];
        private static readonly RaycastHit[] RayHits = new RaycastHit[32];

        public static T FindBest<T>(Vector3 origin, Vector3 forward, float range, float coneAngle, Transform ignoreRoot,
            int layerMask = ~0) where T : Component
        {
            int n = Physics.OverlapSphereNonAlloc(origin, range, Buffer, layerMask, QueryTriggerInteraction.Ignore);
            T best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < n; i++)
            {
                Collider c = Buffer[i];
                if (!c) continue;
                if (ignoreRoot && c.transform.IsChildOf(ignoreRoot)) continue;

                T t = c.GetComponentInParent<T>();
                if (!t || t == best) continue;
                if (t is Health h && h.IsDead) continue;

                Vector3 to = c.bounds.center - origin;
                float dist = to.magnitude;
                if (dist < 0.01f) continue;
                float angle = Vector3.Angle(forward, to);
                if (angle > coneAngle) continue;

                if (!HasLineOfSight(origin, c.bounds.center, t.transform, ignoreRoot, layerMask)) continue;

                float score = angle * 2f + dist * 0.5f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = t;
                }
            }
            return best;
        }

        public static bool HasLineOfSight(Vector3 from, Vector3 to, Transform targetRoot, Transform ignoreRoot, int layerMask = ~0)
        {
            Vector3 d = to - from;
            float dist = d.magnitude;
            if (dist < 0.01f) return true;
            int n = Physics.RaycastNonAlloc(from, d / dist, RayHits, dist, layerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Transform t = RayHits[i].collider.transform;
                if (ignoreRoot && t.IsChildOf(ignoreRoot)) continue;
                if (targetRoot && t.IsChildOf(targetRoot)) continue;
                return false;
            }
            return true;
        }

        public static Vector3 CenterOf(Component c)
        {
            var col = c.GetComponentInChildren<Collider>();
            return col ? col.bounds.center : c.transform.position + Vector3.up;
        }

        /// <summary>Point under the screen center (crosshair) or far point if nothing is hit.</summary>
        public static Vector3 CameraAimPoint(Camera cam, float range, Transform ignoreRoot, int layerMask = ~0)
        {
            if (!cam) return ignoreRoot ? ignoreRoot.position + ignoreRoot.forward * range : Vector3.forward * range;
            Vector3 origin = cam.transform.position;
            Vector3 dir = cam.transform.forward;
            int n = Physics.RaycastNonAlloc(origin, dir, RayHits, range, layerMask, QueryTriggerInteraction.Ignore);
            float best = range;
            for (int i = 0; i < n; i++)
            {
                if (ignoreRoot && RayHits[i].collider.transform.IsChildOf(ignoreRoot)) continue;
                if (RayHits[i].distance < best) best = RayHits[i].distance;
            }
            return origin + dir * best;
        }
    }
}
