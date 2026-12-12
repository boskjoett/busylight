namespace BusyLightController;

public enum KuandoRingtone : byte
{
    OpenOffice = 0x88,
    Quiet = 0x90,
    Funky = 0x98,
    FairyTale = 0xA0,
    KuandoTrain = 0xA8,
    TelephoneNordic = 0xB0,
    TelephoneOriginal = 0xB8,
    TelephonePickMeUp = 0xC0,
    Buzz = 0xD8
}

/// <summary>
/// Protocol for controlling Kuando Busy Lights via USB HID reports.
/// </summary>
public static class KuandoBusyLightProtocol
{
    public const int ReportLength = 65;
    public const byte Silent = 0x80;
    private const byte LightCommand = 0x10;
    private const byte KeepAliveCommand = 0x8F;

    private static byte Scale(byte value) => (byte)Math.Round(value * 100.0 / 255, MidpointRounding.AwayFromZero);

    public static byte[] CreateColorReport(byte red, byte green, byte blue,
        byte on = 50, byte off = 0, byte audio = Silent)
    {
        var report = new byte[ReportLength];
        report[1] = LightCommand;
        report[2] = 1;
        report[3] = Scale(red);
        report[4] = Scale(green);
        report[5] = Scale(blue);
        report[6] = on;
        report[7] = off;
        report[8] = audio;
        return Finish(report);
    }

    public static byte EncodeAudio(KuandoRingtone ringtone, byte volume)
    {
        if (!Enum.IsDefined(ringtone))
            throw new ArgumentOutOfRangeException(nameof(ringtone));
        if (volume is < 1 or > 7)
            throw new ArgumentOutOfRangeException(nameof(volume));

        return (byte)((byte)ringtone + volume);
    }

    public static byte[] CreateKeepAliveReport()
    {
        var report = new byte[ReportLength];
        report[1] = KeepAliveCommand;
        return Finish(report);
    }

    private static byte[] Finish(byte[] report)
    {
        // Match the web controller payload, with the HID report ID at index zero.
        Array.Fill(report, (byte)0xFF, 59, 4);
        int sum = 0;
        for (int i = 1; i < 63; i++) sum += report[i];
        report[63] = (byte)(sum >> 8);
        report[64] = (byte)sum;
        return report;
    }
}
