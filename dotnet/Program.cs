using BusyLightController;
using HidSharp;

if (args.Contains("--list"))
{
    ListDevices();
    return;
}

using var light = new KuandoBusyLightDevice();
(byte R, byte G, byte B) color = (0,255,0);
byte brightness = 100;

(byte R, byte G, byte B) SelectedColor() =>
    ((byte)Math.Round(color.R * brightness / 100.0),
     (byte)Math.Round(color.G * brightness / 100.0),
     (byte)Math.Round(color.B * brightness / 100.0));

void ApplyColor()
{
    var (r,g,b) = SelectedColor();
    light.SetColor(r,g,b);
}

try
{
    if (!light.Connect())
        Console.WriteLine("Busylight not found. Connect a device and select C to retry.");

    while (true)
    {
        Console.WriteLine($"\nKuando Busylight | {light.DeviceInfo} | Brightness: {brightness}%");
        Console.WriteLine("1 Available (green) | 2 Busy (red) | 3 Incoming call (blue)");
        Console.WriteLine("4 Away (yellow) | 5 Do not disturb (purple) | 6 White");
        Console.WriteLine("7 All off | 8 Custom RGB | 9 Brightness");
        Console.WriteLine("B Blink | P Pulse | R Rainbow | S Ringtone | A Light + ringtone");
        Console.WriteLine("C Connect | D Disconnect | I USB diagnostics | L Report log | X Clear log | 0 Exit");
        Console.Write("Select an option: ");

        var option = Console.ReadLine()?.Trim().ToUpperInvariant();
        try
        {
            switch (option)
            {
                case "1": color = (0,255,0); ApplyColor(); break;
                case "2": color = (255,0,0); ApplyColor(); break;
                case "3": color = (0,0,255); ApplyColor(); break;
                case "4": color = (255,255,0); ApplyColor(); break;
                case "5": color = (128,0,255); ApplyColor(); break;
                case "6": color = (255,255,255); ApplyColor(); break;
                case "7": light.TurnOff(); break;
                case "8":
                    Console.Write("RGB (three numbers from 0 to 255 separated by spaces): ");
                    var parts = Console.ReadLine()?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts?.Length == 3 && byte.TryParse(parts[0],out byte red) &&
                        byte.TryParse(parts[1],out byte green) && byte.TryParse(parts[2],out byte blue))
                    {
                        color = (red,green,blue);
                        ApplyColor();
                    }
                    else Console.WriteLine("Invalid RGB value.");
                    break;

                case "9":
                    if (ReadNumber("Brightness (0-100%): ", 0, 100) is int level)
                    {
                        brightness = (byte)level;
                        ApplyColor();
                    }
                    break;

                case "B":
                    if (ReadNumber("On time (100-25500 ms, multiple of 100): ", 100, 25500, 100) is int on &&
                        ReadNumber("Off time (100-25500 ms, multiple of 100): ", 100, 25500, 100) is int off)
                    {
                        var (r,g,b) = SelectedColor();
                        light.SetColor(r,g,b,(byte)(on / 100),(byte)(off / 100));
                    }
                    break;

                case "P":
                    var (pr,pg,pb) = SelectedColor();
                    light.StartPulse(pr,pg,pb);
                    break;

                case "R": light.StartRainbow(brightness); break;

                case "S":
                case "A":
                    var tones = Enum.GetValues<KuandoRingtone>();
                    for (int i = 0; i < tones.Length; i++)
                        Console.WriteLine($"{i + 1}. {tones[i]}");
                    if (ReadNumber("Ringtone: ", 1, tones.Length) is int tone &&
                        ReadNumber("Volume (1-7, start low): ", 1, 7) is int volume)
                    {
                        var (r,g,b) = option == "A" ? SelectedColor() : ((byte)0,(byte)0,(byte)0);
                        light.PlayRingtone(tones[tone - 1],(byte)volume,r,g,b);
                        Console.WriteLine("Alert sent. It will stop after five seconds.");
                    }
                    break;

                case "C":
                    Console.WriteLine(light.IsConnected || light.Connect() ? "Connected." : "Busylight not found.");
                    break;

                case "D":
                    try { if (light.IsConnected) light.TurnOff(); }
                    finally { light.Disconnect(); }
                    break;

                case "I": ListDevices(); break;
                case "L":
                    foreach (var report in light.GetReportLog()) Console.WriteLine(report);
                    break;
                case "X": light.ClearReportLog(); break;
                case "0":
                case null:
                    return;

                default:
                    Console.WriteLine("Unknown option.");
                    break;
            }
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or InvalidOperationException or UnauthorizedAccessException)
        {
            Console.WriteLine(ex.Message);
        }
    }
}
finally
{
    if (light.IsConnected)
    {
        try { light.TurnOff(); }
        catch (Exception) { }
    }
}

static int? ReadNumber(string prompt, int min, int max, int step = 1)
{
    Console.Write(prompt);
    if (int.TryParse(Console.ReadLine(), out int value) && value >= min && value <= max && value % step == 0)
        return value;

    Console.WriteLine("Invalid value.");
    return null;
}

static void ListDevices()
{
    foreach (var d in DeviceList.Local.GetHidDevices())
    {
        Console.Write($"VID={d.VendorID:X4} PID={d.ProductID:X4}");
        try
        {
            Console.Write($" {d.GetProductName()} Output={d.GetMaxOutputReportLength()}");
        }
        catch (Exception)
        { }

        Console.WriteLine();
    }
}
