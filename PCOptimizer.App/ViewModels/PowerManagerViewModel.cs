using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using PCOptimizer.Core.Services;
using PCOptimizer.Shared.Helpers;

namespace PCOptimizer.App.ViewModels
{
    public class PowerManagerViewModel : ObservableObject
    {
        private readonly PowerManagerService _powerService;
        private ObservableCollection<PowerPlan> _powerPlans = new();
        private PowerPlan? _selectedPlan;
        private string _statusMessage = "Loading power plans...";

        public ObservableCollection<PowerPlan> PowerPlans
        {
            get => _powerPlans;
            set => SetProperty(ref _powerPlans, value);
        }

        public PowerPlan? SelectedPlan
        {
            get => _selectedPlan;
            set => SetProperty(ref _selectedPlan, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public ICommand RefreshCommand { get; }
        public ICommand ActivatePlanCommand { get; }

        public PowerManagerViewModel()
        {
            _powerService = new PowerManagerService();

            RefreshCommand = new RelayCommand(async _ => await LoadPowerPlans());
            ActivatePlanCommand = new RelayCommand(_ => ActivateSelectedPlan(), _ => SelectedPlan != null);

            _ = LoadPowerPlans();
        }

        private async Task LoadPowerPlans()
        {
            StatusMessage = "Loading power plans...";

            await Task.Run(() =>
            {
                var plans = _powerService.GetPowerPlans();
                PowerPlans = new ObservableCollection<PowerPlan>(plans);

                var activePlan = _powerService.GetActivePowerPlan();
                if (activePlan != null)
                {
                    StatusMessage = $"Active plan: {activePlan.Name}";
                }
                else
                {
                    StatusMessage = $"Loaded {plans.Count} power plans";
                }
            });
        }

        private void ActivateSelectedPlan()
        {
            if (SelectedPlan != null)
            {
                StatusMessage = $"Activating {SelectedPlan.Name}...";
                if (_powerService.SetActivePowerPlan(SelectedPlan.Guid))
                {
                    StatusMessage = $"✓ Activated: {SelectedPlan.Name}";
                    _ = LoadPowerPlans();
                }
                else
                {
                    StatusMessage = $"✗ Failed to activate: {SelectedPlan.Name}";
                }
            }
        }
    }
}
