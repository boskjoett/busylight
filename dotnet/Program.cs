using BusyLightController;
using HidSharp;
if (args.Contains("--list"))
{
    foreach (var d in DeviceList.Local.GetHidDevices())
    {
        Console.Write($"VID={d.VendorID:X4} PID={d.ProductID:X4}");
        try { Console.Write($" {d.GetProductName()} Output={d.GetMaxOutputReportLength()}"); } catch (Exception) { }
        Console.WriteLine();
    }
    return;
}
using var light = new BusyLightDevice();
try
{
    if (!light.Connect()) { Console.WriteLine("Busylight ikke fundet. Prøv dotnet run -- --list"); return; }
    while (true)
    {
        Console.WriteLine("\n1 Grøn | 2 Rød | 3 Blå | 4 Gul | 5 Lilla | 6 Hvid | 7 Sluk | 8 RGB | 0 Afslut");
        switch (Console.ReadLine())
        {
            case "1": light.SetColor(0,255,0); break;
            case "2": light.SetColor(255,0,0); break;
            case "3": light.SetColor(0,0,255); break;
            case "4": light.SetColor(255,255,0); break;
            case "5": light.SetColor(128,0,255); break;
            case "6": light.SetColor(255,255,255); break;
            case "7": light.TurnOff(); break;
            case "8":
                Console.Write("RGB (tre tal 0-255 adskilt af mellemrum): ");
                var parts = Console.ReadLine()?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts?.Length == 3 && byte.TryParse(parts[0],out byte r) && byte.TryParse(parts[1],out byte g) && byte.TryParse(parts[2],out byte b)) light.SetColor(r,g,b);
                else Console.WriteLine("Ugyldig RGB-værdi.");
                break;
            case "0": case null: return;
            default: Console.WriteLine("Ukendt valg."); break;
        }
    }
}
catch (Exception ex) { Console.WriteLine(ex.Message); }
finally { if (light.IsConnected) { try { light.TurnOff(); } catch (Exception) { } } }
