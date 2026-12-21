/*
  This source is subject to the Microsoft Public License. See LICENSE.TXT for details.
  The original developer is Iros <irosff@outlook.com>
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AppCore;
using SharpCompress.Archives;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace Iros.Workshop
{
    public static class Install
    {
        public static string SafeStr(string s)
        {
            return new string(s.Select(c => Char.IsLetterOrDigit(c) ? c : '_').ToArray());
        }

        public static void DownloadAndInstall(Mod m, bool isUpdatingMod = false)
        {
            // validate mod is not already downloading/updating
            ModStatus status = Sys.GetStatus(m.ID);
            if (status == ModStatus.Downloading)
            {
                Sys.Message(
                    new WMessage($"{m.Name} [{StringKey.IsAlreadyDownloading}]", true)
                    {
                        TextTranslationKey = StringKey.IsAlreadyDownloading,
                    }
                );
                return;
            }

            if (status == ModStatus.Updating)
            {
                Sys.Message(
                    new WMessage($"{m.Name} [{StringKey.IsAlreadyUpdating}]", true)
                    {
                        TextTranslationKey = StringKey.IsAlreadyUpdating,
                    }
                );
                return;
            }

            if (status == ModStatus.Installed && !isUpdatingMod)
            {
                Sys.Message(
                    new WMessage($"{m.Name} [{StringKey.IsAlreadyDownloadedAndInstalled}]", true)
                    {
                        TextTranslationKey = StringKey.IsAlreadyDownloadedAndInstalled,
                    }
                );
                return;
            }

            Action onCancel = () => Sys.RevertStatus(m.ID);
            Action<Exception> onError = ex =>
            {
                Sys.Message(
                    new WMessage(
                        $"[{StringKey.ErrorOccurredDownloadingInstalling}] {m.Name} - {ex.Message}",
                        WMessageLogLevel.Error,
                        ex
                    )
                    {
                        TextTranslationKey = StringKey.InstallErrorWithDetails,
                        TextTranslationArguments = new object[] { m.Name, ex },
                    }
                );
                Sys.RevertStatus(m.ID);
            };

            string file = String.Format(
                "{0}_{1}_{2}.iro",
                m.ID,
                SafeStr(m.Name),
                m.LatestVersion.Version
            );
            string temppath = Path.Combine(Sys.Settings.LibraryLocation, "temp");
            Directory.CreateDirectory(temppath);

            var install = Sys.Library.GetItem(m.ID);
            if (install != null)
            {
                // mod is installed so download update files for updating mod
                Sys.SetStatus(m.ID, ModStatus.Updating);

                List<ModPatch> patches = m.GetPatchesFromTo(
                    install.LatestInstalled.VersionDetails.Version,
                    m.LatestVersion.Version
                );
                if (patches.Any())
                {
                    // download patches to update the mod
                    string pfile = String.Format(
                        "{0}_{1}_{2}.irop",
                        m.ID,
                        SafeStr(m.Name),
                        m.LatestVersion.Version
                    );
                    DownloadItem download = new DownloadItem()
                    {
                        Links = patches.Select(p => p.Link).ToList(),
                        SaveFilePath = Path.Combine(temppath, pfile),
                        Category = DownloadCategory.ModPatch,
                        ItemName =
                            $"[{StringKey.Downloading}] {m.Name} patch {install.LatestInstalled.VersionDetails.Version} -> {m.LatestVersion.Version}",
                        ItemNameTranslationKey = StringKey.DownloadPatchName,
                        ItemNameTranslationArguments = new object[]
                        {
                            StringKey.Downloading,
                            m.Name,
                            $"{install.LatestInstalled.VersionDetails.Version} -> {m.LatestVersion.Version}",
                        },
                        OnCancel = onCancel,
                    };

                    download.IProc = new PatchModProcedure()
                    {
                        Filename = pfile,
                        Install = install,
                        Mod = m,
                        Error = onError,
                    };

                    Sys.Downloads.AddToDownloadQueue(download);
                    return;
                }
                else
                {
                    // no patches available to update so download entire new mod version .iro
                    DownloadAndInstallMod(m, temppath, file);
                    return;
                }
            }

            Sys.SetStatus(m.ID, ModStatus.Downloading);

            if (m.Patches.Any())
            {
                // mod is not installed and the latest version has patches available
                // so first download and install mod then download all patches for mod

                Guid downloadId = DownloadAndInstallMod(m, temppath, file);

                int pCount = 0;
                foreach (
                    IGrouping<decimal, ModPatch> linksPerVersion in m.Patches.GroupBy(mp =>
                        mp.VerTo
                    )
                )
                {
                    string pfile = String.Format(
                        "{0}_{1}_{2}_patch{3}.irop",
                        m.ID,
                        SafeStr(m.Name),
                        m.LatestVersion.Version,
                        pCount
                    );

                    DownloadItem patchDownload = new DownloadItem()
                    {
                        ParentUniqueID = downloadId, // this is set to know these patch downloads are dependent of the main mod download or previous patch.
                        Links = linksPerVersion.Select(mp => mp.Link).ToList(),
                        SaveFilePath = Path.Combine(temppath, pfile),
                        ItemName =
                            $"[{StringKey.Downloading}] {m.Name} patch {linksPerVersion.Key}",
                        ItemNameTranslationKey = StringKey.DownloadPatchName,
                        ItemNameTranslationArguments = new object[]
                        {
                            StringKey.Downloading,
                            m.Name,
                            linksPerVersion.Key,
                        },
                        Category = DownloadCategory.ModPatch,
                        OnCancel = onCancel,
                    };

                    patchDownload.IProc = new PatchModProcedure()
                    {
                        Filename = pfile,
                        Error = onError,
                        Mod = m,
                    };

                    downloadId = patchDownload.UniqueId; // get the id of the patch download so it can be set as the parent for the following patch

                    Sys.Downloads.AddToDownloadQueue(patchDownload);
                    pCount++;
                }
            }
            else
            {
                // mod is not installed in library so just download using the links of latest version
                DownloadAndInstallMod(m, temppath, file);
            }
        }

        private static Guid DownloadAndInstallMod(Mod m, string pathToFolder, string fileName)
        {
            DownloadItem installDownload = new DownloadItem()
            {
                Links = m.LatestVersion.Links,
                SaveFilePath = Path.Combine(pathToFolder, fileName),
                Category = DownloadCategory.Mod,
                ItemName = $"[{StringKey.Downloading}] {m.Name}",
                ItemNameTranslationKey = StringKey.Downloading,
            };

            installDownload.IProc = new InstallModProcedure()
            {
                FileName = fileName,
                Mod = m,
                ExtractSubFolder = m.LatestVersion.ExtractSubFolder,
                ExtractInto = m.LatestVersion.ExtractInto,
            };

            installDownload.OnCancel = () =>
            {
                Sys.Library.RemovePendingInstall(installDownload);
                Sys.RevertStatus(m.ID);
            };

            installDownload.IProc.Error = ex =>
            {
                Sys.Library.QueuePendingInstall(installDownload);
                Sys.Message(
                    new WMessage(
                        $"Error installing {m.Name} - The mod is queued for install.",
                        WMessageLogLevel.Error,
                        ex
                    )
                    {
                        TextTranslationKey = StringKey.InstallErrorQueued,
                        TextTranslationArguments = new object[] { m.Name },
                    }
                );
                Sys.SetStatus(m.ID, ModStatus.PendingInstall);
            };

            Sys.Downloads.AddToDownloadQueue(installDownload);

            return installDownload.UniqueId;
        }

        public abstract class InstallProcedure
        {
            public Action<int, string, bool> SetProgress;

            public Action Complete;

            public Action<Exception> Error;

            private int _lastReportedPercent = -1;
            private string _lastReportedFile;
            private bool _lastReportedIndeterminate;

            protected void ReportProgress(
                int percent,
                string currentFile = null,
                bool indeterminate = false
            )
            {
                percent = Math.Clamp(percent, 0, 100);
                if (
                    percent == _lastReportedPercent
                    && currentFile == _lastReportedFile
                    && indeterminate == _lastReportedIndeterminate
                )
                {
                    return;
                }

                _lastReportedPercent = percent;
                _lastReportedFile = currentFile;
                _lastReportedIndeterminate = indeterminate;
                SetProgress?.Invoke(percent, currentFile, indeterminate);
            }

            protected void ReportProgress(
                long processedBytes,
                long totalBytes,
                string currentFile
            )
            {
                bool indeterminate = totalBytes <= 0;
                int percent = indeterminate
                    ? 0
                    : (int)Math.Clamp(Math.Floor(processedBytes * 100.0 / totalBytes), 0, 100);
                ReportProgress(percent, currentFile, indeterminate);
            }

            /// <summary>
            /// Called after Complete() has run and should tidy everything up, notify user, etc.
            /// </summary>
            /// <param name="e"></param>
            public abstract void DownloadComplete(System.ComponentModel.AsyncCompletedEventArgs e);

            /// <summary>
            /// Needs to process the downloaded file - such as extracting compressed iro- and afterwards, call Complete() (or Error())
            /// </summary>
            public abstract void Schedule();
        }

        public class InstallProcedureCallback : InstallProcedure
        {
            private Action<System.ComponentModel.AsyncCompletedEventArgs> _callback;

            public InstallProcedureCallback(
                Action<System.ComponentModel.AsyncCompletedEventArgs> callback
            )
            {
                try
                {
                    _callback = callback;
                }
                catch (Exception e)
                {
                    Error(e);
                }
            }

            public override void Schedule()
            {
                ReportProgress(100);
                Complete();
            }

            public override void DownloadComplete(System.ComponentModel.AsyncCompletedEventArgs e)
            {
                _callback(e);
            }
        }

        internal class PatchModProcedure : InstallProcedure
        {
            public string Filename { get; set; }
            public Mod Mod { get; set; }
            public InstalledItem Install { get; set; }

            private void ProcessDownload(object state)
            {
                string patchfile = Path.Combine(Sys.Settings.LibraryLocation, "temp", Filename);
                try
                {
                    if (Install == null)
                    {
                        Install = Sys.Library.GetItem(Mod.ID);

                        if (Install == null)
                        {
                            // don't go any further since mod is not installed
                            Error(new ModNotInstalledException(Mod.Name));
                            return;
                        }
                    }

                    string source = Path.Combine(
                        Sys.Settings.LibraryLocation,
                        Install.LatestInstalled.InstalledLocation
                    );
                    using (var iro = new AppWrapper.IrosArc(source, true))
                    {
                        using (var patch = new AppWrapper.IrosArc(patchfile))
                        {
                            iro.ApplyPatch(patch, (d, msg) =>
                            {
                                Sys.Message(new WMessage(msg, WMessageLogLevel.LogOnly));
                                ReportProgress((int)(100 * d), msg);
                            });
                        }
                    }

                    File.Delete(patchfile);
                }
                catch (Exception e)
                {
                    Error(e);
                    return;
                }

                ReportProgress(100);
                Complete();
            }

            public override void Schedule()
            {
                System.Threading.ThreadPool.QueueUserWorkItem(ProcessDownload);
            }

            public override void DownloadComplete(System.ComponentModel.AsyncCompletedEventArgs e)
            {
                if (e.Error != null)
                {
                    Sys.Message(
                        new WMessage($"[{StringKey.ErrorUpdating}] {Mod.Name}")
                        {
                            TextTranslationKey = StringKey.ErrorUpdating,
                            LoggedException = e.Error,
                        }
                    );
                    Sys.RevertStatus(Mod.ID);
                }
                else
                {
                    // update the cached mod details by re-reading the mod.xml
                    string sourceFileName = Install.LatestInstalled.InstalledLocation;
                    string sourcePath = Path.Combine(Sys.Settings.LibraryLocation, sourceFileName);
                    Mod updatedMod = new ModImporter().ParseModXmlFromSource(sourcePath, Mod);

                    Install.CachedDetails = updatedMod;
                    Install.Versions.Clear();
                    Install.Versions.Add(
                        new InstalledVersion()
                        {
                            VersionDetails = updatedMod.LatestVersion,
                            InstalledLocation = sourceFileName,
                        }
                    );

                    Sys.Message(
                        new WMessage($"[{StringKey.Updated}] {Mod.Name}")
                        {
                            TextTranslationKey = StringKey.Updated,
                        }
                    );
                    Sys.SetStatus(Mod.ID, ModStatus.Installed);
                }

                Sys.SaveLibrary();
            }
        }

        internal class InstallModProcedure : InstallProcedure
        {
            public string FileName { get; set; }
            public Mod Mod { get; set; }
            public string ExtractSubFolder { get; set; }
            public string ExtractInto { get; set; }
            private string _dest;
            private bool HasProcessed { get; set; } = false;

            private long CopyStreamToFile(
                Stream source,
                string destination,
                long processedBytes,
                long totalBytes,
                string currentFile
            )
            {
                using (var output = new FileStream(destination, FileMode.Create, FileAccess.Write))
                {
                    byte[] buffer = new byte[81920];
                    int bytesRead;
                    while ((bytesRead = source.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, bytesRead);
                        processedBytes += bytesRead;
                        ReportProgress(processedBytes, totalBytes, currentFile);
                    }
                }

                return processedBytes;
            }

            private static string GetSafeExtractionPath(string extractionRoot, string entryPath)
            {
                string root = Path.GetFullPath(extractionRoot);
                string fullPath = Path.GetFullPath(Path.Combine(root, entryPath));
                string rootPrefix = root.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar
                ) + Path.DirectorySeparatorChar;

                if (
                    !fullPath.Equals(root, StringComparison.OrdinalIgnoreCase)
                    && !fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase)
                )
                {
                    throw new InvalidDataException(
                        $"Archive entry '{entryPath}' resolves outside the extraction directory."
                    );
                }

                return fullPath;
            }

            private void ProcessDownload(object state)
            {
                // check if already finished processing download and call Complete()
                if (HasProcessed)
                {
                    ReportProgress(100);
                    Complete();
                    return;
                }

                try
                {
                    string source = Path.Combine(Sys.Settings.LibraryLocation, "temp", FileName);
                    _dest = Path.Combine(Sys.Settings.LibraryLocation, FileName);

                    byte[] sig = new byte[4];
                    int isig = 0;
                    using (var fs = new FileStream(source, FileMode.Open, FileAccess.Read))
                    {
                        fs.ReadExactly(sig, 0, 4);
                        isig = BitConverter.ToInt32(sig, 0);
                        fs.Close();
                    }

                    if (isig == AppWrapper.IrosArc.SIG)
                    {
                        //plain IRO file, just move into place
                        using (var iro = new AppWrapper.IrosArc(source))
                            if (!iro.CheckValid())
                                throw new Exception(
                                    "IRO archive appears to be invalid: corrupted download?"
                                );

                        long totalBytes = new FileInfo(source).Length;
                        ReportProgress(0, null, totalBytes <= 0);
                        using (var input = new FileStream(source, FileMode.Open, FileAccess.Read))
                        {
                            CopyStreamToFile(
                                input,
                                _dest,
                                0,
                                totalBytes,
                                Path.GetFileName(_dest)
                            );
                        }
                        File.Delete(source);
                    }
                    else
                    {
                        using (var fs = new FileStream(source, FileMode.Open, FileAccess.Read))
                        {
                            var archive = ArchiveFactory.OpenArchive(fs);
                            var iroEnt = archive.Entries.FirstOrDefault(e =>
                                Path.GetExtension(e.Key)
                                    .Equals(".iro", StringComparison.InvariantCultureIgnoreCase)
                            );
                            if (iroEnt != null)
                            {
                                long totalBytes = Math.Max(0, iroEnt.Size);
                                ReportProgress(0, null, totalBytes <= 0);
                                using (var input = iroEnt.OpenEntryStream())
                                {
                                    CopyStreamToFile(
                                        input,
                                        _dest,
                                        0,
                                        totalBytes,
                                        iroEnt.Key
                                    );
                                }
                            }
                            else
                            {
                                //extract entire archive...
                                if (
                                    _dest.EndsWith(
                                        ".iro",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                    _dest = _dest.Substring(0, _dest.Length - 4);
                                string extractTo = _dest;
                                if (!String.IsNullOrEmpty(ExtractInto))
                                    extractTo = Path.Combine(extractTo, ExtractInto);
                                Directory.CreateDirectory(extractTo);

                                var entries = archive.Entries.ToArray();
                                var fileEntries = entries
                                    .Where(entry => !entry.IsDirectory)
                                    .ToArray();
                                long totalBytes = fileEntries.Any(entry => entry.Size < 0)
                                    ? 0
                                    : fileEntries.Sum(entry => entry.Size);
                                long processedBytes = 0;
                                ReportProgress(0, null, totalBytes <= 0);

                                using (var reader = archive.ExtractAllEntries())
                                {
                                    while (reader.MoveToNextEntry())
                                    {
                                        var entry = reader.Entry;
                                        string entryPath = GetSafeExtractionPath(extractTo, entry.Key);

                                        if (entry.IsDirectory)
                                        {
                                            Directory.CreateDirectory(entryPath);
                                            continue;
                                        }

                                        Directory.CreateDirectory(Path.GetDirectoryName(entryPath));
                                        using (var input = reader.OpenEntryStream())
                                        {
                                            processedBytes = CopyStreamToFile(
                                                input,
                                                entryPath,
                                                processedBytes,
                                                totalBytes,
                                                entry.Key
                                            );
                                        }
                                    }
                                }
                            }
                            fs.Close();
                        }

                        File.Delete(source);
                    }
                }
                catch (Exception e)
                {
                    Error(e);
                    return;
                }

                HasProcessed = true; // if reached this point then successfully processed the download with no error
                ReportProgress(100);
                Complete();
            }

            public override void DownloadComplete(System.ComponentModel.AsyncCompletedEventArgs e)
            {
                if (e.Error != null)
                {
                    Sys.Message(
                        new WMessage($"[{StringKey.ErrorDownloading}] {Mod.Name}")
                        {
                            TextTranslationKey = StringKey.ErrorDownloading,
                            LoggedException = e.Error,
                        }
                    );
                    Sys.RevertStatus(Mod.ID);
                    return;
                }

                InstalledItem inst = Sys.Library.GetItem(Mod.ID);
                bool isIro = Path.GetExtension(_dest) == ".iro";
                string modName = Mod?.Name;

                if (string.IsNullOrWhiteSpace(modName))
                {
                    modName = ModImporter.ParseNameFromFileOrFolder(_dest);
                }

                try
                {
                    Mod = ModImporter.ImportMod(_dest, modName, isIro, noCopy: true); // noCopy set to true because ProcessDownload() already copied the downloaded mod to the 'mods' library folder
                }
                catch (Exception ex)
                {
                    base.Error(ex);
                    return;
                }

                if (inst == null)
                {
                    Sys.Message(
                        new WMessage($"[{StringKey.Installed}] {Mod.Name}")
                        {
                            TextTranslationKey = StringKey.Installed,
                        }
                    );
                }
                else
                {
                    Sys.Message(
                        new WMessage($"[{StringKey.Updated}] {Mod.Name}")
                        {
                            TextTranslationKey = StringKey.Updated,
                        }
                    );
                }

                Sys.SetStatus(Mod.ID, ModStatus.Installed);
                Sys.SaveLibrary();
            }

            public override void Schedule()
            {
                System.Threading.ThreadPool.QueueUserWorkItem(ProcessDownload);
            }
        }
    }
}
