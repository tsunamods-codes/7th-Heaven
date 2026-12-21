using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using AppCore;
using AppUI.Classes;
using AppUI.ViewModels;
using Iros.Workshop;

namespace AppUI.UserControls
{
    /// <summary>
    /// Interaction logic for CatalogUserControl.xaml
    /// </summary>
    public partial class CatalogUserControl : UserControl
    {
        CatalogViewModel ViewModel { get; set; }
        GridViewColumnHeader _lastHeaderClicked = null;
        ListSortDirection _lastDirection = ListSortDirection.Ascending;

        private readonly GridViewColumnAutoSizer _columnAutoSizer;

        Dictionary<string, string> ColumnTranslations
        {
            get
            {
                return new Dictionary<string, string>()
                {
                    { ResourceHelper.Get(StringKey.Name), "Name" },
                    { ResourceHelper.Get(StringKey.Author), "Author" },
                    { ResourceHelper.Get(StringKey.Released), "Released" },
                    { ResourceHelper.Get(StringKey.Category), "Category" },
                    { ResourceHelper.Get(StringKey.Size), "Size" },
                    { ResourceHelper.Get(StringKey.Inst), "Inst." },
                };
            }
        }

        public CatalogUserControl()
        {
            InitializeComponent();
            _columnAutoSizer = new GridViewColumnAutoSizer(
                lstCatalogMods,
                colName,
                colAuthor,
                nameof(CatalogModItemViewModel.Name),
                nameof(CatalogModItemViewModel.Author),
                nameof(CatalogModItemViewModel.ReleaseDate),
                nameof(CatalogModItemViewModel.Category),
                nameof(CatalogModItemViewModel.DownloadSize),
                nameof(CatalogModItemViewModel.IsInstalled)
            );
        }

        public void SetDataContext(CatalogViewModel viewModel)
        {
            ViewModel = viewModel;
            this.DataContext = ViewModel;
        }

        private void lstCatalogMods_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ViewModel.RaiseSelectedModChanged(
                sender,
                (lstCatalogMods.SelectedItem as CatalogModItemViewModel)
            );
        }

        private void btnRefresh_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            ViewModel.RefreshCatalogList();
            RecalculateColumnWidths();
        }

        private void btnDownload_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (lstCatalogMods.SelectedItem == null)
            {
                Sys.Message(
                    new WMessage(ResourceHelper.Get(StringKey.SelectModToDownloadFirst), true)
                );
                return;
            }

            ViewModel.DownloadMod((lstCatalogMods.SelectedItem as CatalogModItemViewModel));
        }

        private void ListViewItem_MouseDoubleClick(
            object sender,
            System.Windows.Input.MouseButtonEventArgs e
        )
        {
            if (lstCatalogMods.SelectedItem != null)
            {
                ViewModel.DownloadMod((lstCatalogMods.SelectedItem as CatalogModItemViewModel));
            }
        }

        internal void RecalculateColumnWidths()
        {
            _columnAutoSizer.RequestResize();
        }

        private void GridViewColumnHeaderClickedHandler(object sender, RoutedEventArgs e)
        {
            GridViewColumnHeader headerClicked = e.OriginalSource as GridViewColumnHeader;
            ListSortDirection direction;

            if (headerClicked == null || headerClicked?.Role == GridViewColumnHeaderRole.Padding)
            {
                return;
            }

            if (headerClicked != _lastHeaderClicked)
            {
                direction = ListSortDirection.Ascending;
            }
            else
            {
                if (_lastDirection == ListSortDirection.Ascending)
                {
                    direction = ListSortDirection.Descending;
                }
                else
                {
                    direction = ListSortDirection.Ascending;
                }
            }

            string propertyNameToSortBy = "";

            if (headerClicked.Column.DisplayMemberBinding != null)
            {
                Binding headerBinding =
                    headerClicked.Column.DisplayMemberBinding.ProvideValue(null) as Binding;

                if (headerBinding == null)
                {
                    return;
                }

                propertyNameToSortBy = headerBinding.Path?.Path;
            }
            else
            {
                if (ColumnTranslations[headerClicked.Content.ToString()] == "Inst.")
                {
                    propertyNameToSortBy = "IsInstalled";
                }
                else
                {
                    return;
                }
            }

            Sort(propertyNameToSortBy, direction);

            _lastHeaderClicked = headerClicked;
            _lastDirection = direction;
        }

        private void Sort(string sortBy, ListSortDirection direction)
        {
            // The ItemCollection retains sorting when ItemsSource is replaced.
            ICollectionView dataView = lstCatalogMods.Items;

            dataView.SortDescriptions.Clear();

            if (sortBy == nameof(CatalogModItemViewModel.ReleaseDate) || sortBy == "Released")
            {
                sortBy = nameof(CatalogModItemViewModel.ReleaseDateSortValue);
            }
            else if (sortBy == nameof(CatalogModItemViewModel.DownloadSize) || sortBy == "Size")
            {
                sortBy = nameof(CatalogModItemViewModel.DownloadSizeInBytes);
            }

            dataView.SortDescriptions.Add(new SortDescription(sortBy, direction));
            dataView.Refresh();
        }

        internal List<ColumnInfo> GetColumnSettings()
        {
            GridViewColumnCollection columns = (lstCatalogMods.View as GridView).Columns;

            if (columns == null)
            {
                return null;
            }

            bool hasInvalidColumns = columns.Any(c =>
            {
                ColumnTranslations.TryGetValue(
                    (c.Header as GridViewColumnHeader).Content as string,
                    out string translatedName
                );
                return string.IsNullOrEmpty(translatedName);
            });

            if (hasInvalidColumns)
            {
                return null; // exit out if can not translate columns correctly (happens if not initialized in Visual Tree yet and switch languages)
            }

            return columns
                .Select(c => new ColumnInfo()
                {
                    Name = ColumnTranslations[(c.Header as GridViewColumnHeader).Content as string],
                    Width = c.ActualWidth,
                    AutoResize = true,
                })
                .ToList();
        }

        internal void SaveUsersColumnSettings()
        {
            Sys.Settings.UserColumnSettings.BrowseCatalogColumns = GetColumnSettings();
        }

        private void btnResetColumns_Click(object sender, RoutedEventArgs e)
        {
            List<ColumnInfo> defaultColumns = ColumnSettings
                .GetDefaultSettings()
                .BrowseCatalogColumns;
            ApplyColumnSettings(defaultColumns);
        }

        internal void ApplyColumnSettings(List<ColumnInfo> newColumns)
        {
            GridViewColumnCollection columns = (lstCatalogMods.View as GridView).Columns;

            for (int i = 0; i < newColumns.Count; i++)
            {
                // get the current index of the column
                int colIndex = columns
                    .ToList()
                    .FindIndex(c =>
                        ColumnTranslations[((c.Header as GridViewColumnHeader).Content as string)]
                        == newColumns[i].Name
                    );

                // apply the new width if the column does not auto resize
                if (!newColumns[i].AutoResize)
                {
                    columns[colIndex].Width = newColumns[i].Width;
                }

                // move the column to expected index
                columns.Move(colIndex, i);
            }

            RecalculateColumnWidths(); // call this to have auto resize columns recalculate
        }

        private void lstCatalogMods_GotFocus(object sender, RoutedEventArgs e)
        {
            ViewModel.SelectedDownload = null;
        }
    }
}
