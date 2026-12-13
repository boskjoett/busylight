using System;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace HealthMonitor;

public sealed class PrometheusClient : IDisposable
{
    private readonly HttpClient client;
    private readonly string url;

    public PrometheusClient(PrometheusSettings settings)
    {
        client = new HttpClient { Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds) };
        url = settings.Url.TrimEnd('/') + "/api/v1/query?query=" + Uri.EscapeDataString(settings.Query);
    }

    public async Task<double> QueryAsync(CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(url, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = JObject.Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
        if ((string?)json["status"] != "success")
            throw new InvalidOperationException("Prometheus returned an unsuccessful response.");
        var data = json["data"];
        JToken? sample;
        switch ((string?)data?["resultType"])
        {
            case "vector":
                if (!(data?["result"] is JArray results) || results.Count != 1)
                    throw new InvalidOperationException("Expected exactly one Prometheus time series.");
                sample = results[0]["value"];
                break;
            case "scalar":
                sample = data?["result"];
                break;
            default:
                throw new InvalidOperationException("Expected a scalar or instant vector.");
        }
        if (!(sample is JArray pair) || pair.Count != 2 ||
            !double.TryParse((string?)pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
            double.IsNaN(value) || double.IsInfinity(value))
            throw new InvalidOperationException("Invalid Prometheus sample.");
        return value;
    }

    public void Dispose() => client.Dispose();
}
