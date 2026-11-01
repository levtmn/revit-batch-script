using System.Text.Json;

namespace RevitBatch.Core;

public sealed record UiComboState(long Handle, int ControlId, string ClassName, int SelectedIndex, string[] Items);
public sealed record UiDefaultSample(long WindowHandle, int Pid, string ClassName, string FilePath, UiComboState[] Combos, bool Complete);
public sealed record UiDefaultSnapshot(string PathName, string CentralPath, bool IsWorkshared, bool IsDetached, bool IsModified,
    bool IsReadOnly, int MainDocuments, bool ActiveDocumentMatches, WorksetSnapshot[] Worksets);
public sealed record UiDefaultReview(bool Passed, string[] Issues, int MatchingSamples);

public static class UiDefault
{
    public const string Operation = "inspect-ui-default";
    public static bool IsSavedOperation(string operation) => operation is Operation or SavedFailures.Operation;
    private static string Label(string text) => text.Replace("&", "", StringComparison.Ordinal).Trim();
    public static UiComboState SelectedAll(UiDefaultSample sample, string path, int pid)
    {
        if (!sample.Complete || sample.Pid != pid || sample.WindowHandle <= 0 || sample.ClassName != "#32770" || !VerificationTarget.SamePath(sample.FilePath, path))
            throw new InvalidDataException("Нет полного снимка собственного диалога с выбранным файлом результата.");
        var candidates = sample.Combos.Where(c => c.ClassName == "ComboBox" && c.Handle > 0 && c.Items.Select(Label).Contains("Все") && c.Items.Select(Label).Contains("Редактируемые")).ToArray();
        if (candidates.Length != 1 || candidates[0].Items.Length > 32 || candidates[0].SelectedIndex < 0 || candidates[0].SelectedIndex >= candidates[0].Items.Length ||
            Label(candidates[0].Items[candidates[0].SelectedIndex]) != "Все") throw new InvalidDataException("Поле рабочих наборов не определено однозначно или выбран вариант, отличный от «Все».");
        return candidates[0];
    }
    public static void CheckSnapshot(SavedFailureModel model, UiDefaultSnapshot snapshot)
    {
        if (!snapshot.IsWorkshared || snapshot.IsDetached || snapshot.IsModified || snapshot.IsReadOnly || snapshot.MainDocuments != 1 || !snapshot.ActiveDocumentMatches ||
            !VerificationTarget.SamePath(snapshot.CentralPath, model.OutputPath) || !Path.IsPathFullyQualified(snapshot.PathName) || snapshot.Worksets.Length != model.Worksets.Length || snapshot.Worksets.Length == 0 ||
            snapshot.Worksets.Select(w => w.Id).Distinct().Count() != snapshot.Worksets.Length || snapshot.Worksets.Any(w =>
                !model.Worksets.Any(x => x.Id == w.Id && x.Name == w.Name) || !w.IsOpen || !string.IsNullOrEmpty(w.Owner) || w.IsEditable))
            throw new InvalidDataException("Не подтверждён один активный неизменённый документ результата со всеми освобождёнными наборами.");
    }
    public static UiDefaultReview Review(string directory)
    {
        var matching = 0;
        try
        {
            var logs = Path.Combine(directory, "_logs");
            var m = Contract.ReadJson<SessionManifest>(Path.Combine(logs, "session-1.manifest.json"));
            if (m.Operation != Operation) throw new InvalidDataException("Другая операция наблюдения интерфейса.");
            m.Validate(m.Token, Contract.BuildId, Path.Combine(logs, "session-1.manifest.json"));
            var target = m.SavedFailures!; var model = target.Models[0];
            var p = Contract.ReadJson<JsonElement>(Path.Combine(logs, "run-plan.json"));
            if (!VerificationTarget.SamePath(directory, m.RunDirectory) || p.GetProperty("runId").GetString() != m.RunId || p.GetProperty("buildId").GetString() != m.BuildId || p.GetProperty("operation").GetString() != Operation ||
                !VerificationTarget.SamePath(p.GetProperty("runDirectory").GetString()!, directory) || p.GetProperty("source").GetString() != m.SourcePath || p.GetProperty("mode").GetString() != "detach" ||
                p.GetProperty("audit").GetBoolean() || !p.GetProperty("openAllWorksets").GetBoolean() || p.GetProperty("savedFailures").GetRawText() != JsonSerializer.SerializeToElement(target, Contract.Json).GetRawText())
                throw new InvalidDataException("Корневой план не связан с манифестом/источником наблюдения.");
            var es = ParallelProbeReview.Events(directory, m.RunId, "session-1");
            var id = Contract.ReadJson<ProcessIdentity>(Path.Combine(logs, "session-1.pid.json"));
            var claim = Contract.ReadJson<SessionClaim>(Path.Combine(logs, "session-1.claim.json"));
            var boot = es.Single(e => e.Type == "bootstrapValidated"); var ready = es.Single(e => e.Type == "ready");
            if (id.Pid <= 0 || claim != new SessionClaim(m.RunId, 1, m.BuildId, id.Pid, id.StartedUtc) || es.Any(e => e.Pid != id.Pid || e.SessionIndex != 1 || e.SchemaVersion != Contract.SchemaVersion) ||
                boot.Sequence >= ready.Sequence || boot.Data.GetProperty("pid").GetInt32() != id.Pid || boot.Data.GetProperty("processStart").GetDateTimeOffset() != id.StartedUtc ||
                boot.Data.GetProperty("fileVersion").GetString() != Contract.RevitVersion || ready.Data.GetProperty("versionBuild").GetString() != Contract.RevitVersion ||
                ready.Data.GetProperty("username").GetString() != target.RevitUser || ready.Data.GetProperty("pid").GetInt32() != id.Pid || ready.Data.GetProperty("buildId").GetString() != m.BuildId ||
                !Path.IsPathFullyQualified(ready.Data.GetProperty("journalPath").GetString()!)) throw new InvalidDataException("Нет привязки PID/старта/версии/пользователя/журнала.");
            if (es.Zip(es.Skip(1)).Any(p => p.First.TimestampUtc > p.Second.TimestampUtc || p.First.ElapsedMs > p.Second.ElapsedMs) || es.Any(e =>
                e.Type.Contains("Failed", StringComparison.OrdinalIgnoreCase) || e.Type.Contains("Action", StringComparison.Ordinal) || e.Type is "observerFailed" or "uiDefaultUnexpectedFailure" or "uiDefaultCancelled" ||
                e.Type.StartsWith("saved", StringComparison.Ordinal) || e.Type.StartsWith("sequence", StringComparison.Ordinal) || e.Type.StartsWith("dimension", StringComparison.Ordinal) || e.Type.StartsWith("coordination", StringComparison.Ordinal)))
                throw new InvalidDataException("Есть ошибка, чужое доказательство или автоматическое действие.");
            var callbacks = es.Where(e => e.Type == "externalEventRaised").ToArray();
            if (callbacks.Length != 2 || callbacks.Any(e => e.Data.GetProperty("result").GetString() != "Accepted") || callbacks[0].Sequence >= ready.Sequence)
                throw new InvalidDataException("Нет двух принятых собственных callbacks наблюдения.");
            var begin = es.Single(e => e.Type == "uiDefaultStarted");
            if (begin.Sequence <= ready.Sequence || begin.Data.GetProperty("documentsBefore").GetInt32() != 0 || begin.Data.GetProperty("sourceRunId").GetString() != target.RunId ||
                !VerificationTarget.SamePath(begin.Data.GetProperty("outputPath").GetString()!, model.OutputPath) || begin.Data.GetProperty("expectedUiValue").GetString() != "Все" ||
                begin.Data.GetProperty("automaticResponses").GetBoolean() || begin.Data.GetProperty("saveOrSynchronize").GetBoolean() || begin.Data.GetProperty("apiOpenOptionsUsed").GetBoolean() ||
                begin.Data.GetProperty("storedDefaultValueRead").GetBoolean()) throw new InvalidDataException("Не подтверждены начальные условия наблюдения.");
            var requested = es.Single(e => e.Type == "uiDefaultOpenRequested"); var posted = es.Single(e => e.Type == "uiDefaultOpenPosted");
            var opening = es.Where(e => e.Type == "uiDefaultOpening").ToArray(); var opened = es.Single(e => e.Type == "uiDefaultOpened");
            if (opening.Length == 0 || !(begin.Sequence < requested.Sequence && requested.Sequence < posted.Sequence && posted.Sequence < opening[0].Sequence && opening[0].Sequence < opened.Sequence) ||
                requested.Data.GetProperty("command").GetString() != "OpenProject" || posted.Data.GetProperty("command").GetString() != "OpenProject" || opened.Data.GetProperty("isLinked").GetBoolean() || opened.Data.GetProperty("status").GetString() != "Succeeded")
                throw new InvalidDataException("Нет собственной команды Open и завершённого открытия основной модели.");
            if (opening.Any(e => e.Sequence <= posted.Sequence || e.Sequence >= opened.Sequence)) throw new InvalidDataException("Позднее или чужое событие открытия.");
            foreach (var linked in es.Where(e => e.Type is "uiDefaultLinkedOpened" or "uiDefaultLinkedFailureSkipped"))
                if (linked.Sequence <= opening[0].Sequence || linked.Sequence >= opened.Sequence || linked.Type == "uiDefaultLinkedFailureSkipped" &&
                    (!linked.Data.GetProperty("linked").GetBoolean() || linked.Data.GetProperty("action").GetString() != "manual")) throw new InvalidDataException("Связанное наблюдение вне своей фазы.");
            var samples = es.Where(e => e.Type == "uiDefaultSample").ToArray();
            if (samples.Length == 0 || samples.Any(e => e.Sequence <= posted.Sequence || e.Sequence >= opening[0].Sequence)) throw new InvalidDataException("Снимки интерфейса вне своего окна открытия.");
            UiDefaultSample? previous = null; DiagnosticEvent? previousEvent = null; var stable = false;
            foreach (var e in samples)
            {
                var sample = e.Data.Deserialize<UiDefaultSample>(Contract.Json)!;
                if (sample.Pid != id.Pid || sample.WindowHandle <= 0 || sample.ClassName != "#32770") throw new InvalidDataException("Чужой диалог в наблюдениях интерфейса.");
                if (!VerificationTarget.SamePath(sample.FilePath, model.OutputPath)) continue;
                var combo = SelectedAll(sample, model.OutputPath, id.Pid); matching++;
                if (previous != null && previousEvent != null && previous.WindowHandle == sample.WindowHandle &&
                    JsonSerializer.Serialize(SelectedAll(previous, model.OutputPath, id.Pid), Contract.Json) == JsonSerializer.Serialize(combo, Contract.Json) &&
                    e.ElapsedMs - previousEvent.ElapsedMs >= 300) stable = true;
                previous = sample; previousEvent = e;
            }
            if (!stable) throw new InvalidDataException("Нет двух согласованных снимков выбранного файла и поля «Все» перед открытием.");
            var snapshot = es.Single(e => e.Type == "uiDefaultSnapshot"); var done = es.Single(e => e.Type == "uiDefaultCompleted");
            if (!(opened.Sequence < callbacks[1].Sequence && callbacks[1].Sequence < snapshot.Sequence && snapshot.Sequence < done.Sequence)) throw new InvalidDataException("Снимок документа вне фазы завершения UI-открытия.");
            var state = snapshot.Data.Deserialize<UiDefaultSnapshot>(Contract.Json)!; CheckSnapshot(model, state);
            if (!VerificationTarget.SamePath(opened.Data.GetProperty("pathName").GetString()!, state.PathName) ||
                done.Data.GetProperty("documentLeftOpen").GetBoolean() != true || done.Data.GetProperty("storedDefaultValueRead").GetBoolean()) throw new InvalidDataException("Документ/границы результата не подтверждены.");
            var before = es.Single(e => e.Type == "uiDefaultFileBefore"); var after = es.Single(e => e.Type == "uiDefaultFileAfter");
            if (!(begin.Sequence < before.Sequence && before.Sequence < requested.Sequence && snapshot.Sequence < after.Sequence && after.Sequence < done.Sequence)) throw new InvalidDataException("Хеши вне своих фаз.");
            foreach (var file in new[] { before, after })
                if (!VerificationTarget.SamePath(file.Data.GetProperty("outputPath").GetString()!, model.OutputPath) || file.Data.GetProperty("length").GetInt64() != model.Length || file.Data.GetProperty("sha256").GetString() != model.Sha256)
                    throw new InvalidDataException("Исходный RVT изменился при наблюдении.");
            foreach (var e in es.Where(e => e.Type == "uiDefaultDialog"))
                if (e.Sequence <= posted.Sequence || e.Sequence >= snapshot.Sequence || e.Data.GetProperty("dialogId").GetString() is not ("TaskDialog_Unresolved_References" or "TaskDialog_Confirm_Create_New_Local") || e.Data.GetProperty("action").GetString() != "manual")
                    throw new InvalidDataException("Неизвестное окно или диалог вне своего открытия.");
            var result = Contract.ReadJson<SessionResult>(Path.Combine(logs, "session-1.result.json"));
            if (result.RunId != m.RunId || result.SessionIndex != 1 || result.Outcome != "uiDefaultObserved" || result.Error != null || result.OutputPath != null || result.FinishedUtc < done.TimestampUtc ||
                es.Any(e => e.Type is "apiStarting" or "apiReturned")) throw new InvalidDataException("Нет полного результата или есть API-открытие/сохранение, подменяющее наблюдение UI.");
            return new(true, [], matching);
        }
        catch (Exception ex) { return new(false, [ex.Message], matching); }
    }
}
