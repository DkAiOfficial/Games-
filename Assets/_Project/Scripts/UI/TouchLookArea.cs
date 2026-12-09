using UnityEngine;
using UnityEngine.EventSystems;

namespace MafiaHero.UI
{
    /// <summary>
    /// Invisible full-height panel on the right side of the screen. Dragging on it rotates the camera.
    /// Sits BEHIND the action buttons so buttons still receive their taps.
    /// </summary>
    public class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Tooltip("Degrees of camera rotation per pixel dragged (normalized to a 1080p screen).")]
        [SerializeField] private float sensitivity = 0.2f;
        [SerializeField] private bool invertY = false;

        private Vector2 accumulated;
        private int activePointer = int.MinValue;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointer == int.MinValue) activePointer = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer) return;
            float screenScale = 1080f / Mathf.Max(1, Screen.height);
            Vector2 d = eventData.delta * sensitivity * screenScale;
            if (invertY) d.y = -d.y;
            accumulated += d;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == activePointer) activePointer = int.MinValue;
        }

        private void OnDisable()
        {
            activePointer = int.MinValue;
            accumulated = Vector2.zero;
        }

        /// <summary>Returns the look delta (degrees) collected since the last call.</summary>
        public Vector2 ConsumeDelta()
        {
            Vector2 d = accumulated;
            accumulated = Vector2.zero;
            return d;
        }
    }
}
