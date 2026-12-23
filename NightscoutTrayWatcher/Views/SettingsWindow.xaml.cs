using NightscoutClientDotNet.Models.Enums;
using NightscoutTrayWatcher.Models;
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace NightscoutTrayWatcher.Views
{
    public partial class SettingsWindow : Window
    {
        private readonly Settings _settings;

        internal SettingsWindow(Settings settings)
        {
            InitializeComponent();
            _settings = settings;

            AuthTypeComboBox.ItemsSource = Enum.GetValues<ApiKeyType>();
            GlucoseUnitComboBox.ItemsSource = Enum.GetValues<GlucoseUnit>();
            IconThemeComboBox.ItemsSource = Enum.GetValues<IconTheme>();

            UrlTextBox.Text = settings.NightscoutUrl;
            SelectApiVersion(settings.ApiVersion);
            AuthTypeComboBox.SelectedItem = settings.NightscoutAuthenticationType;
            ApiKeyPasswordBox.Password = settings.NightscoutApiKey;
            PollingSecondsTextBox.Text = Math.Max(10, settings.PollingTimerInterval / 1000.0).ToString("0", CultureInfo.InvariantCulture);
            LowThresholdTextBox.Text = settings.LowThreshold.ToString(CultureInfo.InvariantCulture);
            HighThresholdTextBox.Text = settings.HighThreshold.ToString(CultureInfo.InvariantCulture);
            StaleMinutesTextBox.Text = settings.StaleMinutes.ToString(CultureInfo.InvariantCulture);
            GlucoseUnitComboBox.SelectedItem = settings.GlucoseUnit;
            IconThemeComboBox.SelectedItem = settings.IconTheme;
            IgnoreSslErrorsCheckBox.IsChecked = settings.IgnoreSslErrors;
        }

        private void SelectApiVersion(string version)
        {
            foreach (object item in ApiVersionComboBox.Items)
            {
                if (item is ComboBoxItem cbi && string.Equals(cbi.Tag?.ToString(), version, StringComparison.Ordinal))
                {
                    ApiVersionComboBox.SelectedItem = cbi;
                    return;
                }
            }

            ApiVersionComboBox.SelectedIndex = 0;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlTextBox.Text.Trim();
            if (!string.IsNullOrEmpty(url) && !Uri.TryCreate(url, UriKind.Absolute, out _))
            {
                MessageBox.Show(this, "Please enter a valid Nightscout URL (e.g. https://your-site.example).", "Invalid URL", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(PollingSecondsTextBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double pollingSec) || pollingSec < 10)
            {
                MessageBox.Show(this, "Polling interval must be at least 10 seconds.", "Invalid Interval", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(LowThresholdTextBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double lowThreshold) ||
                !double.TryParse(HighThresholdTextBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double highThreshold) ||
                lowThreshold >= highThreshold)
            {
                MessageBox.Show(this, "Please enter valid low and high thresholds (low must be less than high).", "Invalid Thresholds", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(StaleMinutesTextBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int staleMinutes) || staleMinutes < 1)
            {
                MessageBox.Show(this, "Stale minutes must be a positive integer.", "Invalid Stale Minutes", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _settings.NightscoutUrl = url;
            _settings.ApiVersion = (ApiVersionComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "3";
            _settings.NightscoutAuthenticationType = AuthTypeComboBox.SelectedItem is ApiKeyType authType ? authType : ApiKeyType.None;
            _settings.NightscoutApiKey = ApiKeyPasswordBox.Password;
            _settings.PollingTimerInterval = pollingSec * 1000.0;
            _settings.LowThreshold = lowThreshold;
            _settings.HighThreshold = highThreshold;
            _settings.StaleMinutes = staleMinutes;
            _settings.GlucoseUnit = GlucoseUnitComboBox.SelectedItem is GlucoseUnit unit ? unit : GlucoseUnit.MgDl;
            _settings.IconTheme = IconThemeComboBox.SelectedItem is IconTheme theme ? theme : IconTheme.Dark;
            _settings.IgnoreSslErrors = IgnoreSslErrorsCheckBox.IsChecked == true;

            DialogResult = true;
            Close();
        }
    }
}
