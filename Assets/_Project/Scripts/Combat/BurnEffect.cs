using UnityEngine;
using MafiaHero.Core;
using MafiaHero.FX;
using MafiaHero.World;

namespace MafiaHero.Combat
{
    /// <summary>
    /// Burn Damage-over-Time with fire particles. Added automatically by Energy Blast.
    /// Pauses during Time Stop, gets extinguished in water, refreshes when re-ignited.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class BurnEffect : MonoBehaviour
    {
        private const float TickInterval = 0.25f;

        private Health health;
        private ParticleSystem fire;
        private float dps;
        private float remaining;
        private float tickTimer;
        private GameObject source;

        public bool IsBurning => remaining > 0f;

        public static BurnEffect Apply(Health target, float damagePerSecond, float duration, GameObject source)
        {
            if (!target || target.IsDead || damagePerSecond <= 0f || duration <= 0f) return null;
            var burn = target.GetComponent<BurnEffect>();
            if (!burn) burn = target.gameObject.AddComponent<BurnEffect>();
            burn.Ignite(damagePerSecond, duration, source);
            return burn;
        }

        private void Awake()
        {
            health = GetComponent<Health>();
        }

        private void OnEnable() => TimeManager.OnTimeStop += HandleTimeStop;
        private void OnDisable() => TimeManager.OnTimeStop -= HandleTimeStop;

        private void OnDestroy()
        {
            if (fire) Destroy(fire.gameObject);
        }

        public void Ignite(float damagePerSecond, float duration, GameObject from)
        {
            dps = Mathf.Max(IsBurning ? dps : 0f, damagePerSecond);
            remaining = Mathf.Max(remaining, duration);
            source = from;

            if (!fire)
            {
                Bounds b = EstimateBounds();
                fire = FxFactory.CreateFire(transform, b.center, b.extents.magnitude * 0.6f);
            }
            if (!fire.isPlaying) fire.Play(true);
            if (TimeManager.IsTimeStopped) fire.Pause(true);
        }

        public void Extinguish()
        {
            remaining = 0f;
            dps = 0f;
            tickTimer = 0f;
            if (fire) fire.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Update()
        {
            if (remaining <= 0f) return;
            float dt = TimeManager.WorldDeltaTime;
            if (dt <= 0f) return;

            if (IsUnderwater())
            {
                Extinguish();
                return;
            }

            remaining -= dt;
            tickTimer += dt;
            while (tickTimer >= TickInterval)
            {
                tickTimer -= TickInterval;
                if (health && !health.IsDead) health.TakeDamage(dps * TickInterval, source);
            }

            if (remaining <= 0f) Extinguish();
        }

        private void HandleTimeStop(bool stopped)
        {
            if (!fire || !IsBurning) return;
            if (stopped) fire.Pause(true);
            else fire.Play(true);
        }

        private bool IsUnderwater()
        {
            Vector3 p = transform.position;
            return WaterZone.TryGetWater(p, out float surface) && surface > p.y + 0.6f;
        }

        private Bounds EstimateBounds()
        {
            var rends = GetComponentsInChildren<Renderer>();
            Bounds b = new Bounds(transform.position + Vector3.up, Vector3.one);
            bool has = false;
            foreach (var r in rends)
            {
                if (r is ParticleSystemRenderer) continue;
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }
    }
}
