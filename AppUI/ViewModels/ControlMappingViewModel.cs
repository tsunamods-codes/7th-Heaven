using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using AppCore;
using AppUI;
using AppUI.Classes;
using AppUI.ViewModels;
using AppUI.Windows;
using Iros.Workshop;
using SDL3;

namespace AppUI.ViewModels
{
    public class ControlMappingViewModel : ViewModelBase
    {
        private enum CaptureState
        {
            NotCapturing,
            CaptureKeyboard,
            CaptureController,
        }

        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        private List<string> _defaultControlNames = new List<string>()
        {
            "[Default] Steam KB+PlayStation (Stock)",
            "[Default-Alt] Steam KB+PlayStation (Swap AB-XO)",
            "1998 KB+PlayStation (Stock)",
            "1998 KB+PlayStation (Swap AB-XO)",
            "unab0mb's Choice+PlayStation (Stock)",
            "unab0mb's Choice+PlayStation (Swap AB-XO)",
        };

        private bool _isCapturing;
        private GameControl _controlToCapture;
        private CaptureState _captureState;
        private bool _hasUnsavedChanges;
        private string _selectedGameConfigOption;
        private Dictionary<GameControl, int?> _savedKeyboardInputs;
        private Dictionary<GameControl, int?> _savedGamepadInputs;

        private GameController _controller;
        private DispatcherTimer _controllerTimer;
        private bool _waitForControllerRelease;
        private bool _canTestRumble;
        private SDL.GamepadType _controllerType = SDL.GamepadType.Unknown;
        private ControllerGlyphVariant _controllerGlyphVariant;

        private string _okKeyboardText;
        private string _cancelKeyboardText;
        private string _menuKeyboardText;
        private string _switchKeyboardText;
        private string _pageUpKeyboardText;
        private string _pageDownKeyboardText;
        private string _cameraKeyboardText;
        private string _targetKeyboardText;
        private string _assistKeyboardText;
        private string _startKeyboardText;
        private string _upKeyboardText;
        private string _downKeyboardText;
        private string _leftKeyboardText;
        private string _rightKeyboardText;

        private string _okControllerText;
        private string _cancelControllerText;
        private string _menuControllerText;
        private string _switchControllerText;
        private string _pageUpControllerText;
        private string _pageDownControllerText;
        private string _cameraControllerText;
        private string _targetControllerText;
        private string _startControllerText;
        private string _upControllerText;
        private string _assistControllerText;
        private string _downControllerText;
        private string _leftControllerText;
        private string _rightControllerText;

        private string _okIcon;
        private string _cancelIcon;
        private string _menuIcon;
        private string _switchIcon;
        private string _pageUpIcon;
        private string _pageDownIcon;
        private string _cameraIcon;
        private string _targetIcon;
        private string _assistIcon;
        private string _startIcon;
        private string _upIcon;
        private string _downIcon;
        private string _leftIcon;
        private string _rightIcon;

        private ControlConfiguration LoadedConfiguration { get; set; }

        public string OkIcon
        {
            get { return _okIcon; }
            set
            {
                _okIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string CancelIcon
        {
            get { return _cancelIcon; }
            set
            {
                _cancelIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string MenuIcon
        {
            get { return _menuIcon; }
            set
            {
                _menuIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string SwitchIcon
        {
            get { return _switchIcon; }
            set
            {
                _switchIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string PageUpIcon
        {
            get { return _pageUpIcon; }
            set
            {
                _pageUpIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string PageDownIcon
        {
            get { return _pageDownIcon; }
            set
            {
                _pageDownIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string CameraIcon
        {
            get { return _cameraIcon; }
            set
            {
                _cameraIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string TargetIcon
        {
            get { return _targetIcon; }
            set
            {
                _targetIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string AssistIcon
        {
            get { return _assistIcon; }
            set
            {
                _assistIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string StartIcon
        {
            get { return _startIcon; }
            set
            {
                _startIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string UpIcon
        {
            get { return _upIcon; }
            set
            {
                _upIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string DownIcon
        {
            get { return _downIcon; }
            set
            {
                _downIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string LeftIcon
        {
            get { return _leftIcon; }
            set
            {
                _leftIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string RightIcon
        {
            get { return _rightIcon; }
            set
            {
                _rightIcon = value;
                NotifyPropertyChanged();
            }
        }

        public string OkKeyboardText
        {
            get { return _okKeyboardText; }
            set
            {
                _okKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string CancelKeyboardText
        {
            get { return _cancelKeyboardText; }
            set
            {
                _cancelKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string MenuKeyboardText
        {
            get { return _menuKeyboardText; }
            set
            {
                _menuKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string SwitchKeyboardText
        {
            get { return _switchKeyboardText; }
            set
            {
                _switchKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string PageUpKeyboardText
        {
            get { return _pageUpKeyboardText; }
            set
            {
                _pageUpKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string PageDownKeyboardText
        {
            get { return _pageDownKeyboardText; }
            set
            {
                _pageDownKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string CameraKeyboardText
        {
            get { return _cameraKeyboardText; }
            set
            {
                _cameraKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string TargetKeyboardText
        {
            get { return _targetKeyboardText; }
            set
            {
                _targetKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string AssistKeyboardText
        {
            get { return _assistKeyboardText; }
            set
            {
                _assistKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string StartKeyboardText
        {
            get { return _startKeyboardText; }
            set
            {
                _startKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string UpKeyboardText
        {
            get { return _upKeyboardText; }
            set
            {
                _upKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string DownKeyboardText
        {
            get { return _downKeyboardText; }
            set
            {
                _downKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string LeftKeyboardText
        {
            get { return _leftKeyboardText; }
            set
            {
                _leftKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string RightKeyboardText
        {
            get { return _rightKeyboardText; }
            set
            {
                _rightKeyboardText = value;
                NotifyPropertyChanged();
            }
        }

        public string OkControllerText
        {
            get { return _okControllerText; }
            set
            {
                _okControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string CancelControllerText
        {
            get { return _cancelControllerText; }
            set
            {
                _cancelControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string MenuControllerText
        {
            get { return _menuControllerText; }
            set
            {
                _menuControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string SwitchControllerText
        {
            get { return _switchControllerText; }
            set
            {
                _switchControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string PageUpControllerText
        {
            get { return _pageUpControllerText; }
            set
            {
                _pageUpControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string PageDownControllerText
        {
            get { return _pageDownControllerText; }
            set
            {
                _pageDownControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string CameraControllerText
        {
            get { return _cameraControllerText; }
            set
            {
                _cameraControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string TargetControllerText
        {
            get { return _targetControllerText; }
            set
            {
                _targetControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string AssistControllerText
        {
            get { return _assistControllerText; }
            set
            {
                _assistControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string StartControllerText
        {
            get { return _startControllerText; }
            set
            {
                _startControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string UpControllerText
        {
            get { return _upControllerText; }
            set
            {
                _upControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string DownControllerText
        {
            get { return _downControllerText; }
            set
            {
                _downControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string LeftControllerText
        {
            get { return _leftControllerText; }
            set
            {
                _leftControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public string RightControllerText
        {
            get { return _rightControllerText; }
            set
            {
                _rightControllerText = value;
                NotifyPropertyChanged();
            }
        }

        public bool IsCapturing
        {
            get { return _isCapturing; }
            set
            {
                _isCapturing = value;
                if (!value && _controllerTimer != null)
                    _controllerTimer.Interval = TimeSpan.FromMilliseconds(500);
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(IsNotCapturing));
            }
        }

        public bool IsNotCapturing
        {
            get { return !_isCapturing; }
        }

        public bool HasUnsavedChanges
        {
            get { return _hasUnsavedChanges; }
            set
            {
                _hasUnsavedChanges = value;
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(ApplyButtonIsEnabled));
            }
        }

        public bool ApplyButtonIsEnabled
        {
            get { return HasUnsavedChanges && IsCustomConfigOptionSelected; }
        }

        public bool CanTestRumble
        {
            get { return _canTestRumble; }
            private set
            {
                if (_canTestRumble == value)
                    return;
                _canTestRumble = value;
                NotifyPropertyChanged();
            }
        }

        public List<string> InGameConfigOptions
        {
            get { return InGameConfigurationMap.Keys.ToList(); }
        }

        public Dictionary<string, string> InGameConfigurationMap { get; set; }

        public string SelectedGameConfigOption
        {
            get { return _selectedGameConfigOption; }
            set
            {
                _selectedGameConfigOption = value;
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(IsCustomConfigOptionSelected));

                if (_selectedGameConfigOption != null)
                {
                    SetSelectedConfigOptionInLaunchSettings();
                    LoadSelectedConfiguration();
                    IsCapturing = false;
                }
            }
        }

        public bool IsCustomConfigOptionSelected
        {
            get
            {
                return !_defaultControlNames.Any(s =>
                    s.Equals(SelectedGameConfigOption, StringComparison.InvariantCultureIgnoreCase)
                );
            }
        }

        public ControlMappingViewModel()
        {
            _captureState = CaptureState.NotCapturing;

            InitInGameConfigOptions();

            _selectedGameConfigOption = InGameConfigurationMap
                .Where(s => s.Value == Sys.Settings.GameLaunchSettings.InGameConfigOption)
                .Select(c => c.Key)
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(SelectedGameConfigOption))
            {
                // default to first option if their previous option is missing
                _selectedGameConfigOption = InGameConfigOptions[0];
            }

            LoadSelectedConfiguration();
        }

        private void LoadSelectedConfiguration()
        {
            LoadedConfiguration = ControlMapper.LoadConfigurationFromFile(
                Path.Combine(
                    Sys.PathToControlsFolder,
                    InGameConfigurationMap[SelectedGameConfigOption]
                )
            );
            UpdateAllButtonText();
            UpdateAllButtonIcons();
            RememberSavedConfiguration();
            if (LoadedConfiguration.HasUnsupportedGamepadBindings())
            {
                MessageDialogWindow.Show(
                    ResourceHelper.Get(StringKey.UnsupportedGamepadBindingsWarning),
                    ResourceHelper.Get(StringKey.Controls),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }

        private void RememberSavedConfiguration()
        {
            _savedKeyboardInputs = LoadedConfiguration.KeyboardInputs.ToDictionary(
                input => input.Key,
                input => input.Value?.ConfigValue
            );
            _savedGamepadInputs = LoadedConfiguration.GamepadInputs.ToDictionary(
                input => input.Key,
                input => input.Value?.ConfigValue
            );
            HasUnsavedChanges = false;
        }

        private void UpdateUnsavedChanges()
        {
            HasUnsavedChanges =
                !BindingsMatch(LoadedConfiguration.KeyboardInputs, _savedKeyboardInputs)
                || !BindingsMatch(LoadedConfiguration.GamepadInputs, _savedGamepadInputs);
        }

        private static bool BindingsMatch(
            Dictionary<GameControl, ControlInputSetting> current,
            Dictionary<GameControl, int?> saved
        )
        {
            return current.Count == saved.Count
                && current.All(input =>
                    saved.TryGetValue(input.Key, out int? value)
                    && input.Value?.ConfigValue == value
                );
        }

        internal void ResetControls()
        {
            IsCapturing = false;
            _captureState = CaptureState.NotCapturing;
            try
            {
                LoadSelectedConfiguration();
            }
            catch (Exception e)
            {
                Logger.Error(e, "Could not reload control preset");
                MessageDialogWindow.Show(
                    e.Message,
                    ResourceHelper.Get(StringKey.Controls),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void InitInGameConfigOptions()
        {
            Dictionary<string, string> configOptions = new Dictionary<string, string>();

            if (!Directory.Exists(Sys.PathToControlsFolder))
            {
                Logger.Warn($"Controls folder missing. creating {Sys.PathToControlsFolder}");
                Directory.CreateDirectory(Sys.PathToControlsFolder);
            }

            foreach (
                string filePath in Directory
                    .GetFiles(Sys.PathToControlsFolder, "*.cfg")
                    .OrderBy(s => s)
            )
            {
                FileInfo info = new FileInfo(filePath);
                configOptions.Add(Path.GetFileNameWithoutExtension(filePath), info.Name);
            }

            InGameConfigurationMap = configOptions;
            NotifyPropertyChanged(nameof(InGameConfigOptions));
        }

        /// <summary>
        /// Saves which input configuration to use in-game (saves back to <see cref="Sys.Settings.GameLaunchSettings"/>)
        /// </summary>
        internal void SetSelectedConfigOptionInLaunchSettings()
        {
            try
            {
                Sys.Settings.GameLaunchSettings.InGameConfigOption = InGameConfigurationMap[
                    SelectedGameConfigOption
                ];
                Sys.SaveSettings();
            }
            catch (Exception e)
            {
                Logger.Error(e);
            }
        }

        internal bool SetControlIfCapturing(System.Windows.Input.Key key)
        {
            if (!IsCapturing || _captureState != CaptureState.CaptureKeyboard)
            {
                return false;
            }

            LoadedConfiguration.SetKeyboardInput(_controlToCapture, key);

            UpdateAllButtonText();

            IsCapturing = false;
            UpdateUnsavedChanges();
            _captureState = CaptureState.NotCapturing;
            return true;
        }

        internal bool SetControlIfCapturing(GamePadButton pressedButton)
        {
            if (!IsCapturing || _captureState != CaptureState.CaptureController)
            {
                return false;
            }

            LoadedConfiguration.SetControllerInput(_controlToCapture, pressedButton);

            UpdateAllButtonText();
            UpdateAllButtonIcons();

            IsCapturing = false;
            _captureState = CaptureState.NotCapturing;
            UpdateUnsavedChanges();
            return true;
        }

        internal bool SetNumpadEnterControlIfCapturing()
        {
            if (!IsCapturing)
            {
                return false;
            }

            ControlInputSetting numpadEnterSetting = ControlMapper
                .ControlInputs.Where(c => c.DisplayText == "NUMPADENTER")
                .FirstOrDefault();
            LoadedConfiguration.SetKeyboardInput(_controlToCapture, numpadEnterSetting);

            UpdateAllButtonText();

            IsCapturing = false;
            UpdateUnsavedChanges();
            _captureState = CaptureState.NotCapturing;
            return true;
        }

        internal void UpdateAllButtonIcons()
        {
            Dictionary<GameControl, string> propertiesToUpdate = new Dictionary<
                GameControl,
                string
            >()
            {
                { GameControl.Ok, nameof(OkIcon) },
                { GameControl.Cancel, nameof(CancelIcon) },
                { GameControl.Menu, nameof(MenuIcon) },
                { GameControl.Switch, nameof(SwitchIcon) },
                { GameControl.Pageup, nameof(PageUpIcon) },
                { GameControl.Pagedown, nameof(PageDownIcon) },
                { GameControl.Camera, nameof(CameraIcon) },
                { GameControl.Target, nameof(TargetIcon) },
                { GameControl.Assist, nameof(AssistIcon) },
                { GameControl.Start, nameof(StartIcon) },
                { GameControl.Up, nameof(UpIcon) },
                { GameControl.Down, nameof(DownIcon) },
                { GameControl.Left, nameof(LeftIcon) },
                { GameControl.Right, nameof(RightIcon) },
            };

            foreach (var item in propertiesToUpdate)
            {
                LoadedConfiguration.GamepadInputs.TryGetValue(
                    item.Key,
                    out ControlInputSetting setting
                );
                if (setting != null)
                {
                    SetButtonIcon(item.Value, setting.GamepadInput);
                }
                else
                {
                    SetButtonIcon(item.Value, null);
                }
            }
        }

        internal void UpdateAllButtonText()
        {
            foreach (GameControl item in Enum.GetValues(typeof(GameControl)).Cast<GameControl>())
            {
                UpdateButtonText(item);
            }
        }

        private void UpdateButtonText(GameControl controlToUpdate)
        {
            Dictionary<GameControl, string> propertiesToUpdate = new Dictionary<
                GameControl,
                string
            >()
            {
                { GameControl.Ok, nameof(OkKeyboardText) },
                { GameControl.Cancel, nameof(CancelKeyboardText) },
                { GameControl.Menu, nameof(MenuKeyboardText) },
                { GameControl.Switch, nameof(SwitchKeyboardText) },
                { GameControl.Pageup, nameof(PageUpKeyboardText) },
                { GameControl.Pagedown, nameof(PageDownKeyboardText) },
                { GameControl.Camera, nameof(CameraKeyboardText) },
                { GameControl.Target, nameof(TargetKeyboardText) },
                { GameControl.Assist, nameof(AssistKeyboardText) },
                { GameControl.Start, nameof(StartKeyboardText) },
                { GameControl.Up, nameof(UpKeyboardText) },
                { GameControl.Down, nameof(DownKeyboardText) },
                { GameControl.Left, nameof(LeftKeyboardText) },
                { GameControl.Right, nameof(RightKeyboardText) },
            };

            Dictionary<GameControl, string> gamepadpropertiesToUpdate = new Dictionary<
                GameControl,
                string
            >()
            {
                { GameControl.Ok, nameof(OkControllerText) },
                { GameControl.Cancel, nameof(CancelControllerText) },
                { GameControl.Menu, nameof(MenuControllerText) },
                { GameControl.Switch, nameof(SwitchControllerText) },
                { GameControl.Pageup, nameof(PageUpControllerText) },
                { GameControl.Pagedown, nameof(PageDownControllerText) },
                { GameControl.Camera, nameof(CameraControllerText) },
                { GameControl.Target, nameof(TargetControllerText) },
                { GameControl.Assist, nameof(AssistControllerText) },
                { GameControl.Start, nameof(StartControllerText) },
                { GameControl.Up, nameof(UpControllerText) },
                { GameControl.Down, nameof(DownControllerText) },
                { GameControl.Left, nameof(LeftControllerText) },
                { GameControl.Right, nameof(RightControllerText) },
            };

            // use reflection to set the correct property based on the control that was updated

            PropertyInfo prop = this.GetType()
                .GetProperty(
                    propertiesToUpdate[controlToUpdate],
                    BindingFlags.Public | BindingFlags.Instance
                );
            if (
                prop?.CanWrite == true
                && LoadedConfiguration.KeyboardInputs.ContainsKey(controlToUpdate)
            )
            {
                prop.SetValue(
                    this,
                    LoadedConfiguration.KeyboardInputs[controlToUpdate]?.DisplayText,
                    null
                );
            }

            prop = this.GetType()
                .GetProperty(
                    gamepadpropertiesToUpdate[controlToUpdate],
                    BindingFlags.Public | BindingFlags.Instance
                );
            if (
                prop?.CanWrite == true
                && LoadedConfiguration.GamepadInputs.ContainsKey(controlToUpdate)
            )
            {
                prop.SetValue(
                    this,
                    LoadedConfiguration.GamepadInputs[controlToUpdate]?.DisplayText,
                    null
                );
            }
        }

        internal void StartCapturingKeyboardInput(GameControl controlToCapture)
        {
            IsCapturing = true;
            _controlToCapture = controlToCapture;
            _captureState = CaptureState.CaptureKeyboard;
        }

        internal void StartCapturingControllerInput(GameControl controlToCapture)
        {
            try
            {
                EnsureControllerMonitoring();
                _controlToCapture = controlToCapture;
                _captureState = CaptureState.CaptureController;
                _waitForControllerRelease = true;
                IsCapturing = true;
                _controllerTimer.Interval = TimeSpan.FromMilliseconds(20);
            }
            catch (Exception e)
            {
                IsCapturing = false;
                StopControllerMonitoring();
                Logger.Error(e, "Could not initialize SDL controller input");
                MessageDialogWindow.Show(
                    e.Message,
                    ResourceHelper.Get(StringKey.Controls),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        internal void StartControllerMonitoring()
        {
            try
            {
                EnsureControllerMonitoring();
            }
            catch (Exception e)
            {
                StopControllerMonitoring();
                Logger.Error(e, "Could not initialize SDL controller input");
                MessageDialogWindow.Show(
                    e.Message,
                    ResourceHelper.Get(StringKey.Controls),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void EnsureControllerMonitoring()
        {
            if (_controller != null)
                return;
            _controller = new GameController();
            _controller.Initialize();
            _controller.ReadPressedButton();
            UpdateControllerState();
            _controllerTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _controllerTimer.Tick += PollController;
            _controllerTimer.Start();
        }

        internal void TestRumble()
        {
            try
            {
                _controller.ReadPressedButton();
                UpdateControllerState();
                _controller.TestRumble();
            }
            catch (Exception e)
            {
                Logger.Error(e, "Could not test controller rumble");
                MessageDialogWindow.Show(
                    $"{ResourceHelper.Get(StringKey.RumbleTestFailed)} {e.Message}",
                    ResourceHelper.Get(StringKey.Controls),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void PollController(object sender, EventArgs e)
        {
            try
            {
                GamePadButton? pressedButton = _controller.ReadPressedButton();
                UpdateControllerState();
                if (IsCapturing && _captureState == CaptureState.CaptureController)
                {
                    if (!pressedButton.HasValue)
                        _waitForControllerRelease = false;
                    else if (!_waitForControllerRelease)
                        SetControlIfCapturing(pressedButton.Value);
                }
            }
            catch (Exception ex)
            {
                IsCapturing = false;
                _captureState = CaptureState.NotCapturing;
                StopControllerMonitoring();
                Logger.Error(ex, "Could not read SDL controller input");
                MessageDialogWindow.Show(
                    ex.Message,
                    ResourceHelper.Get(StringKey.Controls),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        internal void StopControllerMonitoring()
        {
            if (_controllerTimer != null)
            {
                _controllerTimer.Stop();
                _controllerTimer.Tick -= PollController;
                _controllerTimer = null;
            }
            _controller?.Dispose();
            _controller = null;
            CanTestRumble = false;
            if (
                _controllerType != SDL.GamepadType.Unknown
                || _controllerGlyphVariant != ControllerGlyphVariant.Default
            )
            {
                _controllerType = SDL.GamepadType.Unknown;
                _controllerGlyphVariant = ControllerGlyphVariant.Default;
                if (LoadedConfiguration != null)
                    UpdateAllButtonIcons();
            }
        }

        private void UpdateControllerState()
        {
            CanTestRumble = _controller.CanRumble;
            SDL.GamepadType type = _controller.ControllerType;
            ControllerGlyphVariant variant = _controller.GlyphVariant;
            if (_controllerType != type || _controllerGlyphVariant != variant)
            {
                _controllerType = type;
                _controllerGlyphVariant = variant;
                if (LoadedConfiguration != null)
                    UpdateAllButtonIcons();
            }
        }

        internal void SaveNewCustomControl()
        {
            if (!ValidateConfigurationForSave())
                return;

            bool isValid = true;
            string title = ResourceHelper.Get(StringKey.SaveControlConfiguration);
            string prompt = ResourceHelper.Get(StringKey.SaveControlsPreset);
            string controlName;
            string pathToFile;

            do
            {
                isValid = true;
                InputTextWindow inputBox = new InputTextWindow(title, prompt);
                inputBox.ViewModel.MaxCharLength = 24;

                bool? dialogResult = inputBox.ShowDialog();
                if (!dialogResult.GetValueOrDefault(false))
                {
                    return;
                }

                controlName = inputBox.ViewModel.TextInput;

                if (string.IsNullOrEmpty(controlName))
                {
                    isValid = false;
                    MessageDialogWindow.Show(
                        ResourceHelper.Get(StringKey.ControlNameIsEmpty),
                        ResourceHelper.Get(StringKey.SaveError),
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                    continue;
                }

                if (Path.GetInvalidFileNameChars().Any(c => controlName.Contains(c)))
                {
                    isValid = false;
                    MessageDialogWindow.Show(
                        ResourceHelper.Get(StringKey.ControlNameContainsInvalidChars),
                        ResourceHelper.Get(StringKey.SaveError),
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                    continue;
                }

                // construct path and check if already exists if name is valid
                if (isValid)
                {
                    if (controlName.EndsWith(".cfg"))
                    {
                        controlName = controlName.Substring(0, controlName.Length - 4);
                    }

                    pathToFile = Path.Combine(Sys.PathToControlsFolder, $"{controlName}.cfg");

                    if (File.Exists(pathToFile))
                    {
                        isValid = false;
                        MessageDialogWindow.Show(
                            ResourceHelper.Get(StringKey.ControlsWithThatNameAlreadyExist),
                            ResourceHelper.Get(StringKey.SaveError),
                            MessageBoxButton.OK,
                            MessageBoxImage.Error
                        );
                    }
                }
            } while (!isValid);

            try
            {
                string pathToDefaultFile = Path.Combine(
                    Sys.PathToControlsFolder,
                    InGameConfigurationMap[_defaultControlNames[0]]
                );

                if (
                    !ControlMapper.CopyConfigurationFileAndSaveAsNew(
                        pathToDefaultFile,
                        $"{controlName}.cfg",
                        LoadedConfiguration
                    )
                )
                {
                    MessageDialogWindow.Show(
                        ResourceHelper.Get(StringKey.ControlPresetSaveFailed),
                        ResourceHelper.Get(StringKey.SaveError),
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                    return;
                }

                InitInGameConfigOptions();
                SelectedGameConfigOption = controlName;
                //StatusMessage = ResourceHelper.Get(StringKey.SuccessfullyCreatedCustomControls);
            }
            catch (Exception e)
            {
                Logger.Error(e);
                MessageDialogWindow.Show(
                    e.Message,
                    ResourceHelper.Get(StringKey.SaveError),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        internal void DeleteSelectedCustomControl()
        {
            if (!IsCustomConfigOptionSelected)
            {
                return;
            }

            string fileName = $"{SelectedGameConfigOption}.cfg";
            string pathToFile = Path.Combine(Sys.PathToControlsFolder, fileName);

            if (!File.Exists(pathToFile))
            {
                Logger.Warn($"Can not delete custom contols: no file found at {pathToFile}");
                return;
            }

            try
            {
                File.Delete(pathToFile);
                InitInGameConfigOptions();
                SelectedGameConfigOption = InGameConfigOptions[0];
                //StatusMessage = $"{ResourceHelper.Get(StringKey.SuccessfullyDeletedCustomControls)} {fileName}.";
            }
            catch (Exception e)
            {
                Logger.Error(e);
                //StatusMessage = $"{ResourceHelper.Get(StringKey.FailedToDeleteCustomControls)}: {e.Message}";
            }
        }

        /// <summary>
        /// Copies ff7input.cfg from FF7 game folder to ./Resources/Controls/ folder with the given <paramref name="customFileName"/>
        /// </summary>
        /// <param name="forceCopy"> copies ff7input.cfg if it already exists; overwriting the current custom.cfg </param>
        public bool CopyInputCfgToCustomCfg(bool forceCopy, string customFileName)
        {
            string pathToCustomCfg = Path.Combine(Sys.PathToControlsFolder, customFileName);
            string pathToInputCfg = Path.Combine(
                Sys.Settings.FF7InstalledVersion == FF7Version.Steam
                    ? GameConverter.GetSteamFF7UserPath()
                    : Path.GetDirectoryName(Sys.Settings.FF7Exe),
                "ff7input.cfg"
            );

            Directory.CreateDirectory(Sys.PathToControlsFolder);

            if (!File.Exists(pathToCustomCfg) || forceCopy)
            {
                if (File.Exists(pathToInputCfg))
                {
                    try
                    {
                        File.Copy(pathToInputCfg, pathToCustomCfg, true);
                        return true;
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex);
                        //StatusMessage = $"{ResourceHelper.Get(StringKey.ErrorCopyingFf7InputCfg)} {ex.Message}";
                    }
                }
                else
                {
                    //StatusMessage = $"{ResourceHelper.Get(StringKey.NoFf7InputCfgFoundAt)} {pathToInputCfg}";
                    //Logger.Warn(StatusMessage);
                }
            }
            else
            {
                //StatusMessage = $"{customFileName} {ResourceHelper.Get(StringKey.AlreadyExistsAt)} {Sys.PathToControlsFolder}";
                //Logger.Warn(StatusMessage);
            }

            return false;
        }

        private bool ValidateConfigurationForSave()
        {
            string warning = null;
            if (
                LoadedConfiguration.KeyboardInputs.Values.Any(input => input == null)
                || LoadedConfiguration.GamepadInputs.Values.Any(input => input == null)
            )
                warning = ResourceHelper.Get(StringKey.IncompleteControlBindingsWarning);
            else if (LoadedConfiguration.HasUnsupportedGamepadBindings())
                warning = ResourceHelper.Get(StringKey.UnsupportedGamepadBindingsWarning);

            if (warning == null)
                return true;
            MessageDialogWindow.Show(
                warning,
                ResourceHelper.Get(StringKey.SaveError),
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );
            return false;
        }

        internal bool SaveChangesToFile()
        {
            if (!ValidateConfigurationForSave())
                return false;
            try
            {
                string path = Path.Combine(
                    Sys.PathToControlsFolder,
                    InGameConfigurationMap[SelectedGameConfigOption]
                );
                if (!ControlMapper.SaveConfigurationToFile(path, LoadedConfiguration))
                {
                    MessageDialogWindow.Show(
                        $"{ResourceHelper.Get(StringKey.InputCfgFileNotFoundAt)} {path}",
                        ResourceHelper.Get(StringKey.SaveError),
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                    return false;
                }
                RememberSavedConfiguration();
                return true;
            }
            catch (Exception e)
            {
                Logger.Error(e);
                MessageDialogWindow.Show(
                    e.Message,
                    ResourceHelper.Get(StringKey.SaveError),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return false;
            }
        }

        private void SetButtonIcon(string propertyToUpdate, GamePadButton? newButton)
        {
            PropertyInfo prop = this.GetType()
                .GetProperty(propertyToUpdate, BindingFlags.Public | BindingFlags.Instance);
            prop.SetValue(
                this,
                ControllerGlyphs.GetDeviceIcon(_controllerType, _controllerGlyphVariant, newButton),
                null
            );
        }

        internal void LaunchControlPanelGameControllersWindow()
        {
            Process.Start(
                new ProcessStartInfo("control.exe")
                {
                    Arguments = "joy.cpl",
                    UseShellExecute = true,
                }
            );
        }
    }
}
