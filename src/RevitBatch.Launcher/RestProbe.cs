using System.Diagnostics;
using System.Net;
using System.Text.Json;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal sealed record RestReply(int? Status, string? Body, string? Error);

internal static class RestProbe
{
    public static async Task<string?> Request(Settings settings, string host, string resource, EventWriter events)
        => (await RequestDetailed(settings, host, resource, events)).Body;

    public static async Task<RestReply> RequestDetailed(Settings settings, string host, string resource, EventWriter events, bool allowCredentials = false,
        CancellationToken cancellationToken = default)
    {
        var operationId = Guid.NewGuid().ToString();
        var watch = Stopwatch.StartNew();
        string? url = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!settings.ServerHosts.Contains(host, StringComparer.OrdinalIgnoreCase)) throw new InvalidOperationException("Сервер отсутствует в разрешённом списке serverHosts.");
            if (Uri.CheckHostName(host) == UriHostNameType.Unknown) throw new FormatException("Неверное имя сервера.");
            var template = settings.RestEndpointTemplates.FirstOrDefault(p => string.Equals(p.Key, host, StringComparison.OrdinalIgnoreCase)).Value ?? settings.RestEndpointTemplate;
            var uriHost = Uri.CheckHostName(host.Trim('[', ']')) == UriHostNameType.IPv6 ? "[" + host.Trim('[', ']') + "]" : host;
            var candidate = template.Replace("{server}", uriHost).TrimEnd('/') + "/" + resource;
            if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)) throw new FormatException("Неверный адрес сервиса REST.");
            if (uri.Scheme is not ("http" or "https")) throw new FormatException("REST требует HTTP или HTTPS.");
            if (!string.Equals(uri.Host.Trim('[', ']'), host.Trim('[', ']'), StringComparison.OrdinalIgnoreCase) || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0)
                throw new FormatException("Адрес REST должен указывать на сервер из RSN-пути, без учётных данных, запроса и фрагмента.");
            url = uri.AbsoluteUri;
            // Existing probes remain anonymous; the list diagnostic can opt in only for explicitly trusted hosts.
            var credentials = allowCredentials && settings.RestCredentialHosts.Contains(host, StringComparer.OrdinalIgnoreCase);
            using var handler = new HttpClientHandler { UseDefaultCredentials = credentials, UseProxy = settings.RestUseProxy, AllowAutoRedirect = false };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(Math.Clamp(settings.RestTimeoutSeconds, 1, 60)) };
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            static string Ascii(string s) => new(s.Select(c => c is >= ' ' and <= '~' ? c : '_').ToArray());
            request.Headers.Add("User-Name", Ascii(Environment.UserName));
            request.Headers.Add("User-Machine-Name", Ascii(Environment.MachineName));
            request.Headers.Add("Operation-GUID", operationId);
            var proxy = settings.RestUseProxy && !HttpClient.DefaultProxy.IsBypassed(uri) ? HttpClient.DefaultProxy.GetProxy(uri) : null;
            events.Write("restStarting", "REST", new { url = uri.AbsoluteUri, operationId, useProxy = settings.RestUseProxy, proxyRoute = proxy == null || proxy == uri ? "direct" : proxy.GetComponents(UriComponents.SchemeAndServer, UriFormat.UriEscaped), authentication = credentials ? "windows-default" : "anonymous" });
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(settings.RestTimeoutSeconds, 1, 60)));
            using var memory = new MemoryStream();
            var buffer = new byte[8192];
            while (true)
            {
                var n = await stream.ReadAsync(buffer, timeout.Token);
                if (n == 0) break;
                if (memory.Length + n > 4 * 1024 * 1024) throw new InvalidDataException("Ответ REST превышает 4 MiB.");
                memory.Write(buffer, 0, n);
            }
            var body = new System.Text.UTF8Encoding(false, true).GetString(memory.ToArray()).TrimStart('\uFEFF');
            events.Write("restReturned", "REST", new { url, operationId, status = (int)response.StatusCode, elapsedMs = watch.ElapsedMilliseconds, body });
            return response.StatusCode == HttpStatusCode.OK ? new(200, body, null) : new((int)response.StatusCode, null, $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase})");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            events.Write("restFailed", "REST", new { url, operationId, elapsedMs = watch.ElapsedMilliseconds, exception = ex.ToString() });
            return new(null, null, ex.Message);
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
