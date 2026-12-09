using UnityEngine;
using UnityEngine.EventSystems;

namespace MafiaHero.UI
{
    /// <summary>
    /// Bottom-left 360° virtual joystick. Put this on the joystick BACKGROUND image (pivot center).
    /// The handle must be a child anchored to the center of the background.
    /// Output: <see cref="Value"/> in range -1..1 (magnitude 0..1, dead zone removed).
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.1f;
        [Tooltip("How far the handle can travel, as a fraction of the background radius.")]
        [SerializeField, Range(0.2f, 1.5f)] private float handleRange = 1f;

        public Vector2 Value { get; private set; }
        public bool IsActive { get; private set; }

        private Canvas canvas;
        private int activePointer = int.MinValue;

        private void Awake()
        {
            if (!background) background = transform as RectTransform;
            canvas = GetComponentInParent<Canvas>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsActive) return;
            IsActive = true;
            activePointer = eventData.pointerId;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!IsActive || eventData.pointerId != activePointer) return;

            Camera cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, cam, out Vector2 local))
                return;

            local -= background.rect.center;
            Vector2 radius = background.rect.size * 0.5f;
            Vector2 v = new Vector2(local.x / Mathf.Max(1f, radius.x), local.y / Mathf.Max(1f, radius.y));
            v = Vector2.ClampMagnitude(v, 1f);

            if (handle) handle.anchoredPosition = Vector2.Scale(v, radius) * handleRange;

            float m = v.magnitude;
            Value = m < deadZone ? Vector2.zero : v.normalized * Mathf.InverseLerp(deadZone, 1f, m);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer) return;
            ResetStick();
        }

        private void OnDisable() => ResetStick();

        private void ResetStick()
        {
            IsActive = false;
            activePointer = int.MinValue;
            Value = Vector2.zero;
            if (handle) handle.anchoredPosition = Vector2.zero;
        }
    }
}
