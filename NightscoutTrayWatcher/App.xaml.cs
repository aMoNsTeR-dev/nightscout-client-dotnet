using Hardcodet.Wpf.TaskbarNotification;
using NightscoutTrayWatcher.Services;
using NightscoutTrayWatcher.ViewModels;
using System;
using System.Threading;
using System.Windows;

namespace NightscoutTrayWatcher
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private const string SingleInstanceMutexName = @"Global\NightscoutTrayWatcher_SingleInstance";

        private Mutex? _singleInstanceMutex;
        private TaskbarIcon? _notifyIcon;
        private TrayIconViewModel? _viewModel;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                _singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool createdNew);
                if (!createdNew)
                {
                    Shutdown();
                    return;
                }

                var settingsService = new SettingsService();
                await settingsService.LoadSettingsAsync().ConfigureAwait(true);

                _notifyIcon = (TaskbarIcon)FindResource("NotifyIcon");
                _viewModel = new TrayIconViewModel(_notifyIcon, settingsService);
                _notifyIcon.DataContext = _viewModel;
            }
            catch (Exception ex)
            {
                FileLogger.Error("Unhandled exception during application startup.", ex);
                MessageBox.Show($"Failed to start Nightscout Tray Watcher: {ex.Message}", "Nightscout Tray Watcher", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _viewModel?.Dispose();
            _notifyIcon?.Dispose();
            _singleInstanceMutex?.Dispose();
            base.OnExit(e);
        }
    }
}
