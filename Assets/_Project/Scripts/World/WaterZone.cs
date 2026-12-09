using System.Collections.Generic;
using UnityEngine;

namespace MafiaHero.World
{
    /// <summary>
    /// Marks a box volume as water (river / lake / ocean). The TOP of the BoxCollider is the water surface.
    /// The player queries water via <see cref="TryGetWater"/> every frame, so it works reliably with
    /// CharacterController (no dependency on trigger callbacks / rigidbodies).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class WaterZone : MonoBehaviour
    {
        private static readonly List<WaterZone> Zones = new List<WaterZone>();

        [Tooltip("Extra margin below the volume that still counts as 'in water' (prevents flicker at the bottom).")]
        [SerializeField] private float bottomMargin = 2f;

        private BoxCollider box;

        public float SurfaceY => box.bounds.max.y;

        private void Awake()
        {
            box = GetComponent<BoxCollider>();
            box.isTrigger = true;
        }

        private void OnEnable()
        {
            if (!box) box = GetComponent<BoxCollider>();
            if (!Zones.Contains(this)) Zones.Add(this);
        }

        private void OnDisable()
        {
            Zones.Remove(this);
        }

        /// <summary>Is the point inside any water column? Returns the surface height.</summary>
        public static bool TryGetWater(Vector3 point, out float surfaceY)
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                WaterZone z = Zones[i];
                if (!z || !z.box) continue;
                Bounds b = z.box.bounds;
                if (point.x >= b.min.x && point.x <= b.max.x &&
                    point.z >= b.min.z && point.z <= b.max.z &&
                    point.y <= b.max.y + 0.05f && point.y >= b.min.y - z.bottomMargin)
                {
                    surfaceY = b.max.y;
                    return true;
                }
            }

            surfaceY = float.NegativeInfinity;
            return false;
        }

        private void OnDrawGizmos()
        {
            var col = GetComponent<BoxCollider>();
            if (!col) return;
            Gizmos.color = new Color(0.1f, 0.5f, 1f, 0.25f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(col.center, col.size);
            Gizmos.color = new Color(0.1f, 0.6f, 1f, 0.9f);
            Gizmos.DrawWireCube(col.center, col.size);
        }
    }
}
