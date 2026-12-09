using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MafiaHero.UI
{
    /// <summary>Press-and-hold button (Fly Up / Fly Down / Dive). Read <see cref="IsHeld"/> every frame.</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Graphic targetGraphic;
        [SerializeField] private Color pressedTint = new Color(0.65f, 0.65f, 0.65f, 1f);

        public bool IsHeld { get; private set; }

        private Color normalColor;

        private void Awake()
        {
            if (!targetGraphic) targetGraphic = GetComponent<Graphic>();
            if (targetGraphic) normalColor = targetGraphic.color;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsHeld = true;
            if (targetGraphic) targetGraphic.color = normalColor * pressedTint;
        }

        public void OnPointerUp(PointerEventData eventData) => Release();
        public void OnPointerExit(PointerEventData eventData) => Release();
        private void OnDisable() => Release();

        private void Release()
        {
            IsHeld = false;
            if (targetGraphic) targetGraphic.color = normalColor;
        }
    }
}
