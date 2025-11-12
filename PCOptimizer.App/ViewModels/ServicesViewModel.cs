using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using PCOptimizer.Core.Services;
using PCOptimizer.Shared.Helpers;

namespace PCOptimizer.App.ViewModels
{
    public class ServicesViewModel : ObservableObject
    {
        private readonly WindowsServicesService _servicesService;
        private ObservableCollection<WindowsServiceInfo> _services = new();
        private ObservableCollection<WindowsServiceInfo> _filteredServices = new();
        private WindowsServiceInfo? _selectedService;
        private string _statusMessage = "Ready";
        private string _searchText = string.Empty;

        public ObservableCollection<WindowsServiceInfo> Services
        {
            get => _services;
            set => SetProperty(ref _services, value);
        }

        public ObservableCollection<WindowsServiceInfo> FilteredServices
        {
            get => _filteredServices;
            set => SetProperty(ref _filteredServices, value);
        }

        public WindowsServiceInfo? SelectedService
        {
            get => _selectedService;
            set => SetProperty(ref _selectedService, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                SetProperty(ref _searchText, value);
                FilterServices();
            }
        }

        public ICommand RefreshCommand { get; }
        public ICommand StopServiceCommand { get; }
        public ICommand StartServiceCommand { get; }
        public ICommand SetAutomaticCommand { get; }
        public ICommand SetManualCommand { get; }
        public ICommand SetDisabledCommand { get; }

        public ServicesViewModel()
        {
            _servicesService = new WindowsServicesService();

            RefreshCommand = new RelayCommand(_ => LoadServices());
            StopServiceCommand = new RelayCommand(_ => StopService(), _ => SelectedService != null);
            StartServiceCommand = new RelayCommand(_ => StartService(), _ => SelectedService != null);
            SetAutomaticCommand = new RelayCommand(_ => SetStartupType("Automatic"), _ => SelectedService != null);
            SetManualCommand = new RelayCommand(_ => SetStartupType("Manual"), _ => SelectedService != null);
            SetDisabledCommand = new RelayCommand(_ => SetStartupType("Disabled"), _ => SelectedService != null);

            LoadServices();
        }

        private void LoadServices()
        {
            StatusMessage = "Loading services...";
            var services = _servicesService.GetServices();
            Services = new ObservableCollection<WindowsServiceInfo>(services);
            FilteredServices = Services;
            StatusMessage = $"Loaded {services.Count} services";
        }

        private void FilterServices()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                FilteredServices = Services;
            }
            else
            {
                var filtered = Services.Where(s =>
                    s.DisplayName.ToLower().Contains(SearchText.ToLower()) ||
                    s.Name.ToLower().Contains(SearchText.ToLower())).ToList();
                FilteredServices = new ObservableCollection<WindowsServiceInfo>(filtered);
            }
        }

        private void StopService()
        {
            if (SelectedService != null)
            {
                StatusMessage = $"Stopping {SelectedService.DisplayName}...";
                if (_servicesService.StopService(SelectedService.Name))
                {
                    StatusMessage = $"✓ Stopped: {SelectedService.DisplayName}";
                    LoadServices();
                }
                else
                {
                    StatusMessage = $"✗ Failed to stop: {SelectedService.DisplayName}";
                }
            }
        }

        private void StartService()
        {
            if (SelectedService != null)
            {
                StatusMessage = $"Starting {SelectedService.DisplayName}...";
                if (_servicesService.StartService(SelectedService.Name))
                {
                    StatusMessage = $"✓ Started: {SelectedService.DisplayName}";
                    LoadServices();
                }
                else
                {
                    StatusMessage = $"✗ Failed to start: {SelectedService.DisplayName}";
                }
            }
        }

        private void SetStartupType(string startType)
        {
            if (SelectedService != null)
            {
                StatusMessage = $"Setting {SelectedService.DisplayName} to {startType}...";
                if (_servicesService.ChangeServiceStartup(SelectedService.Name, startType))
                {
                    StatusMessage = $"✓ Set {SelectedService.DisplayName} to {startType}";
                    LoadServices();
                }
                else
                {
                    StatusMessage = $"✗ Failed to change startup type";
                }
            }
        }
    }
}
