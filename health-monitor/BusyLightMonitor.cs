using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading;

namespace HealthMonitor;

public sealed class BusyLightMonitor : IDisposable
{
    private readonly BusyLightSettings settings;
    private readonly object sync = new();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Timer timer;
    private IBusyLightDevice? device;
    private BusyLightState state;
    private double? previousValue;
    private long stateStart, audioEnd, nextConnect, nextRefresh;
    private byte audio = KuandoBusyLightProtocol.Silent;
    private byte[]? lastRgb;
    private byte lastAudio;
    private SoundPlayer? player;
    private bool disposed, connectedBefore;

    public BusyLightMonitor(BusyLightSettings settings)
    {
        this.settings = settings;
        state = settings.ErrorState;
        timer = new Timer(Tick, null, Timeout.Infinite, Timeout.Infinite);
        timer.Change(0, Timeout.Infinite);
    }

    public void SetValue(double value)
    {
        lock (sync)
        {
            bool entered = previousValue.HasValue ? previousValue.Value != value : settings.PlayAudioOnStartup;
            var next = settings.States.FirstOrDefault(pair =>
                double.Parse(pair.Key, CultureInfo.InvariantCulture) == value).Value ?? settings.UnknownState;
            if (previousValue != value) Log("Gauge: " + value.ToString(CultureInfo.InvariantCulture));
            previousValue = value;
            ChangeState(next);
            if (entered && next.Audio != null) StartAudio(next.Audio);
        }
    }

    public void SetError()
    {
        lock (sync) ChangeState(settings.ErrorState);
    }

    private void ChangeState(BusyLightState next)
    {
        if (ReferenceEquals(state, next)) return;
        StopAudio();
        state = next;
        stateStart = clock.ElapsedMilliseconds;
        lastRgb = null;
        Log("Light state: " + next.Mode + " " + next.Color);
    }

    private void StartAudio(AudioSettings alert)
    {
        StopAudio();
        try
        {
            if (!string.IsNullOrWhiteSpace(alert.WavFile))
            {
                player = new SoundPlayer(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, alert.WavFile));
                player.LoadTimeout = 1000;
                player.Play();
            }
            else if (device?.Name == "EPOS")
            {
                device.PlayBuiltInRingtone();
                Log("EPOS built-in ringtone triggered.");
                return;
            }
            else if (device?.SupportsAudio == true && settings.EnableExperimentalKuandoAudio &&
                KuandoBusyLightProtocol.TryEncodeAudio(alert.Ringtone, alert.VolumePercent, out var encoded))
                audio = encoded;
            else
            {
                Log("Audio skipped: no enabled compatible audio output.");
                return;
            }
            audioEnd = clock.ElapsedMilliseconds + alert.DurationMilliseconds;
            Log("Audio alert started.");
        }
        catch (Exception ex)
        {
            StopAudio();
            Log("Audio failed: " + ex.Message);
        }
    }

    private void StopAudio()
    {
        audio = KuandoBusyLightProtocol.Silent;
        audioEnd = 0;
        if (player != null)
        {
            try { player.Stop(); }
            finally { player.Dispose(); player = null; }
        }
    }

    private void Tick(object? ignored)
    {
        lock (sync)
        {
            if (disposed) return;
            try
            {
                long now = clock.ElapsedMilliseconds;
                if (audioEnd != 0 && now >= audioEnd) StopAudio();
                if (device == null && now >= nextConnect)
                {
                    nextConnect = now + 5000;
                    device = UsbBusyLightDevice.Connect(settings.DeviceType);
                    if (device != null)
                    {
                        Log("Connected: " + device.Name);
                        lastRgb = null;
                        if (connectedBefore && settings.PlayAudioOnReconnect && state.Audio != null)
                            StartAudio(state.Audio);
                        connectedBefore = true;
                    }
                }
                if (device == null) return;
                var rgb = state.GetRgb(settings.Brightness);
                if (state.Mode == BusyLightMode.Blink &&
                    (now - stateStart) % (state.OnMilliseconds + state.OffMilliseconds) >= state.OnMilliseconds)
                    rgb = new byte[3];

                // Do not retrigger a Kuando ringtone on every software blink.
                // Hold the selected color during the short hardware audio alert.
                if (audio != KuandoBusyLightProtocol.Silent) rgb = state.GetRgb(settings.Brightness);
                if (lastRgb == null || !lastRgb.SequenceEqual(rgb) || lastAudio != audio)
                {
                    device.Apply(rgb, audio);
                    lastRgb = rgb;
                    lastAudio = audio;
                    nextRefresh = now + 4000;
                }
                else if (now >= nextRefresh)
                {
                    if (audio == KuandoBusyLightProtocol.Silent)
                        device.Apply(rgb, audio);
                    device.KeepAlive();
                    nextRefresh = now + 4000;
                }
            }
            catch (Exception ex)
            {
                Log("USB or effect error: " + ex.Message);
                CloseDevice();
                nextConnect = clock.ElapsedMilliseconds + 5000;
            }
            finally
            {
                if (!disposed) timer.Change(50, Timeout.Infinite);
            }
        }
    }

    private void CloseDevice()
    {
        try { device?.Dispose(); }
        catch (Exception ex) { Log("USB close failed: " + ex.Message); }
        device = null;
        lastRgb = null;
        audio = KuandoBusyLightProtocol.Silent;
    }

    public void Dispose()
    {
        lock (sync)
        {
            disposed = true;
            timer.Dispose();
            StopAudio();
            try { device?.Apply(new byte[3], KuandoBusyLightProtocol.Silent); }
            catch (Exception ex) { Log("Shutdown light off failed: " + ex.Message); }
            finally { CloseDevice(); }
        }
    }

    public static void Log(string message) => Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}");
}
