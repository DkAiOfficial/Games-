using System;
using System.Collections.Generic;
using UnityEngine;

namespace MafiaHero.Core
{
    /// <summary>
    /// Global Time Stop controller (singleton).
    /// IMPORTANT: never touches Time.timeScale, so the player, camera and UI keep running normally.
    /// Instead it broadcasts <see cref="OnTimeStop"/>(isFrozen). Every AI / vehicle / drone / helicopter
    /// listens through a <see cref="Freezable"/> component (or reads <see cref="WorldDeltaTime"/>).
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }
        public static bool IsTimeStopped { get; private set; }

        /// <summary>Broadcast: true when time stops, false when it resumes.</summary>
        public static event Action<bool> OnTimeStop;

        /// <summary>Use this instead of Time.deltaTime in ANY world/AI script that must obey Time Stop.</summary>
        public static float WorldDeltaTime => IsTimeStopped ? 0f : Time.deltaTime;
        public static float WorldFixedDeltaTime => IsTimeStopped ? 0f : Time.fixedDeltaTime;

        [SerializeField] private float defaultDuration = 10f;
        [Tooltip("Also freeze dynamic Rigidbodies that have no Freezable (loose props, debris). Player is skipped.")]
        [SerializeField] private bool freezeLooseRigidbodies = true;

        public float Duration { get; private set; }
        public float Remaining { get; private set; }
        public float RemainingNormalized => Duration > 0f ? Remaining / Duration : 0f;

        private struct FrozenBody
        {
            public Rigidbody rb;
            public Vector3 velocity;
            public Vector3 angularVelocity;
        }

        private readonly List<FrozenBody> looseBodies = new List<FrozenBody>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsTimeStopped = false;
            OnTimeStop = null;
            Instance = null;
        }

        public static TimeManager GetOrCreate()
        {
            if (Instance) return Instance;
            var existing = FindFirstObjectByType<TimeManager>();
            if (existing)
            {
                Instance = existing;
                return existing;
            }
            return new GameObject("TimeManager").AddComponent<TimeManager>();
        }

        private void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            if (IsTimeStopped) EndTimeStop();
            Instance = null;
        }

        public bool StartTimeStop() => StartTimeStop(defaultDuration);

        public bool StartTimeStop(float duration)
        {
            if (IsTimeStopped) return false;
            Duration = Mathf.Max(0.1f, duration);
            Remaining = Duration;
            IsTimeStopped = true;
            if (freezeLooseRigidbodies) FreezeLooseBodies();
            OnTimeStop?.Invoke(true);
            return true;
        }

        public void EndTimeStop()
        {
            if (!IsTimeStopped) return;
            IsTimeStopped = false;
            Remaining = 0f;
            RestoreLooseBodies();
            OnTimeStop?.Invoke(false);
        }

        private void Update()
        {
            if (!IsTimeStopped) return;
            Remaining -= Time.deltaTime; // real time; timeScale is untouched
            if (Remaining <= 0f) EndTimeStop();
        }

        private void FreezeLooseBodies()
        {
            looseBodies.Clear();
            foreach (var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (!rb || rb.isKinematic) continue;
                if (rb.GetComponentInParent<Freezable>()) continue;
                if (rb.transform.root.CompareTag("Player")) continue;

                looseBodies.Add(new FrozenBody
                {
                    rb = rb,
                    velocity = PhysicsCompat.GetVelocity(rb),
                    angularVelocity = rb.angularVelocity
                });
                rb.isKinematic = true;
            }
        }

        private void RestoreLooseBodies()
        {
            foreach (var b in looseBodies)
            {
                if (!b.rb) continue;
                b.rb.isKinematic = false;
                PhysicsCompat.SetVelocity(b.rb, b.velocity);
                b.rb.angularVelocity = b.angularVelocity;
            }
            looseBodies.Clear();
        }
    }
}
