using System;
using System.Collections.Generic;
using UnityEngine;
using MafiaHero.Core;
using MafiaHero.FX;

namespace MafiaHero.Combat
{
    /// <summary>
    /// Energy Blast projectile. Moves itself with a SphereCast every frame (no Rigidbody, never tunnels),
    /// deals direct damage + burn DoT, knockback, and a small splash. Hangs in mid-air during Time Stop
    /// (Prototype-style) and continues when time resumes.
    /// </summary>
    public class EnergyProjectile : MonoBehaviour
    {
        [Serializable]
        public struct Settings
        {
            public float damage;
            public float speed;
            public float maxDistance;
            public float radius;
            public float impactForce;
            public float burnDps;
            public float burnDuration;
            public float splashRadius;
            public float splashDamageFactor;
            public Color color;
            public GameObject owner;
            public LayerMask hitMask;
            public bool freezeDuringTimeStop;
        }

        private Settings s;
        private Vector3 dir;
        private float traveled;
        private bool launched;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private static readonly Collider[] SplashBuffer = new Collider[64];
        private static readonly List<Health> Processed = new List<Health>();

        public void Launch(Settings settings, Vector3 direction)
        {
            s = settings;
            dir = direction.sqrMagnitude > 1e-6f ? direction.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(dir);
            launched = true;
        }

        private void Update()
        {
            if (!launched) return;
            float dt = s.freezeDuringTimeStop ? TimeManager.WorldDeltaTime : Time.deltaTime;
            if (dt <= 0f) return;

            float step = s.speed * dt;
            if (CastForHit(step, out RaycastHit hit, out Vector3 hitPoint))
            {
                transform.position = hitPoint;
                OnImpact(hit.collider, hitPoint);
                return;
            }

            transform.position += dir * step;
            traveled += step;
            if (traveled >= s.maxDistance) Fizzle();
        }

        private bool CastForHit(float step, out RaycastHit best, out Vector3 point)
        {
            int n = Physics.SphereCastNonAlloc(transform.position, s.radius, dir, Hits, step, s.hitMask,
                QueryTriggerInteraction.Ignore);
            best = default;
            point = transform.position;
            float bestDist = float.MaxValue;
            bool found = false;
            Transform ownerRoot = s.owner ? s.owner.transform : null;

            for (int i = 0; i < n; i++)
            {
                RaycastHit h = Hits[i];
                if (!h.collider) continue;
                if (ownerRoot && h.collider.transform.IsChildOf(ownerRoot)) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    best = h;
                    // distance 0 = overlapping at cast start, point is undefined
                    point = h.distance <= 0f ? transform.position : h.point;
                    found = true;
                }
            }
            return found;
        }

        private void OnImpact(Collider hitCollider, Vector3 point)
        {
            Health primary = hitCollider.GetComponentInParent<Health>();
            if (primary)
            {
                primary.TakeDamage(s.damage, s.owner);
                if (s.burnDuration > 0f) BurnEffect.Apply(primary, s.burnDps, s.burnDuration, s.owner);
            }
            ImpactForce.Apply(hitCollider, (dir + Vector3.up * 0.25f).normalized * s.impactForce, point);

            if (s.splashRadius > 0f) Splash(point, primary);

            FxFactory.Explosion(point, s.color, primary ? 1.2f : 0.8f);
            Destroy(gameObject);
        }

        private void Splash(Vector3 point, Health primary)
        {
            Processed.Clear();
            if (primary) Processed.Add(primary);
            Transform ownerRoot = s.owner ? s.owner.transform : null;

            int n = Physics.OverlapSphereNonAlloc(point, s.splashRadius, SplashBuffer, s.hitMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = SplashBuffer[i];
                if (!c || (ownerRoot && c.transform.IsChildOf(ownerRoot))) continue;

                Health h = c.GetComponentInParent<Health>();
                if (h && !Processed.Contains(h))
                {
                    Processed.Add(h);
                    h.TakeDamage(s.damage * s.splashDamageFactor, s.owner);
                    if (s.burnDuration > 0f) BurnEffect.Apply(h, s.burnDps, s.burnDuration * 0.5f, s.owner);
                }

                if (h && h == primary) continue; // primary already pushed
                Vector3 away = c.bounds.center - point;
                away.y = Mathf.Abs(away.y) + 0.5f;
                ImpactForce.Apply(c, away.normalized * s.impactForce * 0.5f, c.bounds.center);
            }
        }

        private void Fizzle()
        {
            FxFactory.Burst(transform.position, s.color, 10, 3f, 0.4f, 0.3f);
            Destroy(gameObject);
        }

        /// <summary>Placeholder projectile (glowing sphere + trail + light) used when no prefab is assigned.</summary>
        public static EnergyProjectile CreateDefault(Vector3 position, Color color, float radius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "EnergyProjectile";
            DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = position;
            go.transform.localScale = Vector3.one * radius * 2f;

            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = FxFactory.Glow(Color.Lerp(color, Color.white, 0.4f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.startWidth = radius * 1.8f;
            trail.endWidth = 0f;
            trail.sharedMaterial = FxFactory.Glow(Color.white);
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 7f;
            light.intensity = 3f;
            light.shadows = LightShadows.None;

            return go.AddComponent<EnergyProjectile>();
        }
    }
}
