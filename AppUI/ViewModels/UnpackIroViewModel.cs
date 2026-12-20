using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using AppCore;
using AppUI;
using AppUI.Classes;
using AppUI.ViewModels;
using AppUI.Windows;

namespace AppUI.ViewModels
{
    public class UnpackIroViewModel : ViewModelBase
    {
        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        private string _pathToOutputFolder;
        private string _pathToIroFile;
        private bool _isUnpacking;
        private int _progressValue;
        private string _statusText;

        public string PathToOutputFolder
        {
            get { return _pathToOutputFolder; }
            set
            {
                _pathToOutputFolder = value;
                NotifyPropertyChanged();
            }
        }

        public string PathToIroFile
        {
            get { return _pathToIroFile; }
            set
            {
                _pathToIroFile = value;
                NotifyPropertyChanged();
            }
        }

        public string StatusText
        {
            get { return _statusText; }
            set
            {
                _statusText = value;
                NotifyPropertyChanged();
            }
        }

        public int ProgressValue
        {
            get { return _progressValue; }
            set
            {
                _progressValue = value;
                NotifyPropertyChanged();
            }
        }

        public bool IsUnpacking
        {
            get { return _isUnpacking; }
            set
            {
                _isUnpacking = value;
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(IsNotUnpacking));
            }
        }

        public bool IsNotUnpacking
        {
            get { return !_isUnpacking; }
        }

        public UnpackIroViewModel()
        {
            ProgressValue = 0;
            IsUnpacking = false;
            PathToOutputFolder = "";
            PathToIroFile = "";
            StatusText = "";
        }

        internal bool Validate(bool showErrorMsg = true)
        {
            string errorMsg = "";
            bool isValid = true;

            if (string.IsNullOrEmpty(PathToOutputFolder))
            {
                errorMsg = ResourceHelper.Get(StringKey.PathToOutputFolderRequired);
                isValid = false;
            }
            else if (string.IsNullOrEmpty(PathToIroFile))
            {
                errorMsg = ResourceHelper.Get(StringKey.PathToSourceIroFileIsRequired);
                isValid = false;
            }

            if (!isValid && showErrorMsg)
            {
                Logger.Warn($"{ResourceHelper.Get(StringKey.InvalidUnpackIroOptions)}: {errorMsg}");
                MessageDialogWindow.Show(
                    errorMsg,
                    ResourceHelper.Get(StringKey.MissingRequiredInput),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }

            return isValid;
        }

        internal async Task<bool> UnpackIro(Window owner, IroOperationControl control = null)
        {
            string pathToOutput = PathToOutputFolder;
            string pathToIro = PathToIroFile;

            IsUnpacking = true;

            try
            {
                await Task.Run(() =>
                {
                    using (AppWrapper.IrosArc arc = new AppWrapper.IrosArc(pathToIro))
                    {
                        List<string> files = arc.AllFileNames().ToList();
                        int count = 0;
                        IroFileConflictChoice? applyToAll = null;
                        foreach (string file in files)
                        {
                            control?.Checkpoint();
                            string path = Path.Combine(pathToOutput, file);

                            IroProgress(1.0 * count / files.Count, file);
                            ExtractionDecision decision = ResolveConflict(
                                path,
                                owner,
                                control,
                                ref applyToAll
                            );
                            if (decision == ExtractionDecision.Skip)
                            {
                                count++;
                                IroProgress(1.0 * count / files.Count, file);
                                continue;
                            }

                            byte[] data = arc.GetBytes(file);
                            control?.Checkpoint();
                            Directory.CreateDirectory(Path.GetDirectoryName(path));
                            string temporaryFile = Path.Combine(
                                Path.GetDirectoryName(path),
                                $".7h-{Guid.NewGuid():N}.tmp"
                            );
                            bool temporaryCreated = false;
                            try
                            {
                                using (
                                    var output = new FileStream(temporaryFile, FileMode.CreateNew)
                                )
                                {
                                    temporaryCreated = true;
                                    for (int offset = 0; offset < data.Length; )
                                    {
                                        control?.Checkpoint();
                                        int length = Math.Min(1024 * 1024, data.Length - offset);
                                        output.Write(data, offset, length);
                                        offset += length;
                                    }
                                }

                                while (decision != ExtractionDecision.Skip)
                                {
                                    control?.Checkpoint();
                                    if (decision == ExtractionDecision.Replace)
                                    {
                                        File.Move(temporaryFile, path, true);
                                        temporaryCreated = false;
                                        break;
                                    }

                                    try
                                    {
                                        File.Move(temporaryFile, path);
                                        temporaryCreated = false;
                                        break;
                                    }
                                    catch (IOException) when (File.Exists(path))
                                    {
                                        decision = ResolveConflict(
                                            path,
                                            owner,
                                            control,
                                            ref applyToAll
                                        );
                                    }
                                }
                            }
                            finally
                            {
                                if (temporaryCreated)
                                    File.Delete(temporaryFile);
                            }

                            count++;
                            IroProgress(1.0 * count / files.Count, file);
                        }
                    }
                });
                StatusText = ResourceHelper.Get(StringKey.UnpackingComplete);
                return true;
            }
            catch (OperationCanceledException) when (control?.IsCancellationRequested == true)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                StatusText = ResourceHelper.Get(StringKey.IroCancelled);
                return false;
            }
            catch (Exception ex)
            {
                Logger.Warn(ex);
                StatusText =
                    $"{ResourceHelper.Get(StringKey.AnErrorOccuredWhileUnpacking)}: {ResourceHelper.ExceptionMessage(ex)}";
                return false;
            }
            finally
            {
                ProgressValue = 0;
                IsUnpacking = false;
            }
        }

        private enum ExtractionDecision
        {
            Create,
            Replace,
            Skip,
        }

        private static ExtractionDecision ResolveConflict(
            string path,
            Window owner,
            IroOperationControl control,
            ref IroFileConflictChoice? applyToAll
        )
        {
            if (!File.Exists(path))
                return ExtractionDecision.Create;

            IroFileConflictChoice choice = applyToAll
                ?? IroOverwritePrompt.ConfirmUnpack(owner, path);
            control?.Checkpoint();
            switch (choice)
            {
                case IroFileConflictChoice.ReplaceAll:
                    applyToAll = choice;
                    return ExtractionDecision.Replace;
                case IroFileConflictChoice.Replace:
                    return ExtractionDecision.Replace;
                case IroFileConflictChoice.SkipAll:
                    applyToAll = choice;
                    return File.Exists(path) ? ExtractionDecision.Skip : ExtractionDecision.Create;
                case IroFileConflictChoice.Skip:
                    return File.Exists(path) ? ExtractionDecision.Skip : ExtractionDecision.Create;
                case IroFileConflictChoice.Cancel:
                    control?.Cancel();
                    throw new OperationCanceledException();
                default:
                    throw new ArgumentOutOfRangeException(nameof(choice), choice, null);
            }
        }

        private void IroProgress(double d, string s)
        {
            StatusText = s;
            ProgressValue = (int)(100 * d);
        }
    }
}
