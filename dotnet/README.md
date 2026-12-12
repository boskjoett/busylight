# Kuando Busylight Controller (.NET 11)

C# console application for controlling a Kuando Busylight Alpha connected to a Mac or Windows PC via USB. 
It communicates directly with the device using HID reports through HidSharp, without relying on the manufacturer's application.

## Supported hardware

Kuando Busylight Alpha (USB) is the intended target device.

<img src="../doc/kuando-busylight.jpeg" alt="Kuando Busylight Alpha USB status light" width="300">

## Features

- Automatic detection of matching USB HID devices.
- Presence presets, custom RGB, adjustable brightness, and all off.
- Adjustable device-timed blinking, host-driven pulse and rainbow effects.
- Nine ringtone choices, seven volume levels, and combined light/sound alerts with a five-second automatic stop.
- Connect, disconnect, and a rolling log of the last 30 successful HID output reports.
- Periodic keep-alive reports every eight seconds.
- HID device enumeration for diagnostics.
- Best-effort switch-off and resource cleanup when exiting.

## Requirements

- Windows PC and a USB-connected Kuando Busylight Alpha.
- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0).
- [HidSharp 2.1.0](https://www.nuget.org/packages/HidSharp/2.1.0), restored automatically by NuGet.

## Console controls

| Key | Action |
| --- | --- |
| 1 | Green |
| 2 | Red |
| 3 | Blue |
| 4 | Yellow |
| 5 | Purple |
| 6 | White |
| 7 | Off |
| 8 | Custom RGB |
| 9 | Brightness (0–100%) |
| B | Blink (100–25,500 ms on/off, in 100 ms increments) |
| P | Pulse |
| R | Rainbow |
| S | Ringtone |
| A | Light and ringtone |
| C | Connect |
| D | Disconnect |
| I | USB diagnostics |
| L | Report log |
| X | Clear report log |
| 0 | Exit |

For custom RGB, enter three integers between 0 and 255 separated by spaces, e.g. `255 128 0` for orange.

## USB diagnostics

```powershell
dotnet run -- --list
```

This lists HID vendor IDs (VID), product IDs (PID), and, when available, product names and output report lengths.

The current device filter accepts the following candidate identifiers; compatibility with individual hardware revisions is not confirmed.

| VID | PID |
| --- | --- |
| 0x27BB | 0x3BCA, 0x3BCB, 0x3BCE |
| 0x04D8 | 0xF848 |

The controller also requires an output report length of 65 bytes and opens the first matching device it can initialize.

## Project structure

| File | Responsibility |
| --- | --- |
| `BusyLightController.csproj` | .NET 11 target and NuGet dependency |
| `Program.cs` | Console menu, RGB validation and diagnostics |
| `BusyLightDevice.cs` | Device detection, HID stream, synchronized writes and keep-alive |
| `BusyLightProtocol.cs` | Report construction, RGB scaling and checksum |
| `.gitignore` | Excludes local build and IDE artifacts |

## Protocol implementation

The following describes the current code, not a verified device specification. Reports use a 65-byte buffer including the report ID at index 0. RGB values are scaled from 0–255 to 0–100.

| Buffer index (zero-based) | Current implementation |
| --- | --- |
| 0 | Report ID (0x00) |
| 1 | Color command (0x10) or keep-alive (0x8F) |
| 3–5 | Scaled red, green and blue |
| 2 | Repeat count (1 for light commands) |
| 6–7 | On/off timing in tenths of a second |
| 8 | Audio command (0x80 for silence) |
| 59–62 | Four 0xFF footer bytes |
| 63–64 | Big-endian sum of bytes 1–62 |

See the repository's [Busylight API v2.2 documentation](../doc/Busylight_API_v_2.2_documentation%20-%20rev_5.pdf) for protocol reference. The current implementation still needs to be checked against that specification and actual hardware.

## Run and validation

From the dotnet folder, run `dotnet run`. Close other Busylight controllers first. Sound requires a speaker-equipped device. Pulse and rainbow use host timers, and selecting another effect cancels the previous one. Disconnect or exit to turn off the device on a best-effort basis.

The report layout now follows the [web showcase](../web/index.html), with the additional leading HID report ID byte required by HidSharp. This changes the previous footer and timing fields. Protocol compliance, sustained illumination, audio, and physical hardware behavior remain unverified. The application uses US English.
