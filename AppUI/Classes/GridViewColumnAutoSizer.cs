using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace AppUI.Classes
{
    internal sealed class GridViewColumnAutoSizer
    {
        private readonly ListView _list;
        private readonly GridViewColumn _nameColumn;
        private readonly GridViewColumn _authorColumn;
        private readonly HashSet<string> _sizingProperties;
        private readonly HashSet<INotifyPropertyChanged> _items =
            new HashSet<INotifyPropertyChanged>();
        private ScrollViewer _scrollViewer;
        private bool _itemsChanged = true;
        private bool _resizePending;
        private bool _isResizing;
        private double _availableWidth = double.NaN;

        internal GridViewColumnAutoSizer(
            ListView list,
            GridViewColumn nameColumn,
            GridViewColumn authorColumn,
            params string[] sizingProperties
        )
        {
            _list = list;
            _nameColumn = nameColumn;
            _authorColumn = authorColumn;
            _sizingProperties = new HashSet<string>(sizingProperties);

            _list.Loaded += (sender, e) => RequestResize();
            _list.IsVisibleChanged += (sender, e) => RequestResize();
            _list.SizeChanged += (sender, e) => RequestResize();
            _list.LayoutUpdated += List_LayoutUpdated;
            ((INotifyCollectionChanged)_list.Items).CollectionChanged += Items_CollectionChanged;
        }

        internal void RequestResize()
        {
            // Ignore requests raised by our own width changes (e.g. LayoutUpdated fired from
            // inside Resize()/UpdateLayout()); they would only queue a redundant pass.
            if (_resizePending || _isResizing)
                return;

            _resizePending = true;
            _list.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(Resize));
        }

        private void Items_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            _itemsChanged = true;
            RequestResize();
        }

        private void UpdateItemSubscriptions()
        {
            foreach (INotifyPropertyChanged item in _items)
                PropertyChangedEventManager.RemoveHandler(item, Item_PropertyChanged, string.Empty);

            _items.Clear();
            foreach (INotifyPropertyChanged item in _list.Items.OfType<INotifyPropertyChanged>())
            {
                if (_items.Add(item))
                    PropertyChangedEventManager.AddHandler(
                        item,
                        Item_PropertyChanged,
                        string.Empty
                    );
            }
        }

        private void Item_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName) || _sizingProperties.Contains(e.PropertyName))
                RequestResize();
        }

        private void List_LayoutUpdated(object sender, EventArgs e)
        {
            if (_isResizing || !_list.IsVisible)
                return;

            // Compare against a width that does NOT depend on scrollbar visibility.
            // Using ScrollViewer.ViewportWidth here caused an endless loop: resizing the
            // columns could toggle the vertical (or horizontal) scrollbar, which changed
            // ViewportWidth by the scrollbar width, which requested another resize, which
            // toggled the scrollbar back, and so on (UI thread pinned at 100% CPU).
            double availableWidth = GetAvailableWidth();
            if (!double.IsNaN(availableWidth) && Math.Abs(availableWidth - _availableWidth) > 0.5)
                RequestResize();
        }

        /// <summary>
        /// Width available to the columns, always reserving room for the vertical scrollbar,
        /// so the result is the same whether or not the scrollbar is currently visible.
        /// </summary>
        private double GetAvailableWidth()
        {
            ScrollViewer scrollViewer = GetScrollViewer();
            double outerWidth = scrollViewer?.ActualWidth ?? _list.ActualWidth;
            if (outerWidth <= 0)
                return double.NaN;

            return Math.Max(0, outerWidth - SystemParameters.VerticalScrollBarWidth);
        }

        private void Resize()
        {
            _resizePending = false;
            if (_itemsChanged)
            {
                UpdateItemSubscriptions();
                _itemsChanged = false;
            }

            if (!_list.IsVisible || _list.ActualWidth <= 0)
                return;

            _isResizing = true;
            try
            {
                GridViewColumnCollection columns = ((GridView)_list.View).Columns;
                foreach (GridViewColumn column in columns)
                {
                    // Reset Auto so WPF can shrink columns as well as grow them.
                    column.Width = column.ActualWidth;
                    column.Width = double.NaN;
                }

                _list.UpdateLayout();

                double availableWidth = GetAvailableWidth();
                if (double.IsNaN(availableWidth))
                    return;

                _availableWidth = availableWidth;
                double remaining =
                    availableWidth
                    - 8
                    - columns
                        .Where(column => column != _nameColumn && column != _authorColumn)
                        .Sum(column => column.ActualWidth);

                // Long author lists must not push the name or the metadata out of the viewport.
                _authorColumn.Width = Math.Min(_authorColumn.ActualWidth, Math.Max(60, remaining / 3));
                _nameColumn.Width = Math.Max(100, remaining - _authorColumn.Width);
            }
            finally
            {
                _isResizing = false;
            }
        }

        private ScrollViewer GetScrollViewer()
        {
            if (_scrollViewer == null || !_list.IsAncestorOf(_scrollViewer))
                _scrollViewer = FindScrollViewer(_list);
            return _scrollViewer;
        }

        private static ScrollViewer FindScrollViewer(DependencyObject parent)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is ScrollViewer scrollViewer)
                    return scrollViewer;

                ScrollViewer descendant = FindScrollViewer(child);
                if (descendant != null)
                    return descendant;
            }
            return null;
        }
    }
}
