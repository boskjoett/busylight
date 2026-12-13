using System;

namespace HealthMonitor;

public static class EposBusyLightProtocol
{
    public static byte[] Audio(int length, params byte[] payload)
    {
        if (length < payload.Length + 1) throw new ArgumentOutOfRangeException(nameof(length));
        var report = new byte[length];
        report[0] = 1;
        Array.Copy(payload, 0, report, 1, payload.Length);
        return report;
    }

    public static byte[] Color(int length, byte[] rgb)
    {
        if (length < 10 || length > 65) throw new ArgumentOutOfRangeException(nameof(length));
        var report = new byte[length];
        report[0] = 1;
        report[1] = 0x12;
        report[2] = 0x02;
        Array.Copy(rgb, 0, report, 3, 3);
        Array.Copy(rgb, 0, report, 6, 3);
        report[9] = (byte)((rgb[0] | rgb[1] | rgb[2]) != 0 ? 1 : 0);
        return report;
    }
}
