using System.Text.Json;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal sealed record ListModelCheck(int SessionIndex, int LineNumber, string SourcePath, string Status, string? Reason, long? ModelSize = null);
internal sealed record ListServerCheckResult(ListModelCheck[] Models)
{
    public bool HasMissing => Models.Any(m => m.Status == "missing");
    public bool HasUnverified => Models.Any(m => m.Status == "unverified");
    public string AcceptedSummary() => !HasUnverified ? "Наличие моделей на сервере: проверено" : Models.All(m => m.Status == "unverified")
        ? "Наличие моделей на сервере: не проверено (пропущено пользователем)"
        : "Наличие моделей на сервере: проверено частично (" + string.Join("; ", Models.GroupBy(m => RsnPath.Parse(m.SourcePath).Host, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.Key + " — " + (g.Any(m => m.Status == "unverified") ? "пропущено пользователем" : "проверено"))) + ")";
}

internal static class ListServerCheck
{
    public static async Task<ListServerCheckResult> Check(BatchListDocument document, Settings settings, EventWriter events,
        Func<string, string, Task<RestReply>>? request = null, CancellationToken cancellationToken = default)
    {
        if (!document.Accepted) throw new ArgumentException("Проверка сервера требует принятого списка.");
        request ??= (host, resource) => RestProbe.RequestDetailed(settings, host, resource, events, allowCredentials: true, cancellationToken: cancellationToken);
        List<ListModelCheck> result = [];
        foreach (var host in document.Groups.SelectMany(g => g.Models.Select(m => (g.SessionIndex, Model: m, Path: RsnPath.Parse(m.SourcePath))))
                     .GroupBy(m => m.Path.Host, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var alive = await request(host.Key, "serverProperties");
            var aliveError = ObjectError(alive);
            var folders = new Dictionary<string, RestReply>(StringComparer.OrdinalIgnoreCase);
            async Task<RestReply> Folder(string[] segments)
            {
                var key = string.Join('/', segments);
                if (!folders.TryGetValue(key, out var reply))
                {
                    var path = segments.Length == 0 ? "|" : string.Join('|', segments.Select(Uri.EscapeDataString));
                    folders[key] = reply = await request(host.Key, path + "/contents");
                }
                return reply;
            }
            foreach (var item in host)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string status = "unverified";
                string? reason = aliveError;
                long? size = null;
                if (aliveError == null)
                {
                    var segments = item.Path.Segments[..^1];
                    var reply = await Folder(segments);
                    reason = reply.Error;
                    if (reply.Status == 200)
                    {
                        var models = Names(reply, "Models", out reason);
                        if (models != null)
                        {
                            var match = models.FirstOrDefault(m => string.Equals(m.GetProperty("Name").GetString(), item.Path.FileName, StringComparison.OrdinalIgnoreCase));
                            status = match.ValueKind == JsonValueKind.Undefined ? "missing" : "found";
                            if (status == "missing") reason = "модель отсутствует в Models";
                            else if (match.TryGetProperty("ModelSize", out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var bytes) && bytes >= 0) size = bytes;
                        }
                    }
                    else if (reply.Status == 404)
                    {
                        reason = "папку не удалось прочитать; отсутствие не подтверждено";
                        for (var level = segments.Length - 1; level >= 0; level--)
                        {
                            var parent = await Folder(segments[..level]);
                            var names = Names(parent, "Folders", out var parentError);
                            if (names == null) { reason = parentError; continue; }
                            if (!names.Any(n => string.Equals(n.GetProperty("Name").GetString(), segments[level], StringComparison.OrdinalIgnoreCase)))
                            { status = "missing"; reason = "папка не найдена"; }
                            else reason = "сервер подтверждает часть пути, но отклоняет запрошенную папку";
                            break;
                        }
                    }
                }
                var check = new ListModelCheck(item.SessionIndex, item.Model.LineNumber, item.Path.Normalized, status, reason, size);
                result.Add(check);
                events.Write("listModelChecked", "REST", check);
            }
        }
        // Host grouping must not change the input/session order in the handoff.
        return new(result.OrderBy(m => m.LineNumber).ToArray());
    }

    private static string? ObjectError(RestReply reply)
    {
        if (reply.Status != 200 || reply.Body == null) return reply.Error ?? "нет успешного ответа REST";
        try
        {
            using var doc = JsonDocument.Parse(reply.Body.TrimStart('\uFEFF'));
            return doc.RootElement.ValueKind == JsonValueKind.Object ? null : "REST вернул JSON, не являющийся объектом";
        }
        catch (JsonException ex) { return "неверный JSON REST: " + ex.Message; }
    }

    private static JsonElement[]? Names(RestReply reply, string property, out string? error)
    {
        error = ObjectError(reply);
        if (error != null) return null;
        using var doc = JsonDocument.Parse(reply.Body!.TrimStart('\uFEFF'));
        if (!doc.RootElement.TryGetProperty(property, out var list) || list.ValueKind != JsonValueKind.Array ||
            list.EnumerateArray().Any(e => e.ValueKind != JsonValueKind.Object || !e.TryGetProperty("Name", out var name) || name.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(name.GetString())))
        { error = "неверный список " + property + " в ответе REST"; return null; }
        return list.EnumerateArray().Select(e => e.Clone()).ToArray();
    }
}
