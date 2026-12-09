using System;
using UnityEngine;
using MafiaHero.UI;

namespace MafiaHero.Controls
{
    /// <summary>
    /// Single source of truth for all player input.
    /// Merges the mobile HUD (joystick, look area, buttons) with keyboard/mouse for Editor / PC testing.
    /// Gameplay scripts ONLY read from this hub, never from Input directly.
    ///
    /// Keyboard (testing): WASD/Arrows = move, Right-Mouse drag = look, Space = jump / fly up / swim up,
    /// Ctrl or C = fly down / dive, Shift = sprint / supersonic boost, F = flight toggle,
    /// Q = Energy Blast, E = Freeze, T = Time Stop, R = Robot Transform (Phase 2).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInputHub : MonoBehaviour
    {
        public static PlayerInputHub Instance { get; private set; }

        [Header("Touch Sources")]
        [SerializeField] private VirtualJoystick moveJoystick;
        [SerializeField] private TouchLookArea lookArea;

        [Header("Keyboard & Mouse (Editor / PC testing)")]
        [SerializeField] private bool enableKeyboardMouse = true;
        [Tooltip("Degrees of camera rotation per pixel of mouse movement.")]
        [SerializeField] private float mouseLookSensitivity = 0.15f;

        // ---- Continuous values ----
        public Vector2 Move { get; private set; }
        /// <summary>Camera look delta in DEGREES for this frame (x = yaw, y = pitch).</summary>
        public Vector2 Look { get; private set; }
        public bool FlyUpHeld => touchFlyUp || keyFlyUp;
        public bool FlyDownHeld => touchFlyDown || keyFlyDown;
        public bool BoostHeld => touchBoost || keyBoost;

        // ---- One-shot actions ----
        public event Action FlightTogglePressed;
        public event Action BlastPressed;
        public event Action FreezePressed;
        public event Action TimeStopPressed;
        public event Action TransformPressed;

        /// <summary>Fired when a button is pressed but no system listens yet (e.g. Phase 2 powers).</summary>
        public event Action<string> ActionUnavailable;

        private bool touchFlyUp, touchFlyDown, touchBoost;
        private bool keyFlyUp, keyFlyDown, keyBoost;
        private bool jumpQueued;

        private void Awake()
        {
            if (Instance != null && Instance != this)
                Debug.LogWarning("[PlayerInputHub] More than one hub in scene. Using the newest one.", this);
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetTouchSources(VirtualJoystick joystick, TouchLookArea look)
        {
            moveJoystick = joystick;
            lookArea = look;
        }

        private void Update()
        {
            Vector2 move = moveJoystick ? moveJoystick.Value : Vector2.zero;
            Vector2 look = lookArea ? lookArea.ConsumeDelta() : Vector2.zero;

            keyFlyUp = keyFlyDown = keyBoost = false;
            if (enableKeyboardMouse) ReadKeyboardMouse(ref move, ref look);

            Move = Vector2.ClampMagnitude(move, 1f);
            Look = look;
        }

        private void ReadKeyboardMouse(ref Vector2 move, ref Vector2 look)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                float x = ((kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1f : 0f)
                        - ((kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? 1f : 0f);
                float y = ((kb.wKey.isPressed || kb.upArrowKey.isPressed) ? 1f : 0f)
                        - ((kb.sKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f);
                Vector2 k = new Vector2(x, y);
                if (k.sqrMagnitude > move.sqrMagnitude) move = k;

                keyFlyUp = kb.spaceKey.isPressed;
                keyFlyDown = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
                keyBoost = kb.leftShiftKey.isPressed;

                if (kb.spaceKey.wasPressedThisFrame) jumpQueued = true;
                if (kb.fKey.wasPressedThisFrame) PressFlightToggle();
                if (kb.qKey.wasPressedThisFrame) PressBlast();
                if (kb.eKey.wasPressedThisFrame) PressFreeze();
                if (kb.tKey.wasPressedThisFrame) PressTimeStop();
                if (kb.rKey.wasPressedThisFrame) PressTransform();
            }

            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
                look += mouse.delta.ReadValue() * mouseLookSensitivity;
#elif ENABLE_LEGACY_INPUT_MANAGER
            float x = ((UnityEngine.Input.GetKey(KeyCode.D) || UnityEngine.Input.GetKey(KeyCode.RightArrow)) ? 1f : 0f)
                    - ((UnityEngine.Input.GetKey(KeyCode.A) || UnityEngine.Input.GetKey(KeyCode.LeftArrow)) ? 1f : 0f);
            float y = ((UnityEngine.Input.GetKey(KeyCode.W) || UnityEngine.Input.GetKey(KeyCode.UpArrow)) ? 1f : 0f)
                    - ((UnityEngine.Input.GetKey(KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.DownArrow)) ? 1f : 0f);
            Vector2 k = new Vector2(x, y);
            if (k.sqrMagnitude > move.sqrMagnitude) move = k;

            keyFlyUp = UnityEngine.Input.GetKey(KeyCode.Space);
            keyFlyDown = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.C);
            keyBoost = UnityEngine.Input.GetKey(KeyCode.LeftShift);

            if (UnityEngine.Input.GetKeyDown(KeyCode.Space)) jumpQueued = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.F)) PressFlightToggle();
            if (UnityEngine.Input.GetKeyDown(KeyCode.Q)) PressBlast();
            if (UnityEngine.Input.GetKeyDown(KeyCode.E)) PressFreeze();
            if (UnityEngine.Input.GetKeyDown(KeyCode.T)) PressTimeStop();
            if (UnityEngine.Input.GetKeyDown(KeyCode.R)) PressTransform();

            if (UnityEngine.Input.GetMouseButton(1))
                look += new Vector2(UnityEngine.Input.GetAxisRaw("Mouse X"), UnityEngine.Input.GetAxisRaw("Mouse Y"))
                        * mouseLookSensitivity * 20f;
#endif
        }

        // ================= HUD hooks (called by HUDManager / buttons) =================

        /// <summary>Returns true once per jump press, then clears it.</summary>
        public bool ConsumeJump()
        {
            bool j = jumpQueued;
            jumpQueued = false;
            return j;
        }

        public void PressJump() => jumpQueued = true;
        public void SetFlyUp(bool held) => touchFlyUp = held;
        public void SetFlyDown(bool held) => touchFlyDown = held;
        public void SetBoost(bool held) => touchBoost = held;

        public void PressFlightToggle() => Fire(FlightTogglePressed, "Supersonic Flight");
        public void PressBlast() => Fire(BlastPressed, "Energy Blast");
        public void PressFreeze() => Fire(FreezePressed, "Freeze");
        public void PressTimeStop() => Fire(TimeStopPressed, "Time Stop");
        public void PressTransform() => Fire(TransformPressed, "Robot Transform");

        private void Fire(Action action, string actionName)
        {
            if (action != null) action.Invoke();
            else ActionUnavailable?.Invoke(actionName);
        }
    }
}
