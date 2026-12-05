# Sensors and remote commands

## Sharing this PC's sensors

Sharing is off by default. Turn it on in **Settings → Sensor Sharing**, pick the sensors, and they
appear in Home Assistant under a `mobile_app` device with the name you give it. They update every
30 seconds.

| Group | Sensors | Notes |
| --- | --- | --- |
| System | CPU, memory, disk activity, storage used, disk throughput, GPU, battery, uptime, active window, session lock, volume | Active window is Windows only, and its title reveals what you are looking at. GPU needs NVIDIA (`nvidia-smi`), or AMD on Windows or Linux |
| Audio | Active output and input device, and whether each is in use | Windows only |
| Camera | Active camera and whether it is in use | Windows only |
| Network | Throughput, Wi-Fi SSID and BSSID, connection type | Wi-Fi details are Windows only |
| Display | Number of displays and primary display resolution | Windows only |

## Remote commands from HA

With the **System volume** sensor enabled, Home Assistant can also control the volume (Windows
only). It uses the same `notify.mobile_app_<device_slug>` service as notifications, with a
`command_*` message that the app acts on instead of showing.

Mute, unmute or toggle mute:

```yaml
service: notify.mobile_app_<device_slug>
data:
  message: "command_volume_mute"        # or command_volume_unmute / command_volume_toggle_mute
```

Set a level from 0 to 100:

```yaml
service: notify.mobile_app_<device_slug>
data:
  message: "command_volume_set"
  data:
    volume_level: 40
```

`<device_slug>` is the device name from **Settings → Sensor Sharing**, slugified. The app shows it
below that field.
