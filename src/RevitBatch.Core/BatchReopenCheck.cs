using System.Text.Json;

namespace RevitBatch.Core;

public sealed record BatchReopenSnapshot(int SourceSessionIndex, int ModelIndex, string PathName, string CentralPath,
    bool IsWorkshared, bool IsDetached, bool IsModified, bool IsReadOnly, int MainDocuments,
    bool IsActiveDocument, WorksetSnapshot[] Worksets, long LengthAfter, string Sha256After);

public static class BatchReopenCheck
{
    public const string Operation = "verify-batch-reopen";
    // Validates a snapshot from an owned, background reopen with explicitly selected worksets.
    // It does not prove the RVT's stored UI default, geometry, or a native Revit execution.
    public static void Check(BatchReopenTarget target, BatchReopenModel model, BatchReopenSnapshot snapshot)
    {
        if (target.Models.Count(m => m.SessionIndex == model.SessionIndex && m.ModelIndex == model.ModelIndex && m == model) != 1 ||
            snapshot.SourceSessionIndex != model.SessionIndex || snapshot.ModelIndex != model.ModelIndex ||
            !VerificationTarget.SamePath(snapshot.PathName, model.OutputPath) || !snapshot.IsWorkshared || snapshot.IsDetached ||
            snapshot.IsModified || snapshot.IsReadOnly || snapshot.MainDocuments != 1 || snapshot.IsActiveDocument ||
            snapshot.LengthAfter != model.Length || snapshot.Sha256After != model.Sha256)
            throw new InvalidDataException("Повторное открытие не соответствует выбранному файлу, состоянию документа или хешу.");
        var centralMatches = target.Mode == "detach"
            ? VerificationTarget.SamePath(snapshot.CentralPath, model.OutputPath)
            : target.Mode == "local" && string.Equals(RsnPath.Parse(snapshot.CentralPath).Normalized, model.SourcePath, StringComparison.OrdinalIgnoreCase);
        if (!centralMatches) throw new InvalidDataException("Центральная модель повторно открытого файла не соответствует заданию.");
        if (snapshot.Worksets.Length != model.Worksets.Length || snapshot.Worksets.Select(w => w.Id).Distinct().Count() != snapshot.Worksets.Length ||
            snapshot.Worksets.Any(w => !model.Worksets.Any(m => m.Id == w.Id && m.Name == w.Name) || w.IsOpen != target.OpenAllWorksets ||
                target.Mode == "detach" && (!string.IsNullOrEmpty(w.Owner) || w.IsEditable)))
            throw new InvalidDataException("Рабочие наборы повторно открытой модели не соответствуют заданию.");
    }

    public static BatchReopenReview Review(string directory)
    {
        var issues = new List<string>(); var checkedModels = 0;
        try
        {
            var logs = Path.Combine(directory, "_logs");
            var manifest = Contract.ReadJson<SessionManifest>(Path.Combine(logs, "session-1.manifest.json"));
            manifest.Validate(manifest.Token, Contract.BuildId, Path.Combine(logs, "session-1.manifest.json"));
            var target = manifest.BatchReopen ?? throw new InvalidDataException("Нет выбранного пакетного задания.");
            if (manifest.Operation != Operation || !VerificationTarget.SamePath(directory, manifest.RunDirectory)) throw new InvalidDataException("Другая операция или папка проверки.");
            var plan = Contract.ReadJson<JsonElement>(Path.Combine(logs, "run-plan.json"));
            if (plan.GetProperty("runId").GetString() != manifest.RunId || plan.GetProperty("buildId").GetString() != manifest.BuildId ||
                plan.GetProperty("operation").GetString() != Operation || !VerificationTarget.SamePath(plan.GetProperty("runDirectory").GetString()!, directory) ||
                plan.GetProperty("batchReopen").GetRawText() != JsonSerializer.SerializeToElement(target, Contract.Json).GetRawText())
                throw new InvalidDataException("План не связан с выбранным пакетным заданием.");
            var launcher = ParallelProbeReview.Events(directory, manifest.RunId, "launcher");
            if (launcher.Count(e => e.Type == "launcherStarting" && e.Data.GetProperty("command").GetString() == "--verify-batch-reopen") != 1)
                throw new InvalidDataException("Не подтверждена команда проверки.");
            var selected = launcher.Single(e => e.Type == "batchReopenSelected");
            if (selected.Data.GetProperty("runId").GetString() != target.RunId ||
                !VerificationTarget.SamePath(selected.Data.GetProperty("runDirectory").GetString()!, target.RunDirectory) ||
                selected.Data.GetProperty("models").GetRawText() != JsonSerializer.SerializeToElement(target.Models.Select(m => new { m.SessionIndex, m.ModelIndex, m.OutputPath, m.Sha256 }), Contract.Json).GetRawText())
                throw new InvalidDataException("Выбранное пакетное задание не соответствует манифесту.");
            var events = ParallelProbeReview.Events(directory, manifest.RunId, "session-1");
            DiagnosticEvent One(string type) => events.Single(e => e.Type == type);
            var identity = Contract.ReadJson<ProcessIdentity>(Path.Combine(logs, "session-1.pid.json"));
            var claim = Contract.ReadJson<SessionClaim>(Path.Combine(logs, "session-1.claim.json"));
            var boot = One("bootstrapValidated"); var initialized = One("applicationInitialized"); var ready = One("ready"); var start = One("batchReopenStarted");
            if (identity.Pid <= 0 || claim != new SessionClaim(manifest.RunId, 1, manifest.BuildId, identity.Pid, identity.StartedUtc) ||
                events.Any(e => e.Pid != identity.Pid || e.SessionIndex != 1 || e.SchemaVersion != Contract.SchemaVersion) ||
                boot.Data.GetProperty("pid").GetInt32() != identity.Pid || boot.Data.GetProperty("processStart").GetDateTimeOffset() != identity.StartedUtc || boot.Data.GetProperty("fileVersion").GetString() != Contract.RevitVersion ||
                ready.Data.GetProperty("pid").GetInt32() != identity.Pid || ready.Data.GetProperty("versionBuild").GetString() != Contract.RevitVersion ||
                ready.Data.GetProperty("username").GetString() != target.RevitUser || ready.Data.GetProperty("buildId").GetString() != manifest.BuildId ||
                !Path.IsPathFullyQualified(ready.Data.GetProperty("journalPath").GetString()!) ||
                events.Zip(events.Skip(1)).Any(x => x.First.TimestampUtc > x.Second.TimestampUtc || x.First.ElapsedMs > x.Second.ElapsedMs))
                throw new InvalidDataException("Не подтверждена идентичность процесса, пользователя или времени.");
            string[] known = ["bootstrapValidated", "applicationInitialized", "externalEventRaised", "ready", "batchReopenStarted", "batchReopenFileBefore", "apiStarting", "apiReturned", "batchReopenDocumentObserved", "batchReopenFileAfter", "batchReopenSnapshot", "batchReopenCompleted", "awaitingUser"];
            var callbacks = events.Where(e => e.Type == "externalEventRaised").ToArray();
            if (events.Any(e => !known.Contains(e.Type)) || !(boot.Sequence < initialized.Sequence && initialized.Sequence < ready.Sequence && ready.Sequence < start.Sequence) ||
                callbacks.Length != 1 || callbacks[0].Sequence <= initialized.Sequence || callbacks[0].Sequence >= ready.Sequence || callbacks[0].Data.GetProperty("result").GetString() != "Accepted" ||
                start.Data.GetProperty("sourceRunId").GetString() != target.RunId || start.Data.GetProperty("documentsBefore").GetInt32() != 0 ||
                start.Data.GetProperty("automaticResponses").GetBoolean() || start.Data.GetProperty("saveOrSynchronize").GetBoolean() ||
                start.Data.GetProperty("storedDefaultTested").GetBoolean() || !start.Data.GetProperty("explicitWorksets").GetBoolean() ||
                start.Data.GetProperty("openAllWorksets").GetBoolean() != target.OpenAllWorksets || start.Data.GetProperty("reopenAudit").GetBoolean() ||
                start.Data.GetProperty("detachOption").GetString() != "DoNotDetach" || start.Data.GetProperty("modelCount").GetInt32() != target.Models.Length ||
                start.Data.GetProperty("sourceHashRecordedAt").GetString() != "verificationPreparation")
                throw new InvalidDataException("Начальные условия или события проверки не подтверждены.");
            var previous = start.Sequence; var validDialogs = 0;
            foreach (var model in target.Models)
            {
                bool Match(DiagnosticEvent e) => e.Data.GetProperty("sourceSessionIndex").GetInt32() == model.SessionIndex && e.Data.GetProperty("modelIndex").GetInt32() == model.ModelIndex;
                DiagnosticEvent ModelEvent(string type) => events.Single(e => e.Type == type && Match(e));
                var before = ModelEvent("batchReopenFileBefore"); var observed = ModelEvent("batchReopenDocumentObserved");
                var after = ModelEvent("batchReopenFileAfter"); var result = ModelEvent("batchReopenSnapshot");
                var prefix = $"BatchReopen.{model.SessionIndex}.{model.ModelIndex}.";
                DiagnosticEvent Api(string type, string action) => events.Single(e => e.Type == type && e.Stage == prefix + action);
                var open = Api("apiStarting", "OpenDocumentFile"); var opened = Api("apiReturned", "OpenDocumentFile");
                var close = Api("apiStarting", "CloseWithoutSaving"); var closed = Api("apiReturned", "CloseWithoutSaving");
                if (!(previous < before.Sequence && before.Sequence < open.Sequence && open.Sequence < opened.Sequence && opened.Sequence < observed.Sequence && observed.Sequence < close.Sequence &&
                    close.Sequence < closed.Sequence && closed.Sequence < after.Sequence && after.Sequence < result.Sequence))
                    throw new InvalidDataException("Нарушен порядок открытия, закрытия и снимка.");
                foreach (var f in new[] { before, after })
                    if (!VerificationTarget.SamePath(f.Data.GetProperty("outputPath").GetString()!, model.OutputPath) || f.Data.GetProperty("length").GetInt64() != model.Length || f.Data.GetProperty("sha256").GetString() != model.Sha256)
                        throw new InvalidDataException("Контроль файла до/после не совпадает.");
                foreach (var api in new[] { open, opened, close, closed })
                    if (api.Data.GetProperty("modelIndex").GetInt32() != model.ModelIndex || !VerificationTarget.SamePath(api.Data.GetProperty("outputPath").GetString()!, model.OutputPath) || api.Data.GetProperty("sourcePath").GetString() != model.SourcePath)
                        throw new InvalidDataException("API-вызов относится к другой модели.");
                if (new[] { before, observed, after, result }.Any(e => e.Stage != "batchReopen")) throw new InvalidDataException("Событие относится к другому этапу.");
                var finalSnapshot = result.Data.Deserialize<BatchReopenSnapshot>(Contract.Json)!;
                var openSnapshot = observed.Data.Deserialize<BatchReopenSnapshot>(Contract.Json)!;
                if (openSnapshot.LengthAfter != 0 || openSnapshot.Sha256After != "" ||
                    JsonSerializer.Serialize(openSnapshot with { LengthAfter = finalSnapshot.LengthAfter, Sha256After = finalSnapshot.Sha256After }, Contract.Json) != JsonSerializer.Serialize(finalSnapshot, Contract.Json))
                    throw new InvalidDataException("Снимок до закрытия не совпадает с итогом проверки.");
                Check(target, model, finalSnapshot);
                foreach (var dialog in events.Where(e => e.Type == "awaitingUser" && open.Sequence < e.Sequence && e.Sequence < opened.Sequence))
                {
                    if (dialog.Data.GetProperty("dialogId").GetString() != "TaskDialog_Unresolved_References" || dialog.Data.GetProperty("action").GetString() != "manual" ||
                        !VerificationTarget.SamePath(dialog.Data.GetProperty("outputPath").GetString()!, model.OutputPath))
                        throw new InvalidDataException("Неизвестное окно повторного открытия.");
                    validDialogs++;
                }
                previous = result.Sequence; checkedModels++;
            }
            if (events.Count(e => e.Type is "batchReopenFileBefore" or "batchReopenFileAfter" or "batchReopenSnapshot" or "batchReopenDocumentObserved") != target.Models.Length * 4 ||
                events.Count(e => e.Type is "apiStarting" or "apiReturned") != target.Models.Length * 4 || events.Count(e => e.Type == "awaitingUser") != validDialogs)
                throw new InvalidDataException("Обнаружены лишние действия или чужие диалоги.");
            var done = One("batchReopenCompleted"); var resultFile = Contract.ReadJson<SessionResult>(Path.Combine(logs, "session-1.result.json"));
            if (done.Sequence <= previous || done.Data.GetProperty("documentsAfter").GetInt32() != 0 || done.Data.GetProperty("modelsChecked").GetInt32() != target.Models.Length ||
                resultFile.RunId != manifest.RunId || resultFile.SessionIndex != 1 || resultFile.Outcome != "batchReopenVerified" || resultFile.OutputPath != null || resultFile.Error != null || resultFile.FinishedUtc < done.TimestampUtc)
                throw new InvalidDataException("Нет полного результата повторного открытия.");
            var monitor = ParallelProbeReview.Events(directory, manifest.RunId, "session-launcher");
            var confirmed = monitor.Single(e => e.Type == "confirmed"); var processStarting = monitor.Single(e => e.Type == "processStarting"); var process = monitor.Single(e => e.Type == "processStarted");
            var finished = monitor.Single(e => e.Type == "sessionFinished");
            if (monitor.Count != 4 || monitor.Any(e => e.Pid != launcher[0].Pid || e.SessionIndex != 0) || !(confirmed.Sequence < processStarting.Sequence && processStarting.Sequence < process.Sequence && process.Sequence < finished.Sequence) ||
                !VerificationTarget.SamePath(confirmed.Data.GetProperty("runDirectory").GetString()!, directory) ||
                !VerificationTarget.SamePath(processStarting.Data.GetProperty("exe").GetString()!, boot.Data.GetProperty("exe").GetString()!) ||
                process.Data.GetProperty("pid").GetInt32() != identity.Pid || process.Data.GetProperty("startedUtc").GetDateTimeOffset() != identity.StartedUtc ||
                finished.TimestampUtc < resultFile.FinishedUtc || finished.Data.GetProperty("result").Deserialize<SessionResult>(Contract.Json) != resultFile)
                throw new InvalidDataException("Launcher не подтвердил тот же процесс и результат.");
        }
        catch (Exception ex) { issues.Add(ex.Message); }
        return new(issues.Count == 0, issues.ToArray(), checkedModels, false);
    }
}

public sealed record BatchReopenReview(bool Passed, string[] Issues, int ModelsChecked, bool StoredDefaultVerified);
