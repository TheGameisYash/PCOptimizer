using System.Windows.Input;
using PCOptimizer.Core.Services;
using PCOptimizer.Shared.Helpers;

namespace PCOptimizer.App.ViewModels
{
    public class NetworkOptimizerViewModel : ObservableObject
    {
        private readonly NetworkOptimizerService _networkService;
        private string _statusMessage = "Ready";
        private string _networkInfo = "Click 'Show Network Info' to view details";

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public string NetworkInfo
        {
            get => _networkInfo;
            set => SetProperty(ref _networkInfo, value);
        }

        public ICommand FlushDnsCommand { get; }
        public ICommand ResetWinsockCommand { get; }
        public ICommand ResetTcpIpCommand { get; }
        public ICommand RenewIpCommand { get; }
        public ICommand ShowNetworkInfoCommand { get; }

        public NetworkOptimizerViewModel()
        {
            _networkService = new NetworkOptimizerService();

            FlushDnsCommand = new RelayCommand(_ => FlushDns());
            ResetWinsockCommand = new RelayCommand(_ => ResetWinsock());
            ResetTcpIpCommand = new RelayCommand(_ => ResetTcpIp());
            RenewIpCommand = new RelayCommand(_ => RenewIp());
            ShowNetworkInfoCommand = new RelayCommand(_ => ShowNetworkInfo());
        }

        private void FlushDns()
        {
            StatusMessage = "Flushing DNS cache...";
            if (_networkService.FlushDnsCache())
            {
                StatusMessage = "✓ DNS cache flushed successfully";
            }
            else
            {
                StatusMessage = "✗ Failed to flush DNS cache";
            }
        }

        private void ResetWinsock()
        {
            StatusMessage = "Resetting Winsock...";
            if (_networkService.ResetWinsock())
            {
                StatusMessage = "✓ Winsock reset successfully. Restart required.";
            }
            else
            {
                StatusMessage = "✗ Failed to reset Winsock";
            }
        }

        private void ResetTcpIp()
        {
            StatusMessage = "Resetting TCP/IP stack...";
            if (_networkService.ResetTcpIp())
            {
                StatusMessage = "✓ TCP/IP reset successfully. Restart required.";
            }
            else
            {
                StatusMessage = "✗ Failed to reset TCP/IP";
            }
        }

        private void RenewIp()
        {
            StatusMessage = "Renewing IP address...";
            if (_networkService.RenewIpAddress())
            {
                StatusMessage = "✓ IP address renewed successfully";
            }
            else
            {
                StatusMessage = "✗ Failed to renew IP address";
            }
        }

        private void ShowNetworkInfo()
        {
            StatusMessage = "Retrieving network information...";
            NetworkInfo = _networkService.GetNetworkInfo();
            StatusMessage = "Network information retrieved";
        }
    }
}
