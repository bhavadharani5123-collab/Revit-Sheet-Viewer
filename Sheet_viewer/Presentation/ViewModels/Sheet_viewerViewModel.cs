using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Data;
using System.Windows.Threading;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sheet_viewer.Application.DTOs;
using Sheet_viewer.Commands;
using Sheet_viewer.Domain.Enums;

namespace Sheet_viewer.Presentation.ViewModels
{
    public enum SheetViewerState
    {
        Ready,
        Scanning,
        Results,
        Removing,
        Refreshing,
        Error
    }

    public sealed partial class Sheet_viewerViewModel : ObservableObject
    {
        // ── Infrastructure ────────────────────────────────────────────────────
        private readonly ExternalEvent? _externalEvent;
        private readonly SheetViewerExternalEventHandler? _eventHandler;
        private readonly DispatcherTimer _searchDebounceTimer;

        /// <summary>Suppresses per-item selection notifications during batch operations (SelectAll).</summary>
        private bool _bulkUpdating;

        /// <summary>Cached backing value for <see cref="HasSelection"/> so we only raise PropertyChanged when it actually flips.</summary>
        private bool _hasSelectionCache;

        /// <summary>Pre-lowered, pre-trimmed search text, refreshed only when the debounce timer fires.</summary>
        private string _normalizedSearchText = string.Empty;

        // ── State ─────────────────────────────────────────────────────────────

        [ObservableProperty]
        private SheetViewerState _state = SheetViewerState.Ready;

        public bool IsBusy => State == SheetViewerState.Scanning || 
                              State == SheetViewerState.Removing || 
                              State == SheetViewerState.Refreshing;

        public bool IsNotBusy => !IsBusy;

        [ObservableProperty]
        private bool _isProgressIndeterminate;

        [ObservableProperty]
        private double _progressValue;

        [ObservableProperty]
        private string _progressMessage = string.Empty;

        [ObservableProperty]
        private string _progressDetail = string.Empty;

        [ObservableProperty]
        private string _statusMessage = "Select a category, then click Scan Model.";

        [ObservableProperty]
        private int _totalItems;

        [ObservableProperty]
        private int _duplicateGroups;

        [ObservableProperty]
        private int _emptySheets;

        [ObservableProperty]
        private int _temporarySheets;

        [ObservableProperty]
        private string _searchText = string.Empty;

        private string _selectedCategory = "Select Category";

        public string SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (_selectedCategory == value)
                    return;

                _selectedCategory = value;
                OnPropertyChanged();

                // Clear previous results on category change
                ClearResults();
                State = SheetViewerState.Ready;
                StatusMessage = "Category changed. Click Scan Model to scan.";

                OnPropertyChanged(nameof(CanScan));
                ScanCommand.NotifyCanExecuteChanged();
            }
        }

        public ObservableCollection<string> Categories { get; } = new()
        {
            "Select Category",
            "Floor Plans",
            "Ceiling Plans",
            "Sections",
            "Elevations",
            "3D Views",
            "Drafting Views",
            "Legends",
            "Callouts",
            "Duplicate Sheets",
            "Empty Sheets",
            "Temporary Sheets",
            "Import"
        };

        /// <summary>
        /// Scanned duplicate results. Uses BulkObservableCollection to avoid lag.
        /// </summary>
        public BulkObservableCollection<Application.Services.DuplicateItem> Results { get; } = new();

        public ICollectionView FilteredItemsView { get; }

        public bool CanScan =>
            !IsBusy &&
            !string.IsNullOrWhiteSpace(SelectedCategory) &&
            SelectedCategory != "Select Category";

        public bool CanRemove =>
            !IsBusy &&
            Results.Any(x =>
                x.IsSelected &&
                x.IsRemovable);

        /// <summary>Returns true when at least one row is checked. Backed by cached flag.</summary>
        public bool HasSelection => _hasSelectionCache;

        // ── Constructors ─────────────────────────────────────────────────────

        public Sheet_viewerViewModel()
        {
            FilteredItemsView = CollectionViewSource.GetDefaultView(Results);
            FilteredItemsView.Filter = FilterItem;

            _searchDebounceTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(250)
            };
            _searchDebounceTimer.Tick += (_, _) =>
            {
                _searchDebounceTimer.Stop();
                _normalizedSearchText = (SearchText ?? string.Empty).Trim().ToLowerInvariant();
                FilteredItemsView.Refresh();
            };
        }

        public Sheet_viewerViewModel(ExternalEvent externalEvent, SheetViewerExternalEventHandler eventHandler)
            : this()
        {
            _externalEvent = externalEvent ?? throw new ArgumentNullException(nameof(externalEvent));
            _eventHandler = eventHandler ?? throw new ArgumentNullException(nameof(eventHandler));

            _eventHandler.OnScanCompleted = OnScanCompleted;
            _eventHandler.OnScanFailed = OnScanFailed;
            _eventHandler.OnRemoveCompleted = OnRemoveCompleted;
            _eventHandler.OnRemoveFailed = OnRemoveFailed;
        }

        // ── Partial property callbacks ────────────────────────────────────────

        partial void OnSearchTextChanged(string value)
        {
            _searchDebounceTimer.Stop();
            _searchDebounceTimer.Start();
        }

        partial void OnStateChanged(SheetViewerState value)
        {
            OnPropertyChanged(nameof(IsBusy));
            OnPropertyChanged(nameof(IsNotBusy));
            OnPropertyChanged(nameof(CanScan));
            OnPropertyChanged(nameof(CanRemove));

            ScanCommand.NotifyCanExecuteChanged();
            RemoveSelectedCommand.NotifyCanExecuteChanged();
            SelectAllCommand.NotifyCanExecuteChanged();
        }

        // ── Commands ─────────────────────────────────────────────────────────

        [RelayCommand(CanExecute = nameof(CanScan))]
        private void Scan()
        {
            if (!CanScan)
                return;

            Results.Clear();

            DuplicateGroups = 0;
            TotalItems = 0;
            EmptySheets = 0;
            TemporarySheets = 0;

            State = SheetViewerState.Scanning;
            IsProgressIndeterminate = false;

            ProgressMessage = $"Scanning {SelectedCategory}...";
            ProgressDetail = "Please wait while duplicates are detected.";

            OnPropertyChanged(nameof(CanScan));
            OnPropertyChanged(nameof(CanRemove));

            if (_eventHandler != null && _externalEvent != null)
            {
                // Let the event handler parse the category string directly instead of Mapping here
                _eventHandler.CategoryToScan = SelectedCategory;
                _eventHandler.ActionToExecute = ExternalEventAction.Scan;
                _externalEvent.Raise();
            }
        }

        [RelayCommand(CanExecute = nameof(CanRemove))]
        private void RemoveSelected()
        {
            var selected = Results
                .Where(x =>
                    x.IsSelected &&
                    x.IsDuplicate &&
                    x.IsRemovable)
                .ToList();

            if (selected.Count == 0)
                return;

            State = SheetViewerState.Removing;
            IsProgressIndeterminate = false;
            ProgressValue = 0;

            ProgressMessage = "Removing selected duplicates...";
            ProgressDetail = $"Preparing {selected.Count} item(s)...";

            if (_eventHandler != null && _externalEvent != null)
            {
                _eventHandler.ElementIdsToRemove = selected.Select(x => x.ElementId).ToList();
                _eventHandler.ActionToExecute = ExternalEventAction.Remove;
                _externalEvent.Raise();
            }
        }

        [RelayCommand]
        public void SelectAll()
        {
            var visible = FilteredItemsView.Cast<Application.Services.DuplicateItem>().Where(i => i.IsRemovable).ToList();
            if (visible.Count == 0)
                return;

            bool targetState = visible.Any(i => !i.IsSelected);

            _bulkUpdating = true;
            try
            {
                foreach (var item in visible)
                    item.IsSelected = targetState;
            }
            finally
            {
                _bulkUpdating = false;
            }

            RecomputeHasSelection();
        }

        public void UpdateProgress(double value, string message, string detail)
        {
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                ProgressValue = value;
                ProgressMessage = message;
                ProgressDetail = detail;
            });
        }

        public void CompleteRemoval(int deleted)
        {
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                State = SheetViewerState.Refreshing;
                IsProgressIndeterminate = true;

                ProgressMessage = "Refreshing...";
                ProgressDetail = "Checking remaining duplicates...";

                if (_eventHandler != null && _externalEvent != null)
                {
                    _eventHandler.ActionToExecute = ExternalEventAction.Scan;
                    _externalEvent.Raise();
                }
            });
        }

        public void ShowError(string title, Exception ex)
        {
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                State = SheetViewerState.Error;
                ProgressMessage = string.Empty;
                ProgressDetail = string.Empty;
                StatusMessage = $"{title}: {ex.Message}";
            });
        }

        // ── ExternalEvent callbacks ───────────────────────────────────────────

        private void OnScanCompleted(Application.Services.DuplicateScanResult result)
        {
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                foreach (var item in result.Items)
                {
                    item.PropertyChanged += OnItemPropertyChanged;
                }

                Results.ReplaceAll(result.Items);

                TotalItems = result.DuplicateCount;
                DuplicateGroups = result.GroupCount;

                _normalizedSearchText = (SearchText ?? string.Empty).Trim().ToLowerInvariant();
                FilteredItemsView.Refresh();

                State = SheetViewerState.Results;
                ProgressMessage = string.Empty;
                ProgressDetail = string.Empty;

                StatusMessage = TotalItems == 0
                    ? $"No duplicate/copy items found in '{SelectedCategory}'."
                    : $"Found {TotalItems} duplicate item(s) in {DuplicateGroups} group(s) for '{SelectedCategory}'.";

                RecomputeHasSelection();
            });
        }

        private void OnScanFailed(Exception ex)
        {
            ShowError("Scan failed", ex);
        }

        private void OnRemoveCompleted(RemoveResultDto result)
        {
            CompleteRemoval(result.DeletedCount);
        }

        private void OnRemoveFailed(Exception ex)
        {
            ShowError("Remove failed", ex);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_bulkUpdating)
                return;

            if (e.PropertyName == nameof(Application.Services.DuplicateItem.IsSelected))
                RecomputeHasSelection();
        }

        private void RecomputeHasSelection()
        {
            bool newValue = Results.Any(i => i.IsSelected);
            if (newValue != _hasSelectionCache)
            {
                _hasSelectionCache = newValue;
                OnPropertyChanged(nameof(HasSelection));
            }

            OnPropertyChanged(nameof(CanRemove));
            RemoveSelectedCommand.NotifyCanExecuteChanged();
        }

        private void ClearResults()
        {
            Results.Clear();
            TotalItems = 0;
            DuplicateGroups = 0;
            EmptySheets = 0;
            TemporarySheets = 0;
            RecomputeHasSelection();
        }

        private bool FilterItem(object obj)
        {
            if (obj is not Application.Services.DuplicateItem item)
                return false;

            if (string.IsNullOrEmpty(_normalizedSearchText))
                return true;

            return item.MatchesSearch(_normalizedSearchText);
        }
    }

    // ── Bulk-update collection ─────────────────────────────────────────────

    public sealed class BulkObservableCollection<T> : ObservableCollection<T>
    {
        private bool _suppressNotification;

        public void ReplaceAll(IEnumerable<T> items)
        {
            _suppressNotification = true;
            try
            {
                Items.Clear();
                foreach (var item in items)
                    Items.Add(item);
            }
            finally
            {
                _suppressNotification = false;
            }

            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }

        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            if (_suppressNotification)
                return;

            base.OnCollectionChanged(e);
        }
    }
}