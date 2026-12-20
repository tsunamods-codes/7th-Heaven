using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using AppCore;
using AppUI.Classes;
using AppUI.ViewModels;

namespace AppUI.Windows
{
    public partial class IroProgressWindow : Window
    {
        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();
        private readonly string _source;
        private readonly bool _isPacking;
        private readonly PackIroViewModel _packViewModel;
        private readonly UnpackIroViewModel _unpackViewModel;
        private readonly IroOperationControl _control = new IroOperationControl();
        private bool _isRunning = true;
        private bool _isPaused;
        private bool _confirmingCancel;
        private bool _closeWhenFinished;
        private bool _canCloseAfterWork;

        public IroProgressWindow()
            : this(Environment.GetCommandLineArgs().First(App.IsArchiveCommand)) { }

        private IroProgressWindow(string command)
            : this(
                command.Substring(
                    command.StartsWith("/PACKIRO:", StringComparison.InvariantCultureIgnoreCase)
                        ? 9
                        : 11
                ),
                command.StartsWith("/PACKIRO:", StringComparison.InvariantCultureIgnoreCase)
            ) { }

        internal IroProgressWindow(PackIroViewModel viewModel)
            : this(viewModel.PathToSourceFolder, true)
        {
            _packViewModel = viewModel;
        }

        internal IroProgressWindow(UnpackIroViewModel viewModel)
            : this(viewModel.PathToIroFile, false)
        {
            _unpackViewModel = viewModel;
        }

        private IroProgressWindow(string source, bool isPacking)
        {
            InitializeComponent();

            _isPacking = isPacking;
            _source = source;
            sourcePath.Text = _source;
            SetResourceReference(TitleProperty, _isPacking ? "PackIRO" : "UnpackIRO");
            sourceLabel.SetResourceReference(
                System.Windows.Controls.TextBlock.TextProperty,
                _isPacking ? "SourceFolder" : "SourceIro"
            );
            outputLabel.SetResourceReference(
                System.Windows.Controls.TextBlock.TextProperty,
                _isPacking ? "SaveAsIro" : "OutputFolderLabel"
            );
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                string source = Path.GetFullPath(_source);
                sourcePath.Text = source;
                bool succeeded;

                if (_isPacking)
                {
                    DirectoryInfo folder = new DirectoryInfo(source);
                    var viewModel = _packViewModel;
                    if (viewModel == null)
                    {
                        viewModel = new PackIroViewModel
                        {
                            PathToSourceFolder = source,
                            PathToOutputFile = Path.Combine(
                                folder.Parent.FullName,
                                $"{folder.Name}.iro"
                            ),
                        };
                    }
                    outputPath.Text = Path.GetFullPath(viewModel.PathToOutputFile);
                    viewModel.StatusText = string.Format(
                        ResourceHelper.Get(StringKey.PackingIntoIro),
                        folder.Name
                    );
                    DataContext = viewModel;
                    succeeded = await viewModel.PackIro(this, _control);
                }
                else
                {
                    string name = Path.GetFileNameWithoutExtension(source);
                    var viewModel = _unpackViewModel;
                    if (viewModel == null)
                    {
                        viewModel = new UnpackIroViewModel
                        {
                            PathToIroFile = source,
                            PathToOutputFolder = Path.Combine(Path.GetDirectoryName(source), name),
                        };
                    }
                    outputPath.Text = Path.GetFullPath(viewModel.PathToOutputFolder);
                    viewModel.StatusText = string.Format(
                        ResourceHelper.Get(StringKey.UnpackingIroIntoSubfolder),
                        name
                    );
                    DataContext = viewModel;
                    succeeded = await viewModel.UnpackIro(this, _control);
                }

                _canCloseAfterWork = succeeded;
                BindingOperations.ClearBinding(
                    progressBar,
                    System.Windows.Controls.ProgressBar.ValueProperty
                );
                progressBar.Value = succeeded ? 100 : 0;
            }
            catch (OperationCanceledException) when (_control.IsCancellationRequested)
            {
                _canCloseAfterWork = true;
                BindingOperations.ClearBinding(
                    statusText,
                    System.Windows.Controls.TextBlock.TextProperty
                );
                statusText.Text = ResourceHelper.Get(StringKey.IroCancelled);
                BindingOperations.ClearBinding(
                    progressBar,
                    System.Windows.Controls.ProgressBar.ValueProperty
                );
            }
            catch (Exception ex)
            {
                Logger.Warn(ex);
                BindingOperations.ClearBinding(
                    statusText,
                    System.Windows.Controls.TextBlock.TextProperty
                );
                statusText.Text =
                    $"{ResourceHelper.Get(_isPacking ? StringKey.FailedToPackIntoIro : StringKey.FailedToUnpackIro)}: {ResourceHelper.ExceptionMessage(ex)}";
            }
            finally
            {
                _isRunning = false;
                _control.Dispose();
                pauseButton.Visibility = Visibility.Collapsed;
                cancelButton.Visibility = Visibility.Collapsed;
                closeButton.Visibility = Visibility.Visible;
                if (_closeWhenFinished && _canCloseAfterWork)
                    Close();
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (!_isRunning)
                return;

            e.Cancel = true;
            if (_control.IsCancellationRequested)
            {
                _closeWhenFinished = true;
                return;
            }

            if (ConfirmCancel())
            {
                if (_isRunning)
                {
                    _closeWhenFinished = true;
                    CancelOperation();
                }
                else
                {
                    e.Cancel = false;
                }
            }
        }

        private bool ConfirmCancel()
        {
            if (_confirmingCancel)
                return false;

            _confirmingCancel = true;
            try
            {
                var dialog = new MessageDialogWindow(
                    ResourceHelper.Get(StringKey.Warning),
                    ResourceHelper.Get(StringKey.IroCancelConfirmation),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                )
                {
                    Owner = this,
                };
                dialog.ShowDialog();
                return dialog.ViewModel.Result == MessageBoxResult.Yes;
            }
            finally
            {
                _confirmingCancel = false;
            }
        }

        private void CancelOperation()
        {
            _control.Cancel();
            pauseButton.IsEnabled = false;
            cancelButton.IsEnabled = false;
            cancelButton.SetResourceReference(
                System.Windows.Controls.ContentControl.ContentProperty,
                "Cancelling"
            );
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isRunning || _control.IsCancellationRequested)
                return;

            if (_isPaused)
                _control.Resume();
            else
                _control.Pause();

            _isPaused = !_isPaused;
            pauseButton.SetResourceReference(
                System.Windows.Controls.ContentControl.ContentProperty,
                _isPaused ? "IroResume" : "IroPause"
            );
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isRunning || _control.IsCancellationRequested)
                return;

            if (ConfirmCancel() && _isRunning)
                CancelOperation();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
