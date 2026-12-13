using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace HealthMonitor;

public sealed class ApplicationSettings
{
    public PrometheusSettings Prometheus { get; set; } = new();
    public BusyLightSettings BusyLight { get; set; } = new();

    public void Validate()
    {
        if (!Uri.TryCreate(Prometheus.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "http" && uri.Scheme != "https") ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) ||
            string.IsNullOrWhiteSpace(Prometheus.Query))
            throw new ArgumentException("Configure a valid Prometheus base URL and query.");
        if (Prometheus.PollIntervalSeconds < 1 || Prometheus.PollIntervalSeconds > 86400 ||
            Prometheus.TimeoutSeconds < 1 || Prometheus.TimeoutSeconds > 300)
            throw new ArgumentException("Invalid polling interval or timeout.");
        if (BusyLight.Brightness < 0 || BusyLight.Brightness > 100 ||
            !new[] { "Auto", "Kuando", "Epos" }.ContainsIgnoreCase(BusyLight.DeviceType))
            throw new ArgumentException("Invalid brightness or device type.");
        var keys = new HashSet<double>();
        foreach (var pair in BusyLight.States)
        {
            if (!double.TryParse(pair.Key, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
                double.IsNaN(value) || double.IsInfinity(value) || !keys.Add(value))
                throw new ArgumentException("Invalid or duplicate numeric state: " + pair.Key);
            pair.Value.Validate();
        }
        BusyLight.UnknownState.Validate();
        BusyLight.ErrorState.Validate();
        if (BusyLight.UnknownState.Audio != null || BusyLight.ErrorState.Audio != null)
            throw new ArgumentException("Audio is supported only for numeric states.");
    }
}

internal static class SettingsExtensions
{
    public static bool ContainsIgnoreCase(this string[] values, string value) =>
        Array.Exists(values, item => string.Equals(item, value, StringComparison.OrdinalIgnoreCase));
}

public sealed class PrometheusSettings
{
    public string Url { get; set; } = "http://localhost:9090";
    public string Query { get; set; } = "service_status";
    public int PollIntervalSeconds { get; set; } = 10;
    public int TimeoutSeconds { get; set; } = 5;
}

public sealed class BusyLightSettings
{
    public string DeviceType { get; set; } = "Auto";
    public int Brightness { get; set; } = 100;
    public bool PlayAudioOnStartup { get; set; }
    public bool PlayAudioOnReconnect { get; set; }
    public bool EnableExperimentalKuandoAudio { get; set; }
    public Dictionary<string, BusyLightState> States { get; set; } = new();
    public BusyLightState UnknownState { get; set; } = new() { Color = "#0000FF" };
    public BusyLightState ErrorState { get; set; } = new() { Color = "#0000FF", Mode = BusyLightMode.Blink, OnMilliseconds = 500, OffMilliseconds = 1500 };
}

[JsonConverter(typeof(StringEnumConverter))]
public enum BusyLightMode { Off, Solid, Blink }

public sealed class BusyLightState
{
    public BusyLightMode Mode { get; set; } = BusyLightMode.Solid;
    public string Color { get; set; } = "#000000";
    public int OnMilliseconds { get; set; } = 500;
    public int OffMilliseconds { get; set; } = 500;
    public AudioSettings? Audio { get; set; }

    public byte[] GetRgb(int brightness)
    {
        if (Mode == BusyLightMode.Off) return new byte[3];
        if (Color == null || Color.Length != 7 || Color[0] != '#')
            throw new ArgumentException("Colors must use #RRGGBB.");
        var rgb = new byte[3];
        for (int i = 0; i < 3; i++)
            rgb[i] = (byte)Math.Round(byte.Parse(Color.Substring(1 + i * 2, 2), NumberStyles.HexNumber) * brightness / 100.0);
        return rgb;
    }

    public void Validate()
    {
        GetRgb(100);
        if (!Enum.IsDefined(typeof(BusyLightMode), Mode) ||
            (Mode == BusyLightMode.Blink && (OnMilliseconds < 100 || OffMilliseconds < 100 ||
             OnMilliseconds > 60000 || OffMilliseconds > 60000)))
            throw new ArgumentException("Invalid light mode or blink timing.");
        Audio?.Validate();
    }
}

public sealed class AudioSettings
{
    public string Ringtone { get; set; } = "OpenOffice";
    public int VolumePercent { get; set; } = 40;
    public int DurationMilliseconds { get; set; } = 2000;
    public string? WavFile { get; set; }

    public void Validate()
    {
        if (VolumePercent < 1 || VolumePercent > 100 || DurationMilliseconds < 100 || DurationMilliseconds > 5000)
            throw new ArgumentException("Invalid audio volume or duration.");
        if (string.IsNullOrWhiteSpace(WavFile) && !KuandoBusyLightProtocol.TryEncodeAudio(Ringtone, VolumePercent, out _))
            throw new ArgumentException("Unknown Kuando ringtone: " + Ringtone);
    }
}
