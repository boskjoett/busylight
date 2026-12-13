using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace HealthMonitor;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        try
        {
            var path = args.Length > 0 ? args[0] : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
            var settings = JsonConvert.DeserializeObject<ApplicationSettings>(File.ReadAllText(path))
                ?? throw new InvalidOperationException("Configuration is empty.");
            settings.Validate();
            using var cancellation = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancellation.Cancel(); };
            using var client = new PrometheusClient(settings.Prometheus);
            using var monitor = new BusyLightMonitor(settings.BusyLight);
            BusyLightMonitor.Log("Health Monitor started. Press Ctrl+C to exit.");
            while (!cancellation.IsCancellationRequested)
            {
                try
                {
                    monitor.SetValue(await client.QueryAsync(cancellation.Token).ConfigureAwait(false));
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    BusyLightMonitor.Log("Query failed: " + ex.Message);
                    monitor.SetError();
                }
                try { await Task.Delay(TimeSpan.FromSeconds(settings.Prometheus.PollIntervalSeconds), cancellation.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }
            return 0;
        }
        catch (Exception ex)
        {
            BusyLightMonitor.Log("Fatal error: " + ex.Message);
            return 1;
        }
    }
}
