using UnityEngine;
using MafiaHero.Controls;
using MafiaHero.Player;

namespace MafiaHero.CameraSystem
{
    /// <summary>
    /// Orbit third-person camera. Reads look delta from PlayerInputHub (touch drag / right mouse).
    /// Pulls back and widens FOV while flying / going supersonic. Avoids clipping into buildings.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Links")]
        [SerializeField] private Transform target;
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInputHub input;

        [Header("Orbit")]
        [SerializeField] private float pivotHeight = 1.6f;
        [SerializeField] private float groundDistance = 6f;
        [SerializeField] private float swimDistance = 7f;
        [SerializeField] private float flightDistance = 10f;
        [SerializeField] private float supersonicDistance = 15f;
        [SerializeField] private float startPitch = 15f;
        [SerializeField] private float minPitch = -35f;
        [SerializeField] private float maxPitch = 80f;
        [SerializeField] private float distanceSharpness = 4f;

        [Header("Collision")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float collisionRadius = 0.3f;
        [SerializeField] private float minDistance = 0.8f;

        [Header("Field Of View")]
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float supersonicFov = 85f;
        [SerializeField] private float fovSharpness = 3f;

        private Camera cam;
        private float distanceMultiplier = 1f;
        private float targetPivotHeight;
        private float currentPivotHeight;
        private float yaw;
        private float pitch;
        private float currentDistance;
        private readonly RaycastHit[] hits = new RaycastHit[16];

        public float Yaw => yaw;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (!input) input = FindFirstObjectByType<PlayerInputHub>();
            if (!player) player = FindFirstObjectByType<PlayerController>();
            if (!target && player) target = player.transform;
        }

        private void Start()
        {
            if (target) yaw = target.eulerAngles.y;
            pitch = startPitch;
            currentDistance = groundDistance;
            if (targetPivotHeight <= 0f) targetPivotHeight = pivotHeight;
            currentPivotHeight = targetPivotHeight;
            cam.fieldOfView = baseFov;
        }

        private void LateUpdate()
        {
            if (!target) return;
            float dt = Time.deltaTime;

            Vector2 look = input ? input.Look : Vector2.zero;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);

            float desired = groundDistance;
            float blend = 0f;
            if (player)
            {
                switch (player.State)
                {
                    case MoveState.Swim: desired = swimDistance; break;
                    case MoveState.Flight:
                        blend = player.SupersonicBlend;
                        desired = Mathf.Lerp(flightDistance, supersonicDistance, blend);
                        break;
                }
            }
            desired *= distanceMultiplier;
            currentDistance = Mathf.Lerp(currentDistance, desired, 1f - Mathf.Exp(-distanceSharpness * dt));
            currentPivotHeight = Mathf.Lerp(currentPivotHeight, targetPivotHeight, 1f - Mathf.Exp(-distanceSharpness * dt));

            Vector3 pivot = target.position + Vector3.up * currentPivotHeight;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 dir = rot * Vector3.back;
            float dist = ResolveCollision(pivot, dir, currentDistance);

            transform.SetPositionAndRotation(pivot + dir * dist, rot);

            float fov = Mathf.Lerp(baseFov, supersonicFov, blend);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-fovSharpness * dt));
        }

        private float ResolveCollision(Vector3 pivot, Vector3 dir, float desired)
        {
            int n = Physics.SphereCastNonAlloc(pivot, collisionRadius, dir, hits, desired, collisionMask,
                QueryTriggerInteraction.Ignore);
            float best = desired;
            Transform root = target.root;
            for (int i = 0; i < n; i++)
            {
                Collider c = hits[i].collider;
                if (!c || c.transform.IsChildOf(root)) continue;
                if (hits[i].distance <= 0f) continue; // overlapping at start, ignore
                best = Mathf.Min(best, hits[i].distance);
            }
            return Mathf.Max(minDistance, best);
        }

        /// <summary>Called by FormController: Robot form pulls the camera back and raises the pivot.</summary>
        public void SetFormFraming(float distanceMul, float newPivotHeight)
        {
            distanceMultiplier = Mathf.Max(0.1f, distanceMul);
            targetPivotHeight = newPivotHeight > 0f ? newPivotHeight : pivotHeight;
        }

        public void SetTarget(Transform newTarget, PlayerController controller)
        {
            target = newTarget;
            player = controller;
        }
    }
}
