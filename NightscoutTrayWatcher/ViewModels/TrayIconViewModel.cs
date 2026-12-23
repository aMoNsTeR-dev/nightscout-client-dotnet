using Hardcodet.Wpf.TaskbarNotification;
using NightscoutClientDotNet;
using NightscoutClientDotNet.Interfaces;
using NightscoutClientDotNet.Models;
using NightscoutClientDotNet.Models.Enums;
using NightscoutTrayWatcher.Models;
using NightscoutTrayWatcher.Services;
using NightscoutTrayWatcher.Utils;
using NightscoutTrayWatcher.Views;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace NightscoutTrayWatcher.ViewModels
{
    internal sealed class TrayIconViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly TaskbarIcon _notifyIcon;
        private readonly SettingsService _settingsService;
        private INightscoutRestApiClient? _connector;
        private CancellationTokenSource? _pollingCts;
        private Task? _pollingTask;
        private Icon? _currentIcon;
        private string _lastEntryString = "Nightscout Tray Watcher";
        private bool _isRefreshing;
        private bool _disposed;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string LastEntryString
        {
            get => _lastEntryString;
            private set
            {
                if (_lastEntryString != value)
                {
                    _lastEntryString = value;
                    OnPropertyChanged();
                }
            }
        }

        public ICommand RefreshNowCommand { get; }
        public ICommand OpenNightscoutCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand ExitApplicationCommand { get; }

        public TrayIconViewModel(TaskbarIcon notifyIcon, SettingsService settingsService)
        {
            _notifyIcon = notifyIcon ?? throw new ArgumentNullException(nameof(notifyIcon));
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));

            RefreshNowCommand = new DelegateCommand(() => _ = SafeRefreshAsync(), () => _connector != null && !_isRefreshing);
            OpenNightscoutCommand = new DelegateCommand(OpenNightscout, () => !string.IsNullOrWhiteSpace(_settingsService.Settings.NightscoutUrl));
            OpenSettingsCommand = new DelegateCommand(OpenSettings);
            ExitApplicationCommand = new DelegateCommand(() => Application.Current.Shutdown());

            ReconfigureClientAndPolling();
        }

        private void ReconfigureClientAndPolling()
        {
            StopPolling();
            _connector?.Dispose();
            _connector = null;

            Settings settings = _settingsService.Settings;
            if (string.IsNullOrWhiteSpace(settings.NightscoutUrl))
            {
                SetStatusIcon("?", Color.Goldenrod, "Not configured. Right-click -> Settings...");
                return;
            }

            try
            {
                var options = new NightscoutClientOptions
                {
                    BaseAddress = settings.NightscoutUrl,
                    AuthenticationType = settings.ApiVersion == "1" ? settings.NightscoutAuthenticationType : ApiKeyType.JwToken,
                    ApiKey = settings.NightscoutApiKey,
                    IgnoreSslErrors = settings.IgnoreSslErrors
                };

                _connector = settings.ApiVersion == "1"
                    ? new NightscoutRestApiV1Client(options)
                    : new NightscoutRestApiV3Client(options);

                SetStatusIcon("...", settings.IconTheme == IconTheme.Light ? Color.Black : Color.White, "Connecting to Nightscout...");
                StartPolling(settings.PollingTimerInterval);
            }
            catch (Exception ex)
            {
                FileLogger.Error("Failed to initialize Nightscout client.", ex);
                SetStatusIcon("!", Color.OrangeRed, $"Configuration error: {ex.Message}");
            }
        }

        private void StartPolling(double intervalMs)
        {
            double safeIntervalMs = intervalMs >= 10000 ? intervalMs : 60000;
            _pollingCts = new CancellationTokenSource();
            CancellationToken token = _pollingCts.Token;

            _pollingTask = Task.Run(async () =>
            {
                await SafeRefreshAsync(token).ConfigureAwait(false);

                using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(safeIntervalMs));
                try
                {
                    while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
                    {
                        await SafeRefreshAsync(token).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Expected on shutdown or reconfigure.
                }
            }, token);
        }

        private void StopPolling()
        {
            if (_pollingCts != null)
            {
                _pollingCts.Cancel();
                _pollingCts.Dispose();
                _pollingCts = null;
            }

            _pollingTask = null;
        }

        private async Task SafeRefreshAsync(CancellationToken cancellationToken = default)
        {
            INightscoutRestApiClient? connector = _connector;
            if (connector == null || _isRefreshing)
            {
                return;
            }

            _isRefreshing = true;
            try
            {
                var entries = await connector.GetEntriesAsync(string.Empty, 1, cancellationToken).ConfigureAwait(false);
                Entry? entry = entries.FirstOrDefault();

                if (entry == null)
                {
                    SetStatusIcon("-", Color.Gray, "No entries returned from Nightscout.");
                    return;
                }

                if (!string.Equals(entry.Type, "sgv", StringComparison.OrdinalIgnoreCase))
                {
                    SetStatusIcon("-", Color.Gray, $"Latest entry type: {entry.Type}");
                    return;
                }

                Settings settings = _settingsService.Settings;
                string tooltip = entry.ToString(settings.GlucoseUnit);
                Icon newIcon = NightscoutUtils.CreateIconFromEntry(entry, settings);
                ReplaceTrayIcon(newIcon, tooltip);
            }
            catch (OperationCanceledException)
            {
                // Ignore cancellation.
            }
            catch (Exception ex)
            {
                FileLogger.Error("Failed to refresh Nightscout entry.", ex);
                SetStatusIcon("!", Color.OrangeRed, $"Error: {ex.Message}");
            }
            finally
            {
                _isRefreshing = false;
            }
        }

        private void OpenNightscout()
        {
            string url = _settingsService.Settings.NightscoutUrl;
            if (string.IsNullOrWhiteSpace(url))
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                FileLogger.Error("Failed to open Nightscout URL in browser.", ex);
            }
        }

        private void OpenSettings()
        {
            var window = new SettingsWindow(_settingsService.Settings);
            if (window.ShowDialog() == true)
            {
                _ = SaveAndReloadAsync();
            }
        }

        private async Task SaveAndReloadAsync()
        {
            try
            {
                await _settingsService.SaveSettingsAsync().ConfigureAwait(true);
                ReconfigureClientAndPolling();
            }
            catch (Exception ex)
            {
                FileLogger.Error("Failed to save settings.", ex);
                MessageBox.Show($"Failed to save settings: {ex.Message}", "Nightscout Tray Watcher", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SetStatusIcon(string symbol, Color color, string tooltip)
        {
            Icon icon = NightscoutUtils.CreateStatusIcon(symbol, color);
            ReplaceTrayIcon(icon, tooltip);
        }

        private void ReplaceTrayIcon(Icon newIcon, string tooltip)
        {
            Application.Current?.Dispatcher.Invoke(() =>
            {
                if (_disposed)
                {
                    newIcon.Dispose();
                    return;
                }

                Icon? previous = _currentIcon;
                _currentIcon = newIcon;
                _notifyIcon.Icon = newIcon;
                previous?.Dispose();

                LastEntryString = tooltip;
            });
        }

        private void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopPolling();
            _connector?.Dispose();
            _connector = null;
            _currentIcon?.Dispose();
            _currentIcon = null;
        }
    }
}
