using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using AppCore;
using AppUI;
using AppUI.Windows;
using Iros.Workshop;
using Newtonsoft.Json.Linq;
using SharpCompress.Archives;
using SharpCompress.Archives.Zip;
using SharpCompress.Common;

namespace AppUI.Classes
{
    class FFNxDriverUpdater
    {
        private FileVersionInfo _currentDriverVersion = null;

        private string GetUpdateInfoPath()
        {
            return Path.Combine(Sys.PathToTempFolder, "ffnxupdateinfo.json");
        }

        public string GetCurrentDriverVersion()
        {
            _currentDriverVersion = null;

            try
            {
                if (IsAlreadyInstalled())
                {
                    _currentDriverVersion = FileVersionInfo.GetVersionInfo(
                        Path.Combine(
                            Sys.InstallPath,
                            Sys.Settings.FF7InstalledVersion == FF7Version.Original98
                                ? "FFNx.dll"
                                : "AF3DN.P"
                        )
                    );
                }
            }
            catch (FileNotFoundException)
            {
                _currentDriverVersion = null;
            }

            return _currentDriverVersion != null ? _currentDriverVersion.FileVersion : "0.0.0.0";
        }

        private string GetUpdateChannel(FFNxUpdateChannelOptions channel)
        {
            switch (channel)
            {
                case FFNxUpdateChannelOptions.Stable:
                    return "https://api.github.com/repos/julianxhokaxhiu/FFNx/releases/latest";
                case FFNxUpdateChannelOptions.Canary:
                    return "https://api.github.com/repos/julianxhokaxhiu/FFNx/releases/tags/canary";
                default:
                    return "";
            }
        }

        private string GetUpdateVersion(string name)
        {
            return name.Replace("FFNx-v", "");
        }

        private string GetUpdateReleaseUrl(dynamic assets)
        {
            for (int i = 0; i < assets.Count; i++)
            {
                string url = assets[i].browser_download_url.Value;
                string prefix =
                    Sys.Settings.FF7InstalledVersion == FF7Version.Original98
                        ? "FFNx-FF7_1998"
                        : "FFNx-Steam";

                if (url.Contains(prefix))
                    return url;
            }

            return String.Empty;
        }

        private void SwitchToDownloadPanel()
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                MainWindow window = App.Current.MainWindow as MainWindow;

                window.tabCtrlMain.SelectedIndex = 1;
            });
        }

        private void SwitchToModPanel()
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                MainWindow window = App.Current.MainWindow as MainWindow;

                window.tabCtrlMain.SelectedIndex = 0;
            });
        }

        public void CheckForUpdates(FFNxUpdateChannelOptions channel, bool manualCheck = false)
        {
            string gameExe = Sys.Settings.FF7Exe;
            FF7Version gameVersion = Sys.Settings.FF7InstalledVersion;

            DownloadItem download = new DownloadItem()
            {
                Links = new List<string>()
                {
                    LocationUtil.FormatHttpUrl(GetUpdateChannel(channel)),
                },
                SaveFilePath = GetUpdateInfoPath(),
                Category = DownloadCategory.AppUpdate,
                ItemName = string.Format(
                    ResourceHelper.Get(StringKey.FFNxCheckingChannel),
                    LocalizedOptionConverter.GetDisplayName(Sys.Settings.FFNxUpdateChannel)
                ),
            };

            download.IProc = new Install.InstallProcedureCallback(e =>
            {
                bool success = (e.Error == null && e.Cancelled == false);

                if (success)
                {
                    try
                    {
                        StreamReader file = File.OpenText(download.SaveFilePath);
                        dynamic release = JValue.Parse(file.ReadToEnd());
                        file.Close();
                        File.Delete(download.SaveFilePath);

                        Version curVersion = new Version(GetCurrentDriverVersion());
                        Version newVersion = new Version(GetUpdateVersion(release.name.Value));

                        switch (newVersion.CompareTo(curVersion))
                        {
                            case 1: // NEWER
                                if (manualCheck)
                                {
                                    if (
                                        MessageDialogWindow
                                            .Show(
                                                string.Format(
                                                    ResourceHelper.Get(StringKey.FFNxUpdateConfirm),
                                                    curVersion,
                                                    newVersion
                                                ),
                                                ResourceHelper.Get(StringKey.UpdateFound),
                                                System.Windows.MessageBoxButton.YesNo,
                                                System.Windows.MessageBoxImage.Question
                                            )
                                            .Result == System.Windows.MessageBoxResult.Yes
                                    )
                                        DownloadAndExtract(
                                            GetUpdateReleaseUrl(release.assets),
                                            newVersion.ToString()
                                        );
                                }
                                else
                                {
                                    App.Current.Dispatcher.Invoke(() =>
                                    {
                                        MainWindow window = App.Current.MainWindow as MainWindow;

                                        if (
                                            string.Equals(
                                                gameExe,
                                                Sys.Settings.FF7Exe,
                                                StringComparison.OrdinalIgnoreCase
                                            )
                                            && gameVersion == Sys.Settings.FF7InstalledVersion
                                            && channel == Sys.Settings.FFNxUpdateChannel
                                        )
                                        {
                                            window.ViewModel.FFNxUpdateVersion =
                                                $"{newVersion.ToString()} ({LocalizedOptionConverter.GetDisplayName(channel)})";
                                        }
                                    });
                                }
                                break;
                            case 0: // SAME
                                if (manualCheck)
                                    MessageDialogWindow.Show(
                                        string.Format(
                                            ResourceHelper.Get(StringKey.UpdateVersionCurrent),
                                            "FFNx"
                                        ),
                                        ResourceHelper.Get(StringKey.UpdateNoUpdateFound),
                                        System.Windows.MessageBoxButton.OK,
                                        System.Windows.MessageBoxImage.Information
                                    );
                                break;
                            case -1: // OLDER
                                if (manualCheck)
                                {
                                    if (
                                        MessageDialogWindow
                                            .Show(
                                                string.Format(
                                                    ResourceHelper.Get(
                                                        StringKey.UpdateDowngradeConfirm
                                                    ),
                                                    "FFNx",
                                                    curVersion,
                                                    newVersion
                                                ),
                                                ResourceHelper.Get(StringKey.UpdateFound),
                                                System.Windows.MessageBoxButton.YesNo,
                                                System.Windows.MessageBoxImage.Question
                                            )
                                            .Result == System.Windows.MessageBoxResult.Yes
                                    )
                                        DownloadAndExtract(
                                            GetUpdateReleaseUrl(release.assets),
                                            newVersion.ToString()
                                        );
                                }
                                break;
                        }
                    }
                    catch (Exception)
                    {
                        MessageDialogWindow.Show(
                            string.Format(ResourceHelper.Get(StringKey.UpdateCheckFailed), "FFNx"),
                            ResourceHelper.Get(StringKey.Error),
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Error
                        );
                        Sys.Message(
                            new WMessage()
                            {
                                Text = string.Format(
                                    ResourceHelper.Get(StringKey.UpdateParseFailedStatus),
                                    "FFNx",
                                    GetUpdateChannel(channel)
                                ),
                                LoggedException = e.Error,
                            }
                        );
                    }
                }
                else
                {
                    MessageDialogWindow.Show(
                        string.Format(ResourceHelper.Get(StringKey.UpdateCheckFailed), "FFNx"),
                        ResourceHelper.Get(StringKey.Error),
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Error
                    );
                    Sys.Message(
                        new WMessage()
                        {
                            Text = string.Format(
                                ResourceHelper.Get(StringKey.UpdateFetchFailedStatus),
                                "FFNx",
                                GetUpdateChannel(channel)
                            ),
                            LoggedException = e.Error,
                        }
                    );
                }
            });

            Sys.Downloads.AddToDownloadQueue(download);
        }

        public void DownloadAndExtractLatestVersion(FFNxUpdateChannelOptions channel)
        {
            SwitchToDownloadPanel();

            DownloadItem download = new DownloadItem()
            {
                Links = new List<string>()
                {
                    LocationUtil.FormatHttpUrl(GetUpdateChannel(channel)),
                },
                SaveFilePath = GetUpdateInfoPath(),
                Category = DownloadCategory.AppUpdate,
                ItemName = string.Format(
                    ResourceHelper.Get(StringKey.FFNxFetchingLatest),
                    LocalizedOptionConverter.GetDisplayName(Sys.Settings.FFNxUpdateChannel)
                ),
            };

            download.IProc = new Install.InstallProcedureCallback(e =>
            {
                bool success = (e.Error == null && e.Cancelled == false);

                if (success)
                {
                    try
                    {
                        StreamReader file = File.OpenText(download.SaveFilePath);
                        dynamic release = JValue.Parse(file.ReadToEnd());
                        file.Close();
                        File.Delete(download.SaveFilePath);

                        Version newVersion = new Version(GetUpdateVersion(release.name.Value));
                        DownloadAndExtract(
                            GetUpdateReleaseUrl(release.assets),
                            newVersion.ToString()
                        );
                    }
                    catch (Exception)
                    {
                        MessageDialogWindow.Show(
                            string.Format(ResourceHelper.Get(StringKey.UpdateCheckFailed), "FFNx"),
                            ResourceHelper.Get(StringKey.Error),
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Error
                        );
                        Sys.Message(
                            new WMessage()
                            {
                                Text = string.Format(
                                    ResourceHelper.Get(StringKey.UpdateParseFailedStatus),
                                    "FFNx",
                                    GetUpdateChannel(channel)
                                ),
                                LoggedException = e.Error,
                            }
                        );
                    }
                }
                else
                {
                    MessageDialogWindow.Show(
                        string.Format(ResourceHelper.Get(StringKey.UpdateCheckFailed), "FFNx"),
                        ResourceHelper.Get(StringKey.Error),
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Error
                    );
                    Sys.Message(
                        new WMessage()
                        {
                            Text = string.Format(
                                ResourceHelper.Get(StringKey.UpdateFetchFailedStatus),
                                "FFNx",
                                GetUpdateChannel(channel)
                            ),
                            LoggedException = e.Error,
                        }
                    );
                }
            });

            Sys.Downloads.AddToDownloadQueue(download);
        }

        private void DownloadAndExtract(string url, string version)
        {
            if (url != String.Empty)
            {
                SwitchToDownloadPanel();

                DownloadItem download = new DownloadItem()
                {
                    Links = new List<string>() { LocationUtil.FormatHttpUrl(url) },
                    SaveFilePath = Path.Combine(
                        Sys.PathToTempFolder,
                        url.Substring(url.LastIndexOf("/") + 1)
                    ),
                    Category = DownloadCategory.AppUpdate,
                    ItemName = string.Format(
                        ResourceHelper.Get(StringKey.UpdateDownloadingFrom),
                        "FFNx",
                        url
                    ),
                };

                download.IProc = new Install.InstallProcedureCallback(e =>
                {
                    bool success = (e.Error == null && e.Cancelled == false);

                    if (success)
                    {
                        try
                        {
                            var previousSettings = Sys.FFNxConfig.ReadSettingsForUpdate();
                            using (
                                var archive = ZipArchive.OpenArchive(
                                    download.SaveFilePath,
                                    new SharpCompress.Readers.ReaderOptions()
                                    {
                                        LeaveStreamOpen = false,
                                    }
                                )
                            )
                            {
                                foreach (
                                    var entry in archive.Entries.Where(entry => !entry.IsDirectory)
                                )
                                {
                                    entry.WriteToDirectory(
                                        Sys.InstallPath,
                                        new ExtractionOptions()
                                        {
                                            ExtractFullPath = true,
                                            Overwrite = true,
                                        }
                                    );
                                }
                            }

                            Sys.FFNxConfig.ReloadForUpdate();
                            Sys.FFNxConfig.Backup();
                            Sys.FFNxConfig.ResetTo7thHeavenDefaults();
                            Sys.FFNxConfig.ApplyPreviousSettings(previousSettings);
                            Sys.FFNxConfig.OverrideInternalKeys();
                            Sys.FFNxConfig.Save();

                            File.Delete(download.SaveFilePath);
                        }
                        catch (Exception ex)
                        {
                            MessageDialogWindow.Show(
                                string.Format(
                                    ResourceHelper.Get(StringKey.UpdateInstallFailed),
                                    "FFNx"
                                ),
                                ResourceHelper.Get(StringKey.Error),
                                System.Windows.MessageBoxButton.OK,
                                System.Windows.MessageBoxImage.Error
                            );
                            Sys.Message(
                                new WMessage()
                                {
                                    Text = string.Format(
                                        ResourceHelper.Get(StringKey.UpdateInstallFailedStatus),
                                        "FFNx",
                                        url
                                    ),
                                    LoggedException = ex,
                                    LogLevel = WMessageLogLevel.Error,
                                }
                            );
                            return;
                        }

                        SwitchToModPanel();

                        MessageDialogWindow.Show(
                            string.Format(
                                ResourceHelper.Get(StringKey.UpdateInstalled),
                                "FFNx",
                                version
                            ),
                            ResourceHelper.Get(StringKey.UpdateSuccess),
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Information
                        );
                        Sys.Message(
                            new WMessage()
                            {
                                Text = string.Format(
                                    ResourceHelper.Get(StringKey.UpdateInstalledStatus),
                                    "FFNx",
                                    version
                                ),
                            }
                        );
                    }
                    else
                    {
                        MessageDialogWindow.Show(
                            string.Format(
                                ResourceHelper.Get(StringKey.UpdateDownloadFailed),
                                "FFNx"
                            ),
                            ResourceHelper.Get(StringKey.Error),
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Error
                        );
                        Sys.Message(
                            new WMessage()
                            {
                                Text = string.Format(
                                    ResourceHelper.Get(StringKey.UpdateDownloadFailedStatus),
                                    "FFNx",
                                    url
                                ),
                                LoggedException = e.Error,
                            }
                        );
                    }
                });

                Sys.Downloads.AddToDownloadQueue(download);
            }
            else
            {
                MessageDialogWindow.Show(
                    string.Format(ResourceHelper.Get(StringKey.UpdateDownloadFailed), "FFNx"),
                    ResourceHelper.Get(StringKey.Error),
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error
                );
            }
        }

        public static void CleanupUnnecessaryFiles()
        {
            // ================================================================================================
            // Always cleanup these files if present, to avoid conflict with various mods
            // ================================================================================================

            Dictionary<string, bool> pathsToDelete = new Dictionary<string, bool>()
            {
                { "hext", true },
            };

            string entryPath = "";
            bool entryDeleteRecursive = false;

            foreach (var entry in pathsToDelete)
            {
                entryPath = Sys.InstallPath + "\\" + entry.Key;
                entryDeleteRecursive = entry.Value;

                // Delete recursively
                if (entryDeleteRecursive)
                {
                    if (Directory.Exists(entryPath))
                        Directory.Delete(entryPath, true);
                }
                else
                {
                    if (File.Exists(entryPath))
                        File.Delete(entryPath);
                }
            }
        }

        public static bool IsAlreadyInstalled()
        {
            var fi = new FileInfo(
                Path.Combine(
                    Sys.InstallPath,
                    Sys.Settings.FF7InstalledVersion == FF7Version.Original98
                        ? "FFNx.dll"
                        : "AF3DN.P"
                )
            );
            bool ret = fi.Exists;

            if (Sys.Settings.FF7InstalledVersion == FF7Version.Steam && fi.Exists)
            {
                // Steam driver is not FFNx, force installation
                if (fi.Length <= (192 * 1024))
                    ret = false;
            }

            return ret;
        }
    }
}
