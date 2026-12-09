using UnityEngine;

namespace MafiaHero.Testing
{
    /// <summary>Phase 2 test vehicle: kinematic back-and-forth movement. Real traffic AI comes in Phase 3.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TestPatrolMover : MonoBehaviour
    {
        [SerializeField] private Vector3 axis = Vector3.right;
        [SerializeField] private float distance = 25f;
        [SerializeField] private float speed = 9f;

        private Rigidbody rb;
        private Vector3 start;
        private float dirSign = 1f;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            start = transform.position;
        }

        private void FixedUpdate()
        {
            Vector3 target = start + axis.normalized * distance * dirSign;
            Vector3 next = Vector3.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);
            if ((next - target).sqrMagnitude < 0.01f) dirSign = -dirSign;
            Vector3 dir = target - rb.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) rb.MoveRotation(Quaternion.LookRotation(dir));
            rb.MovePosition(next);
        }
    }
}
