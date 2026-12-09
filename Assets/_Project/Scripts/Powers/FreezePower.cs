using UnityEngine;
using MafiaHero.Combat;
using MafiaHero.Controls;
using MafiaHero.Core;
using MafiaHero.FX;

namespace MafiaHero.Powers
{
    /// <summary>
    /// Freeze: ice beam on the best Freezable target in front of the camera (NPC / police / vehicle / drone).
    /// Target (plus anything in a small radius around it) is frozen for <see cref="freezeDuration"/> seconds.
    /// </summary>
    public class FreezePower : PowerBase
    {
        [SerializeField] private float cooldown = 2.5f;
        [Tooltip("Seconds the target stays frozen (10-15 recommended).")]
        [SerializeField, Range(1f, 30f)] private float freezeDuration = 12f;
        [SerializeField] private float range = 45f;
        [SerializeField] private float assistAngle = 25f;
        [Tooltip("Everything Freezable within this radius of the main target is frozen too. 0 = single target.")]
        [SerializeField] private float groupRadius = 3f;
        [SerializeField] private Color beamColor = new Color(0.6f, 0.95f, 1f, 1f);

        private static readonly Collider[] Buffer = new Collider[32];

        public override string DisplayName => "Freeze";
        protected override float CooldownSeconds => cooldown;
        public float FreezeDuration => freezeDuration;

        protected override void Bind(PlayerInputHub hub, bool subscribe)
        {
            if (subscribe) hub.FreezePressed += TryActivate;
            else hub.FreezePressed -= TryActivate;
        }

        protected override bool Activate()
        {
            Freezable target = Targeting.FindBest<Freezable>(Chest, AimForward, range, assistAngle, transform);
            if (!target)
            {
                Fail("Freeze: koi target nazar me nahi");
                return false;
            }

            Vector3 center = Targeting.CenterOf(target);
            FaceTowards(center);
            FxFactory.LineFlash(Muzzle, center, beamColor, 0.3f, 0.35f);
            FxFactory.IceBurst(center);
            target.Freeze(freezeDuration);

            if (groupRadius > 0f)
            {
                int n = Physics.OverlapSphereNonAlloc(center, groupRadius, Buffer, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    if (!Buffer[i] || Buffer[i].transform.IsChildOf(transform)) continue;
                    var f = Buffer[i].GetComponentInParent<Freezable>();
                    if (f && f != target && !f.IsPowerFrozen) f.Freeze(freezeDuration);
                }
            }
            return true;
        }
    }
}
