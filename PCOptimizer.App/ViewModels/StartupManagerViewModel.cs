using System.Collections.ObjectModel;
using System.Windows.Input;
using PCOptimizer.Core.Services;
using PCOptimizer.Shared.Helpers;

namespace PCOptimizer.App.ViewModels
{
    public class StartupManagerViewModel : ObservableObject
    {
        private readonly StartupService _startupService;
        private ObservableCollection<StartupItem> _startupItems = new();
        private StartupItem? _selectedItem;
        private string _statusMessage = "Ready";

        public ObservableCollection<StartupItem> StartupItems
        {
            get => _startupItems;
            set => SetProperty(ref _startupItems, value);
        }

        public StartupItem? SelectedItem
        {
            get => _selectedItem;
            set => SetProperty(ref _selectedItem, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public ICommand RefreshCommand { get; }
        public ICommand DisableCommand { get; }
        public ICommand DeleteCommand { get; }

        public StartupManagerViewModel()
        {
            _startupService = new StartupService();

            RefreshCommand = new RelayCommand(_ => LoadStartupItems());
            DisableCommand = new RelayCommand(_ => DisableSelectedItem(), _ => SelectedItem != null);
            DeleteCommand = new RelayCommand(_ => DeleteSelectedItem(), _ => SelectedItem != null);

            LoadStartupItems();
        }

        private void LoadStartupItems()
        {
            StatusMessage = "Loading startup items...";
            var items = _startupService.GetStartupEntries();
            StartupItems = new ObservableCollection<StartupItem>(items);
            StatusMessage = $"Found {items.Count} startup items";
        }

        private void DisableSelectedItem()
        {
            if (SelectedItem != null)
            {
                if (_startupService.DisableStartupEntry(SelectedItem))
                {
                    StatusMessage = $"Disabled: {SelectedItem.Name}";
                    LoadStartupItems();
                }
                else
                {
                    StatusMessage = $"Failed to disable: {SelectedItem.Name}";
                }
            }
        }

        private void DeleteSelectedItem()
        {
            if (SelectedItem != null)
            {
                if (_startupService.DisableStartupEntry(SelectedItem))
                {
                    StatusMessage = $"Deleted: {SelectedItem.Name}";
                    LoadStartupItems();
                }
                else
                {
                    StatusMessage = $"Failed to delete: {SelectedItem.Name}";
                }
            }
        }
    }
}
