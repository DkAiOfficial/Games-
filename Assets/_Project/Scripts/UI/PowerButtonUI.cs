using UnityEngine;
using UnityEngine.UI;
using MafiaHero.Core;

namespace MafiaHero.UI
{
    /// <summary>Radial cooldown overlay + seconds text on an action button. Source = any ICooldownSource.</summary>
    public class PowerButtonUI : MonoBehaviour
    {
        [Tooltip("A component implementing ICooldownSource (EnergyBlastPower, FreezePower, TimeStopPower, FormController).")]
        [SerializeField] private MonoBehaviour cooldownSource;
        [SerializeField] private Image cooldownOverlay;
        [SerializeField] private Text cooldownText;

        private ICooldownSource source;

        private void Awake() => source = cooldownSource as ICooldownSource;

        public void Bind(MonoBehaviour newSource)
        {
            cooldownSource = newSource;
            source = newSource as ICooldownSource;
        }

        private void Update()
        {
            float n = source != null ? source.CooldownNormalized : 0f;
            if (cooldownOverlay)
            {
                cooldownOverlay.enabled = n > 0f;
                cooldownOverlay.fillAmount = n;
            }
            if (cooldownText)
            {
                float r = source != null ? source.CooldownRemaining : 0f;
                cooldownText.text = r > 0.05f ? (r >= 1f ? Mathf.CeilToInt(r).ToString() : r.ToString("0.0")) : string.Empty;
            }
        }
    }
}
