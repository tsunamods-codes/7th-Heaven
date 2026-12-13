using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AppCore;
using Iros.Workshop;
using SDL3;

namespace AppUI.Classes
{
    internal sealed class GameController : IDisposable
    {
        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        // FFNx exposes these SDL inputs as FF7 buttons 1 through 13.
        private static readonly SDL.GamepadButton[] Buttons =
        {
            SDL.GamepadButton.West,
            SDL.GamepadButton.South,
            SDL.GamepadButton.East,
            SDL.GamepadButton.North,
            SDL.GamepadButton.LeftShoulder,
            SDL.GamepadButton.RightShoulder,
            SDL.GamepadButton.Invalid,
            SDL.GamepadButton.Invalid,
            SDL.GamepadButton.Back,
            SDL.GamepadButton.Start,
            SDL.GamepadButton.LeftStick,
            SDL.GamepadButton.RightStick,
            SDL.GamepadButton.Guide,
        };

        private IntPtr _gamepad;
        private IntPtr _joystick;
        private IntPtr _haptic;
        private int _hapticEffect = -1;
        private bool _nativeRumble;
        private DateTime _nativeRumbleUntil;
        private bool _preferHaptic;
        private uint _deviceId;
        private bool _initialized;
        private bool _hapticsInitialized;
        private uint[] _devices = Array.Empty<uint>();
        private DateTime _nextDeviceRetry;
        private bool _retryDeviceSelection;

        internal bool CanRumble =>
            _joystick != IntPtr.Zero && (_nativeRumble || _haptic != IntPtr.Zero);

        internal SDL.GamepadType ControllerType =>
            _gamepad != IntPtr.Zero
                ? SDL.GetRealGamepadTypeForID(_deviceId)
                : SDL.GamepadType.Unknown;

        internal ControllerGlyphVariant GlyphVariant =>
            _gamepad != IntPtr.Zero
                ? ControllerGlyphs.GetVariant(
                    ControllerType,
                    SDL.GetJoystickVendorForID(_deviceId),
                    SDL.GetJoystickProductForID(_deviceId),
                    SDL.GetGamepadName(_gamepad)
                )
                : ControllerGlyphVariant.Default;

        internal void Initialize()
        {
            if (!SDL.SetHint(SDL.Hints.JoystickHIDAPIPS3, "1"))
                Logger.Warn("SDL could not set the PS3 joystick hint: {0}", SDL.GetError());
            if (!SDL.SetHint(SDL.Hints.JoystickHIDAPIPS3SixAxisDriver, "1"))
                Logger.Warn("SDL could not set the PS3 Sixaxis hint: {0}", SDL.GetError());
            if (
                !SDL.SetHint(SDL.Hints.JoystickAllowBackgroundEvents, "1")
                && SDL.GetHint(SDL.Hints.JoystickAllowBackgroundEvents) != "1"
            )
                throw new InvalidOperationException(
                    string.Format(
                        ResourceHelper.Get(StringKey.ControllerJoystickSetupFailed),
                        SDL.GetError()
                    )
                );
            if (!SDL.InitSubSystem(SDL.InitFlags.Gamepad))
                throw new InvalidOperationException(
                    string.Format(
                        ResourceHelper.Get(StringKey.ControllerGamepadInitFailed),
                        SDL.GetError()
                    )
                );

            _initialized = true;
            _hapticsInitialized = SDL.InitSubSystem(SDL.InitFlags.Haptic);
            if (!_hapticsInitialized)
                Logger.Warn("SDL haptic initialization failed: {0}", SDL.GetError());

            if (string.IsNullOrWhiteSpace(Sys.Settings?.FF7Exe))
                throw new InvalidOperationException(
                    ResourceHelper.Get(StringKey.ControllerGamePathRequired)
                );
            string gameDirectory = Path.GetDirectoryName(Sys.Settings.FF7Exe);
            if (string.IsNullOrEmpty(gameDirectory))
                throw new InvalidOperationException(
                    ResourceHelper.Get(StringKey.ControllerGamePathDirectoryRequired)
                );
            string mappings = Path.Combine(gameDirectory, "gamecontrollerdb.txt");
            if (File.Exists(mappings) && SDL.AddGamepadMappingsFromFile(mappings) < 0)
                throw new InvalidOperationException(
                    string.Format(
                        ResourceHelper.Get(StringKey.ControllerMappingsLoadFailed),
                        SDL.GetError()
                    )
                );
        }

        internal GamePadButton? ReadPressedButton()
        {
            bool remapped = false;
            while (SDL.PollEvent(out SDL.Event sdlEvent))
                remapped |= (SDL.EventType)sdlEvent.Type == SDL.EventType.GamepadRemapped;
            uint[] devices = SDL.GetJoysticks(out _);
            if (devices == null)
                throw new InvalidOperationException(
                    string.Format(
                        ResourceHelper.Get(StringKey.ControllerEnumerationFailed),
                        SDL.GetError()
                    )
                );

            if (
                remapped
                || !_devices.SequenceEqual(devices)
                || (_joystick != IntPtr.Zero && !SDL.JoystickConnected(_joystick))
                || (
                    (_joystick == IntPtr.Zero || _retryDeviceSelection)
                    && devices.Length > 0
                    && DateTime.UtcNow >= _nextDeviceRetry
                )
            )
            {
                _devices = devices;
                if (_joystick != IntPtr.Zero && !SDL.JoystickConnected(_joystick))
                    CloseDevice();
                SelectDevice(devices);
                _nextDeviceRetry = DateTime.UtcNow.AddSeconds(1);
            }

            if (_joystick == IntPtr.Zero)
                return null;

            for (int i = 0; i < Buttons.Length; i++)
            {
                bool pressed =
                    i == 6 || i == 7 ? TriggerPressed(i == 6) : ButtonPressed(i, Buttons[i]);
                if (pressed)
                    return (GamePadButton)i;
            }

            int x =
                _gamepad != IntPtr.Zero
                    ? SDL.GetGamepadAxis(_gamepad, SDL.GamepadAxis.LeftX)
                    : RawAxis(0);
            int y =
                _gamepad != IntPtr.Zero
                    ? SDL.GetGamepadAxis(_gamepad, SDL.GamepadAxis.LeftY)
                    : RawAxis(1);
            if (DirectionPressed(SDL.GamepadButton.DPadUp, SDL.JoystickHat.Up) || y < -16384)
                return GamePadButton.Up;
            if (DirectionPressed(SDL.GamepadButton.DPadDown, SDL.JoystickHat.Down) || y > 16384)
                return GamePadButton.Down;
            if (DirectionPressed(SDL.GamepadButton.DPadLeft, SDL.JoystickHat.Left) || x < -16384)
                return GamePadButton.Left;
            if (DirectionPressed(SDL.GamepadButton.DPadRight, SDL.JoystickHat.Right) || x > 16384)
                return GamePadButton.Right;
            return null;
        }

        private void SelectDevice(uint[] devices)
        {
            // Match FFNx's preference for Xbox devices, then rumble-capable devices.
            _retryDeviceSelection = false;
            var candidates = devices
                .Select(id => new
                {
                    Id = id,
                    Mapped = SDL.IsGamepad(id),
                    Type = SDL.IsGamepad(id)
                        ? SDL.GetRealGamepadTypeForID(id)
                        : SDL.GamepadType.Unknown,
                })
                .ToList();
            int nonXboxCount = candidates.Count(c =>
                c.Type != SDL.GamepadType.Xbox360 && c.Type != SDL.GamepadType.XboxOne
            );

            var ranked = new List<(uint Id, bool Mapped, int Priority)>();
            foreach (var candidate in candidates)
            {
                int priority =
                    candidate.Type == SDL.GamepadType.Xbox360
                    || candidate.Type == SDL.GamepadType.XboxOne
                        ? 2
                        : 0;
                if (priority == 0 && nonXboxCount > 1 && HasRumble(candidate.Id, candidate.Mapped))
                    priority = 1;
                ranked.Add((candidate.Id, candidate.Mapped, priority));
            }

            foreach (
                var candidate in ranked
                    .OrderByDescending(c => c.Priority)
                    .ThenByDescending(c => c.Id == _deviceId)
            )
            {
                if (candidate.Id == _deviceId && candidate.Mapped == (_gamepad != IntPtr.Zero))
                {
                    if (_haptic == IntPtr.Zero && (_preferHaptic || !_nativeRumble))
                        OpenSelectedHaptic();
                    return;
                }
                IntPtr gamepad = candidate.Mapped ? SDL.OpenGamepad(candidate.Id) : IntPtr.Zero;
                IntPtr joystick = candidate.Mapped
                    ? (gamepad != IntPtr.Zero ? SDL.GetGamepadJoystick(gamepad) : IntPtr.Zero)
                    : SDL.OpenJoystick(candidate.Id);
                if (joystick == IntPtr.Zero)
                {
                    Logger.Warn(
                        "SDL could not open controller {0}: {1}",
                        candidate.Id,
                        SDL.GetError()
                    );
                    _retryDeviceSelection = true;
                    if (gamepad != IntPtr.Zero)
                        SDL.CloseGamepad(gamepad);
                    continue;
                }
                CloseDevice();
                _gamepad = gamepad;
                _joystick = joystick;
                _deviceId = candidate.Id;
                _nativeRumble = SDL.GetBooleanProperty(
                    SDL.GetJoystickProperties(_joystick),
                    SDL.Props.JoystickCapRumbleBoolean,
                    false
                );
                SDL.GamepadType type = candidate.Mapped
                    ? SDL.GetRealGamepadTypeForID(candidate.Id)
                    : SDL.GamepadType.Unknown;
                _preferHaptic = type != SDL.GamepadType.Xbox360 && type != SDL.GamepadType.XboxOne;
                if (_preferHaptic || !_nativeRumble)
                    OpenSelectedHaptic();
                return;
            }
            CloseDevice();
        }

        private void OpenSelectedHaptic()
        {
            if (!_hapticsInitialized || !SDL.IsJoystickHaptic(_joystick))
                return;
            _haptic = SDL.OpenHapticFromJoystick(_joystick);
            if (_haptic == IntPtr.Zero)
            {
                Logger.Warn("SDL could not open controller haptics: {0}", SDL.GetError());
                _retryDeviceSelection = true;
            }
            else if ((SDL.GetHapticFeatures(_haptic) & SDL.HAPTIC_SQUARE) == 0)
            {
                SDL.CloseHaptic(_haptic);
                _haptic = IntPtr.Zero;
            }
        }

        internal void TestRumble()
        {
            if (!CanRumble || !SDL.JoystickConnected(_joystick))
                throw new InvalidOperationException(
                    ResourceHelper.Get(StringKey.ControllerCannotRumble)
                );

            if (_haptic != IntPtr.Zero && (_preferHaptic || !_nativeRumble))
            {
                if (PlayHapticTest())
                    return;
                string error = SDL.GetError();
                if (!_nativeRumble)
                    throw new InvalidOperationException(
                        string.Format(
                            ResourceHelper.Get(StringKey.ControllerHapticTestFailed),
                            error
                        )
                    );
                Logger.Warn("SDL haptic test failed; trying native rumble: {0}", error);
            }

            if (_nativeRumble)
            {
                bool success =
                    _gamepad != IntPtr.Zero
                        ? SDL.RumbleGamepad(
                            _gamepad,
                            (ushort)short.MaxValue,
                            (ushort)short.MaxValue,
                            500
                        )
                        : SDL.RumbleJoystick(_joystick, short.MaxValue, short.MaxValue, 500);
                if (success)
                {
                    _nativeRumbleUntil = DateTime.UtcNow.AddMilliseconds(500);
                    return;
                }
                string error = SDL.GetError();
                if (_haptic == IntPtr.Zero && !_preferHaptic)
                    OpenSelectedHaptic();
                if (!_preferHaptic && _haptic != IntPtr.Zero && PlayHapticTest())
                {
                    Logger.Warn("SDL native rumble failed; used haptics instead: {0}", error);
                    return;
                }
                throw new InvalidOperationException(
                    string.Format(ResourceHelper.Get(StringKey.ControllerRumbleTestFailed), error)
                );
            }
        }

        private bool PlayHapticTest()
        {
            if (_hapticEffect >= 0)
            {
                SDL.DestroyHapticEffect(_haptic, _hapticEffect);
                _hapticEffect = -1;
            }
            SDL.HapticEffect effect = new SDL.HapticEffect();
            effect.Periodic.Type = (ushort)SDL.HAPTIC_SQUARE;
            effect.Periodic.Direction.Type = SDL.HAPTIC_POLAR;
            effect.Periodic.Length = 500;
            effect.Periodic.Period = 50;
            effect.Periodic.Magnitude = 16384;
            effect.Periodic.AttackLength = 10;
            effect.Periodic.FadeLength = 100;
            _hapticEffect = SDL.CreateHapticEffect(_haptic, ref effect);
            return _hapticEffect >= 0 && SDL.RunHapticEffect(_haptic, _hapticEffect, 1);
        }

        private bool HasRumble(uint id, bool mapped)
        {
            if (id == _deviceId && _haptic != IntPtr.Zero)
                return true;
            IntPtr gamepad = mapped ? SDL.OpenGamepad(id) : IntPtr.Zero;
            IntPtr joystick = mapped
                ? (gamepad != IntPtr.Zero ? SDL.GetGamepadJoystick(gamepad) : IntPtr.Zero)
                : SDL.OpenJoystick(id);
            if (joystick == IntPtr.Zero)
            {
                Logger.Warn("SDL could not probe controller {0}: {1}", id, SDL.GetError());
                _retryDeviceSelection = true;
                if (gamepad != IntPtr.Zero)
                    SDL.CloseGamepad(gamepad);
                return false;
            }

            bool rumble = SDL.GetBooleanProperty(
                SDL.GetJoystickProperties(joystick),
                SDL.Props.JoystickCapRumbleBoolean,
                false
            );
            if (!rumble && _hapticsInitialized && SDL.IsJoystickHaptic(joystick))
            {
                IntPtr haptic = SDL.OpenHapticFromJoystick(joystick);
                if (haptic != IntPtr.Zero)
                {
                    rumble = (SDL.GetHapticFeatures(haptic) & SDL.HAPTIC_SQUARE) != 0;
                    SDL.CloseHaptic(haptic);
                }
                else
                {
                    Logger.Warn("SDL could not probe controller haptics: {0}", SDL.GetError());
                    _retryDeviceSelection = true;
                }
            }
            if (gamepad != IntPtr.Zero)
                SDL.CloseGamepad(gamepad);
            else
                SDL.CloseJoystick(joystick);
            return rumble;
        }

        private bool ButtonPressed(int index, SDL.GamepadButton button) =>
            _gamepad != IntPtr.Zero
                ? SDL.GetGamepadButton(_gamepad, button)
                : index < SDL.GetNumJoystickButtons(_joystick)
                    && SDL.GetJoystickButton(_joystick, index);

        private bool TriggerPressed(bool left) =>
            _gamepad != IntPtr.Zero
                ? SDL.GetGamepadAxis(
                    _gamepad,
                    left ? SDL.GamepadAxis.LeftTrigger : SDL.GamepadAxis.RightTrigger
                )
                    > 0.85f * short.MaxValue
                : ButtonPressed(left ? 6 : 7, SDL.GamepadButton.Invalid);

        private int RawAxis(int axis) =>
            axis < SDL.GetNumJoystickAxes(_joystick) ? SDL.GetJoystickAxis(_joystick, axis) : 0;

        private bool DirectionPressed(SDL.GamepadButton button, SDL.JoystickHat direction) =>
            _gamepad != IntPtr.Zero
                ? SDL.GetGamepadButton(_gamepad, button)
                : SDL.GetNumJoystickHats(_joystick) > 0
                    && (SDL.GetJoystickHat(_joystick, 0) & direction) != 0;

        private void CloseDevice()
        {
            if (_haptic != IntPtr.Zero)
            {
                if (_hapticEffect >= 0)
                    SDL.DestroyHapticEffect(_haptic, _hapticEffect);
                SDL.CloseHaptic(_haptic);
            }
            _haptic = IntPtr.Zero;
            _hapticEffect = -1;
            if (
                DateTime.UtcNow < _nativeRumbleUntil
                && _joystick != IntPtr.Zero
                && SDL.JoystickConnected(_joystick)
            )
            {
                bool stopped =
                    _gamepad != IntPtr.Zero
                        ? SDL.RumbleGamepad(_gamepad, 0, 0, 0)
                        : SDL.RumbleJoystick(_joystick, 0, 0, 0);
                if (!stopped)
                    Logger.Warn("SDL could not stop controller rumble: {0}", SDL.GetError());
            }
            _nativeRumble = false;
            _nativeRumbleUntil = default;
            if (_gamepad != IntPtr.Zero)
                SDL.CloseGamepad(_gamepad);
            else if (_joystick != IntPtr.Zero)
                SDL.CloseJoystick(_joystick);
            _gamepad = IntPtr.Zero;
            _joystick = IntPtr.Zero;
            _deviceId = 0;
        }

        public void Dispose()
        {
            CloseDevice();
            if (_hapticsInitialized)
                SDL.QuitSubSystem(SDL.InitFlags.Haptic);
            if (_initialized)
                SDL.QuitSubSystem(SDL.InitFlags.Gamepad);
            _initialized = false;
            _hapticsInitialized = false;
        }
    }
}
