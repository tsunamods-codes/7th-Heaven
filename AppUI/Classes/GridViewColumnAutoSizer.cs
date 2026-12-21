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
        private bool _measureColumns = true;
        private bool _measuringColumns;
        private bool _resizePending;
        private double _viewportWidth;
        private double _authorDesiredWidth;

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
            _list.SizeChanged += (sender, e) => QueueResize();
            _list.LayoutUpdated += List_LayoutUpdated;
            ((INotifyCollectionChanged)_list.Items).CollectionChanged += Items_CollectionChanged;
        }

        internal void RequestResize()
        {
            _measureColumns = true;
            QueueResize();
        }

        private void QueueResize()
        {
            if (_resizePending)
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
            if (!_list.IsVisible || _measuringColumns)
                return;

            ScrollViewer scrollViewer = GetScrollViewer();
            if (scrollViewer != null && Math.Abs(scrollViewer.ViewportWidth - _viewportWidth) > 0.5)
                QueueResize();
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

            GridViewColumnCollection columns = ((GridView)_list.View).Columns;
            if (_measureColumns)
            {
                _measureColumns = false;
                _measuringColumns = true;
                try
                {
                    foreach (GridViewColumn column in columns)
                    {
                        // Reset Auto so WPF can shrink columns as well as grow them.
                        column.Width = column.ActualWidth;
                        column.Width = double.NaN;
                    }

                    _list.UpdateLayout();
                    _authorDesiredWidth = _authorColumn.ActualWidth;
                }
                finally
                {
                    _measuringColumns = false;
                }
            }

            ScrollViewer scrollViewer = GetScrollViewer();
            _viewportWidth = scrollViewer?.ViewportWidth ?? _list.ActualWidth;
            double remaining =
                _viewportWidth
                - 8
                - columns
                    .Where(column => column != _nameColumn && column != _authorColumn)
                    .Sum(column => column.ActualWidth);

            // Long author lists must not push the name or the metadata out of the viewport.
            _authorColumn.Width = Math.Min(_authorDesiredWidth, Math.Max(60, remaining / 3));
            _nameColumn.Width = Math.Max(100, remaining - _authorColumn.Width);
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
