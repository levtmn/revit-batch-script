using System.Diagnostics;
using System.Net;
using System.Text.Json;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal static class RestProbe
{
    public static async Task<string?> Request(Settings settings, string host, string resource, EventWriter events)
    {
        var operationId = Guid.NewGuid().ToString();
        var watch = Stopwatch.StartNew();
        string? url = null;
        try
        {
            if (!settings.ServerHosts.Contains(host, StringComparer.OrdinalIgnoreCase)) throw new InvalidOperationException("Сервер отсутствует в разрешённом списке serverHosts.");
            if (Uri.CheckHostName(host) == UriHostNameType.Unknown) throw new FormatException("Неверное имя сервера.");
            url = settings.RestEndpointTemplate.Replace("{server}", host).TrimEnd('/') + "/" + resource;
            var uri = new Uri(url, UriKind.Absolute);
            if (uri.Scheme is not ("http" or "https")) throw new FormatException("REST требует HTTP или HTTPS.");
            // First probe is anonymous; no credentials are forwarded, including on redirects.
            using var handler = new HttpClientHandler { UseDefaultCredentials = false, UseProxy = settings.RestUseProxy, AllowAutoRedirect = false };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(Math.Clamp(settings.RestTimeoutSeconds, 1, 60)) };
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            static string Ascii(string s) => new(s.Select(c => c is >= ' ' and <= '~' ? c : '_').ToArray());
            request.Headers.Add("User-Name", Ascii(Environment.UserName));
            request.Headers.Add("User-Machine-Name", Ascii(Environment.MachineName));
            request.Headers.Add("Operation-GUID", operationId);
            events.Write("restStarting", "REST", new { url = uri.AbsoluteUri, operationId, useProxy = settings.RestUseProxy, authentication = "anonymous" });
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            using var stream = await response.Content.ReadAsStreamAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(Math.Clamp(settings.RestTimeoutSeconds, 1, 60)));
            using var memory = new MemoryStream();
            var buffer = new byte[8192];
            while (true)
            {
                var n = await stream.ReadAsync(buffer, timeout.Token);
                if (n == 0) break;
                if (memory.Length + n > 4 * 1024 * 1024) throw new InvalidDataException("Ответ REST превышает 4 MiB.");
                memory.Write(buffer, 0, n);
            }
            var body = System.Text.Encoding.UTF8.GetString(memory.ToArray()).TrimStart('\uFEFF');
            events.Write("restReturned", "REST", new { url, operationId, status = (int)response.StatusCode, elapsedMs = watch.ElapsedMilliseconds, body });
            return response.StatusCode == HttpStatusCode.OK ? body : null;
        }
        catch (Exception ex)
        {
            events.Write("restFailed", "REST", new { url, operationId, elapsedMs = watch.ElapsedMilliseconds, exception = ex.ToString() });
            return null;
        }
    }

    public static async Task<string> CheckModel(Settings settings, RsnPath source, EventWriter events)
    {
        var body = await Request(settings, source.Host, source.RestFolder + "/contents", events);
        return CheckResponse(body, source, events);
    }

    public static async Task<Dictionary<string, string>> CheckModels(Settings settings, IEnumerable<RsnPath> sources, EventWriter events)
    {
        var checks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in sources.GroupBy(s => s.Host + "/" + s.RestFolder, StringComparer.OrdinalIgnoreCase))
        {
            var first = folder.First();
            var body = await Request(settings, first.Host, first.RestFolder + "/contents", events);
            foreach (var source in folder) checks[source.Normalized] = CheckResponse(body, source, events);
        }
        return checks;
    }

    private static string CheckResponse(string? body, RsnPath source, EventWriter events)
    {
        if (body == null) return "unverified";
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("Models", out var models) || models.ValueKind != JsonValueKind.Array) return "unverified";
            return models.EnumerateArray().Any(m => m.TryGetProperty("Name", out var n) && string.Equals(n.GetString(), source.FileName, StringComparison.OrdinalIgnoreCase)) ? "found" : "missing";
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) { events.Write("restParseFailed", "REST", new { exception = ex.ToString() }); return "unverified"; }
    }
}
