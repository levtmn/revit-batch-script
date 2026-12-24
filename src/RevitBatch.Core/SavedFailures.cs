using System.Text.Json;
using System.Text;
using System.Security.Cryptography;

namespace RevitBatch.Core;

public sealed record SavedFailureFile(string Name, string Sha256, string RedactedBase64, string RedactedSha256);
public sealed record SavedFailureModel(int Index, string SourcePath, string OutputPath, long Length, string Sha256,
    long[] DeletedDimensions, long[] RetainedDimensions, long[] RetainedLinks, WorksetSnapshot[] Worksets);
public sealed record SavedFailureTarget(string RunDirectory, string RunId, string BuildId, string RevitUser,
    DateTimeOffset FinishedUtc, SavedFailureModel[] Models, SavedFailureFile[] Evidence)
{
    // Explicit compatibility for reading .27 evidence only. All execution contracts still require the current build.
    public const string SourceBuild = "0.1.0+984b55ff58f9.984b55ff58f9fd0ed8cfec6156eba563fdfc087b";
    public static SavedFailureTarget Load(string directory)
    {
        directory = Path.GetFullPath(directory);
        if (directory.StartsWith(@"\\") || directory.StartsWith("//")) throw new InvalidDataException("Требуется локальная папка результатов .27.");
        var logs = Path.Combine(directory, "_logs");
        var plan = ParallelProbePlan.LoadBuild(directory, SourceBuild);
        if (plan.JobOperation != BatchFailures.Operation || plan.SessionCount != 1 || plan.Batch!.Mode != "detach" || plan.Batch.Audit || !plan.Batch.OpenAllWorksets ||
            !plan.Sources(1).SequenceEqual(new[] { DimensionResolution.Source, "RSN://revit/Test/Test_S2_R25.rvt" }))
            throw new InvalidDataException("Требуется успешный опыт .27: Test_ALL, затем Test_S2; отсоединение, Audit: Нет, все наборы.");
        var review = ParallelProbeReview.EvaluateBuild(directory, SourceBuild);
        if (!review.Passed) throw new InvalidDataException("Исходное задание .27 не подтверждено: " + string.Join("; ", review.Issues.Concat(review.Sessions.SelectMany(s => s.Issues))));
        var manifest = Contract.ReadJson<SessionManifest>(Path.Combine(logs, "session-1.manifest.json"));
        if (manifest.SchemaVersion != Contract.SchemaVersion || manifest.BuildId != plan.BuildId || manifest.RunId != plan.RunId || manifest.SessionIndex != 1 || manifest.Operation != plan.JobOperation ||
            !VerificationTarget.SamePath(manifest.RunDirectory, directory) || manifest.SourcePath != plan.Sources(1)[0] || !manifest.SequenceSources.SequenceEqual(plan.Sources(1)) ||
            manifest.Mode != "detach" || manifest.Audit || !manifest.OpenAllWorksets || manifest.Verification != null || manifest.SavedFailures != null || manifest.BatchReopen != null ||
            manifest.DialogRules != plan.DialogRules || manifest.DimensionRules != plan.DimensionRules || manifest.CoordinationRules != plan.CoordinationRules ||
            manifest.RuleRemovalSource != null || manifest.ParallelRules || manifest.SaveFailureModelIndex != null || manifest.Token.Length != 64 || manifest.Token.Any(c => !Uri.IsHexDigit(c)))
            throw new InvalidDataException("Манифест исходного задания не соответствует подтверждённому плану .27.");
        var events = ParallelProbeReview.ReadEvents(directory, plan.RunId, "session-1", SourceBuild);
        var models = BatchLocal.Models(plan, 1, review.Sessions.Single().RevitUser);
        var targets = models.Select(m =>
        {
            var post = events.Single(e => e.Type == "batchFailurePostcondition" && e.Stage == "afterSave" && e.Data.GetProperty("modelIndex").GetInt32() == m.Index).Data;
            var actions = post.GetProperty("dimensionActions").EnumerateArray().ToArray();
            long[] DimensionIds(string resolution) => actions.Where(a => a.GetProperty("resolution").GetString() == resolution)
                .SelectMany(a => a.GetProperty("elements").EnumerateArray().Select(e => e.GetProperty("id").GetInt64())).Distinct().Order().ToArray();
            var links = post.GetProperty("coordinationElements").EnumerateArray().Select(e => e.GetProperty("id").GetInt64()).Distinct().Order().ToArray();
            var snapshot = events.Single(e => e.Type == "documentSnapshot" && e.Stage == (events.Any(x => x.Type == "documentSnapshot" && x.Stage == "afterRelinquish" && x.Data.GetProperty("modelIndex").GetInt32() == m.Index) ? "afterRelinquish" : "afterSave") && e.Data.GetProperty("modelIndex").GetInt32() == m.Index).Data;
            var path = Path.Combine(directory, m.OutputFileName);
            if (!VerificationTarget.SamePath(Path.GetDirectoryName(path)!, directory) || !File.Exists(path)) throw new InvalidDataException("Нет сохранённого RVT: " + path);
            var length = new FileInfo(path).Length;
            var savedLength = events.Single(e => e.Type == "modelVerified" && e.Data.GetProperty("modelIndex").GetInt32() == m.Index).Data.GetProperty("length").GetInt64();
            if (length <= 0 || length != savedLength || links.Length == 0) throw new InvalidDataException("Размер RVT изменился или нет проверенных элементов связи.");
            return new SavedFailureModel(m.Index, m.SourcePath, path, length, Contract.Hash(path), DimensionIds("DeleteElements"), DimensionIds("DetachElements"), links,
                snapshot.GetProperty("worksets").Deserialize<WorksetSnapshot[]>(Contract.Json)!);
        }).ToArray();
        if (targets[0].DeletedDimensions.Length == 0) throw new InvalidDataException("Нет доказанного удаления размера в первой модели .27.");
        string[] names = ["run-plan.json", "parallel-plan.json", "dialog-rules.snapshot.json", "dimension-rule.snapshot.json", "coordination-rule.snapshot.json", "parallel-monitor.events.jsonl",
            "session-1.manifest.json", "session-1.pid.json", "session-1.claim.json", "session-1.result.json", "session-1.sequence-progress.json", "session-1.events.jsonl"];
        var evidence = names.Select(name =>
        {
            var path = Path.Combine(logs, name);
            var text = name.EndsWith(".jsonl", StringComparison.Ordinal) ? string.Join("\n", File.ReadAllLines(path).Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => ReportExporter.Redact(l, false))) + "\n" : ReportExporter.Redact(File.ReadAllText(path), false);
            var redacted = Encoding.UTF8.GetBytes(text);
            return new SavedFailureFile(name, Contract.Hash(path), Convert.ToBase64String(redacted), Convert.ToHexString(SHA256.HashData(redacted)));
        }).ToArray();
        return new(directory, plan.RunId, plan.BuildId, review.Sessions.Single().RevitUser!, review.Sessions.Single().FinishedUtc!.Value, targets, evidence);
    }
    public void Validate()
    {
        // Recompute expectations from primary evidence; a serialized target is never trusted on its own.
        var current = Load(RunDirectory);
        if (JsonSerializer.Serialize(current, Contract.Json) != JsonSerializer.Serialize(this, Contract.Json))
            throw new InvalidDataException("Исходные доказательства или сохранённые RVT изменились после выбора задания.");
    }
    public static SavedFailureTarget? FindLatest(string historyRoot)
    {
        if (!Directory.Exists(historyRoot)) return null;
        var found = new List<SavedFailureTarget>();
        foreach (var dir in Directory.EnumerateDirectories(historyRoot))
        {
            try
            {
                var location = Contract.ReadJson<RunLocation>(Path.Combine(dir, "_logs", "run-location.json"));
                var initial = Contract.ReadJson<JsonElement>(Path.Combine(dir, "_logs", "run-plan.json"));
                if (initial.GetProperty("runId").GetString() != location.RunId) continue;
                var target = Load(location.RunDirectory);
                if (target.RunId == location.RunId) found.Add(target);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException or KeyNotFoundException or FormatException) { }
        }
        return found.OrderByDescending(t => t.FinishedUtc).FirstOrDefault();
    }
}

public sealed record SavedElementState(long Id, bool Exists, string? Kind, string? UniqueId);
public sealed record SavedFailureSnapshot(int ModelIndex, string OutputPath, bool IsWorkshared, bool IsDetached, bool IsModified, bool IsReadOnly,
    string CentralPath, WorksetSnapshot[] Worksets, SavedElementState[] Elements, Guid[] RemainingKnownWarnings);
public sealed record SavedFailureReview(bool Passed, string[] Issues, int ModelsChecked);

public static class SavedFailures
{
    public const string Operation = "verify-saved-failures";
    public static void CheckSnapshot(SavedFailureModel expected, SavedFailureSnapshot actual)
    {
        if (actual.ModelIndex != expected.Index || !VerificationTarget.SamePath(actual.OutputPath, expected.OutputPath) ||
            !VerificationTarget.SamePath(actual.CentralPath, expected.OutputPath) || !actual.IsWorkshared || actual.IsDetached || actual.IsReadOnly || actual.IsModified ||
            actual.RemainingKnownWarnings.Length != 0) throw new InvalidDataException("Не подтверждено состояние повторно открытой центральной модели.");
        if (actual.Worksets.Length == 0 || actual.Worksets.Length != expected.Worksets.Length || actual.Worksets.Select(w => w.Id).Distinct().Count() != actual.Worksets.Length ||
            actual.Worksets.Any(w => !expected.Worksets.Any(x => x.Id == w.Id && x.Name == w.Name) || !w.IsOpen || !string.IsNullOrEmpty(w.Owner) || w.IsEditable))
            throw new InvalidDataException("Структура, загрузка или владение рабочими наборами изменились.");
        var ids = expected.DeletedDimensions.Concat(expected.RetainedDimensions).Concat(expected.RetainedLinks).Distinct().Order().ToArray();
        if (!actual.Elements.Select(e => e.Id).Order().SequenceEqual(ids) || actual.Elements.Any(e =>
            expected.DeletedDimensions.Contains(e.Id) ? e.Exists || e.Kind != null || e.UniqueId != null :
            !e.Exists || string.IsNullOrWhiteSpace(e.UniqueId) || e.Kind != (expected.RetainedLinks.Contains(e.Id) ? "RevitLinkInstance" : "Dimension")))
            throw new InvalidDataException("Удалённый размер появился снова или ожидаемый элемент/его тип не подтверждён.");
    }
    public static SavedFailureReview Review(string directory)
    {
        var count = 0;
        try
        {
            var logs = Path.Combine(directory, "_logs");
            var manifest = Contract.ReadJson<SessionManifest>(Path.Combine(logs, "session-1.manifest.json"));
            if (manifest.Operation != Operation) throw new InvalidDataException("Другая операция проверки.");
            manifest.Validate(manifest.Token, Contract.BuildId, Path.Combine(logs, "session-1.manifest.json"));
            if (!VerificationTarget.SamePath(directory, manifest.RunDirectory)) throw new InvalidDataException("Чужая папка проверки.");
            var target = manifest.SavedFailures!;
            var root = Contract.ReadJson<JsonElement>(Path.Combine(logs, "run-plan.json"));
            if (root.GetProperty("runId").GetString() != manifest.RunId || root.GetProperty("buildId").GetString() != manifest.BuildId || root.GetProperty("operation").GetString() != Operation ||
                !VerificationTarget.SamePath(root.GetProperty("runDirectory").GetString()!, directory) || root.GetProperty("source").GetString() != manifest.SourcePath || root.GetProperty("mode").GetString() != "detach" || root.GetProperty("audit").GetBoolean() || !root.GetProperty("openAllWorksets").GetBoolean() ||
                root.GetProperty("savedFailures").GetRawText() != JsonSerializer.SerializeToElement(target, Contract.Json).GetRawText())
                throw new InvalidDataException("Цель проверки не связана с корневым планом.");
            var events = ParallelProbeReview.Events(directory, manifest.RunId, "session-1");
            var identity = Contract.ReadJson<ProcessIdentity>(Path.Combine(logs, "session-1.pid.json"));
            var claim = Contract.ReadJson<SessionClaim>(Path.Combine(logs, "session-1.claim.json"));
            var bootstrap = events.Single(e => e.Type == "bootstrapValidated");
            var ready = events.Single(e => e.Type == "ready");
            if (claim != new SessionClaim(manifest.RunId, 1, manifest.BuildId, identity.Pid, identity.StartedUtc) || identity.Pid <= 0 ||
                events.Any(e => e.Pid != identity.Pid || e.SessionIndex != 1 || e.SchemaVersion != Contract.SchemaVersion) || bootstrap.Sequence >= ready.Sequence ||
                bootstrap.Data.GetProperty("pid").GetInt32() != identity.Pid || bootstrap.Data.GetProperty("processStart").GetDateTimeOffset() != identity.StartedUtc ||
                bootstrap.Data.GetProperty("fileVersion").GetString() != Contract.RevitVersion || ready.Data.GetProperty("versionBuild").GetString() != Contract.RevitVersion ||
                ready.Data.GetProperty("buildId").GetString() != manifest.BuildId || ready.Data.GetProperty("pid").GetInt32() != identity.Pid || ready.Data.GetProperty("username").GetString() != target.RevitUser ||
                !Path.IsPathFullyQualified(ready.Data.GetProperty("journalPath").GetString()!)) throw new InvalidDataException("Нет точной привязки процесса/старта/имени/версии.");
            if (events.Zip(events.Skip(1)).Any(p => p.First.TimestampUtc > p.Second.TimestampUtc || p.First.ElapsedMs > p.Second.ElapsedMs) ||
                events.Any(e => e.Type.Contains("Failed", StringComparison.OrdinalIgnoreCase) || e.Type.Contains("Action", StringComparison.Ordinal) || e.Type is "failureObserved" or "savedUnexpectedFailure" or "observerFailed" or "modelVerified" or "options" || e.Type.StartsWith("sequence", StringComparison.Ordinal) || e.Type.StartsWith("dimension", StringComparison.Ordinal) || e.Type.StartsWith("coordination", StringComparison.Ordinal)))
                throw new InvalidDataException("Есть ошибка, неизвестное сообщение или автоматическое действие при проверке.");
            var options = events.Single(e => e.Type == "savedVerificationStarted");
            if (options.Sequence <= ready.Sequence || options.Data.GetProperty("documentsBefore").GetInt32() != 0 || options.Data.GetProperty("sourceRunId").GetString() != target.RunId ||
                options.Data.GetProperty("saveOrSynchronize").GetBoolean() || options.Data.GetProperty("automaticResponses").GetBoolean() || !options.Data.GetProperty("allWorksets").GetBoolean() || options.Data.GetProperty("audit").GetBoolean() || options.Data.GetProperty("storedUiDefaultTested").GetBoolean()) throw new InvalidDataException("Не подтверждены начальные условия проверки.");
            long previous = options.Sequence;
            foreach (var model in target.Models)
            {
                DiagnosticEvent One(string type) => events.Single(e => e.Type == type && e.Data.GetProperty("modelIndex").GetInt32() == model.Index);
                var before = One("savedFileBefore"); var snapshot = One("savedReopenSnapshot"); var after = One("savedFileAfter");
                var openStart = Api("apiStarting", "OpenDocumentFile"); var openEnd = Api("apiReturned", "OpenDocumentFile");
                var closeStart = Api("apiStarting", "CloseWithoutSaving"); var closeEnd = Api("apiReturned", "CloseWithoutSaving");
                DiagnosticEvent Api(string type, string name) => events.Single(e => e.Type == type && e.Stage == $"Saved.{model.Index}.{name}");
                if (!(previous < before.Sequence && before.Sequence < openStart.Sequence && openStart.Sequence < openEnd.Sequence && openEnd.Sequence < snapshot.Sequence && snapshot.Sequence < closeStart.Sequence &&
                    closeStart.Sequence < closeEnd.Sequence && closeEnd.Sequence < after.Sequence)) throw new InvalidDataException("Нарушены пары открытия, чтения и закрытия без сохранения.");
                foreach (var file in new[] { before, after })
                    if (!VerificationTarget.SamePath(file.Data.GetProperty("outputPath").GetString()!, model.OutputPath) || file.Data.GetProperty("length").GetInt64() != model.Length || file.Data.GetProperty("sha256").GetString() != model.Sha256)
                        throw new InvalidDataException("Байты RVT изменились при повторном открытии.");
                foreach (var api in new[] { openStart, openEnd, closeStart, closeEnd })
                    if (api.Data.GetProperty("modelIndex").GetInt32() != model.Index || api.Data.GetProperty("sourcePath").GetString() != model.SourcePath || !VerificationTarget.SamePath(api.Data.GetProperty("outputPath").GetString()!, model.OutputPath))
                        throw new InvalidDataException("Пара API относится к другой модели.");
                CheckSnapshot(model, snapshot.Data.Deserialize<SavedFailureSnapshot>(Contract.Json)!);
                foreach (var wait in events.Where(e => e.Type == "awaitingUser" && e.Data.GetProperty("modelIndex").GetInt32() == model.Index))
                    if (wait.Data.GetProperty("dialogId").GetString() != "TaskDialog_Unresolved_References" || !(openStart.Sequence < wait.Sequence && wait.Sequence < openEnd.Sequence))
                        throw new InvalidDataException("Неизвестное окно или диалог вне открытия.");
                foreach (var linked in events.Where(e => e.Type == "savedLinkedFailureSkipped" && e.Data.GetProperty("modelIndex").GetInt32() == model.Index))
                    if (!(openStart.Sequence < linked.Sequence && linked.Sequence < openEnd.Sequence) || !linked.Data.GetProperty("linked").GetBoolean() || linked.Data.GetProperty("action").GetString() != "manual" ||
                        !VerificationTarget.SamePath(linked.Data.GetProperty("outputPath").GetString()!, model.OutputPath)) throw new InvalidDataException("Чужое или позднее сообщение связанной модели.");
                previous = after.Sequence; count++;
            }
            var finished = events.Single(e => e.Type == "savedVerificationCompleted");
            var result = Contract.ReadJson<SessionResult>(Path.Combine(logs, "session-1.result.json"));
            if (finished.Sequence <= previous || finished.Data.GetProperty("documentsAfter").GetInt32() != 0 || result.RunId != manifest.RunId || result.SessionIndex != 1 || result.Outcome != "savedFailuresVerified" ||
                result.OutputPath != null || result.Error != null || result.FinishedUtc < finished.TimestampUtc || finished.Data.GetProperty("modelsChecked").GetInt32() != target.Models.Length ||
                events.Count(e => e.Type is "apiStarting" or "apiReturned") != target.Models.Length * 4 ||
                events.Count(e => e.Type is "savedFileBefore" or "savedFileAfter" or "savedReopenSnapshot") != target.Models.Length * 3 ||
                events.Any(e => e.Type is "awaitingUser" or "savedLinkedFailureSkipped" && (!e.Data.TryGetProperty("modelIndex", out var i) || i.ValueKind != JsonValueKind.Number || !target.Models.Any(m => m.Index == i.GetInt32()))))
                throw new InvalidDataException("Нет полного завершения или есть лишние/чужие операции.");
            return new(true, [], count);
        }
        catch (Exception ex) { return new(false, [ex.Message], count); }
    }
}
