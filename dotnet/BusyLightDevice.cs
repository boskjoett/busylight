using HidSharp;

namespace BusyLightController;

public sealed class KuandoBusyLightDevice : IDisposable
{
    private const int KuandoVendorId = 0x27BB;
    private const int MicrochipVendorId = 0x04D8;
    private const int KeepAliveInterval = 8000;
    private readonly Lock sync = new();
    private readonly Queue<string> reportLog = new();
    private HidStream? stream;
    private HidDevice? device;
    private Timer? timer;
    private Timer? effectTimer;
    private long effectGeneration;

    public bool IsConnected { get { lock (sync) return stream != null; } }
    public string DeviceInfo { get { lock (sync) return device == null ? "Not connected." : $"VID={device.VendorID:X4} PID={device.ProductID:X4}"; } }
    public string[] GetReportLog() { lock (sync) return reportLog.ToArray(); }
    public void ClearReportLog() { lock (sync) reportLog.Clear(); }

    public bool Connect()
    {
        lock (sync)
        {
            Disconnect();

            foreach (var candidate in DeviceList.Local.GetHidDevices().Where(d =>
                (d.VendorID == KuandoVendorId && d.ProductID is 0x3BCA or 0x3BCB or 0x3BCE) ||
                (d.VendorID == MicrochipVendorId && d.ProductID == 0xF848)))
            {
                try
                {
                    if (candidate.GetMaxOutputReportLength() != KuandoBusyLightProtocol.ReportLength || !candidate.TryOpen(out var opened)) continue;
                    stream = opened;
                    device = candidate;
                    stream.WriteTimeout = 1000;
                    Send(KuandoBusyLightProtocol.CreateColorReport(0,0,0));
                    timer = new Timer(KeepAlive, device, KeepAliveInterval, KeepAliveInterval);
                    return true;
                }
                catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
                {
                    Disconnect();
                }
            }

            return false;
        }
    }

    public void SetColor(byte r, byte g, byte b, byte on = 50, byte off = 0)
    {
        lock (sync)
        {
            StopEffect();
            Send(KuandoBusyLightProtocol.CreateColorReport(r,g,b,on,off));
        }
    }

    public void TurnOff() => SetColor(0,0,0);

    public void PlayRingtone(KuandoRingtone ringtone, byte volume, byte r = 0, byte g = 0, byte b = 0)
    {
        var audio = KuandoBusyLightProtocol.EncodeAudio(ringtone, volume);
        lock (sync)
        {
            StopEffect();
            Send(KuandoBusyLightProtocol.CreateColorReport(r,g,b,audio: audio));
            var generation = effectGeneration;
            effectTimer = new Timer(_ => RunEffect(generation, () => TurnOff()), null, 5000, Timeout.Infinite);
        }
    }

    public void StartPulse(byte r, byte g, byte b)
    {
        StartEffect(elapsed =>
        {
            double factor = (1 - Math.Cos(elapsed * Math.PI)) / 2;
            return KuandoBusyLightProtocol.CreateColorReport((byte)Math.Round(r * factor),
                (byte)Math.Round(g * factor), (byte)Math.Round(b * factor));
        });
    }

    public void StartRainbow(byte brightness)
    {
        if (brightness > 100)
            throw new ArgumentOutOfRangeException(nameof(brightness));

        StartEffect(elapsed =>
        {
            double phase = elapsed * Math.PI / 3;
            byte Channel(int index) => (byte)Math.Round(255 * brightness / 100.0 *
                (1 + Math.Cos(phase - index * Math.PI * 2 / 3)) / 2);
            return KuandoBusyLightProtocol.CreateColorReport(Channel(0), Channel(1), Channel(2));
        });
    }

    private void StartEffect(Func<double, byte[]> createReport)
    {
        lock (sync)
        {
            StopEffect();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            Send(createReport(0));
            var generation = effectGeneration;
            effectTimer = new Timer(_ => RunEffect(generation,
                () => Send(createReport(clock.Elapsed.TotalSeconds))), null, 100, 100);
        }
    }

    private void RunEffect(long generation, Action action)
    {
        lock (sync)
        {
            if (stream == null || generation != effectGeneration)
                return;

            try { action(); }
            catch (Exception ex) when (ex is IOException or TimeoutException or ObjectDisposedException or UnauthorizedAccessException)
            {
                Disconnect();
            }
        }
    }

    private void StopEffect()
    {
        effectGeneration++;
        effectTimer?.Dispose();
        effectTimer = null;
    }

    private void Send(byte[] report)
    {
        if (stream == null) throw new InvalidOperationException("Busylight is not connected.");
        try
        {
            stream.Write(report,0,report.Length);
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or ObjectDisposedException or UnauthorizedAccessException)
        {
            Disconnect();
            throw;
        }

        reportLog.Enqueue(Convert.ToHexString(report));
        if (reportLog.Count > 30) reportLog.Dequeue();
    }

    private void KeepAlive(object? state)
    {
        lock (sync)
        {
            if (stream == null || !ReferenceEquals(state, device))
                return;

            try
            {
                Send(KuandoBusyLightProtocol.CreateKeepAliveReport());
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or ObjectDisposedException or UnauthorizedAccessException)
            {
                Disconnect();
            }
        }
    }

    public void Disconnect()
    {
        lock (sync)
        {
            StopEffect();
            timer?.Dispose();
            timer = null;
            stream?.Dispose();
            stream = null;
            device = null;
        }
    }

    public void Dispose() => Disconnect();
}
