using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AppCore;
using AppUI.Classes;
using AppUI.ViewModels;
using Iros.Workshop;

namespace AppUI.UserControls
{
    public partial class DownloadListUserControl : UserControl
    {
        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        private CatalogViewModel ViewModel { get; set; }

        public DownloadListUserControl()
        {
            InitializeComponent();
        }

        public void SetDataContext(CatalogViewModel viewModel)
        {
            ViewModel = viewModel;
            DataContext = ViewModel;
        }

        public void RecalculateColumnWidths()
        {
            double listWidth = lstDownloads.ActualWidth;
            if (listWidth == 0)
            {
                return;
            }

            double padding = 8;
            ScrollViewer scrollViewer = FindVisualChild<ScrollViewer>(lstDownloads);
            if (scrollViewer?.ComputedVerticalScrollBarVisibility == Visibility.Visible)
            {
                padding = 26;
            }

            double remainingWidth = listWidth - 180 - padding;
            double nameWidth = 0.66 * remainingWidth;
            double progressWidth = 0.34 * remainingWidth;

            try
            {
                colDownloadName.Width = Math.Max(100, nameWidth);
                colProgress.Width = Math.Max(60, progressWidth);
            }
            catch (Exception e)
            {
                Logger.Warn(e, "failed to resize download list columns");
            }
        }

        private childItem FindVisualChild<childItem>(DependencyObject obj)
            where childItem : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(obj, i);
                if (child is childItem typedChild)
                {
                    return typedChild;
                }

                childItem childOfChild = FindVisualChild<childItem>(child);
                if (childOfChild != null)
                {
                    return childOfChild;
                }
            }

            return null;
        }

        private void lstDownloads_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RecalculateColumnWidths();
        }

        private void btnPause_Click(object sender, RoutedEventArgs e)
        {
            if (lstDownloads.SelectedItem is not DownloadItemViewModel selectedDownload)
            {
                Sys.Message(new WMessage(ResourceHelper.Get(StringKey.NoDownloadSelected), true));
                return;
            }

            ViewModel.PauseOrResumeDownload(selectedDownload);
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            if (lstDownloads.SelectedItem is not DownloadItemViewModel selectedDownload)
            {
                Sys.Message(new WMessage(ResourceHelper.Get(StringKey.NoDownloadSelected), true));
                return;
            }

            ViewModel.CancelDownload(selectedDownload);
        }

        private void btnRetryInstall_Click(object sender, RoutedEventArgs e)
        {
            Sys.Library.AttemptInstalls();
        }
    }
}
