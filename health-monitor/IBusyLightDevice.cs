using System;

namespace HealthMonitor;

public interface IBusyLightDevice : IDisposable
{
    string Name { get; }
    bool SupportsAudio { get; }
    void Apply(byte[] rgb, byte audio);
    void KeepAlive();
    void PlayBuiltInRingtone();
}
