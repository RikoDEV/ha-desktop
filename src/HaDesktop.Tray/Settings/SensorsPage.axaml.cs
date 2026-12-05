using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using HaDesktop.Core.Diagnostics;
using HaDesktop.Core.Sensors;
using HaDesktop.Core.Storage;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray.Settings;

public partial class SensorsPage : SettingsPage
{
    public SensorsPage()
    {
        InitializeComponent();
        LoadSensorUi();
        _ = TestGpuAvailabilityAsync();
    }

    protected override void OnLanguageChanged() =>
        UpdateDeviceSlugPreview(DeviceNameBox.Text?.Trim() is { Length: > 0 } name ? name : AppSettings.SensorPrefs.DeviceName);

    private static readonly string[] SensorToggleNames =
    {
        "ShareCpuCheckBox", "ShareMemoryCheckBox", "ShareBatteryCheckBox", "ShareDiskCheckBox",
        "ShareUptimeCheckBox", "ShareActiveWindowCheckBox", "ShareGpuCheckBox", "ShareNetworkCheckBox",
        "ShareStorageCheckBox", "ShareDiskThroughputCheckBox", "ShareSessionLockCheckBox", "ShareVolumeCheckBox",
        "ShareActiveAudioOutputCheckBox", "ShareActiveAudioInputCheckBox", "ShareAudioOutputInUseCheckBox", "ShareAudioInputInUseCheckBox",
        "ShareActiveCameraCheckBox", "ShareCameraInUseCheckBox", "ShareSsidCheckBox", "ShareBssidCheckBox", "ShareConnectionTypeCheckBox",
        "ShareDisplayCountCheckBox", "SharePrimaryDisplayCheckBox",
    };

    // Assumed available until TestGpuAvailabilityAsync finishes, so the toggle doesn't flash
    // disabled-then-enabled on the common case where GPU sensing does work.
    private bool _gpuAvailable = true;

    /// <summary>
    /// Samples the local GPU collector to find out whether this machine can actually report GPU
    /// usage at all, rather than just assuming it can and letting the toggle silently do nothing —
    /// the "GPU Engine" performance-counter path (used for non-NVIDIA GPUs) always returns null on
    /// its very first sample by design (it has no prior value yet to diff against), so a second
    /// sample a moment later is needed before concluding it's genuinely unavailable.
    ///
    /// Each CollectAsync is wrapped in Task.Run so its synchronous Win32/perf-counter work runs on
    /// a thread-pool thread instead of this window's UI thread — opening the GPU counter query (or
    /// launching nvidia-smi) for the first time can take long enough to visibly stall the window.
    /// </summary>
    private async Task TestGpuAvailabilityAsync()
    {
        try
        {
            var gpuOnly = SensorPreferences.Default with { ShareGpu = true };
            var first = await Task.Run(() => SystemSensorCollector.Current.CollectAsync(gpuOnly));
            _gpuAvailable = first.GpuPercent is not null;

            if (!_gpuAvailable)
            {
                await Task.Delay(300);
                var second = await Task.Run(() => SystemSensorCollector.Current.CollectAsync(gpuOnly));
                _gpuAvailable = second.GpuPercent is not null;
            }
        }
        catch (Exception ex)
        {
            Log.Swallowed(ex);
            _gpuAvailable = false; // best effort — if sampling itself throws, treat GPU sensing as unavailable
        }

        if (!_gpuAvailable && AppSettings.SensorPrefs.ShareGpu)
        {
            ShareGpuCheckBox.IsChecked = false;
            await SaveSensorPrefsAsync();
        }

        GpuUnavailableBar.IsOpen = !_gpuAvailable;
        UpdateSensorRowsEnabled(SensorSharingMasterCheckBox.IsChecked == true);
    }

    private void LoadSensorUi()
    {
        var prefs = AppSettings.SensorPrefs;
        DeviceNameBox.Text = prefs.DeviceName;
        SensorSharingMasterCheckBox.IsChecked = prefs.Enabled;
        ShareCpuCheckBox.IsChecked = prefs.ShareCpu;
        ShareMemoryCheckBox.IsChecked = prefs.ShareMemory;
        ShareBatteryCheckBox.IsChecked = prefs.ShareBattery;
        ShareDiskCheckBox.IsChecked = prefs.ShareDisk;
        ShareStorageCheckBox.IsChecked = prefs.ShareStorage;
        ShareUptimeCheckBox.IsChecked = prefs.ShareUptime;
        ShareActiveWindowCheckBox.IsChecked = prefs.ShareActiveWindow;
        ShareGpuCheckBox.IsChecked = prefs.ShareGpu;
        ShareNetworkCheckBox.IsChecked = prefs.ShareNetwork;
        ShareDiskThroughputCheckBox.IsChecked = prefs.ShareDiskThroughput;
        ShareSessionLockCheckBox.IsChecked = prefs.ShareSessionLock;
        ShareVolumeCheckBox.IsChecked = prefs.ShareVolume;
        ShareActiveAudioOutputCheckBox.IsChecked = prefs.ShareActiveAudioOutput;
        ShareActiveAudioInputCheckBox.IsChecked = prefs.ShareActiveAudioInput;
        ShareAudioOutputInUseCheckBox.IsChecked = prefs.ShareAudioOutputInUse;
        ShareAudioInputInUseCheckBox.IsChecked = prefs.ShareAudioInputInUse;
        ShareActiveCameraCheckBox.IsChecked = prefs.ShareActiveCamera;
        ShareCameraInUseCheckBox.IsChecked = prefs.ShareCameraInUse;
        ShareSsidCheckBox.IsChecked = prefs.ShareSsid;
        ShareBssidCheckBox.IsChecked = prefs.ShareBssid;
        ShareConnectionTypeCheckBox.IsChecked = prefs.ShareConnectionType;
        ShareDisplayCountCheckBox.IsChecked = prefs.ShareDisplayCount;
        SharePrimaryDisplayCheckBox.IsChecked = prefs.SharePrimaryDisplay;
        UpdateDeviceSlugPreview(prefs.DeviceName);
        UpdateSensorRowsEnabled(prefs.Enabled);
    }

    /// <summary>Greys out the individual sensor toggles when the master switch is off, without touching their saved selections. The GPU toggle additionally stays force-disabled whenever TestGpuAvailabilityAsync found no usable GPU sensor on this machine, regardless of the master switch.</summary>
    private void UpdateSensorRowsEnabled(bool masterEnabled)
    {
        foreach (var name in SensorToggleNames)
        {
            var isGpuToggle = name == "ShareGpuCheckBox";
            this.FindControl<ToggleSwitch>(name)!.IsEnabled = masterEnabled && (!isGpuToggle || _gpuAvailable);
        }
    }

    private async void OnSensorSharingMasterChanged(object? sender, RoutedEventArgs e)
    {
        var enabled = SensorSharingMasterCheckBox.IsChecked == true;
        UpdateSensorRowsEnabled(enabled);
        await SaveSensorPrefsAsync();
    }

    private void UpdateDeviceSlugPreview(string deviceName)
    {
        DeviceNameItem.Description = Loc.Instance.Tr("Sensors.DeviceSlugPreview", deviceName);
    }

    private async void OnDeviceNameLostFocus(object? sender, RoutedEventArgs e) => await SaveSensorPrefsAsync();

    private async void OnSensorToggleChanged(object? sender, RoutedEventArgs e) => await SaveSensorPrefsAsync();

    private async Task SaveSensorPrefsAsync()
    {
        var deviceName = DeviceNameBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(deviceName)) deviceName = "HA Desktop";
        UpdateDeviceSlugPreview(deviceName);

        var prefs = new SensorPreferences(
            deviceName,
            ShareCpuCheckBox.IsChecked == true,
            ShareMemoryCheckBox.IsChecked == true,
            ShareBatteryCheckBox.IsChecked == true,
            ShareDiskCheckBox.IsChecked == true,
            ShareUptimeCheckBox.IsChecked == true,
            ShareActiveWindowCheckBox.IsChecked == true,
            ShareGpuCheckBox.IsChecked == true,
            ShareNetworkCheckBox.IsChecked == true,
            SensorSharingMasterCheckBox.IsChecked == true,
            ShareStorageCheckBox.IsChecked == true,
            ShareDiskThroughputCheckBox.IsChecked == true,
            ShareSessionLockCheckBox.IsChecked == true,
            ShareVolumeCheckBox.IsChecked == true,
            ShareActiveAudioOutputCheckBox.IsChecked == true,
            ShareActiveAudioInputCheckBox.IsChecked == true,
            ShareAudioOutputInUseCheckBox.IsChecked == true,
            ShareAudioInputInUseCheckBox.IsChecked == true,
            ShareActiveCameraCheckBox.IsChecked == true,
            ShareCameraInUseCheckBox.IsChecked == true,
            ShareSsidCheckBox.IsChecked == true,
            ShareBssidCheckBox.IsChecked == true,
            ShareConnectionTypeCheckBox.IsChecked == true,
            ShareDisplayCountCheckBox.IsChecked == true,
            SharePrimaryDisplayCheckBox.IsChecked == true);

        await AppSettings.SetSensorPreferencesAsync(prefs);
    }
}
