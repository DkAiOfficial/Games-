using System;
using System.Collections;
using UnityEngine;
using MafiaHero.CameraSystem;
using MafiaHero.Controls;
using MafiaHero.Core;
using MafiaHero.FX;

namespace MafiaHero.Player
{
    public enum PlayerForm
    {
        Superhero,
        Robot
    }

    /// <summary>
    /// Superhero <-> Heavy Robot transformation (single HUD button).
    /// Swaps the visual prefab slot, resizes the CharacterController, and applies a FormStats profile
    /// (speed, gravity, jump, flight, armor, push power, camera framing, blast multipliers).
    /// Transition: shrink -> particle burst -> swap -> grow (input locked ~0.6 s).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class FormController : MonoBehaviour, ICooldownSource
    {
        [Serializable]
        public class FormStats
        {
            public string displayName = "MAFIA HERO";
            [Header("Body")]
            public float height = 2f;
            public float radius = 0.4f;
            public float stepOffset = 0.4f;
            [Header("Movement")]
            public float speedMultiplier = 1f;
            public float gravityMultiplier = 1f;
            public float jumpMultiplier = 1f;
            public float flightSpeedMultiplier = 1f;
            public bool canFly = true;
            public bool canSupersonic = true;
            public bool canSwim = true;
            [Tooltip("How hard the player shoves rigidbodies on contact.")]
            public float pushPower = 2f;
            [Header("Combat")]
            [Range(0f, 0.95f)] public float damageResistance = 0f;
            public float blastDamageMultiplier = 1f;
            public float blastForceMultiplier = 1f;
            public Color blastColor = new Color(0.3f, 0.75f, 1f);
            [Header("Camera")]
            public float cameraDistanceMultiplier = 1f;

            public static FormStats DefaultHero() => new FormStats();

            public static FormStats DefaultRobot() => new FormStats
            {
                displayName = "HEAVY ROBOT",
                height = 3.2f,
                radius = 0.75f,
                stepOffset = 0.6f,
                speedMultiplier = 0.75f,
                gravityMultiplier = 1.6f,
                jumpMultiplier = 0.55f,
                flightSpeedMultiplier = 0.6f,
                canFly = true,
                canSupersonic = false,
                canSwim = false,
                pushPower = 12f,
                damageResistance = 0.7f,
                blastDamageMultiplier = 1.6f,
                blastForceMultiplier = 2f,
                blastColor = new Color(1f, 0.45f, 0.1f),
                cameraDistanceMultiplier = 1.5f
            };
        }

        [Header("Visual Prefab Slots (children of Player/VisualRoot)")]
        [SerializeField] private GameObject humanVisual;   // PlayerHumanPrefab
        [SerializeField] private GameObject robotVisual;   // PlayerRobotPrefab

        [Header("Form Stats")]
        [SerializeField] private FormStats superhero = FormStats.DefaultHero();
        [SerializeField] private FormStats robot = FormStats.DefaultRobot();

        [Header("Transition")]
        [SerializeField] private float transformDuration = 0.6f;
        [SerializeField] private float cooldown = 1.5f;
        [SerializeField] private Color heroBurstColor = new Color(0.3f, 0.75f, 1f);
        [SerializeField] private Color robotBurstColor = new Color(1f, 0.55f, 0.15f);

        public PlayerForm CurrentForm { get; private set; } = PlayerForm.Superhero;
        public FormStats Current => CurrentForm == PlayerForm.Robot ? robot : superhero;
        public bool IsTransforming { get; private set; }

        public float CooldownRemaining => Mathf.Max(0f, cooldownEnd - Time.time);
        public float CooldownNormalized => cooldown > 0f ? Mathf.Clamp01(CooldownRemaining / cooldown) : 0f;

        public event Action<PlayerForm> FormChanged;
        public event Action<string> Failed;

        private PlayerController player;
        private CharacterController cc;
        private Health health;
        private PlayerInputHub input;
        private ThirdPersonCamera cam;
        private float cooldownEnd = -999f;
        private readonly Collider[] overlap = new Collider[16];

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            cc = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            input = FindFirstObjectByType<PlayerInputHub>();
            cam = FindFirstObjectByType<ThirdPersonCamera>();
        }

        private void Start()
        {
            ApplyForm(PlayerForm.Superhero);
        }

        private void OnEnable()
        {
            if (input) input.TransformPressed += RequestToggle;
        }

        private void OnDisable()
        {
            if (input) input.TransformPressed -= RequestToggle;
            if (IsTransforming)
            {
                IsTransforming = false;
                if (player) player.InputLocked = false;
                if (player && player.VisualRoot) player.VisualRoot.localScale = Vector3.one;
            }
        }

        public void RequestToggle()
        {
            if (IsTransforming || (player && player.InputLocked)) return;
            if (CooldownRemaining > 0f)
            {
                Failed?.Invoke($"Transform ready in {CooldownRemaining:0.0}s");
                return;
            }

            PlayerForm next = CurrentForm == PlayerForm.Superhero ? PlayerForm.Robot : PlayerForm.Superhero;
            if (!HasRoomFor(next == PlayerForm.Robot ? robot : superhero))
            {
                Failed?.Invoke("Robot banne ke liye jagah kam hai");
                return;
            }

            StartCoroutine(TransformRoutine(next));
        }

        private IEnumerator TransformRoutine(PlayerForm next)
        {
            IsTransforming = true;
            player.InputLocked = true;

            Transform vr = player.VisualRoot;
            Color burst = next == PlayerForm.Robot ? robotBurstColor : heroBurstColor;
            FxFactory.TransformBurst(transform.position + Vector3.up * cc.height * 0.5f, burst,
                next == PlayerForm.Robot ? 2f : 1.2f);

            float half = Mathf.Max(0.05f, transformDuration * 0.5f);
            float t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                if (vr) vr.localScale = Vector3.one * Mathf.Lerp(1f, 0.15f, t / half);
                yield return null;
            }

            ApplyForm(next);
            FxFactory.Flash(transform.position + Vector3.up * cc.height * 0.5f, burst, 6f, 12f, 0.35f);

            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                if (vr) vr.localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, t / half);
                yield return null;
            }

            if (vr) vr.localScale = Vector3.one;
            player.InputLocked = false;
            IsTransforming = false;
            cooldownEnd = Time.time + cooldown;
        }

        /// <summary>Instantly switch form (no animation). Used at Start and by respawn.</summary>
        public void ApplyForm(PlayerForm form)
        {
            CurrentForm = form;
            FormStats s = Current;

            if (humanVisual) humanVisual.SetActive(form == PlayerForm.Superhero);
            if (robotVisual) robotVisual.SetActive(form == PlayerForm.Robot);

            cc.height = s.height;
            cc.radius = s.radius;
            cc.center = new Vector3(0f, s.height * 0.5f, 0f);
            cc.stepOffset = Mathf.Min(s.stepOffset, s.height * 0.5f);

            if (player.VisualRoot) player.VisualRoot.localPosition = new Vector3(0f, s.height * 0.5f, 0f);

            player.SpeedMultiplier = s.speedMultiplier;
            player.GravityMultiplier = s.gravityMultiplier;
            player.JumpMultiplier = s.jumpMultiplier;
            player.FlightSpeedMultiplier = s.flightSpeedMultiplier;
            player.CanFly = s.canFly;
            player.CanSupersonic = s.canSupersonic;
            player.CanSwim = s.canSwim;
            player.PushPower = s.pushPower;

            if (health) health.damageResistance = s.damageResistance;
            if (cam) cam.SetFormFraming(s.cameraDistanceMultiplier, s.height * 0.8f);

            if (!s.canSwim && player.State == MoveState.Swim) player.ForceState(MoveState.Ground); // robot sinks
            if (!s.canFly && player.State == MoveState.Flight) player.ForceState(MoveState.Ground);

            FormChanged?.Invoke(form);
        }

        private bool HasRoomFor(FormStats s)
        {
            if (s.height <= cc.height + 0.01f && s.radius <= cc.radius + 0.01f) return true;

            Vector3 bottom = transform.position + Vector3.up * (s.radius + 0.1f);
            Vector3 top = transform.position + Vector3.up * Mathf.Max(s.radius + 0.1f, s.height - s.radius);
            int n = Physics.OverlapCapsuleNonAlloc(bottom, top, s.radius * 0.9f, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (!overlap[i] || overlap[i].transform.IsChildOf(transform)) continue;
                return false;
            }
            return true;
        }
    }
}
