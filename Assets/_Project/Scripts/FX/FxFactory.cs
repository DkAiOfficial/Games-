using System.Collections.Generic;
using UnityEngine;

namespace MafiaHero.FX
{
    /// <summary>
    /// Code-only placeholder VFX so Phase 2 works with zero imported assets.
    /// Uses the always-included "Sprites/Default" shader + a generated soft-circle texture,
    /// so it renders in both Built-in and URP. Replace with real VFX prefabs later.
    /// </summary>
    public static class FxFactory
    {
        private static Texture2D softCircle;
        private static Material particleMaterial;
        private static readonly Dictionary<Color, Material> GlowCache = new Dictionary<Color, Material>();

        private static Shader SpriteShader => Shader.Find("Sprites/Default");

        public static Texture2D SoftCircle
        {
            get
            {
                if (softCircle) return softCircle;
                const int size = 64;
                softCircle = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "FX_SoftCircle",
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color[size * size];
                Vector2 c = new Vector2(size - 1, size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c) / (size * 0.5f);
                    float a = Mathf.Clamp01(1f - d);
                    px[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
                softCircle.SetPixels(px);
                softCircle.Apply();
                return softCircle;
            }
        }

        public static Material ParticleMaterial
        {
            get
            {
                if (particleMaterial) return particleMaterial;
                particleMaterial = new Material(SpriteShader) { name = "FX_Particle" };
                particleMaterial.mainTexture = SoftCircle;
                return particleMaterial;
            }
        }

        /// <summary>Unlit colored material (supports alpha). Cached per color.</summary>
        public static Material Glow(Color color)
        {
            if (GlowCache.TryGetValue(color, out var m) && m) return m;
            m = new Material(SpriteShader) { name = "FX_Glow", color = color };
            GlowCache[color] = m;
            return m;
        }

        // ------------------------------------------------------------------
        private static ParticleSystem NewSystem(string name, Vector3 pos, Transform parent = null)
        {
            var go = new GameObject(name);
            go.SetActive(false); // configure before it starts playing
            go.transform.position = pos;
            if (parent) go.transform.SetParent(parent, true);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticleMaterial;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        private static Gradient FadeGradient(Color a, Color b)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        public static void Burst(Vector3 pos, Color color, int count, float speed, float size, float lifetime, float gravity = 0f)
        {
            var ps = NewSystem("FX_Burst", pos);
            var main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 1, 500)) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(color, color);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            ps.gameObject.SetActive(true);
        }

        public static void Flash(Vector3 pos, Color color, float intensity, float range, float duration)
        {
            var go = new GameObject("FX_Flash");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            go.AddComponent<FxAutoFade>().Init(duration);
        }

        public static void Explosion(Vector3 pos, Color color, float scale = 1f)
        {
            Burst(pos, color, Mathf.RoundToInt(30 * scale), 7f * scale, 0.9f * scale, 0.6f);
            Burst(pos, new Color(1f, 0.95f, 0.8f), Mathf.RoundToInt(12 * scale), 12f * scale, 0.4f * scale, 0.3f);
            Flash(pos, color, 6f, 10f * scale, 0.25f);
        }

        public static void IceBurst(Vector3 pos)
        {
            Burst(pos, new Color(0.7f, 0.95f, 1f), 35, 6f, 0.45f, 0.7f, 1.2f);
        }

        public static void TransformBurst(Vector3 pos, Color color, float scale)
        {
            Burst(pos, color, Mathf.RoundToInt(60 * scale), 9f * scale, 0.8f * scale, 0.8f);
            Shockwave(pos, new Color(color.r, color.g, color.b, 0.35f), 6f * scale, 0.5f);
            Flash(pos, color, 5f, 12f * scale, 0.4f);
        }

        /// <summary>Expanding translucent sphere (Time Stop / transform).</summary>
        public static void Shockwave(Vector3 pos, Color color, float maxRadius, float duration)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "FX_Shockwave";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.5f;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.material = new Material(SpriteShader) { color = color };
            go.AddComponent<FxAutoFade>().Init(duration, maxRadius * 2f);
        }

        /// <summary>Short beam between two points (Freeze ray, lasers).</summary>
        public static void LineFlash(Vector3 from, Vector3 to, Color color, float width, float duration)
        {
            var go = new GameObject("FX_Beam");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.startWidth = width;
            lr.endWidth = width * 0.5f;
            lr.sharedMaterial = Glow(Color.white);
            lr.startColor = color;
            lr.endColor = new Color(1f, 1f, 1f, color.a);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<FxAutoFade>().Init(duration);
        }

        /// <summary>Looping fire attached to a burning target.</summary>
        public static ParticleSystem CreateFire(Transform target, Vector3 worldCenter, float radius)
        {
            var ps = NewSystem("FX_Fire", worldCenter, target);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f * Mathf.Max(1f, radius), 0.8f * Mathf.Max(1f, radius));
            main.startColor = new Color(1f, 0.6f, 0.15f);
            main.gravityModifier = -0.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;

            var em = ps.emission;
            em.rateOverTime = 35f * Mathf.Max(1f, radius);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(0.2f, radius * 0.7f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeGradient(new Color(1f, 0.85f, 0.3f), new Color(0.8f, 0.1f, 0.05f));

            ps.gameObject.SetActive(true);
            return ps;
        }

        /// <summary>Translucent ice block around a frozen target.</summary>
        public static GameObject CreateIceShell(Bounds bounds, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "FX_IceShell";
            if (Application.isPlaying) Object.DestroyImmediate(go.GetComponent<Collider>());
            else Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = bounds.center;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = bounds.size * 1.08f + Vector3.one * 0.1f;
            if (parent) go.transform.SetParent(parent, true);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Glow(new Color(0.6f, 0.9f, 1f, 0.35f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }

    /// <summary>Fades lights / lines / renderers, optionally grows, then destroys itself.</summary>
    public class FxAutoFade : MonoBehaviour
    {
        private float duration = 0.3f;
        private float growTo;
        private float t;
        private Light lightSource;
        private LineRenderer line;
        private Renderer rend;
        private float startIntensity, startWidth, startEndWidth;
        private Vector3 startScale;
        private Color startColor;

        public void Init(float fadeDuration, float growToScale = 0f)
        {
            duration = Mathf.Max(0.01f, fadeDuration);
            growTo = growToScale;
            lightSource = GetComponent<Light>();
            line = GetComponent<LineRenderer>();
            rend = line ? null : GetComponent<Renderer>();
            if (lightSource) startIntensity = lightSource.intensity;
            if (line) { startWidth = line.startWidth; startEndWidth = line.endWidth; }
            if (rend && rend.material) startColor = rend.material.color;
            startScale = transform.localScale;
        }

        private void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float fade = 1f - k;

            if (lightSource) lightSource.intensity = startIntensity * fade;
            if (line)
            {
                line.startWidth = startWidth * fade;
                line.endWidth = startEndWidth * fade;
            }
            if (rend)
            {
                var c = startColor;
                c.a *= fade;
                rend.material.color = c;
            }
            if (growTo > 0f) transform.localScale = Vector3.Lerp(startScale, Vector3.one * growTo, Mathf.Sqrt(k));

            if (k >= 1f) Destroy(gameObject);
        }
    }
}
