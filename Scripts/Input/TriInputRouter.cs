using System;
using System.Collections.Generic;
using Godot;
using ImmuneVector.Core;

namespace ImmuneVector.InputSystem
{
    public enum ActiveInputScheme
    {
        Keyboard,
        Gamepad,
        Touch
    }

    public enum TouchSteeringMode
    {
        CardinalPad,
        SwipeTrackpad
    }

    public sealed class TriInputRouter
    {
        public ActiveInputScheme ActiveScheme { get; private set; } = ActiveInputScheme.Keyboard;
        public int LastGamepadDevice { get; private set; }
        public bool HapticsEnabled { get; set; } = true;

        private readonly List<CardinalDir> _keyStack = new List<CardinalDir>(4);
        private readonly List<CardinalDir> _dpadStack = new List<CardinalDir>(4);

        private CardinalDir _stickLockedDir = CardinalDir.None;
        private CardinalDir _touchDir = CardinalDir.None;
        private bool _touchOverdriveHeld;
        private bool _touchAbilityQueued;
        private bool _touchCancelCutQueued;

        private bool _keyOverdriveHeld;
        private bool _padOverdriveHeld;
        private bool _abilityQueued;
        private bool _pauseQueued;
        private bool _confirmQueued;
        private bool _backQueued;
        private bool _toggleDiveModeQueued;
        private bool _toggleFullscreenQueued;

        private const float StickDeadzone = 0.28f;
        private const float StickHysteresis = 0.14f;

        public bool IsTouchPlatform =>
            OS.HasFeature("mobile") || OS.HasFeature("android") || OS.HasFeature("ios") || DisplayServer.IsTouchscreenAvailable();

        public TriInputRouter()
        {
            if (IsTouchPlatform)
                ActiveScheme = ActiveInputScheme.Touch;
        }

        public void SetTouchState(CardinalDir dir, bool overdriveHeld, bool abilityJustPressed, bool cancelCutRequested = false)
        {
            if (dir != CardinalDir.None || overdriveHeld || abilityJustPressed || cancelCutRequested)
                ActiveScheme = ActiveInputScheme.Touch;

            _touchDir = dir;
            _touchOverdriveHeld = overdriveHeld;
            if (abilityJustPressed)
                _touchAbilityQueued = true;
            if (cancelCutRequested)
                _touchCancelCutQueued = true;
        }

        public void ClearHeldInputs()
        {
            _keyStack.Clear();
            _dpadStack.Clear();
            _keyOverdriveHeld = false;
            _padOverdriveHeld = false;
            _touchDir = CardinalDir.None;
            _touchOverdriveHeld = false;
            _touchCancelCutQueued = false;
            _stickLockedDir = CardinalDir.None;
        }

        public void QueuePauseFromUi() => _pauseQueued = true;

        public void HandleInputEvent(InputEvent @event)
        {
            switch (@event)
            {
                case InputEventKey key when !key.Echo:
                    ActiveScheme = ActiveInputScheme.Keyboard;
                    HandleKeyEvent(key);
                    break;

                case InputEventJoypadButton joyBtn:
                    ActiveScheme = ActiveInputScheme.Gamepad;
                    LastGamepadDevice = joyBtn.Device;
                    HandleJoyButtonEvent(joyBtn);
                    break;

                case InputEventJoypadMotion joyMotion:
                    if (MathF.Abs(joyMotion.AxisValue) > 0.35f)
                    {
                        ActiveScheme = ActiveInputScheme.Gamepad;
                        LastGamepadDevice = joyMotion.Device;
                    }
                    break;

                case InputEventScreenTouch:
                case InputEventScreenDrag:
                    ActiveScheme = ActiveInputScheme.Touch;
                    break;
            }
        }

        public InputSnapshot PollGameplayInput()
        {
            CardinalDir stickDir = ReadCardinalAnalogStick();
            CardinalDir dir = CardinalDir.None;

            if (_touchDir != CardinalDir.None)
                dir = _touchDir;
            else if (_dpadStack.Count > 0)
                dir = _dpadStack[_dpadStack.Count - 1];
            else if (stickDir != CardinalDir.None)
                dir = stickDir;
            else if (_keyStack.Count > 0)
                dir = _keyStack[_keyStack.Count - 1];

            bool rtHeld = Input.GetJoyAxis(LastGamepadDevice, JoyAxis.TriggerRight) > 0.35f;
            bool ability = _abilityQueued || _touchAbilityQueued;
            _abilityQueued = false;
            _touchAbilityQueued = false;
            bool cancelCut = _touchCancelCutQueued;
            _touchCancelCutQueued = false;

            return new InputSnapshot
            {
                MoveDir = dir,
                OverdriveHeld = _keyOverdriveHeld || _padOverdriveHeld || rtHeld || _touchOverdriveHeld,
                AbilityPressed = ability,
                CancelCutPressed = cancelCut
            };
        }

        public bool ConsumePausePressed()
        {
            bool v = _pauseQueued;
            _pauseQueued = false;
            return v;
        }

        public bool ConsumeConfirmPressed()
        {
            bool v = _confirmQueued;
            _confirmQueued = false;
            return v;
        }

        public bool ConsumeBackPressed()
        {
            bool v = _backQueued;
            _backQueued = false;
            return v;
        }

        public bool ConsumeToggleDiveModePressed()
        {
            bool v = _toggleDiveModeQueued;
            _toggleDiveModeQueued = false;
            return v;
        }

        public bool ConsumeToggleFullscreenPressed()
        {
            bool v = _toggleFullscreenQueued;
            _toggleFullscreenQueued = false;
            return v;
        }

        public void TriggerHaptic(float intensity, int durationMs)
        {
            if (!HapticsEnabled) return;

            if (ActiveScheme == ActiveInputScheme.Gamepad)
            {
                float weak = Math.Clamp(intensity * 0.65f, 0.08f, 1f);
                float strong = Math.Clamp(intensity, 0.05f, 1f);
                Input.StartJoyVibration(LastGamepadDevice, weak, strong, durationMs / 1000f);
            }
            else if (ActiveScheme == ActiveInputScheme.Touch && IsTouchPlatform)
            {
                Input.VibrateHandheld(Math.Clamp(durationMs, 8, 120), Math.Clamp(intensity, 0.1f, 1f));
            }
        }

        public string GetPromptHint(DiveMode diveMode)
        {
            string diveLabel = diveMode == DiveMode.ModernPushToDive ? "Boost" : "Cut";
            return ActiveScheme switch
            {
                ActiveInputScheme.Gamepad => $"D-PAD/STICK Move  |  A/RT {diveLabel}  |  X/LB Clot  |  START Pause",
                ActiveInputScheme.Touch => $"DRAG Move  |  LIFT FINGER Undo Cut  |  TAP FRAME Drive  |  2ND FINGER {diveLabel}",
                _ => $"WASD Move  |  SPACE {diveLabel}  |  E Clot  |  CLICK FRAME Drive  |  ESC Menu  |  F11 Full"
            };
        }

        private void HandleKeyEvent(InputEventKey key)
        {
            CardinalDir dir = key.Keycode switch
            {
                Key.W or Key.Up => CardinalDir.Up,
                Key.S or Key.Down => CardinalDir.Down,
                Key.A or Key.Left => CardinalDir.Left,
                Key.D or Key.Right => CardinalDir.Right,
                _ => CardinalDir.None
            };

            if (dir != CardinalDir.None)
            {
                UpdateDirStack(_keyStack, dir, key.Pressed);
                return;
            }

            switch (key.Keycode)
            {
                case Key.Space:
                case Key.Shift:
                    _keyOverdriveHeld = key.Pressed;
                    if (key.Pressed && key.Keycode == Key.Space)
                        _confirmQueued = true;
                    break;
                case Key.E:
                case Key.J:
                case Key.Ctrl:
                    if (key.Pressed) _abilityQueued = true;
                    break;
                case Key.Escape:
                case Key.P:
                    if (key.Pressed)
                        _pauseQueued = true;
                    break;
                case Key.Enter:
                case Key.KpEnter:
                    if (key.Pressed) _confirmQueued = true;
                    break;
                case Key.Backspace:
                    if (key.Pressed) _backQueued = true;
                    break;
                case Key.F2:
                    if (key.Pressed) _toggleDiveModeQueued = true;
                    break;
                case Key.F11:
                    if (key.Pressed) _toggleFullscreenQueued = true;
                    break;
            }
        }

        private void HandleJoyButtonEvent(InputEventJoypadButton btn)
        {
            CardinalDir dpad = btn.ButtonIndex switch
            {
                JoyButton.DpadUp => CardinalDir.Up,
                JoyButton.DpadDown => CardinalDir.Down,
                JoyButton.DpadLeft => CardinalDir.Left,
                JoyButton.DpadRight => CardinalDir.Right,
                _ => CardinalDir.None
            };

            if (dpad != CardinalDir.None)
            {
                UpdateDirStack(_dpadStack, dpad, btn.Pressed);
                return;
            }

            switch (btn.ButtonIndex)
            {
                case JoyButton.A:
                    _padOverdriveHeld = btn.Pressed;
                    if (btn.Pressed) _confirmQueued = true;
                    break;
                case JoyButton.X:
                case JoyButton.LeftShoulder:
                    if (btn.Pressed) _abilityQueued = true;
                    break;
                case JoyButton.B:
                    if (btn.Pressed) _backQueued = true;
                    break;
                case JoyButton.Start:
                    if (btn.Pressed) _pauseQueued = true;
                    break;
            }
        }

        private CardinalDir ReadCardinalAnalogStick()
        {
            float ax = Input.GetJoyAxis(LastGamepadDevice, JoyAxis.LeftX);
            float ay = Input.GetJoyAxis(LastGamepadDevice, JoyAxis.LeftY);
            float mag = MathF.Sqrt(ax * ax + ay * ay);

            if (mag < StickDeadzone)
            {
                _stickLockedDir = CardinalDir.None;
                return CardinalDir.None;
            }

            float absX = MathF.Abs(ax);
            float absY = MathF.Abs(ay);

            // Apply hysteresis so minor diagonal wobble does not flip cardinal axis unintentionally.
            bool horizontalLocked = _stickLockedDir == CardinalDir.Left || _stickLockedDir == CardinalDir.Right;
            bool verticalLocked = _stickLockedDir == CardinalDir.Up || _stickLockedDir == CardinalDir.Down;

            bool chooseHorizontal;
            if (horizontalLocked)
                chooseHorizontal = absX + StickHysteresis >= absY;
            else if (verticalLocked)
                chooseHorizontal = absX > absY + StickHysteresis;
            else
                chooseHorizontal = absX >= absY;

            _stickLockedDir = chooseHorizontal
                ? (ax >= 0f ? CardinalDir.Right : CardinalDir.Left)
                : (ay >= 0f ? CardinalDir.Down : CardinalDir.Up);

            return _stickLockedDir;
        }

        private static void UpdateDirStack(List<CardinalDir> stack, CardinalDir dir, bool pressed)
        {
            stack.Remove(dir);
            if (pressed)
                stack.Add(dir);
        }
    }
}
