using System;
using HidSharp;

namespace HealthMonitor;

public sealed class UsbBusyLightDevice : IBusyLightDevice
{
    private const int KuandoVendorId = 0x27BB;
    private const int MicrochipVendorId = 0x04D8;
    private const int EposVendorId = 0x1395;
    private const int EposProductId = 0x0074;
    private readonly HidStream stream;
    private readonly bool kuando;
    private readonly int length;

    private UsbBusyLightDevice(HidStream stream, bool kuando, int length)
    {
        this.stream = stream;
        this.kuando = kuando;
        this.length = length;
    }

    public string Name => kuando ? "Kuando" : "EPOS";
    public bool SupportsAudio => true;

    public static IBusyLightDevice? Connect(string type)
    {
        foreach (var device in DeviceList.Local.GetHidDevices())
        {
            bool kuando = (device.VendorID == KuandoVendorId && device.ProductID is 0x3BCA or 0x3BCB or 0x3BCE) ||
                (device.VendorID == MicrochipVendorId && device.ProductID == 0xF848);
            bool epos = device.VendorID == EposVendorId && device.ProductID == EposProductId;
            if ((!kuando && !epos) || (kuando && type.Equals("Epos", StringComparison.OrdinalIgnoreCase)) ||
                (epos && type.Equals("Kuando", StringComparison.OrdinalIgnoreCase))) continue;
            int length = device.GetMaxOutputReportLength();
            if (kuando ? length != 65 : length < 10 || length > 65) continue;
            if (!device.TryOpen(out var stream)) continue;
            try
            {
                stream.WriteTimeout = 1000;
                var result = new UsbBusyLightDevice(stream, kuando, length);
                result.Apply(new byte[3], KuandoBusyLightProtocol.Silent);
                return result;
            }
            catch (Exception ex) when (ex is System.IO.IOException or TimeoutException or UnauthorizedAccessException)
            {
                stream.Dispose();
            }
        }
        return null;
    }

    public void Apply(byte[] rgb, byte audio) => Send(kuando
        ? KuandoBusyLightProtocol.Color(rgb, audio: audio)
        : EposBusyLightProtocol.Color(length, rgb));

    public void PlayBuiltInRingtone()
    {
        if (kuando) throw new NotSupportedException();
        Send(EposBusyLightProtocol.Audio(length, 0x04, 0x06));
        System.Threading.Thread.Sleep(500);
        Send(EposBusyLightProtocol.Audio(length, 0x09, 0x04, 0x01, 0x03, 0x01));
    }

    public void KeepAlive()
    {
        if (kuando) Send(KuandoBusyLightProtocol.KeepAlive());
    }

    private void Send(byte[] report) => stream.Write(report, 0, report.Length);

    public void Dispose() => stream.Dispose();
}
