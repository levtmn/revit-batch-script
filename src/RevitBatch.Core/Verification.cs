using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RevitBatch.Core;

public sealed record VerificationTarget(string RunDirectory, string RunId, string SourcePath, string OutputPath,
    bool Audit, bool OpenAllWorksets, string RevitUser, DateTimeOffset FinishedUtc, string Sha256)
{
    public BatchReopenTarget? Batch { get; init; }

    public static VerificationTarget FromBatch(BatchReopenTarget batch, int sessionIndex, int modelIndex)
    {
        batch.Validate();
        if (batch.Mode != "detach") throw new InvalidDataException("Для сравнения содержимого нужен результат отсоединения.");
        var model = batch.Models.Single(m => m.SessionIndex == sessionIndex && m.ModelIndex == modelIndex);
        return new(batch.RunDirectory, batch.RunId, model.SourcePath, model.OutputPath, batch.Audit, batch.OpenAllWorksets,
            batch.RevitUser, DateTimeOffset.MinValue, model.Sha256) { Batch = batch };
    }

    public static VerificationTarget Load(string directory, bool fingerprint = true)
    {
        directory = Path.GetFullPath(directory.Trim().Trim('"'));
        var logs = Path.Combine(directory, "_logs");
        using var plan = JsonDocument.Parse(File.ReadAllText(Path.Combine(logs, "run-plan.json")));
        var p = plan.RootElement;
        var id = p.GetProperty("runId").GetString()!;
        if (!Guid.TryParseExact(id, "N", out _) || p.GetProperty("mode").GetString() != "detach") throw new InvalidDataException("Требуется папка успешного Probe в режиме detach.");
        var result = Contract.ReadJson<SessionResult>(Path.Combine(logs, "session-1.result.json"));
        if (result.RunId != id || result.SessionIndex != 1 || result.Outcome != "savedVerified" || result.Error != null || result.OutputPath == null)
            throw new InvalidDataException("В папке нет подтверждённого успешного detached-результата.");
        if (!Path.IsPathFullyQualified(result.OutputPath)) throw new InvalidDataException("Путь RVT результата должен быть абсолютным.");
        var path = Path.GetFullPath(result.OutputPath);
        if (!SamePath(Path.GetDirectoryName(path)!, directory) || path.StartsWith(@"\\") || path.StartsWith("//") || !path.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
            throw new InvalidDataException("Локальный RVT результата отсутствует или находится вне папки задания.");
        var source = RsnPath.Parse(p.GetProperty("source").GetString()!).Normalized;
        var events = EventReader.Read(Path.Combine(logs, "session-1.events.jsonl"));
        var ready = events.Events.LastOrDefault(e => e.RunId == id && e.Type == "ready");
        var user = ready?.Data.GetProperty("username").GetString();
        if (string.IsNullOrWhiteSpace(user)) throw new InvalidDataException("В исходном задании не записано имя пользователя Revit.");
        return new(directory, id, source, path, p.GetProperty("audit").GetBoolean(), p.GetProperty("openAllWorksets").GetBoolean(), user, result.FinishedUtc, fingerprint ? Contract.Hash(path) : "");
    }

    public static VerificationTarget? FindLatest(string historyRoot)
    {
        if (!Directory.Exists(historyRoot)) return null;
        List<VerificationTarget> found = [];
        foreach (var directory in Directory.EnumerateDirectories(historyRoot))
        {
            try
            {
                var logs = Path.Combine(directory, "_logs");
                var pointer = Path.Combine(logs, "run-location.json");
                var target = directory;
                if (File.Exists(pointer))
                {
                    var location = Contract.ReadJson<RunLocation>(pointer);
                    using var initial = JsonDocument.Parse(File.ReadAllText(Path.Combine(logs, "run-plan.json")));
                    if (initial.RootElement.GetProperty("runId").GetString() != location.RunId) continue;
                    target = location.RunDirectory;
                    var candidate = Load(target, false);
                    if (candidate.RunId == location.RunId) found.Add(candidate);
                }
                else found.Add(Load(target, false));
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException or FormatException) { }
        }
        return found.OrderByDescending(x => x.FinishedUtc).FirstOrDefault();
    }

    public void Validate()
    {
        if (Batch != null)
        {
            Batch.Validate();
            var selected = Batch.Models.Where(m => SamePath(m.OutputPath, OutputPath)).ToArray();
            if (Batch.Mode != "detach" || selected.Length != 1 || Batch.RunId != RunId || !SamePath(Batch.RunDirectory, RunDirectory) ||
                Batch.RevitUser != RevitUser || Batch.Audit != Audit || Batch.OpenAllWorksets != OpenAllWorksets ||
                selected[0].SourcePath != SourcePath || selected[0].Sha256 != Sha256 || FinishedUtc != DateTimeOffset.MinValue)
                throw new InvalidDataException("Результат не соответствует выбранному пакетному заданию.");
            return;
        }
        var current = Load(RunDirectory, false);
        if (current.RunId != RunId || current.SourcePath != SourcePath || !SamePath(current.OutputPath, OutputPath) || current.Audit != Audit || current.OpenAllWorksets != OpenAllWorksets || current.RevitUser != RevitUser)
            throw new InvalidDataException("Данные исходного Probe изменились после выбора.");
        if (Sha256.Length != 64 || !Sha256.All(Uri.IsHexDigit) || Contract.Hash(OutputPath) != Sha256)
            throw new InvalidDataException("RVT изменился после выбора; проверка остановлена.");
    }

    public static bool SamePath(string a, string b) => string.Equals(Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
}

public sealed record ContentFingerprint(long Count, string Sha256)
{
    public static ContentFingerprint Create(IEnumerable<string> uniqueIds)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long count = 0;
        Span<byte> length = stackalloc byte[4];
        foreach (var id in uniqueIds.Order(StringComparer.Ordinal))
        {
            var bytes = Encoding.UTF8.GetBytes(id);
            BinaryPrimitives.WriteInt32LittleEndian(length, bytes.Length);
            hash.AppendData(length); hash.AppendData(bytes); count++;
        }
        return new(count, Convert.ToHexString(hash.GetHashAndReset()));
    }
}

public sealed record WorksetSnapshot(int Id, string Name, bool IsOpen, string Owner, bool IsEditable, ContentFingerprint? Content);
public sealed record ModelSnapshot(string Role, string PathName, bool IsWorkshared, bool IsDetached, bool IsModified, string? CentralPath, WorksetSnapshot[] Worksets);
public sealed record WorksetElements(int Id, string[] UniqueIds);
public sealed record ModelInventory(ModelSnapshot Snapshot, WorksetElements[] Elements);
public sealed record WorksetComparison(int Id, string? SourceName, string? ResultName, long? SourceCount, long? ResultCount,
    bool Matches, string[] MissingUniqueIdSample, string[] AddedUniqueIdSample);
public sealed record VerificationComparison(bool Passed, string[] Issues, WorksetComparison[] Worksets)
{
    public static VerificationComparison Compare(ModelInventory source, ModelSnapshot controlled, ModelInventory result, bool openAll, string outputPath, bool fileUnchanged)
    {
        List<string> issues = [];
        if (!fileUnchanged) issues.Add("Файл результата изменился во время проверки; сравнение не подтверждено.");
        if (!source.Snapshot.IsWorkshared || !source.Snapshot.IsDetached) issues.Add("Исходная модель не открыта как временная отсоединённая модель с рабочими наборами.");
        foreach (var snapshot in new[] { controlled, result.Snapshot })
        {
            if (!snapshot.IsWorkshared || snapshot.IsDetached || snapshot.CentralPath == null || !VerificationTarget.SamePath(snapshot.CentralPath, outputPath))
                issues.Add(snapshot.Role + ": независимый центральный путь не подтверждён.");
            if (snapshot.Worksets.Any(w => !string.IsNullOrEmpty(w.Owner) || w.IsEditable)) issues.Add(snapshot.Role + ": найдены владельцы или редактируемые пользовательские наборы.");
        }
        if (controlled.Worksets.Any(w => w.IsOpen != openAll)) issues.Add("Состояние наборов при контрольном открытии не соответствует заданному.");
        if (source.Snapshot.Worksets.Any(w => !w.IsOpen) || result.Snapshot.Worksets.Any(w => !w.IsOpen)) issues.Add("Для сравнения содержимого должны быть открыты все пользовательские наборы.");
        if (source.Snapshot.Worksets.Length == 0 || source.Snapshot.Worksets.Sum(w => w.Content?.Count ?? 0) == 0) issues.Add("В исходных пользовательских наборах нет элементов; проверка сохранности неинформативна.");
        var original = source.Snapshot.Worksets.ToDictionary(w => w.Id);
        var saved = result.Snapshot.Worksets.ToDictionary(w => w.Id);
        List<WorksetComparison> comparisons = [];
        foreach (var id in original.Keys.Union(saved.Keys).Order())
        {
            original.TryGetValue(id, out var a); saved.TryGetValue(id, out var b);
            var matches = a != null && b != null && a.Name == b.Name && a.Content != null && a.Content == b.Content;
            var aIds = source.Elements.FirstOrDefault(w => w.Id == id)?.UniqueIds ?? [];
            var bIds = result.Elements.FirstOrDefault(w => w.Id == id)?.UniqueIds ?? [];
            comparisons.Add(new(id, a?.Name, b?.Name, a?.Content?.Count, b?.Content?.Count, matches,
                matches ? [] : aIds.Except(bIds, StringComparer.Ordinal).Take(20).ToArray(), matches ? [] : bIds.Except(aIds, StringComparer.Ordinal).Take(20).ToArray()));
            if (!matches) issues.Add($"Набор {id}: различаются структура, количество или UniqueId элементов.");
        }
        if (!controlled.Worksets.Select(w => (w.Id, w.Name)).OrderBy(w => w.Id).SequenceEqual(result.Snapshot.Worksets.Select(w => (w.Id, w.Name)).OrderBy(w => w.Id)))
            issues.Add("Структура наборов изменилась между контрольным открытием и полной загрузкой.");
        return new(issues.Count == 0, issues.ToArray(), comparisons.ToArray());
    }
}
