using HidSharp;

namespace BusyLightController;

public sealed class KuandoBusyLightDevice : IDisposable
{
    private const int KuandoVendorId = 0x27BB;
    private const int MicrochipVendorId = 0x04D8;
    private readonly Lock sync = new();
    private HidStream? stream;
    private Timer? timer;

    public bool IsConnected { get { lock (sync) return stream != null; } }

    public bool Connect()
    {
        lock (sync)
        {
            Disconnect();

            foreach (var device in DeviceList.Local.GetHidDevices().Where(d =>
                (d.VendorID == KuandoVendorId && d.ProductID is 0x3BCA or 0x3BCB or 0x3BCE) ||
                (d.VendorID == MicrochipVendorId && d.ProductID == 0xF848)))
            {
                try
                {
                    if (device.GetMaxOutputReportLength() != KuandoBusyLightProtocol.ReportLength || !device.TryOpen(out var opened)) continue;
                    stream = opened; stream.WriteTimeout = 1000;
                    Send(KuandoBusyLightProtocol.CreateKeepAliveReport());
                    timer = new Timer(KeepAlive, null, 8000, 8000);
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

    public void SetColor(byte r, byte g, byte b)
    {
        lock (sync) Send(KuandoBusyLightProtocol.CreateColorReport(r,g,b));
    }

    public void TurnOff() => SetColor(0,0,0);

    private void Send(byte[] report)
    {
        if (stream == null) throw new InvalidOperationException("Busylight is not connected.");
        stream.Write(report,0,report.Length);
    }

    private void KeepAlive(object? state)
    {
        lock (sync)
        {
            if (stream == null) 
                return;

            try 
            { 
                Send(KuandoBusyLightProtocol.CreateKeepAliveReport()); 
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or ObjectDisposedException) 
            { 
                Disconnect(); 
            }
        }
    }

    public void Disconnect()
    {
        lock (sync) 
        { 
            timer?.Dispose(); 
            timer = null; 
            stream?.Dispose(); 
            stream = null; 
        }
    }

    public void Dispose() => Disconnect();
}
