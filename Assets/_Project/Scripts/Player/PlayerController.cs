using System;
using UnityEngine;
using MafiaHero.Controls;
using MafiaHero.Core;
using MafiaHero.World;

namespace MafiaHero.Player
{
    public enum MoveState
    {
        Ground,
        Swim,
        Flight
    }

    /// <summary>
    /// State-machine based third-person controller.
    ///  - Ground : camera-relative run / sprint / jump with gravity.
    ///  - Swim   : auto-enters inside a WaterZone. Surface swim, Dive (Fly Down), Rise (Fly Up), Jump out at surface.
    ///  - Flight : Supersonic flight. Launch on toggle, hover when idle, speed ramps to supersonic while the
    ///             stick is held fully, Fly Up / Fly Down for altitude, no low ceiling (maxAltitude is configurable).
    ///
    /// Pivot of this GameObject must be at the FEET. The visual model lives under <see cref="visualRoot"/>
    /// (pivot at body center) so it can be tilted for swim / flight poses without touching the collider.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private PlayerInputHub input;
        [Tooltip("Child that holds the visual model (PlayerHumanPrefab / PlayerRobotPrefab). Pivot at body center.")]
        [SerializeField] private Transform visualRoot;

        [Header("Ground Movement")]
        [SerializeField] private float walkSpeed = 7f;
        [SerializeField] private float sprintSpeed = 13f;
        [SerializeField] private float groundAcceleration = 40f;
        [SerializeField] private float airControlAcceleration = 12f;
        [SerializeField] private float turnSpeed = 720f;
        [SerializeField] private float jumpHeight = 2.2f;
        [SerializeField] private float gravity = -25f;
        [SerializeField] private float maxFallSpeed = 60f;

        [Header("Swimming")]
        [SerializeField] private float swimSpeed = 4.5f;
        [SerializeField] private float swimSprintSpeed = 7.5f;
        [SerializeField] private float swimAcceleration = 10f;
        [SerializeField] private float diveSpeed = 4f;
        [Tooltip("Water depth at the feet needed to START swimming.")]
        [SerializeField] private float enterDepth = 1.3f;
        [Tooltip("When depth at the feet drops below this, the player walks out of the water.")]
        [SerializeField] private float exitDepth = 0.8f;
        [Tooltip("How far below the surface the feet float while surface swimming.")]
        [SerializeField] private float surfaceFloatDepth = 1.5f;
        [SerializeField] private float buoyancy = 3f;
        [Tooltip("Upward velocity when pressing Jump at the surface (climb out onto a bank).")]
        [SerializeField] private float waterExitJumpVelocity = 11f;
        [SerializeField] private float waterReentryCooldown = 0.5f;
        [Tooltip("Speed factor for forms that cannot swim (Robot walks on the riverbed).")]
        [SerializeField] private float underwaterWalkFactor = 0.6f;

        [Header("Supersonic Flight")]
        [SerializeField] private bool canFly = true;
        [SerializeField] private float launchVelocity = 28f;
        [SerializeField] private float launchDuration = 0.5f;
        [SerializeField] private float cruiseSpeed = 25f;
        [SerializeField] private float supersonicSpeed = 120f;
        [Tooltip("Seconds of full-stick input to reach supersonic speed (Shift / boost makes it 3x faster).")]
        [SerializeField] private float supersonicRampTime = 2.5f;
        [SerializeField] private float verticalFlySpeed = 20f;
        [SerializeField] private float flightResponsiveness = 4f;
        [Tooltip("High ceiling. Set very high for 'no ceiling'.")]
        [SerializeField] private float maxAltitude = 3000f;
        [Tooltip("If ON, pushing forward flies where the camera looks (incl. up/down).")]
        [SerializeField] private bool pitchFollowsCamera = false;

        [Header("Visual Pose")]
        [SerializeField] private float swimPitch = 70f;
        [SerializeField] private float flightMaxPitch = 75f;
        [SerializeField] private float flightBankAngle = 30f;
        [SerializeField] private float poseSharpness = 8f;

        // ---------- Public API ----------
        public MoveState State { get; private set; } = MoveState.Ground;
        public event Action<MoveState> StateChanged;

        public Vector3 Velocity => new Vector3(planar.x, vertical, planar.z);
        public float CurrentSpeed => Velocity.magnitude;
        public float SupersonicBlend => supersonicBlend;
        public bool IsSupersonic => State == MoveState.Flight && supersonicBlend > 0.85f;
        public bool IsGrounded => cc != null && cc.isGrounded;
        public bool IsInWater => inWater;
        public float WaterSurfaceY => waterSurfaceY;
        public float Altitude => transform.position.y;

        // ---- Form modifiers (set by FormController) ----
        public float SpeedMultiplier { get; set; } = 1f;
        public float GravityMultiplier { get; set; } = 1f;
        public float JumpMultiplier { get; set; } = 1f;
        public float FlightSpeedMultiplier { get; set; } = 1f;
        public bool CanSupersonic { get; set; } = true;
        public bool CanSwim { get; set; } = true;
        public float PushPower { get; set; } = 2f;
        public bool CanFly { get => canFly; set => canFly = value; }
        /// <summary>When true all movement input is ignored (Busted / cutscenes).</summary>
        public bool InputLocked { get; set; }
        public Transform VisualRoot => visualRoot;

        // ---------- Internals ----------
        private CharacterController cc;
        private Vector3 planar;
        private float vertical;
        private float launchTimer;
        private float supersonicBlend;
        private float reentryTimer;
        private bool inWater;
        private float waterSurfaceY;
        private float lastYaw;

        private float Depth => waterSurfaceY - transform.position.y;

        private void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (!input) input = FindFirstObjectByType<PlayerInputHub>();
            if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
            lastYaw = transform.eulerAngles.y;
        }

        private void OnEnable()
        {
            if (input) input.FlightTogglePressed += ToggleFlight;
        }

        private void OnDisable()
        {
            if (input) input.FlightTogglePressed -= ToggleFlight;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (reentryTimer > 0f) reentryTimer -= dt;
            inWater = WaterZone.TryGetWater(transform.position, out waterSurfaceY);

            bool hasInput = input && !InputLocked;
            Vector2 move = hasInput ? input.Move : Vector2.zero;
            bool jump = hasInput && input.ConsumeJump();
            bool up = hasInput && input.FlyUpHeld;
            bool down = hasInput && input.FlyDownHeld;
            bool boost = hasInput && input.BoostHeld;

            switch (State)
            {
                case MoveState.Ground: TickGround(move, jump, boost, dt); break;
                case MoveState.Swim: TickSwim(move, jump, up, down, boost, dt); break;
                case MoveState.Flight: TickFlight(move, up, down, boost, dt); break;
            }

            UpdatePose(dt);
        }

        // =============================== GROUND ===============================
        private void TickGround(Vector2 move, bool jump, bool boost, float dt)
        {
            bool grounded = cc.isGrounded;
            if (grounded && vertical < 0f) vertical = -2f; // keep snapped to ground / slopes

            bool submerged = inWater && Depth >= enterDepth; // only possible here when CanSwim == false
            float g = gravity * GravityMultiplier * (submerged ? 0.5f : 1f);

            float targetSpeed = (boost ? sprintSpeed : walkSpeed) * SpeedMultiplier * (submerged ? underwaterWalkFactor : 1f);
            Vector3 desired = CameraRelative(move, true) * targetSpeed;
            float accel = grounded ? groundAcceleration : airControlAcceleration;
            planar = Vector3.MoveTowards(planar, desired, accel * dt);

            if (jump && grounded)
                vertical = Mathf.Sqrt(2f * jumpHeight * JumpMultiplier * -g);

            vertical = Mathf.Max(vertical + g * dt, -maxFallSpeed * (submerged ? 0.3f : 1f));

            Move(dt);
            FaceDirection(planar, dt);

            if (CanSwim && inWater && reentryTimer <= 0f && Depth >= enterDepth)
                SetState(MoveState.Swim);
        }

        // =============================== SWIM ===============================
        private void TickSwim(Vector2 move, bool jump, bool up, bool down, bool boost, float dt)
        {
            float speed = (boost ? swimSprintSpeed : swimSpeed) * SpeedMultiplier;
            Vector3 desired = CameraRelative(move, true) * speed;
            planar = Vector3.MoveTowards(planar, desired, swimAcceleration * dt);

            float floatY = waterSurfaceY - surfaceFloatDepth;
            float targetV;
            if (down) targetV = -diveSpeed;           // Dive
            else if (up) targetV = diveSpeed;         // Swim up / resurface
            else targetV = Mathf.Clamp((floatY - transform.position.y) * buoyancy, -diveSpeed, diveSpeed); // float back up

            vertical = Mathf.MoveTowards(vertical, targetV, 15f * dt);

            // Never pop above the surface-swim height (shore ground can still push the player up and out).
            if (vertical > 0f && transform.position.y + vertical * dt > floatY)
                vertical = Mathf.Max(0f, (floatY - transform.position.y) / dt);

            bool atSurface = transform.position.y > floatY - 0.35f;
            if (jump && atSurface)
            {
                vertical = waterExitJumpVelocity;
                reentryTimer = waterReentryCooldown;
                SetState(MoveState.Ground);
                Move(dt);
                return;
            }

            Move(dt);
            FaceDirection(planar, dt);

            if (!inWater || Depth < exitDepth)
                SetState(MoveState.Ground);
        }

        // =============================== FLIGHT ===============================
        private void TickFlight(Vector2 move, bool up, bool down, bool boost, float dt)
        {
            if (launchTimer > 0f) launchTimer -= dt;

            Vector3 dir = CameraRelative(move, !pitchFollowsCamera);
            bool pushing = CanSupersonic && (move.magnitude > 0.85f || (boost && move.sqrMagnitude > 0.01f));

            supersonicBlend = pushing
                ? Mathf.MoveTowards(supersonicBlend, 1f, dt / Mathf.Max(0.05f, supersonicRampTime) * (boost ? 3f : 1f))
                : Mathf.MoveTowards(supersonicBlend, 0f, dt * 1.5f);

            float speed = Mathf.Lerp(cruiseSpeed, supersonicSpeed, supersonicBlend * supersonicBlend) * FlightSpeedMultiplier;
            Vector3 targetVel = dir * speed;

            float vInput = (up ? 1f : 0f) - (down ? 1f : 0f);
            targetVel.y += vInput * verticalFlySpeed * Mathf.Max(0.5f, FlightSpeedMultiplier) * (1f + supersonicBlend);

            float k = 1f - Mathf.Exp(-flightResponsiveness * dt);
            Vector3 newVel = Vector3.Lerp(Velocity, targetVel, k);

            if (launchTimer > 0f)
                newVel.y = Mathf.Max(newVel.y, launchVelocity * (launchTimer / launchDuration));

            if (transform.position.y >= maxAltitude && newVel.y > 0f)
                newVel.y = 0f;

            planar = new Vector3(newVel.x, 0f, newVel.z);
            vertical = newVel.y;

            CollisionFlags flags = Move(dt);
            FaceDirection(planar, dt);

            if (launchTimer <= 0f && down)
            {
                if ((flags & CollisionFlags.Below) != 0)
                    SetState(MoveState.Ground);                       // Land on ground / roof
                else if (CanSwim && inWater && Depth > enterDepth)
                    SetState(MoveState.Swim);                         // Dive into water from the air
            }
        }

        /// <summary>Supersonic Flight button. Toggles between flying and falling back to the ground.</summary>
        public void ToggleFlight()
        {
            if (InputLocked) return;

            if (State == MoveState.Flight)
            {
                SetState(MoveState.Ground); // drop out of flight, gravity takes over
                return;
            }

            if (!canFly) return;

            vertical = Mathf.Max(vertical, launchVelocity);
            launchTimer = launchDuration;
            supersonicBlend = 0f;
            SetState(MoveState.Flight);
        }

        /// <summary>Instantly move the player (respawn, Busted screen etc.).</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            cc.enabled = true;
            planar = Vector3.zero;
            vertical = 0f;
            supersonicBlend = 0f;
            lastYaw = rotation.eulerAngles.y;
            SetState(MoveState.Ground);
        }

        public void ForceState(MoveState state) => SetState(state);

        /// <summary>Instantly turn to face a horizontal direction (used by powers when aiming).</summary>
        public void FaceTowards(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.LookRotation(direction);
            lastYaw = transform.eulerAngles.y;
        }

        // Shove physics props / debris on contact (Robot form pushes much harder).
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Rigidbody body = hit.collider.attachedRigidbody;
            if (!body || body.isKinematic || PushPower <= 0f) return;
            if (hit.moveDirection.y < -0.3f) return; // standing on it

            Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
            float speedFactor = Mathf.Clamp(planar.magnitude / Mathf.Max(1f, walkSpeed), 0.5f, 3f);
            Vector3 current = PhysicsCompat.GetVelocity(body);
            Vector3 target = push * PushPower * speedFactor;
            PhysicsCompat.SetVelocity(body, new Vector3(target.x, current.y, target.z));
        }

        // =============================== HELPERS ===============================
        private void SetState(MoveState next)
        {
            if (next == State) return;
            State = next;

            switch (next)
            {
                case MoveState.Swim:
                    vertical *= 0.25f; // water absorbs the fall
                    supersonicBlend = 0f;
                    break;
                case MoveState.Ground:
                    supersonicBlend = 0f;
                    break;
            }

            StateChanged?.Invoke(next);
        }

        private CollisionFlags Move(float dt)
        {
            CollisionFlags flags = cc.Move(new Vector3(planar.x, vertical, planar.z) * dt);

            if ((flags & CollisionFlags.Sides) != 0)
            {
                Vector3 v = cc.velocity;
                planar = new Vector3(v.x, 0f, v.z); // slide along walls instead of "storing" speed
            }

            if ((flags & CollisionFlags.Above) != 0 && vertical > 0f)
                vertical = 0f;

            return flags;
        }

        private Vector3 CameraRelative(Vector2 m, bool flat)
        {
            float mag = Mathf.Min(1f, m.magnitude);
            if (mag < 0.01f) return Vector3.zero;

            Transform basis = cameraTransform ? cameraTransform : transform;
            Vector3 f = basis.forward;
            Vector3 r = basis.right;
            if (flat)
            {
                f.y = 0f;
                r.y = 0f;
                if (f.sqrMagnitude < 1e-4f) { f = basis.up; f.y = 0f; }
            }
            f.Normalize();
            r.Normalize();

            Vector3 d = f * m.y + r * m.x;
            return d.sqrMagnitude > 1e-6f ? d.normalized * mag : Vector3.zero;
        }

        private void FaceDirection(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.04f) return;
            Quaternion target = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * dt);
        }

        private void UpdatePose(float dt)
        {
            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / dt;
            lastYaw = yaw;

            if (!visualRoot) return;

            float pitch = 0f, roll = 0f;
            float horizontalSpeed = planar.magnitude;

            switch (State)
            {
                case MoveState.Swim:
                    pitch = horizontalSpeed > 0.5f ? swimPitch : 15f;
                    break;
                case MoveState.Flight:
                    float t = Mathf.Clamp01(horizontalSpeed / Mathf.Max(1f, supersonicSpeed * 0.5f));
                    pitch = Mathf.Lerp(0f, flightMaxPitch, t);
                    roll = Mathf.Clamp(-yawRate * 0.15f, -flightBankAngle, flightBankAngle);
                    break;
            }

            Quaternion target = Quaternion.Euler(pitch, 0f, roll);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, target,
                1f - Mathf.Exp(-poseSharpness * dt));
        }
    }
}
