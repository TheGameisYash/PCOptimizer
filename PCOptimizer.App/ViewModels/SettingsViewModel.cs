using System.Windows.Input;
using PCOptimizer.App.Services;
using PCOptimizer.Shared.Helpers;

namespace PCOptimizer.App.ViewModels  // ✅ ADDED
{
    public class SettingsViewModel : ObservableObject
    {
        private readonly WpfUpdateService _updateService;

        public ICommand CheckForUpdatesCommand { get; }
        public string CurrentVersion => _updateService.GetCurrentVersion();

        public SettingsViewModel(WpfUpdateService updateService)
        {
            _updateService = updateService;
            CheckForUpdatesCommand = new RelayCommand(async _ =>
                await _updateService.CheckForUpdatesWithDialogAsync(showNoUpdateMessage: true));
        }
    }
}  // ✅ ADDED
