namespace BusyLightController;

/// <summary>
/// Protocol for controlling Kuando Busy Lights via USB HID reports.
/// </summary>
public static class KuandoBusyLightProtocol
{
    public const int ReportLength = 65;
    private static byte Scale(byte value) => (byte)(value * 100 / 255);

    public static byte[] CreateColorReport(byte red, byte green, byte blue)
    {
        var report = new byte[ReportLength];
        report[1] = 0x10;
        report[3] = Scale(red); report[4] = Scale(green); report[5] = Scale(blue);
        return Finish(report);
    }

    public static byte[] CreateKeepAliveReport()
    {
        var report = new byte[ReportLength]; report[1] = 0x8F;
        return Finish(report);
    }

    private static byte[] Finish(byte[] report)
    {
        report[61] = 0x0F; report[62] = 0xFF;
        int sum = 0;
        for (int i = 1; i < 63; i++) sum += report[i];
        report[63] = (byte)(sum >> 8); report[64] = (byte)sum;
        return report;
    }
}
