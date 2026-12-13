using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AppCore;
using AppUI.Classes;
using AppUI.ViewModels;
using Iros;
using Iros.Workshop;

namespace AppUI.Windows
{
    /// <summary>
    /// Interaction logic for ConfigureGLWindow.xaml
    /// </summary>
    public partial class ConfigureGLWindow : Window
    {
        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        private Iros.Workshop.ConfigSettings.Settings _settings;
        private Iros.Workshop.ConfigSettings.ConfigSpec _spec;

        private List<GLSettingViewModel> ViewModels { get; set; }

        public ConfigureGLWindow()
        {
            InitializeComponent();

            ViewModels = new List<GLSettingViewModel>();
        }

        public void SetStatusMessage(string message)
        {
            txtStatusMessage.Text = message;
        }

        public bool Init(string cfgSpec)
        {
            try
            {
                _spec = Util.Deserialize<Iros.Workshop.ConfigSettings.ConfigSpec>(cfgSpec);
            }
            catch (Exception e)
            {
                Logger.Error(e);
                MessageDialogWindow.Show(
                    ResourceHelper.Get(StringKey.FailedToReadRequiredSpecXmlFile),
                    ResourceHelper.Get(StringKey.Error),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return false;
            }

            // build new DDOption for resolutions
            List<Iros.Workshop.ConfigSettings.DDOption> DigitalResolutions =
                new List<Iros.Workshop.ConfigSettings.DDOption>();
            DigitalResolutions.Add(
                new Iros.Workshop.ConfigSettings.DDOption()
                {
                    Settings = "window_size_x = 0,window_size_y = 0",
                    Text = ResourceHelper.Get(StringKey.Automatic),
                }
            );
            foreach (SupportedResolution sr in PrimaryScreen.GetSupportedResolutions())
            {
                DigitalResolutions.Add(
                    new Iros.Workshop.ConfigSettings.DDOption()
                    {
                        Settings = $"window_size_x = {sr.H},window_size_y = {sr.V}",
                        Text = $"{sr.H}x{sr.V}",
                    }
                );
            }
            // find the resolutions option
            Iros.Workshop.ConfigSettings.DropDown ResolutionDD =
                (Iros.Workshop.ConfigSettings.DropDown)
                    _spec.Settings.Find(item =>
                    {
                        return item.DefaultValue == "window_size_x = 0,window_size_y = 0";
                    });
            // override it with OS reported suported resolutions
            ResolutionDD.Options = DigitalResolutions;

            // build new DDOption for displays
            List<Iros.Workshop.ConfigSettings.DDOption> AvailableScreens =
                new List<Iros.Workshop.ConfigSettings.DDOption>();
            AvailableScreens.Add(
                new Iros.Workshop.ConfigSettings.DDOption()
                {
                    Settings = "display_index = -1",
                    Text = ResourceHelper.Get(StringKey.PrimaryDisplay),
                }
            );
            foreach (
                var (index, screen) in WindowsDisplayAPI
                    .DisplayConfig.PathDisplayTarget.GetDisplayTargets()
                    .Index()
            )
            {
                AvailableScreens.Add(
                    new Iros.Workshop.ConfigSettings.DDOption()
                    {
                        Settings = $"display_index = {index + 1}",
                        Text = $"{screen.FriendlyName}",
                    }
                );
            }
            // find the display option
            Iros.Workshop.ConfigSettings.DropDown DisplayDD =
                (Iros.Workshop.ConfigSettings.DropDown)
                    _spec.Settings.Find(item =>
                    {
                        return item.DefaultValue == "display_index = -1";
                    });
            // override it with OS reported displays
            DisplayDD.Options = AvailableScreens;

            _settings = new Iros.Workshop.ConfigSettings.Settings();
            _settings.SetMissingDefaults(_spec.Settings);

            Dictionary<string, int> tabOrders = new Dictionary<string, int>()
            {
                { ResourceHelper.Get(StringKey.Graphics), 0 },
                { ResourceHelper.Get(StringKey.Controls), 1 },
                { ResourceHelper.Get(StringKey.Cheats), 2 },
                { ResourceHelper.Get(StringKey.Advanced), 3 },
            };

            foreach (
                var items in _spec
                    .Settings.GroupBy(s =>
                        s.Group == "Controls" ? ResourceHelper.Get(StringKey.Controls) : s.Group
                    )
                    .Select(g => new { settingGroup = g, SortOrder = tabOrders[g.Key] })
                    .OrderBy(g => g.SortOrder)
                    .Select(g => g.settingGroup)
            )
            {
                TabItem tab = new TabItem() { Header = items.Key };

                StackPanel stackPanel = new StackPanel() { Margin = new Thickness(0, 5, 0, 0) };

                ScrollViewer scrollViewer = new ScrollViewer()
                {
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                };

                foreach (Iros.Workshop.ConfigSettings.Setting setting in items)
                {
                    GLSettingViewModel settingViewModel = new GLSettingViewModel(
                        setting,
                        _settings
                    );

                    ContentControl settingControl = new ContentControl();
                    settingControl.DataContext = settingViewModel;
                    settingControl.MouseEnter += SettingControl_MouseEnter;

                    ViewModels.Add(settingViewModel);
                    stackPanel.Children.Add(settingControl);
                }

                // Update driver version label
                FFNxDriverUpdater ffnxUpdater = new FFNxDriverUpdater();
                txtDriverVersion.Text = $"FFNx v{ffnxUpdater.GetCurrentDriverVersion()}";

                scrollViewer.Content = stackPanel;
                tab.Content = scrollViewer;
                tabCtrlMain.Items.Add(tab);
            }

            GLSettingViewModel resolutionViewModel = ViewModels.Single(item =>
                item.Setting == ResolutionDD
            );
            GLSettingViewModel windowModeViewModel = ViewModels.Single(item =>
                item.Setting.DefaultValue == "fullscreen = false,borderless = false"
            );
            int borderlessIndex = windowModeViewModel.DropdownOptions.FindIndex(item =>
                item.SettingsValue == "fullscreen = false,borderless = true"
            );
            int autoResolutionIndex = resolutionViewModel.DropdownOptions.FindIndex(item =>
                item.SettingsValue == "window_size_x = 0,window_size_y = 0"
            );

            void UpdateResolutionState()
            {
                bool isBorderless = windowModeViewModel.SelectedDropdownIndex == borderlessIndex;
                if (isBorderless)
                {
                    resolutionViewModel.SelectedDropdownIndex = autoResolutionIndex;
                }

                resolutionViewModel.IsDropdownEnabled = !isBorderless;
            }

            windowModeViewModel.PropertyChanged += (sender, e) =>
            {
                if (e.PropertyName == nameof(GLSettingViewModel.SelectedDropdownIndex))
                {
                    UpdateResolutionState();
                }
            };
            UpdateResolutionState();

            return true;
        }

        private void SettingControl_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender == null)
            {
                return;
            }

            GLSettingViewModel viewModel =
                ((ContentControl)sender)?.DataContext as GLSettingViewModel;

            if (viewModel == null)
            {
                return;
            }

            SetStatusMessage(viewModel.Description);
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                foreach (GLSettingViewModel item in ViewModels)
                {
                    item.Save(_settings);
                }

                _settings.Save();

                Sys.Message(new WMessage(ResourceHelper.Get(StringKey.GameDriverSettingsSaved)));
                this.Close();
            }
            catch (UnauthorizedAccessException)
            {
                MessageDialogWindow.Show(
                    ResourceHelper.Get(StringKey.CouldNotWriteTo7HGameDriverCfg),
                    ResourceHelper.Get(StringKey.SaveError),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                SetStatusMessage(ResourceHelper.Get(StringKey.UnknownErrorWhileSaving));
            }
        }

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            Sys.FFNxConfig.RestoreBackup();
            Sys.FFNxConfig.ResetTo7thHeavenDefaults();
            Sys.FFNxConfig.OverrideInternalKeys();
            Sys.FFNxConfig.Save();
            Sys.FFNxConfig.Reload();

            foreach (var item in ViewModels)
            {
                item.RefreshFromCurrent(_settings);
            }

            SetStatusMessage(ResourceHelper.Get(StringKey.GameDriverSettingsResetToDefaults));
        }
    }
}
