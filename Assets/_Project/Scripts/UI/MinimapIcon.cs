using UnityEngine;
using MafiaHero.CameraSystem;

namespace MafiaHero.UI
{
    /// <summary>
    /// Add to any object that should appear on the minimap.
    /// Player = white Arrow, Police / enemies = red Dot (Phase 4 spawns will add this automatically).
    /// Creates a flat procedural mesh on the "Minimap" layer that only the minimap camera renders.
    /// </summary>
    public class MinimapIcon : MonoBehaviour
    {
        public enum Shape { Dot, Arrow }

        [SerializeField] private Shape shape = Shape.Dot;
        [SerializeField] private Color color = Color.red;
        [SerializeField] private float size = 4f;
        [Tooltip("Optional. If empty an unlit material is created at runtime.")]
        [SerializeField] private Material iconMaterial;

        private Transform icon;
        private Renderer iconRenderer;
        private static Mesh dotMesh, arrowMesh;

        public void Configure(Shape newShape, Color newColor, float newSize)
        {
            shape = newShape;
            color = newColor;
            size = newSize;
            if (iconRenderer) ApplyColor(iconRenderer.material);
        }

        private void Start()
        {
            var go = new GameObject($"{name}_MinimapIcon");
            int layer = LayerMask.NameToLayer("Minimap");
            if (layer >= 0) go.layer = layer;

            go.AddComponent<MeshFilter>().sharedMesh = shape == Shape.Arrow ? GetArrowMesh() : GetDotMesh();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            Material m = iconMaterial ? new Material(iconMaterial) : CreateUnlitMaterial();
            ApplyColor(m);
            mr.material = m;

            iconRenderer = mr;
            icon = go.transform;
            LateUpdate();
        }

        private void OnEnable() { if (icon) icon.gameObject.SetActive(true); }
        private void OnDisable() { if (icon) icon.gameObject.SetActive(false); }
        private void OnDestroy() { if (icon) Destroy(icon.gameObject); }

        private void LateUpdate()
        {
            if (!icon) return;
            Vector3 p = transform.position;
            p.y = MinimapCamera.Instance ? MinimapCamera.Instance.IconHeight : p.y + 50f;
            icon.position = p;
            icon.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
            icon.localScale = Vector3.one * size;
        }

        private void ApplyColor(Material m)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        }

        private static Material CreateUnlitMaterial()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (!s) s = Shader.Find("Unlit/Color");
            if (!s) s = Shader.Find("Sprites/Default");
            return new Material(s);
        }

        // ---- Procedural, double-sided meshes in the XY plane (rotated flat at runtime) ----
        private static Mesh GetDotMesh()
        {
            if (dotMesh) return dotMesh;
            const int seg = 20;
            var v = new Vector3[seg + 1];
            var t = new int[seg * 6];
            v[0] = Vector3.zero;
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                v[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f;
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i + 1, b = (i + 1) % seg + 1;
                t[i * 6 + 0] = 0; t[i * 6 + 1] = a; t[i * 6 + 2] = b;
                t[i * 6 + 3] = 0; t[i * 6 + 4] = b; t[i * 6 + 5] = a;
            }
            dotMesh = new Mesh { name = "MinimapDot", vertices = v, triangles = t };
            dotMesh.RecalculateBounds();
            return dotMesh;
        }

        private static Mesh GetArrowMesh()
        {
            if (arrowMesh) return arrowMesh;
            var v = new[]
            {
                new Vector3(0f, 0.6f, 0f),
                new Vector3(0.45f, -0.5f, 0f),
                new Vector3(0f, -0.25f, 0f),
                new Vector3(-0.45f, -0.5f, 0f)
            };
            var t = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
            arrowMesh = new Mesh { name = "MinimapArrow", vertices = v, triangles = t };
            arrowMesh.RecalculateBounds();
            return arrowMesh;
        }
    }
}
