using UnityEngine;
using MafiaHero.Combat;
using MafiaHero.Controls;
using MafiaHero.Core;
using MafiaHero.FX;

namespace MafiaHero.Powers
{
    /// <summary>
    /// Energy Blast / Burn. Raycast + projectile hybrid:
    ///  1) Aim: aim-assist cone picks the best Health target, otherwise the crosshair raycast point.
    ///  2) A fast projectile flies there (sphere-cast each frame) -> damage, knockback, burn DoT, splash.
    /// Superhero = blue energy, Robot = fire cannon (more damage / force, from FormStats).
    /// </summary>
    public class EnergyBlastPower : PowerBase
    {
        [Header("Prefab Slot (optional)")]
        [Tooltip("Leave empty to use the built-in glowing placeholder projectile.")]
        [SerializeField] private EnergyProjectile projectilePrefab;

        [Header("Damage")]
        [SerializeField] private float cooldown = 0.3f;
        [SerializeField] private float damage = 25f;
        [SerializeField] private float burnDamagePerSecond = 8f;
        [SerializeField] private float burnDuration = 4f;
        [SerializeField] private float impactForce = 10f;
        [SerializeField] private float splashRadius = 2.5f;
        [SerializeField, Range(0f, 1f)] private float splashDamageFactor = 0.4f;

        [Header("Projectile")]
        [SerializeField] private float projectileSpeed = 90f;
        [SerializeField] private float range = 250f;
        [SerializeField] private float projectileRadius = 0.35f;
        [SerializeField] private LayerMask hitMask = ~0;
        [Tooltip("Projectiles hang in mid-air during Time Stop and fly on when time resumes.")]
        [SerializeField] private bool freezeDuringTimeStop = true;

        [Header("Aim Assist")]
        [SerializeField] private float assistRange = 60f;
        [SerializeField] private float assistAngle = 20f;

        [Header("Look")]
        [SerializeField] private Color energyColor = new Color(0.3f, 0.75f, 1f);

        public override string DisplayName => "Energy Blast";
        protected override float CooldownSeconds => cooldown;

        protected override void Bind(PlayerInputHub hub, bool subscribe)
        {
            if (subscribe) hub.BlastPressed += TryActivate;
            else hub.BlastPressed -= TryActivate;
        }

        protected override bool Activate()
        {
            Health target = Targeting.FindBest<Health>(Chest, AimForward, assistRange, assistAngle, transform, hitMask);
            Vector3 aimPoint = target ? Targeting.CenterOf(target) : Targeting.CameraAimPoint(Cam, range, transform, hitMask);

            FaceTowards(aimPoint);

            var stats = Stats;
            float dmgMul = stats != null ? stats.blastDamageMultiplier : 1f;
            float forceMul = stats != null ? stats.blastForceMultiplier : 1f;
            Color color = stats != null ? stats.blastColor : energyColor;
            float radius = projectileRadius * (IsRobot ? 1.4f : 1f);

            Vector3 muzzle = Muzzle;
            Vector3 dir = aimPoint - muzzle;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;

            EnergyProjectile p = projectilePrefab
                ? Instantiate(projectilePrefab, muzzle, Quaternion.LookRotation(dir))
                : EnergyProjectile.CreateDefault(muzzle, color, radius);

            p.Launch(new EnergyProjectile.Settings
            {
                damage = damage * dmgMul,
                speed = projectileSpeed,
                maxDistance = range,
                radius = radius,
                impactForce = impactForce * forceMul,
                burnDps = burnDamagePerSecond * dmgMul,
                burnDuration = burnDuration,
                splashRadius = splashRadius * (IsRobot ? 1.5f : 1f),
                splashDamageFactor = splashDamageFactor,
                color = color,
                owner = gameObject,
                hitMask = hitMask,
                freezeDuringTimeStop = freezeDuringTimeStop
            }, dir);

            FxFactory.Flash(muzzle, color, 4f, 6f, 0.12f);
            return true;
        }
    }
}
