using System.Text.Json;

namespace RevitBatch.Core;

public sealed record UiSelectionReview(bool Passed, string[] Issues, int TargetSamples, bool DefaultValueVerified = false, bool ProposedAllObserved = false);
public static class UiSelection
{
    public const string Operation = "inspect-ui-selection";
    public static UiSelectionReview Review(string directory, bool choice = false)
    {
        var samples = 0;
        try
        {
            var logs = Path.Combine(directory, "_logs"); var m = Contract.ReadJson<SessionManifest>(Path.Combine(logs, "session-1.manifest.json"));
            m.Validate(m.Token, Contract.BuildId, Path.Combine(logs, "session-1.manifest.json"));
            var operation = choice ? UiChoice.Operation : Operation;
            if (m.Operation != operation || !VerificationTarget.SamePath(directory, m.RunDirectory)) throw new InvalidDataException("Другая операция/папка осмотра выбора.");
            var p = Contract.ReadJson<JsonElement>(Path.Combine(logs, "run-plan.json")); var t = m.SavedFailures!; var model = t.Models[0];
            if (p.GetProperty("operation").GetString() != operation || p.GetProperty("runId").GetString() != m.RunId || p.GetProperty("buildId").GetString() != m.BuildId ||
                !VerificationTarget.SamePath(p.GetProperty("runDirectory").GetString()!, directory) || p.GetProperty("source").GetString() != m.SourcePath ||
                p.GetProperty("mode").GetString() != "detach" || p.GetProperty("audit").GetBoolean() || !p.GetProperty("openAllWorksets").GetBoolean() ||
                p.GetProperty("savedFailures").GetRawText() != JsonSerializer.SerializeToElement(t, Contract.Json).GetRawText()) throw new InvalidDataException("План осмотра не связан с источником.");
            var es = ParallelProbeReview.Events(directory, m.RunId, "session-1"); DiagnosticEvent One(string type) => es.Single(e => e.Type == type);
            var id = Contract.ReadJson<ProcessIdentity>(Path.Combine(logs, "session-1.pid.json")); var claim = Contract.ReadJson<SessionClaim>(Path.Combine(logs, "session-1.claim.json"));
            var boot = One("bootstrapValidated"); var ready = One("ready");
            if (id.Pid <= 0 || claim != new SessionClaim(m.RunId, 1, m.BuildId, id.Pid, id.StartedUtc) || es.Any(e => e.Pid != id.Pid || e.SessionIndex != 1 || e.SchemaVersion != Contract.SchemaVersion) ||
                boot.Sequence >= ready.Sequence || boot.Data.GetProperty("pid").GetInt32() != id.Pid || boot.Data.GetProperty("processStart").GetDateTimeOffset() != id.StartedUtc || boot.Data.GetProperty("fileVersion").GetString() != Contract.RevitVersion ||
                ready.Data.GetProperty("pid").GetInt32() != id.Pid || ready.Data.GetProperty("versionBuild").GetString() != Contract.RevitVersion || ready.Data.GetProperty("buildId").GetString() != m.BuildId || ready.Data.GetProperty("username").GetString() != t.RevitUser ||
                !Path.IsPathFullyQualified(ready.Data.GetProperty("journalPath").GetString()!) || es.Zip(es.Skip(1)).Any(x => x.First.TimestampUtc > x.Second.TimestampUtc || x.First.ElapsedMs > x.Second.ElapsedMs)) throw new InvalidDataException("Нет строгой идентичности процесса/времени.");
            var known = new HashSet<string>(["bootstrapValidated", "applicationInitialized", "ready", "externalEventRaised", "uiDefaultStarted", "uiDefaultFileBefore", "uiDefaultOpenRequested", "uiDefaultOpenPosted", "uiDefaultSample", "uiSelectionCancelled", "uiDefaultFileAfter", "uiDefaultSourceValidated", "uiSelectionCompleted"]);
            if (es.Any(e => !known.Contains(e.Type))) throw new InvalidDataException("Есть открытие документа, диалог, ошибка или постороннее действие; требуется частичный TXT.");
            var start = One("uiDefaultStarted"); var before = One("uiDefaultFileBefore"); var request = One("uiDefaultOpenRequested"); var posted = One("uiDefaultOpenPosted"); var cancel = One("uiSelectionCancelled"); var after = One("uiDefaultFileAfter"); var validated = One("uiDefaultSourceValidated"); var done = One("uiSelectionCompleted");
            if (!(ready.Sequence < start.Sequence && start.Sequence < before.Sequence && before.Sequence < request.Sequence && request.Sequence < posted.Sequence && posted.Sequence < cancel.Sequence && cancel.Sequence < after.Sequence && after.Sequence < validated.Sequence && validated.Sequence < done.Sequence)) throw new InvalidDataException("Нарушены фазы осмотра/отмены/хешей.");
            if (start.Data.GetProperty("sourceRunId").GetString() != t.RunId || start.Data.GetProperty("documentsBefore").GetInt32() != 0 || start.Data.GetProperty("automaticResponses").GetBoolean() || start.Data.GetProperty("saveOrSynchronize").GetBoolean() || start.Data.GetProperty("apiOpenOptionsUsed").GetBoolean() || start.Data.GetProperty("storedDefaultValueRead").GetBoolean()) throw new InvalidDataException("Начальные условия осмотра не подтверждены.");
            foreach (var e in new[] { request, posted }) if (e.Data.GetProperty("command").GetString() != "OpenProject" || e.Data.GetProperty("commandId").GetString() != "ID_APPMENU_PROJECT_OPEN") throw new InvalidDataException("Другая команда UI.");
            if (!VerificationTarget.SamePath(request.Data.GetProperty("outputPath").GetString()!, model.OutputPath)) throw new InvalidDataException("Другая цель UI.");
            foreach (var e in new[] { before, after }) if (!VerificationTarget.SamePath(e.Data.GetProperty("outputPath").GetString()!, model.OutputPath) || e.Data.GetProperty("length").GetInt64() != model.Length || e.Data.GetProperty("sha256").GetString() != model.Sha256) throw new InvalidDataException("Файл изменён или хеш не связан.");
            DiagnosticEvent? previous = null; long previousWindow = 0; var stable = false; string? previousChoice = null;
            foreach (var e in es.Where(e => e.Type == "uiDefaultSample"))
            {
                var s = e.Data.Deserialize<UiDefaultSample>(Contract.Json)!;
                if (e.Sequence <= posted.Sequence || e.Sequence >= cancel.Sequence || s.Pid != id.Pid || s.WindowHandle <= 0 || s.ClassName != "#32770") throw new InvalidDataException("Чужой или поздний снимок.");
                UiDefault.CheckInventory(s);
                if (!s.Complete || string.IsNullOrWhiteSpace(s.FilePath) || !Path.IsPathFullyQualified(s.FilePath) || !VerificationTarget.SamePath(s.FilePath, model.OutputPath)) continue;
                if (s.FilePathSource is not ("standardCommonDialog" or "revitFilename13006.edit1001") && !(choice && s.FilePathSource == "revitFilename13006.edit1001+folder13001")) throw new InvalidDataException("Путь не получен из текущего поля имени файла.");
                if (choice && !UiChoice.ProposedAll(s, model.OutputPath, id.Pid)) throw new InvalidDataException("Нет видимого списка рабочих наборов 2389 с предложенным «Все».");
                if (choice && s.FilePathSource == "revitFilename13006.edit1001+folder13001" && (s.FileNameText == null || UiChoice.ResolveFile(s.FileNameText, s.Combos.Single(c => c.ControlId == 13001), model.OutputPath) != s.FilePath)) throw new InvalidDataException("Иерархия папки и текущее имя не подтверждают путь.");
                var currentChoice = choice ? JsonSerializer.Serialize(UiDefault.SelectedAll(s, model.OutputPath, id.Pid), Contract.Json) : null;
                samples++; if (previous != null && previousWindow == s.WindowHandle && e.ElapsedMs - previous.ElapsedMs >= 300 && (!choice || previousChoice == currentChoice)) stable = true;
                previousChoice = currentChoice;
                previous = e; previousWindow = s.WindowHandle;
            }
            if (es.Count(e => e.Type == "uiDefaultSample") > 128 || !stable) throw new InvalidDataException("Нет двух собственных снимков полного пути выбранного RVT; осмотр неполный.");
            var callbacks = es.Where(e => e.Type == "externalEventRaised").ToArray();
            if (callbacks.Length != 2 || callbacks.Any(e => e.Data.GetProperty("result").GetString() != "Accepted") || callbacks[0].Sequence >= ready.Sequence || callbacks[1].Sequence <= cancel.Sequence || callbacks[1].Sequence >= after.Sequence || validated.Data.GetProperty("sourceRunId").GetString() != t.RunId || validated.Data.GetProperty("modelsValidated").GetInt32() != t.Models.Length || done.Data.GetProperty("documentsAfter").GetInt32() != 0 || done.Data.GetProperty("defaultValueVerified").GetBoolean() || done.Data.GetProperty("localFileOperation").GetBoolean()) throw new InvalidDataException("Нет двух callbacks/нулевых документов/ограничений осмотра.");
            var r = Contract.ReadJson<SessionResult>(Path.Combine(logs, "session-1.result.json"));
            if (r.RunId != m.RunId || r.SessionIndex != 1 || r.Outcome != "uiSelectionInspected" || r.OutputPath != null || r.Error != null || r.FinishedUtc < done.TimestampUtc) throw new InvalidDataException("Нет связанного результата осмотра.");
            return new(true, [], samples, false, choice);
        }
        catch (Exception ex) { return new(false, [ex.Message], samples); }
    }
}
