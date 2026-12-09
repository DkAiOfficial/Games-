using UnityEngine;

namespace MafiaHero.CameraSystem
{
    /// <summary>
    /// Top-down orthographic camera rendering into a RenderTexture that is shown on the HUD minimap.
    /// Rotates with the main camera so "up" on the minimap = where the player is looking.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MinimapCamera : MonoBehaviour
    {
        public static MinimapCamera Instance { get; private set; }

        [SerializeField] private Transform target;
        [SerializeField] private Transform rotationReference;
        [SerializeField] private float heightAboveTarget = 150f;
        [SerializeField] private bool rotateWithCamera = true;
        [SerializeField] private float orthoSize = 70f;

        /// <summary>Height at which MinimapIcons are drawn (just below this camera, above all buildings).</summary>
        public float IconHeight => transform.position.y - 10f;
        public Transform Target => target;

        private Camera cam;

        private void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.farClipPlane = 5000f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            if (!target) return;
            transform.position = target.position + Vector3.up * heightAboveTarget;
            float yaw = rotateWithCamera && rotationReference ? rotationReference.eulerAngles.y : 0f;
            transform.rotation = Quaternion.Euler(90f, yaw, 0f);
        }

        public void SetTarget(Transform newTarget, Transform cameraReference)
        {
            target = newTarget;
            rotationReference = cameraReference;
        }
    }
}
