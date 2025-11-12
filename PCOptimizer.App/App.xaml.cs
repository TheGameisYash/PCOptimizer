using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using PCOptimizer.Core.Services;
using PCOptimizer.App.Services;
using PCOptimizer.App.ViewModels;

namespace PCOptimizer.App
{
    public partial class App : Application
    {
        private ServiceProvider? _serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Setup DI
            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            // Resolve and show the main window
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();

            // Check for updates on startup (fire-and-forget)
            var updateService = _serviceProvider.GetRequiredService<WpfUpdateService>();
            _ = updateService.CheckForUpdatesOnStartupAsync();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            // Register update service
            services.AddSingleton<WpfUpdateService>();

            // Register Core services
            services.AddSingleton<SystemInfoService>();
            services.AddSingleton<DiskCleanerService>();
            services.AddSingleton<MemoryOptimizerService>();
            services.AddSingleton<StartupService>();
            services.AddSingleton<GameBoosterService>();

            // Register ViewModels - MainViewModel gets WpfUpdateService injected
            services.AddSingleton<LicenseViewModel>();
            services.AddSingleton<MainViewModel>();

            // Register Views
            services.AddSingleton<MainWindow>();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            base.OnExit(e);

            if (_serviceProvider is not null)
            {
                _serviceProvider.Dispose();
                _serviceProvider = null;
            }
        }
    }
}
