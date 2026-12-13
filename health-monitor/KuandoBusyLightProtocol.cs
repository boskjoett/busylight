using System;
using System.Collections.Generic;

namespace HealthMonitor;

public static class KuandoBusyLightProtocol
{
    public const int ReportLength = 65;
    public const byte Silent = 0x80;
    private static readonly Dictionary<string, byte> tones = new(StringComparer.OrdinalIgnoreCase)
    {
        ["OpenOffice"] = 0x88, ["Quiet"] = 0x90, ["Funky"] = 0x98,
        ["FairyTale"] = 0xA0, ["KuandoTrain"] = 0xA8, ["TelephoneNordic"] = 0xB0,
        ["TelephoneOriginal"] = 0xB8, ["TelephonePickMeUp"] = 0xC0, ["Buzz"] = 0xD8
    };

    public static bool TryEncodeAudio(string ringtone, int volume, out byte audio)
    {
        audio = Silent;
        if (ringtone == null || !tones.TryGetValue(ringtone, out var tone) || volume < 1 || volume > 100)
            return false;
        audio = (byte)(tone + Math.Max(1, (int)Math.Round(volume * 7 / 100.0)));
        return true;
    }

    public static byte[] Color(byte[] rgb, byte on = 50, byte off = 0, byte audio = Silent)
    {
        var report = new byte[ReportLength];
        report[1] = 0x10;
        report[2] = 1;
        for (int i = 0; i < 3; i++) report[i + 3] = (byte)Math.Round(rgb[i] * 100.0 / 255);
        report[6] = on;
        report[7] = off;
        report[8] = audio;
        return Finish(report);
    }

    public static byte[] KeepAlive()
    {
        var report = new byte[ReportLength];
        report[1] = 0x8F;
        return Finish(report);
    }

    private static byte[] Finish(byte[] report)
    {
        for (int i = 59; i <= 62; i++) report[i] = 0xFF;
        int sum = 0;
        for (int i = 1; i <= 62; i++) sum += report[i];
        report[63] = (byte)(sum >> 8);
        report[64] = (byte)sum;
        return report;
    }
}
