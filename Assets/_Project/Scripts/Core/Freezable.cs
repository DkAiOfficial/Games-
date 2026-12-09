using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using MafiaHero.FX;

namespace MafiaHero.Core
{
    /// <summary>Optional: implement on AI / vehicle scripts that need custom freeze handling.</summary>
    public interface ITimeFreezable
    {
        void OnFrozenChanged(bool frozen);
    }

    /// <summary>
    /// Put this on EVERY NPC, police unit, vehicle, drone and helicopter.
    /// Handles both:
    ///  - Freeze power (per target, 10-15 s, icy tint + ice shell)
    ///  - Global Time Stop (listens to TimeManager.OnTimeStop, no tint, screen tint is done by the HUD)
    /// While frozen: Rigidbody becomes kinematic (velocity stored), NavMeshAgent stopped, Animators speed 0,
    /// listed AI behaviours disabled, particles and audio paused. Everything is restored afterwards.
    /// </summary>
    [DisallowMultipleComponent]
    public class Freezable : MonoBehaviour
    {
        [Header("What gets paused")]
        [Tooltip("AI / movement scripts disabled while frozen (PedestrianAI, PoliceAI, TrafficCar, HeliRotor...).")]
        [SerializeField] private List<Behaviour> behavioursToDisable = new List<Behaviour>();
        [SerializeField] private bool pauseAnimators = true;
        [SerializeField] private bool pauseParticles = true;
        [SerializeField] private bool pauseAudio = true;

        [Header("Freeze Power Visuals")]
        [SerializeField] private bool showIceVisual = true;
        [SerializeField] private Color iceTint = new Color(0.55f, 0.85f, 1f, 1f);
        [SerializeField, Range(0f, 1f)] private float tintStrength = 0.75f;

        public bool IsFrozen => powerFrozen || timeFrozen;
        public bool IsPowerFrozen => powerFrozen;
        public float PowerFreezeRemaining => powerTimer;
        public event Action<bool> FrozenChanged;

        private Rigidbody rb;
        private NavMeshAgent agent;
        private Animator[] animators;
        private ParticleSystem[] particles;
        private AudioSource[] audios;
        private Renderer[] renderers;
        private ITimeFreezable[] listeners;
        private MaterialPropertyBlock mpb;

        private bool powerFrozen, timeFrozen, applied;
        private float powerTimer;

        private Vector3 storedVelocity, storedAngular, storedAgentVelocity;
        private bool storedKinematic, storedAgentStopped;
        private float[] storedAnimSpeeds;
        private bool[] storedBehaviourStates;
        private GameObject iceShell;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            agent = GetComponent<NavMeshAgent>();
            animators = GetComponentsInChildren<Animator>(true);
            particles = GetComponentsInChildren<ParticleSystem>(true);
            audios = GetComponentsInChildren<AudioSource>(true);
            listeners = GetComponentsInChildren<ITimeFreezable>(true);
            mpb = new MaterialPropertyBlock();

            var list = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (!(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer))
                    list.Add(r);
            renderers = list.ToArray();
        }

        private void OnEnable()
        {
            TimeManager.OnTimeStop += HandleTimeStop;
            if (TimeManager.IsTimeStopped) HandleTimeStop(true);
        }

        private void OnDisable()
        {
            TimeManager.OnTimeStop -= HandleTimeStop;
            timeFrozen = false;
            powerFrozen = false;
            powerTimer = 0f;
            Refresh();
            UpdateIceVisual(false);
        }

        private void OnDestroy()
        {
            if (iceShell) Destroy(iceShell);
        }

        private void Update()
        {
            if (!powerFrozen || TimeManager.IsTimeStopped) return; // freeze timer also pauses in Time Stop
            powerTimer -= Time.deltaTime;
            if (powerTimer <= 0f) Thaw();
        }

        // ============================ Public API ============================
        /// <summary>Freeze power. Re-freezing extends the timer.</summary>
        public void Freeze(float duration)
        {
            if (duration <= 0f) return;
            powerFrozen = true;
            powerTimer = Mathf.Max(powerTimer, duration);
            Refresh();
            UpdateIceVisual(true);
        }

        public void Thaw()
        {
            if (!powerFrozen) return;
            powerFrozen = false;
            powerTimer = 0f;
            Refresh();
            UpdateIceVisual(true);
        }

        public void AddBehaviourToDisable(Behaviour b)
        {
            if (b && !behavioursToDisable.Contains(b)) behavioursToDisable.Add(b);
        }

        public Bounds GetBounds()
        {
            bool has = false;
            Bounds b = new Bounds(transform.position, Vector3.one);
            foreach (var r in renderers)
            {
                if (!r || !r.enabled) continue;
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        // ============================ Internals ============================
        private void HandleTimeStop(bool stopped)
        {
            timeFrozen = stopped;
            Refresh();
        }

        private void Refresh()
        {
            bool frozen = IsFrozen;
            if (frozen == applied) return;
            applied = frozen;

            if (frozen) ApplyFreeze();
            else Release();

            FrozenChanged?.Invoke(frozen);
            if (listeners != null)
                foreach (var l in listeners)
                    l?.OnFrozenChanged(frozen);
        }

        private void ApplyFreeze()
        {
            if (rb)
            {
                storedKinematic = rb.isKinematic;
                if (!rb.isKinematic)
                {
                    storedVelocity = PhysicsCompat.GetVelocity(rb);
                    storedAngular = rb.angularVelocity;
                }
                rb.isKinematic = true;
            }

            if (agent && agent.enabled && agent.isOnNavMesh)
            {
                storedAgentStopped = agent.isStopped;
                storedAgentVelocity = agent.velocity;
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }

            if (pauseAnimators)
            {
                storedAnimSpeeds = new float[animators.Length];
                for (int i = 0; i < animators.Length; i++)
                {
                    if (!animators[i]) continue;
                    storedAnimSpeeds[i] = animators[i].speed;
                    animators[i].speed = 0f;
                }
            }

            storedBehaviourStates = new bool[behavioursToDisable.Count];
            for (int i = 0; i < behavioursToDisable.Count; i++)
            {
                var b = behavioursToDisable[i];
                if (!b) continue;
                storedBehaviourStates[i] = b.enabled;
                b.enabled = false;
            }

            if (pauseParticles)
                foreach (var p in particles)
                    if (p && p.isPlaying) p.Pause(true);

            if (pauseAudio)
                foreach (var a in audios)
                    if (a) a.Pause();
        }

        private void Release()
        {
            if (rb)
            {
                rb.isKinematic = storedKinematic;
                if (!storedKinematic)
                {
                    PhysicsCompat.SetVelocity(rb, storedVelocity);
                    rb.angularVelocity = storedAngular;
                }
            }

            if (agent && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = storedAgentStopped;
                agent.velocity = storedAgentVelocity;
            }

            if (pauseAnimators && storedAnimSpeeds != null)
                for (int i = 0; i < animators.Length && i < storedAnimSpeeds.Length; i++)
                    if (animators[i]) animators[i].speed = storedAnimSpeeds[i];

            if (storedBehaviourStates != null)
                for (int i = 0; i < behavioursToDisable.Count && i < storedBehaviourStates.Length; i++)
                    if (behavioursToDisable[i]) behavioursToDisable[i].enabled = storedBehaviourStates[i];

            if (pauseParticles)
                foreach (var p in particles)
                    if (p && p.isPaused) p.Play(true);

            if (pauseAudio)
                foreach (var a in audios)
                    if (a) a.UnPause();
        }

        private void UpdateIceVisual(bool allowFx)
        {
            bool show = powerFrozen && showIceVisual;

            foreach (var r in renderers)
            {
                if (!r) continue;
                if (show)
                {
                    Color baseColor = Color.white;
                    var m = r.sharedMaterial;
                    if (m)
                    {
                        if (m.HasProperty(BaseColorId)) baseColor = m.GetColor(BaseColorId);
                        else if (m.HasProperty(ColorId)) baseColor = m.GetColor(ColorId);
                    }
                    Color c = Color.Lerp(baseColor, iceTint, tintStrength);
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    r.SetPropertyBlock(mpb);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }

            if (show && !iceShell)
            {
                iceShell = FxFactory.CreateIceShell(GetBounds(), transform);
            }
            else if (!show && iceShell)
            {
                Vector3 center = iceShell.transform.position;
                Destroy(iceShell);
                iceShell = null;
                if (allowFx && Application.isPlaying) FxFactory.IceBurst(center);
            }
        }
    }
}
