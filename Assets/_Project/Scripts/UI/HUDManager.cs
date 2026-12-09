using UnityEngine;
using UnityEngine.UI;
using MafiaHero.Controls;
using MafiaHero.Core;
using MafiaHero.Player;
using MafiaHero.Powers;

namespace MafiaHero.UI
{
    /// <summary>
    /// Central mobile HUD controller.
    ///  Top-Left    : Health bar, Form indicator, Minimap, Speed readout
    ///  Top-Center  : Objective / status text + short toast messages
    ///  Top-Right   : Wanted level (5 stars) + flashing siren
    ///  Bottom-Right: Action cluster (Flight, Fly Up/Down, Jump, Blast, Freeze, Time Stop, Robot)
    /// Other systems talk to the HUD through the public Set* methods (WantedManager in Phase 4, etc.).
    /// </summary>
    public class HUDManager : MonoBehaviour
    {
        public static HUDManager Instance { get; private set; }

        [Header("Links")]
        [SerializeField] private PlayerController player;
        [SerializeField] private Health playerHealth;
        [SerializeField] private PlayerInputHub input;
        [SerializeField] private FormController formController;

        [Header("Top-Left")]
        [SerializeField] private RectTransform healthFill;
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Text formText;
        [SerializeField] private Text speedText;

        [Header("Top-Center")]
        [SerializeField] private Text objectiveText;
        [SerializeField] private Text toastText;
        [SerializeField] private string defaultObjective = "Explore the city. Press FLIGHT to go supersonic.";

        [Header("Top-Right (Wanted)")]
        [SerializeField] private Image[] wantedStars;
        [SerializeField] private Image sirenIcon;
        [SerializeField] private Color starOnColor = new Color(1f, 0.85f, 0.1f, 1f);
        [SerializeField] private Color starOffColor = new Color(1f, 1f, 1f, 0.2f);

        [Header("Bottom-Right (Action Cluster)")]
        [SerializeField] private Button flightButton;
        [SerializeField] private Text flightButtonLabel;
        [SerializeField] private Button jumpButton;
        [SerializeField] private HoldButton flyUpButton;
        [SerializeField] private HoldButton flyDownButton;
        [SerializeField] private Text flyUpLabel;
        [SerializeField] private Text flyDownLabel;
        [SerializeField] private Button blastButton;
        [SerializeField] private Button freezeButton;
        [SerializeField] private Button timeStopButton;
        [SerializeField] private Button robotButton;
        [SerializeField] private Text robotButtonLabel;

        [Header("Time Stop")]
        [SerializeField] private Image timeStopOverlay;
        [SerializeField] private Text timeStopCountdown;
        [SerializeField] private Color timeStopTint = new Color(0.45f, 0.35f, 0.9f, 0.28f);

        public int WantedLevel { get; private set; }

        private float toastTimer;
        private PowerBase[] powers;

        private void Awake()
        {
            Instance = this;
            if (!input) input = FindFirstObjectByType<PlayerInputHub>();
            if (!player) player = FindFirstObjectByType<PlayerController>();
            if (!playerHealth && player) playerHealth = player.GetComponent<Health>();
            if (!formController && player) formController = player.GetComponent<FormController>();
            powers = player ? player.GetComponents<PowerBase>() : new PowerBase[0];
        }

        private void Start()
        {
            if (input)
            {
                if (flightButton) flightButton.onClick.AddListener(input.PressFlightToggle);
                if (jumpButton) jumpButton.onClick.AddListener(input.PressJump);
                if (blastButton) blastButton.onClick.AddListener(input.PressBlast);
                if (freezeButton) freezeButton.onClick.AddListener(input.PressFreeze);
                if (timeStopButton) timeStopButton.onClick.AddListener(input.PressTimeStop);
                if (robotButton) robotButton.onClick.AddListener(input.PressTransform);
                input.ActionUnavailable += OnActionUnavailable;
            }

            if (player)
            {
                player.StateChanged += OnPlayerStateChanged;
                OnPlayerStateChanged(player.State);
            }

            if (playerHealth)
            {
                playerHealth.HealthChanged += SetHealth;
                SetHealth(playerHealth.Normalized);
            }

            if (formController)
            {
                formController.FormChanged += OnFormChanged;
                formController.Failed += OnPowerFailed;
            }
            foreach (var p in powers) p.Failed += OnPowerFailed;
            OnFormChanged(formController ? formController.CurrentForm : PlayerForm.Superhero);

            TimeManager.OnTimeStop += OnTimeStopChanged;
            OnTimeStopChanged(TimeManager.IsTimeStopped);

            SetObjective(defaultObjective);
            SetWanted(0);
            if (toastText) toastText.text = string.Empty;
        }

        private void OnDestroy()
        {
            if (input) input.ActionUnavailable -= OnActionUnavailable;
            if (player) player.StateChanged -= OnPlayerStateChanged;
            if (playerHealth) playerHealth.HealthChanged -= SetHealth;
            if (formController)
            {
                formController.FormChanged -= OnFormChanged;
                formController.Failed -= OnPowerFailed;
            }
            if (powers != null) foreach (var p in powers) if (p) p.Failed -= OnPowerFailed;
            TimeManager.OnTimeStop -= OnTimeStopChanged;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (input)
            {
                input.SetFlyUp(flyUpButton && flyUpButton.isActiveAndEnabled && flyUpButton.IsHeld);
                input.SetFlyDown(flyDownButton && flyDownButton.isActiveAndEnabled && flyDownButton.IsHeld);
            }

            UpdateSpeed();
            UpdateSiren();
            UpdateTimeStop();

            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f && toastText) toastText.text = string.Empty;
            }
        }

        // ============================ Public API ============================
        public void SetHealth(float normalized)
        {
            normalized = Mathf.Clamp01(normalized);
            if (healthFill) healthFill.anchorMax = new Vector2(normalized, healthFill.anchorMax.y);
            if (healthFillImage)
                healthFillImage.color = Color.Lerp(new Color(0.9f, 0.15f, 0.1f), new Color(0.2f, 0.85f, 0.3f), normalized);
        }

        public void SetForm(string formName)
        {
            if (formText) formText.text = "FORM: " + formName;
        }

        public void SetObjective(string text)
        {
            if (objectiveText) objectiveText.text = text;
        }

        public void ShowToast(string message, float duration = 2f)
        {
            if (!toastText) return;
            toastText.text = message;
            toastTimer = duration;
        }

        /// <summary>0 = not wanted, 1..5 stars.</summary>
        public void SetWanted(int stars)
        {
            WantedLevel = Mathf.Clamp(stars, 0, 5);
            if (wantedStars != null)
                for (int i = 0; i < wantedStars.Length; i++)
                    if (wantedStars[i]) wantedStars[i].color = i < WantedLevel ? starOnColor : starOffColor;
        }

        // ============================ Internals ============================
        private void OnActionUnavailable(string actionName)
        {
            ShowToast(actionName + " - Phase 2 me unlock hoga");
        }

        private void OnPowerFailed(string message) => ShowToast(message, 1.5f);

        private void OnFormChanged(PlayerForm form)
        {
            string formName = formController ? formController.Current.displayName
                : (form == PlayerForm.Robot ? "HEAVY ROBOT" : "MAFIA HERO");
            SetForm(formName);
            if (robotButtonLabel) robotButtonLabel.text = form == PlayerForm.Robot ? "HERO" : "ROBOT";
            if (formText)
                formText.color = form == PlayerForm.Robot ? new Color(1f, 0.55f, 0.2f) : new Color(1f, 0.8f, 0.2f);
        }

        private void OnTimeStopChanged(bool stopped)
        {
            if (timeStopOverlay) timeStopOverlay.enabled = stopped;
            if (timeStopCountdown)
            {
                timeStopCountdown.enabled = stopped;
                if (!stopped) timeStopCountdown.text = string.Empty;
            }
            if (stopped) ShowToast("TIME STOP! Duniya ruk gayi hai", 2f);
        }

        private void UpdateTimeStop()
        {
            if (!TimeManager.IsTimeStopped || !TimeManager.Instance) return;
            float remaining = TimeManager.Instance.Remaining;
            if (timeStopCountdown) timeStopCountdown.text = $"TIME STOP  {remaining:0.0}s";
            if (timeStopOverlay)
            {
                float pulse = 0.85f + Mathf.Sin(Time.time * 6f) * 0.15f;
                Color c = timeStopTint;
                c.a *= remaining < 2f ? pulse * (0.5f + 0.5f * Mathf.Repeat(Time.time * 4f, 1f)) : pulse;
                timeStopOverlay.color = c;
            }
        }

        private void OnPlayerStateChanged(MoveState state)
        {
            bool vertical = state != MoveState.Ground;
            if (flyUpButton) flyUpButton.gameObject.SetActive(vertical);
            if (flyDownButton) flyDownButton.gameObject.SetActive(vertical);

            if (state == MoveState.Swim)
            {
                if (flyUpLabel) flyUpLabel.text = "SWIM\nUP";
                if (flyDownLabel) flyDownLabel.text = "DIVE";
            }
            else
            {
                if (flyUpLabel) flyUpLabel.text = "FLY\nUP";
                if (flyDownLabel) flyDownLabel.text = "FLY\nDOWN";
            }

            if (flightButtonLabel) flightButtonLabel.text = state == MoveState.Flight ? "LAND" : "FLIGHT";
            if (jumpButton) jumpButton.gameObject.SetActive(state != MoveState.Flight);
        }

        private void UpdateSpeed()
        {
            if (!speedText || !player) return;
            int kmh = Mathf.RoundToInt(player.CurrentSpeed * 3.6f);
            string mode = player.State == MoveState.Flight
                ? (player.IsSupersonic ? "SUPERSONIC" : "FLYING")
                : player.State == MoveState.Swim ? "SWIMMING" : "ON FOOT";
            speedText.text = $"{mode}  {kmh} km/h  ALT {Mathf.RoundToInt(player.Altitude)} m";
        }

        private void UpdateSiren()
        {
            if (!sirenIcon) return;
            if (WantedLevel <= 0)
            {
                sirenIcon.color = new Color(1f, 1f, 1f, 0.15f);
                return;
            }
            bool red = Mathf.Repeat(Time.time * 4f, 2f) < 1f;
            sirenIcon.color = red ? new Color(1f, 0.1f, 0.1f, 1f) : new Color(0.1f, 0.35f, 1f, 1f);
        }

        [ContextMenu("Debug/Wanted +1")]
        private void DebugWantedUp() => SetWanted(WantedLevel + 1);
    }
}
