/*
  This source is subject to the Microsoft Public License. See LICENSE.TXT for details.
  The original developer is Iros <irosff@outlook.com>
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using AppCore;

namespace Iros.Workshop
{
    public enum FF7Version
    {
        Unknown = -1,
        Steam,
        SteamReRelease,
        ReRelease,
        Original98,
        WindowsStore,
        GOG,
    }

    public enum GeneralOptions
    {
        None = 0,
        KeepOldVersions,
        AutoActiveNewMods,
        AutoImportMods,
        CheckForUpdates,
        BypassCompatibility,
        OpenIrosLinksWith7H,
        OpenModFilesWith7H,
        Show7HInFileExplorerContextMenu,
        WarnAboutModCode, // Retained for compatibility with existing settings; code warnings are mandatory.
        AutoUpdateMods,
        AutoSortMods,
    }

    public enum AppUpdateChannelOptions
    {
        Stable = 0,
        Canary,
    }

    public enum FFNxUpdateChannelOptions
    {
        Stable = 0,
        Canary,
    }

    [Flags]
    public enum InterfaceOptions
    {
        None = 0,
        ProfileCollapse = 0x1,
    }

    public class SavedWindow
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int W { get; set; }
        public int H { get; set; }
        public WindowState State { get; set; }
    }

    public class Subscription
    {
        public DateTime LastSuccessfulCheck { get; set; }
        public int FailureCount { get; set; }
        public string Url { get; set; }
        public string Name { get; set; }
    }

    public class ProgramLaunchInfo
    {
        public string PathToProgram { get; set; }
        public string ProgramArgs { get; set; }
    }

    public class Settings
    {
        public IEnumerable<string> VerifySettings()
        {
            return VerifySettings(null);
        }

        public IEnumerable<string> VerifySettings(Func<StringKey, string> getString)
        {
            bool validexe = System.IO.File.Exists(FF7Exe);
            if (!validexe)
                yield return getString == null
                    ? "FF7 Exe: " + FF7Exe + " not found"
                    : string.Format(getString(StringKey.SettingsFf7ExeMissing), FF7Exe);
            foreach (
                var al in ProgramsToLaunchPrior.Where(s =>
                    !String.IsNullOrWhiteSpace(s.PathToProgram)
                )
            )
                if (!System.IO.File.Exists(al.PathToProgram))
                    yield return getString == null
                        ? "AlsoLaunch: " + al.PathToProgram + " not found"
                        : string.Format(
                            getString(StringKey.SettingsLaunchProgramMissing),
                            al.PathToProgram
                        );
            if (validexe)
            {
                string ff7folder = System.IO.Path.GetDirectoryName(FF7Exe);
                foreach (string extra in ExtraFolders.Where(s => !String.IsNullOrWhiteSpace(s)))
                {
                    string path = System.IO.Path.Combine(ff7folder, extra);
                    if (!System.IO.Directory.Exists(path))
                        yield return getString == null
                            ? "Extra Folder: " + path + " not found"
                            : string.Format(getString(StringKey.SettingsExtraFolderMissing), path);
                }
            }
        }

        public string AppLanguage { get; set; }

        public List<string> SubscribedUrls
        {
            get { return Subscriptions?.Select(s => s.Url).ToList(); }
        }

        public List<string> ExtraFolders { get; set; }
        public List<Subscription> Subscriptions { get; set; }

        public string LibraryLocation { get; set; } = string.Empty;

        public string FF7Exe { get; set; }

        [System.Xml.Serialization.XmlElement("AlsoLaunch")]
        public List<ProgramLaunchInfo> ProgramsToLaunchPrior { get; set; }
        public FF7Version FF7InstalledVersion { get; set; }
        public FFNxUpdateChannelOptions FFNxUpdateChannel { get; set; }
        public AppUpdateChannelOptions AppUpdateChannel { get; set; }
        public DateTime LastUpdateCheck { get; set; }
        public List<GeneralOptions> Options { get; set; }
        public InterfaceOptions IntOptions { get; set; }
        public string CurrentProfile { get; set; }
        public SavedWindow MainWindow { get; set; }
        public string AutoUpdateSource { get; set; }
        public decimal AutoUpdateOffered { get; set; }

        public string DateTimeStringFormat { get; set; }
        public string DateTimeCulture { get; set; }

        /// <summary>
        /// Flag to determine if the app is being launched for the first time.
        /// </summary>
        public bool IsFirstStart { get; set; }

        public LaunchSettings GameLaunchSettings { get; set; }

        public ColumnSettings UserColumnSettings { get; set; }

        public Settings()
        {
            ExtraFolders = new List<string>();
            ProgramsToLaunchPrior = new List<ProgramLaunchInfo>();
            Subscriptions = new List<Subscription>();
            Options = new List<GeneralOptions>();
            AutoUpdateSource = "#F!yBlHTYiJ!SFpmT2xII7iXcgXAmNYLJg";
            DateTimeStringFormat = "MM/dd/yyyy";
            DateTimeCulture = "en-US";
            IsFirstStart = false;
            GameLaunchSettings = LaunchSettings.DefaultSettings();
            UserColumnSettings = new ColumnSettings();
        }

        public bool HasOption(GeneralOptions option)
        {
            return Options != null && Options.Any(o => o == option);
        }

        public void RemoveOption(GeneralOptions option)
        {
            if (Options.Contains(option))
            {
                Options.Remove(option);
            }
        }

        public static Settings UseDefaultSettings()
        {
            Settings defaultSettings = new Settings();

            defaultSettings.Options.Add(GeneralOptions.AutoSortMods);
            defaultSettings.Options.Add(GeneralOptions.AutoImportMods);
            defaultSettings.Options.Add(GeneralOptions.AutoActiveNewMods);
            defaultSettings.Options.Add(GeneralOptions.OpenIrosLinksWith7H);
            defaultSettings.Options.Add(GeneralOptions.OpenModFilesWith7H);
            defaultSettings.Options.Add(GeneralOptions.CheckForUpdates);

            defaultSettings.Subscriptions.Add(
                new Subscription()
                {
                    Url =
                        "iros://Url/https$github.com/tsunamods-codes/7th-Heaven-Catalogs/releases/download/canary/qhimm.xml",
                    Name = "Qhimm Catalog",
                }
            );
            defaultSettings.Subscriptions.Add(
                new Subscription()
                {
                    Url =
                        "iros://Url/https$github.com/tsunamods-codes/7th-Heaven-Catalogs/releases/download/canary/sega.xml",
                    Name = "Sega Catalog",
                }
            );

            defaultSettings.ExtraFolders.Add("ambient");
            defaultSettings.ExtraFolders.Add("direct");
            defaultSettings.ExtraFolders.Add("lighting");
            defaultSettings.ExtraFolders.Add("mesh");
            defaultSettings.ExtraFolders.Add("music");
            defaultSettings.ExtraFolders.Add("override");
            defaultSettings.ExtraFolders.Add("save");
            defaultSettings.ExtraFolders.Add("sfx");
            defaultSettings.ExtraFolders.Add("shaders");
            defaultSettings.ExtraFolders.Add("time");
            defaultSettings.ExtraFolders.Add("voice");
            defaultSettings.ExtraFolders.Add("widescreen");

            FileVersionInfo appVersion = FileVersionInfo.GetVersionInfo(Sys._7HExe);
            if (appVersion.FilePrivatePart > 0 || appVersion.ProductPrivatePart > 0)
            {
                defaultSettings.FFNxUpdateChannel = FFNxUpdateChannelOptions.Canary;
                defaultSettings.AppUpdateChannel = AppUpdateChannelOptions.Canary;
            }
            else
            {
                defaultSettings.FFNxUpdateChannel = FFNxUpdateChannelOptions.Stable;
                defaultSettings.AppUpdateChannel = AppUpdateChannelOptions.Stable;
            }

            defaultSettings.UserColumnSettings = ColumnSettings.GetDefaultSettings();

            defaultSettings.FF7InstalledVersion = FF7Version.Unknown;

            return defaultSettings;
        }

        /// <summary>
        /// Sets the default paths for an FF7 Install i.e 'mods/Textures', 'mods/7th Heaven', 'data/movies'
        /// and creates the folders if they do not exist. Default extra folders like 'direct' and 'music' are also created
        /// </summary>
        /// <param name="pathToFf7Install"></param>
        public void SetPathsFromInstallationPath(string pathToFf7Install)
        {
            switch (Sys.Settings.FF7InstalledVersion)
            {
                case FF7Version.Original98:
                    FF7Exe = Path.Combine(pathToFf7Install, "FF7.exe");
                    break;
                case FF7Version.Steam:
                    FF7Exe = Path.Combine(pathToFf7Install, "ff7_en.exe");
                    break;
                case FF7Version.SteamReRelease:
                case FF7Version.GOG:
                case FF7Version.WindowsStore:
                    FF7Exe = Path.Combine(pathToFf7Install, "ff7", "workingdir", "ff7_en.exe");
                    break;
            }

            if (LibraryLocation == string.Empty)
            {
                string appLibraryPath = Environment.GetEnvironmentVariable("APP_LIBRARY_PATH");
                LibraryLocation =
                    appLibraryPath != null
                        ? appLibraryPath
                        : Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                            @"7th Heaven"
                        );
            }

            LogAndCreateFolderIfNotExists(LibraryLocation);

            foreach (string folder in Settings.UseDefaultSettings().ExtraFolders)
            {
                LogAndCreateFolderIfNotExists(Path.Combine(Sys.InstallPath, folder));
            }
        }

        private static void LogAndCreateFolderIfNotExists(string pathToFolder)
        {
            if (!Directory.Exists(pathToFolder))
            {
                Sys.Message(
                    new WMessage(
                        $"directory missing. creating {pathToFolder}",
                        WMessageLogLevel.LogOnly
                    )
                );
                Directory.CreateDirectory(pathToFolder);
            }
        }
    }
}
