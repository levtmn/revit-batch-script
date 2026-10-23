using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace RevitBatch.Core;

public sealed record DiagnosticEvent(int SchemaVersion, string BuildId, string RunId, int SessionIndex,
    string Source, int Pid, long Sequence, DateTimeOffset TimestampUtc, long ElapsedMs,
    string Type, string Stage, JsonElement Data, string? LogWriteError = null);

public sealed class EventWriter(string logsDirectory, string runId, string source, int sessionIndex = 0, string? fallbackRoot = null)
{
    private readonly object gate = new();
    private readonly Stopwatch elapsed = Stopwatch.StartNew();
    private long sequence;
    public string PrimaryPath => Path.Combine(logsDirectory, source + ".events.jsonl");
    public string FallbackPath => Path.Combine(fallbackRoot ?? Contract.LocalLogs, runId, source + ".events.jsonl");
    public void Write(string type, string stage, object? data = null) { WriteConfirmed(type, stage, data); }
    public bool WriteConfirmed(string type, string stage, object? data = null)
    {
        lock (gate)
        {
            var record = new DiagnosticEvent(Contract.SchemaVersion, Contract.BuildId, runId, sessionIndex,
                source, Environment.ProcessId, ++sequence, DateTimeOffset.UtcNow, elapsed.ElapsedMilliseconds,
                type, stage, JsonSerializer.SerializeToElement(data ?? new { }, Contract.Json));
            try { Append(PrimaryPath, record); return true; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                record = record with { LogWriteError = ex.ToString() };
                try { Append(FallbackPath, record); }
                catch (Exception fallbackError) when (fallbackError is IOException or UnauthorizedAccessException)
                {
                    var emergency = Path.Combine(Path.GetTempPath(), "RevitBatch", runId, source + ".events.jsonl");
                    try { Append(emergency, record); }
                    catch (Exception finalError) when (finalError is IOException or UnauthorizedAccessException) { Console.Error.WriteLine(finalError); }
                    Console.Error.WriteLine($"Отказ записи журнала: {fallbackError.Message}. Аварийный путь: {emergency}");
                }
                return false;
            }
        }
    }
    private static void Append(string path, DiagnosticEvent record)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var f = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(record, Contract.Json) + "\n");
        f.Write(bytes);
        f.Flush(true);
    }
}

public sealed record EventReadResult(List<DiagnosticEvent> Events, List<string> Issues);

public static class EventReader
{
    public static EventReadResult Read(string path)
    {
        List<DiagnosticEvent> events = [];
        List<string> issues = [];
        // Snapshot only the bytes present at open; a writer may still be appending.
        using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var length = f.Length;
        using var memory = new MemoryStream();
        var buffer = new byte[8192];
        for (long left = length; left > 0;)
        {
            var count = f.Read(buffer, 0, (int)Math.Min(left, buffer.Length));
            if (count == 0) break;
            memory.Write(buffer, 0, count); left -= count;
        }
        var text = Encoding.UTF8.GetString(memory.ToArray());
        var lines = text.Split('\n');
        if (lines[^1].Length != 0) issues.Add($"{path}: последняя строка оборвана или ещё записывается; не учитывается.");
        for (var i = 0; i < lines.Length - 1; i++)
        {
            try
            {
                var e = JsonSerializer.Deserialize<DiagnosticEvent>(lines[i].TrimStart('\uFEFF'), Contract.Json) ?? throw new JsonException("null event");
                if (e.SchemaVersion != Contract.SchemaVersion || string.IsNullOrEmpty(e.RunId) || string.IsNullOrEmpty(e.Type) || e.Sequence <= 0 || e.Data.ValueKind == JsonValueKind.Undefined) throw new JsonException("Несовместимое или неполное событие");
                events.Add(e);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException) { issues.Add($"{path}, строка {i + 1}: {ex.Message}"); }
        }
        return new(events, issues);
    }
}
