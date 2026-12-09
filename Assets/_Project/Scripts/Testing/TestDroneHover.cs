using UnityEngine;

namespace MafiaHero.Testing
{
    /// <summary>Phase 2 test drone: hovers, circles and spins rotors. Freezable stops it (rotors stop too).</summary>
    public class TestDroneHover : MonoBehaviour
    {
        [SerializeField] private Transform[] rotors;
        [SerializeField] private float rotorSpeed = 1440f;
        [SerializeField] private float bobAmplitude = 0.6f;
        [SerializeField] private float circleRadius = 5f;
        [SerializeField] private float circleSpeed = 0.5f;

        private Vector3 center;
        private float t;

        public void SetRotors(Transform[] r) => rotors = r;

        private void Awake() => center = transform.position;

        private void Update()
        {
            float dt = Time.deltaTime; // this script is disabled by Freezable during Time Stop / Freeze
            t += dt;
            Vector3 offset = new Vector3(Mathf.Cos(t * circleSpeed), 0f, Mathf.Sin(t * circleSpeed)) * circleRadius;
            offset.y = Mathf.Sin(t * 2f) * bobAmplitude;
            transform.position = center + offset;
            transform.rotation = Quaternion.Euler(0f, -t * circleSpeed * Mathf.Rad2Deg, 0f);

            if (rotors == null) return;
            foreach (var r in rotors)
                if (r) r.Rotate(0f, rotorSpeed * dt, 0f, Space.Self);
        }
    }
}
