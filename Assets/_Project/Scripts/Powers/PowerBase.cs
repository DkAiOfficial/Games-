using System;
using UnityEngine;
using MafiaHero.Controls;
using MafiaHero.Core;
using MafiaHero.Player;

namespace MafiaHero.Powers
{
    /// <summary>
    /// Base for all superpowers. Handles input binding, cooldown, form checks and aiming helpers.
    /// Add power components to the Player GameObject (next to PlayerController).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public abstract class PowerBase : MonoBehaviour, ICooldownSource
    {
        protected PlayerController player;
        protected FormController form;
        protected CharacterController cc;
        protected PlayerInputHub input;
        private Camera cam;

        private float cooldownEnd = -999f;
        private bool bound;

        public abstract string DisplayName { get; }
        protected abstract float CooldownSeconds { get; }

        public float CooldownRemaining => Mathf.Max(0f, cooldownEnd - Time.time);
        public float CooldownNormalized => CooldownSeconds > 0f ? Mathf.Clamp01(CooldownRemaining / CooldownSeconds) : 0f;

        /// <summary>Message for the HUD toast (cooldown, no target...).</summary>
        public event Action<string> Failed;
        public event Action Activated;

        protected virtual void Awake()
        {
            player = GetComponent<PlayerController>();
            form = GetComponent<FormController>();
            cc = GetComponent<CharacterController>();
            input = FindFirstObjectByType<PlayerInputHub>();
        }

        protected virtual void OnEnable()
        {
            if (input && !bound) { Bind(input, true); bound = true; }
        }

        protected virtual void OnDisable()
        {
            if (input && bound) { Bind(input, false); bound = false; }
        }

        /// <summary>Subscribe / unsubscribe TryActivate to the matching hub event.</summary>
        protected abstract void Bind(PlayerInputHub hub, bool subscribe);

        /// <summary>Perform the power. Return true if it was used (starts the cooldown).</summary>
        protected abstract bool Activate();

        public void TryActivate()
        {
            if (player && player.InputLocked) return;
            if (form && form.IsTransforming) return;
            if (CooldownRemaining > 0f)
            {
                Fail($"{DisplayName} ready in {CooldownRemaining:0.0}s");
                return;
            }
            if (Activate())
            {
                cooldownEnd = Time.time + CooldownSeconds;
                Activated?.Invoke();
            }
        }

        protected void Fail(string message) => Failed?.Invoke(message);

        // ---------------- helpers ----------------
        protected Camera Cam
        {
            get
            {
                if (!cam) cam = Camera.main;
                return cam;
            }
        }

        protected Vector3 Chest => transform.position + Vector3.up * (cc ? cc.height * 0.7f : 1.4f);
        protected Vector3 Muzzle => Chest + transform.forward * ((cc ? cc.radius : 0.4f) + 0.35f);
        /// <summary>Camera forward with pitch clamped, so a steep camera angle still aims at street level targets.</summary>
        protected Vector3 AimForward
        {
            get
            {
                Vector3 f = Cam ? Cam.transform.forward : transform.forward;
                f.y = Mathf.Clamp(f.y, -0.35f, 0.6f);
                return f.normalized;
            }
        }
        protected FormController.FormStats Stats => form ? form.Current : null;
        protected bool IsRobot => form && form.CurrentForm == PlayerForm.Robot;

        protected void FaceTowards(Vector3 worldPoint)
        {
            Vector3 flat = worldPoint - transform.position;
            flat.y = 0f;
            if (player) player.FaceTowards(flat);
        }
    }
}
