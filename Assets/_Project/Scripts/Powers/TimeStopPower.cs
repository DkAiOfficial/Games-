using UnityEngine;
using MafiaHero.Controls;
using MafiaHero.Core;
using MafiaHero.FX;

namespace MafiaHero.Powers
{
    /// <summary>
    /// Global Time Stop: freezes ALL NPCs, police, vehicles, drones, helicopters for 10 s via TimeManager.
    /// The player keeps moving and can keep using powers. HUD shows a screen tint + countdown.
    /// </summary>
    public class TimeStopPower : PowerBase
    {
        [Tooltip("Cooldown starts when Time Stop is activated (20 s = 10 s active + 10 s recharge).")]
        [SerializeField] private float cooldown = 20f;
        [SerializeField] private float duration = 10f;
        [SerializeField] private Color shockwaveColor = new Color(0.6f, 0.4f, 1f, 0.35f);

        public override string DisplayName => "Time Stop";
        protected override float CooldownSeconds => cooldown;
        public float Duration => duration;

        protected override void Bind(PlayerInputHub hub, bool subscribe)
        {
            if (subscribe) hub.TimeStopPressed += TryActivate;
            else hub.TimeStopPressed -= TryActivate;
        }

        protected override bool Activate()
        {
            if (TimeManager.IsTimeStopped)
            {
                Fail("Time pehle se ruka hua hai");
                return false;
            }

            if (!TimeManager.GetOrCreate().StartTimeStop(duration)) return false;
            FxFactory.Shockwave(Chest, shockwaveColor, 80f, 0.8f);
            FxFactory.Flash(Chest, new Color(0.6f, 0.4f, 1f), 6f, 25f, 0.6f);
            return true;
        }
    }
}
