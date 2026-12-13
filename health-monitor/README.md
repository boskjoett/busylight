# Health Monitor

Lightweight x86 console application targeting .NET Framework 4.8 only. Polls a Prometheus instant query and controls a Kuando Alpha or EPOS UI 20 BL USB status light.

## Build and deploy

On a development PC with a current .NET SDK and the .NET Framework 4.8 targeting pack:

```powershell
dotnet build HealthMonitor.csproj -c Release
```

Copy the entire bin/Release/net48 directory to the Windows 8.1 PC, install .NET Framework 4.8 if necessary, edit appsettings.json, and run HealthMonitor.exe. An optional first argument specifies an alternative configuration file. Use Ctrl+C for best-effort light-off on exit. For unattended operation create a Windows Task Scheduler task at logon, set its working directory to the deployment directory, and configure restart on failure. Close other USB light controllers first.

## Configuration

Set Prometheus.Url to the server base URL and Query to a PromQL expression returning exactly one instant-vector sample or scalar. Polling waits the configured interval after each request. Invalid, missing, multiple, or nonfinite samples activate ErrorState. Unmapped finite values activate UnknownState.

States map numeric values to Off, Solid or Blink, RGB hex colors, and independent on/off durations in milliseconds (100–60000). Brightness is global. The example maps 1 to green, 2 to yellow, 3 to red, 4 to blinking yellow and 5 to blinking red.

Audio is triggered once per observed numeric transition, not on repeated polls or recovery with the same last valid value. Startup and reconnect alerts are optional and default to false. Alerts occurring without an available hardware audio output are skipped, not queued.

Kuando audio is experimental and disabled by default (EnableExperimentalKuandoAudio). Enable only after verifying the ringtone, volume and stop behavior on your device. During hardware audio the light holds its selected color to avoid retriggering audio on blink writes, then resumes blinking. EPOS hardware audio is enabled by default using the owner-tested web demo commands. It plays the built-in self-terminating ringtone once at the known high volume. Ringtone, VolumePercent and DurationMilliseconds do not control EPOS hardware playback; explicit stop is not implemented. Blinking resumes after the 500 ms volume-to-trigger delay. For either model, set Audio.WavFile to a local WAV file (relative to the executable or absolute) to use the PC audio output instead. WAV volume is controlled by Windows, not VolumePercent. DurationMilliseconds limits playback; a shorter WAV ends naturally. Kuando and WAV audio stop on state change; EPOS playback ends naturally. No cooldown is implemented.

USB writes are serialized by a single effect timer and lock. Both devices use software blinking; the controller retries USB connection every five seconds and refreshes the light periodically. Auto selects the first compatible available device. Set DeviceType to Kuando or Epos to restrict selection. EPOS report framing follows the existing web implementation; Kuando framing follows the existing .NET controller.

## Validation and security

Build and physical hardware testing are pending. USB descriptor compatibility, sustained illumination, audio stop and Windows 8.1 behavior must be verified before unattended deployment. Windows 8.1 is unsupported; isolate the PC on a trusted network. No authentication configuration is included. Console logs are timestamped; redirect output externally if persistent logs are needed. No existing project files were modified.
