using System.Text.Json;
using System.Text.Json.Serialization;

namespace RevitBatch.Core;

public sealed record UiComboState(long Handle, int ControlId, string ClassName, int SelectedIndex, string[] Items, string? CurrentText = null, bool? Visible = null);
public sealed record UiNativeControl(long Handle, long ParentHandle, int Pid, int ControlId, string ClassName, bool Visible, bool Enabled, string Text, long? Style = null, long? ButtonState = null);
public sealed record UiAccessibleNode(int Index, int Parent, int Pid, long Handle, string ControlType, string AutomationId, string ClassName, string Name, string? Value, bool? Selected, [property: JsonRequired] bool ContentExcluded, bool Offscreen, string? ExpandCollapseState = null);
public sealed record UiAccessibleSnapshot(long WindowHandle, int Pid, string Status, UiAccessibleNode[] Nodes, string? Error, string Scope = "fullTree", UiFileSelection? FileSelection = null, UiDialogVisual? DialogVisual = null, UiOpenMenuObservation? OpenMenu = null);
public sealed record UiDefaultSample(long WindowHandle, int Pid, string ClassName, string FilePath, UiComboState[] Combos, bool Complete,
    UiNativeControl[]? Controls = null, UiAccessibleSnapshot? Accessibility = null, string? FilePathSource = null, string? FileNameText = null);
public sealed record UiDefaultSnapshot(string PathName, string CentralPath, bool IsWorkshared, bool IsDetached, bool IsModified,
    bool IsReadOnly, int MainDocuments, bool ActiveDocumentMatches, WorksetSnapshot[] Worksets);
public sealed record UiDefaultReview(bool Passed, string[] Issues, int MatchingSamples, int SamplesObserved = 0, bool DocumentOpened = false,
    bool AllWorksetsOpen = false, bool? IsModified = null, bool SourceHashUnchanged = false);

public static class UiDefault
{
    public const string Operation = "inspect-ui-default";
    public static bool IsSavedOperation(string operation) => operation is Operation or UiSelection.Operation or UiChoice.Operation or UiOpenMenu.Operation or SavedFailures.Operation;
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
        var issues = SnapshotIssues(model, snapshot);
        if (issues.Length != 0) throw new InvalidDataException(string.Join("; ", issues));
    }
    public static string[] SnapshotIssues(SavedFailureModel model, UiDefaultSnapshot snapshot)
    {
        var issues = new List<string>();
        if (!snapshot.IsWorkshared || snapshot.IsDetached) issues.Add("Документ не является неотсоединённой совместной моделью.");
        if (snapshot.IsModified) issues.Add("Открытый документ имеет IsModified=true; причина изменения в памяти не установлена.");
        if (snapshot.IsReadOnly) issues.Add("Открытый документ доступен только для чтения.");
        if (snapshot.MainDocuments != 1 || !snapshot.ActiveDocumentMatches) issues.Add("Нет одного собственного активного основного документа.");
        if (!VerificationTarget.SamePath(snapshot.CentralPath, model.OutputPath) || !Path.IsPathFullyQualified(snapshot.PathName)) issues.Add("Путь документа или центральной модели не соответствует результату.");
        if (snapshot.Worksets.Length != model.Worksets.Length || snapshot.Worksets.Length == 0 ||
            snapshot.Worksets.Select(w => w.Id).Distinct().Count() != snapshot.Worksets.Length || snapshot.Worksets.Any(w =>
                !model.Worksets.Any(x => x.Id == w.Id && x.Name == w.Name) || !w.IsOpen || !string.IsNullOrEmpty(w.Owner) || w.IsEditable))
            issues.Add("Не совпадают все открытые освобождённые рабочие наборы результата.");
        return issues.ToArray();
    }
    public static UiDefaultReview Review(string directory)
    {
        var matching = 0; var samplesObserved = 0; var documentOpened = false; var allOpen = false; bool? modified = null; var hashUnchanged = false;
        var issues = new List<string>();
        void Check(Action check) { try { check(); } catch (Exception ex) { issues.Add(ex.Message); } }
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
            DiagnosticEvent One(string type) => es.Single(e => e.Type == type);
            var boot = One("bootstrapValidated"); var ready = One("ready");
            if (id.Pid <= 0 || claim != new SessionClaim(m.RunId, 1, m.BuildId, id.Pid, id.StartedUtc) || es.Any(e => e.Pid != id.Pid || e.SessionIndex != 1 || e.SchemaVersion != Contract.SchemaVersion) ||
                boot.Sequence >= ready.Sequence || boot.Data.GetProperty("pid").GetInt32() != id.Pid || boot.Data.GetProperty("processStart").GetDateTimeOffset() != id.StartedUtc ||
                boot.Data.GetProperty("fileVersion").GetString() != Contract.RevitVersion || ready.Data.GetProperty("versionBuild").GetString() != Contract.RevitVersion ||
                ready.Data.GetProperty("username").GetString() != target.RevitUser || ready.Data.GetProperty("pid").GetInt32() != id.Pid || ready.Data.GetProperty("buildId").GetString() != m.BuildId ||
                !Path.IsPathFullyQualified(ready.Data.GetProperty("journalPath").GetString()!) ||
                es.Zip(es.Skip(1)).Any(pair => pair.First.TimestampUtc > pair.Second.TimestampUtc || pair.First.ElapsedMs > pair.Second.ElapsedMs))
                throw new InvalidDataException("Нет строгой привязки PID/старта/версии/пользователя/журнала/времени.");
            // Only bound streams can contribute partial facts. A failed check never becomes success.
            var known = new HashSet<string>(["bootstrapValidated", "applicationInitialized", "externalEventRaised", "ready", "probeFailed",
                "uiDefaultStarted", "uiDefaultFileBefore", "uiDefaultOpenRequested", "uiDefaultOpenPosted", "uiDefaultSample", "uiDefaultOpening", "uiDefaultOpened",
                "uiDefaultLinkedOpened", "uiDefaultLinkedFailureSkipped", "uiDefaultUnexpectedFailure", "uiDefaultDialog", "uiDefaultCancelled", "uiDefaultObserverFailed",
                "uiDefaultDocumentState", "uiDefaultDocumentChanged", "uiDefaultSnapshot", "uiDefaultFileAfter", "uiDefaultSourceValidated", "uiDefaultValidation", "uiDefaultCompleted"]);
            if (es.Any(e => !known.Contains(e.Type))) issues.Add("Есть неизвестное событие, API-вызов или автоматическое действие вне разрешений наблюдателя.");
            foreach (var e in es.Where(e => e.Type is "probeFailed" or "uiDefaultObserverFailed" or "uiDefaultUnexpectedFailure" or "uiDefaultCancelled"))
                issues.Add("Ошибка наблюдения: " + e.Type + "; этап " + e.Stage + ". См. первичное событие.");
            var begin = One("uiDefaultStarted"); var requested = One("uiDefaultOpenRequested"); var posted = One("uiDefaultOpenPosted");
            Check(() =>
            {
                if (begin.Sequence <= ready.Sequence || begin.Data.GetProperty("documentsBefore").GetInt32() != 0 || begin.Data.GetProperty("sourceRunId").GetString() != target.RunId ||
                    !VerificationTarget.SamePath(begin.Data.GetProperty("outputPath").GetString()!, model.OutputPath) || begin.Data.GetProperty("expectedUiValue").GetString() != "Все" ||
                    begin.Data.GetProperty("automaticResponses").GetBoolean() || begin.Data.GetProperty("saveOrSynchronize").GetBoolean() || begin.Data.GetProperty("apiOpenOptionsUsed").GetBoolean() || begin.Data.GetProperty("storedDefaultValueRead").GetBoolean())
                    throw new InvalidDataException("Не подтверждены начальные условия наблюдения.");
                if (!(begin.Sequence < requested.Sequence && requested.Sequence < posted.Sequence) ||
                    requested.Data.GetProperty("command").GetString() != "OpenProject" || posted.Data.GetProperty("command").GetString() != "OpenProject" ||
                    requested.Data.GetProperty("commandId").GetString() != "ID_APPMENU_PROJECT_OPEN" || posted.Data.GetProperty("commandId").GetString() != "ID_APPMENU_PROJECT_OPEN" ||
                    !VerificationTarget.SamePath(requested.Data.GetProperty("outputPath").GetString()!, model.OutputPath)) throw new InvalidDataException("Не подтверждена собственная команда OpenProject.");
            });
            var opening = es.Where(e => e.Type == "uiDefaultOpening").ToArray();
            DiagnosticEvent? opened = null;
            Check(() =>
            {
                var e = One("uiDefaultOpened");
                if (opening.Length == 0 || opening.Any(o => o.Sequence <= posted.Sequence || o.Sequence >= e.Sequence) || e.Data.GetProperty("isLinked").GetBoolean() || e.Data.GetProperty("status").GetString() != "Succeeded")
                    throw new InvalidDataException("Нет собственного завершённого открытия основной модели.");
                opened = e;
            });
            Check(() =>
            {
                var callbacks = es.Where(e => e.Type == "externalEventRaised").ToArray();
                if (callbacks.Length != 2 || callbacks.Any(e => e.Data.GetProperty("result").GetString() != "Accepted") || callbacks[0].Sequence >= ready.Sequence || opened == null || callbacks[1].Sequence <= opened.Sequence || callbacks[1].Sequence >= One("uiDefaultSnapshot").Sequence)
                    throw new InvalidDataException("Нет двух принятых callbacks в своих фазах наблюдения.");
            });
            var samples = es.Where(e => e.Type == "uiDefaultSample").ToArray(); samplesObserved = samples.Length;
            UiDefaultSample? previous = null; DiagnosticEvent? previousEvent = null; var stable = false;
            foreach (var e in samples) Check(() =>
            {
                var sample = e.Data.Deserialize<UiDefaultSample>(Contract.Json)!;
                if (sample.Accessibility?.DialogVisual != null || sample.Accessibility?.OpenMenu != null) throw new InvalidDataException("Дополнительный осмотр вне своего режима.");
                if (opening.Length == 0 || e.Sequence <= posted.Sequence || e.Sequence >= opening[0].Sequence || sample.Pid != id.Pid || sample.WindowHandle <= 0 || sample.ClassName != "#32770")
                    throw new InvalidDataException("Чужой диалог или снимок вне своей фазы открытия.");
                CheckInventory(sample);
                if (string.IsNullOrWhiteSpace(sample.FilePath) || !Path.IsPathFullyQualified(sample.FilePath) || !VerificationTarget.SamePath(sample.FilePath, model.OutputPath)) return;
                var combo = SelectedAll(sample, model.OutputPath, id.Pid); matching++;
                if (previous != null && previousEvent != null && previous.WindowHandle == sample.WindowHandle &&
                    JsonSerializer.Serialize(SelectedAll(previous, model.OutputPath, id.Pid), Contract.Json) == JsonSerializer.Serialize(combo, Contract.Json) && e.ElapsedMs - previousEvent.ElapsedMs >= 300) stable = true;
                previous = sample; previousEvent = e;
            });
            if (samples.Length > 128 || !stable) issues.Add("Нет двух согласованных снимков выбранного файла и поля «Все» перед открытием; структура UI приведена для диагностики.");
            DiagnosticEvent? snapshot = null;
            Check(() =>
            {
                var e = One("uiDefaultSnapshot"); var state = e.Data.Deserialize<UiDefaultSnapshot>(Contract.Json)!;
                if (opened == null || e.Sequence <= opened.Sequence || !VerificationTarget.SamePath(opened.Data.GetProperty("pathName").GetString()!, state.PathName) || !VerificationTarget.SamePath(state.CentralPath, model.OutputPath))
                    throw new InvalidDataException("Снимок не связан с собственным открытым результатом.");
                snapshot = e; documentOpened = true; modified = state.IsModified;
                allOpen = SnapshotIssues(model, state with { IsModified = false }).Length == 0;
                issues.AddRange(SnapshotIssues(model, state));
            });
            Check(() =>
            {
                var before = One("uiDefaultFileBefore"); var after = One("uiDefaultFileAfter"); var source = One("uiDefaultSourceValidated");
                if (!(begin.Sequence < before.Sequence && before.Sequence < requested.Sequence && opened != null && opened.Sequence < after.Sequence && after.Sequence < source.Sequence) || snapshot != null && snapshot.Sequence >= after.Sequence ||
                    source.Data.GetProperty("sourceRunId").GetString() != target.RunId || source.Data.GetProperty("modelsValidated").GetInt32() != target.Models.Length)
                    throw new InvalidDataException("Завершающие хеши/проверка источника вне своих фаз.");
                foreach (var file in new[] { before, after })
                    if (!VerificationTarget.SamePath(file.Data.GetProperty("outputPath").GetString()!, model.OutputPath) || file.Data.GetProperty("length").GetInt64() != model.Length || file.Data.GetProperty("sha256").GetString() != model.Sha256)
                        throw new InvalidDataException("Исходный RVT изменился или хеш не соответствует выбранному результату.");
                hashUnchanged = true;
            });
            Check(() =>
            {
                var states = es.Where(e => e.Type == "uiDefaultDocumentState").ToArray(); var initial = states.Single(e => e.Data.GetProperty("phase").GetString() == "DocumentOpened");
                if (opened == null || snapshot == null || initial.Sequence <= opened.Sequence || initial.Sequence >= snapshot.Sequence ||
                    !VerificationTarget.SamePath(initial.Data.GetProperty("pathName").GetString()!, opened.Data.GetProperty("pathName").GetString()!) || initial.Data.GetProperty("linked").GetBoolean() || !initial.Data.GetProperty("matchesOpened").GetBoolean())
                    throw new InvalidDataException("Нет привязанного начального состояния DocumentOpened.");
                foreach (var e in es.Where(e => e.Type is "uiDefaultDocumentState" or "uiDefaultDocumentChanged"))
                {
                    if (opening.Length == 0 || e.Sequence <= opening[0].Sequence || e.Sequence >= snapshot.Sequence ||
                        !e.Data.GetProperty("linked").GetBoolean() && !VerificationTarget.SamePath(e.Data.GetProperty("pathName").GetString()!, opened.Data.GetProperty("pathName").GetString()!))
                        throw new InvalidDataException("Состояние/изменение документа вне собственного открытия.");
                    if (e.Type == "uiDefaultDocumentChanged" && e.Data.GetProperty("truncated").GetBoolean()) issues.Add("Список изменений при открытии усечён; причина изменения полностью не установлена.");
                }
            });
            foreach (var e in es.Where(e => e.Type is "uiDefaultDialog" or "uiDefaultLinkedOpened" or "uiDefaultLinkedFailureSkipped")) Check(() =>
            {
                if (snapshot == null || e.Sequence <= posted.Sequence || e.Sequence >= snapshot.Sequence) throw new InvalidDataException("Диалог/связанное наблюдение вне своего открытия.");
                if (e.Type == "uiDefaultDialog" && (e.Data.GetProperty("dialogId").GetString() is not ("TaskDialog_Unresolved_References" or "TaskDialog_Confirm_Create_New_Local") || e.Data.GetProperty("action").GetString() != "manual"))
                    throw new InvalidDataException("Неизвестное окно или немануальное действие.");
                if (e.Type != "uiDefaultDialog" && (opening.Length == 0 || opened == null || e.Sequence <= opening[0].Sequence || e.Sequence >= opened.Sequence || e.Type == "uiDefaultLinkedFailureSkipped" && (!e.Data.GetProperty("linked").GetBoolean() || e.Data.GetProperty("action").GetString() != "manual")))
                    throw new InvalidDataException("Связанное наблюдение вне собственной фазы.");
            });
            Check(() =>
            {
                var validation = One("uiDefaultValidation"); var after = One("uiDefaultFileAfter");
                if (validation.Sequence <= after.Sequence || validation.Sequence <= One("uiDefaultSourceValidated").Sequence || validation.Data.GetProperty("issues").GetArrayLength() != 0 || !validation.Data.GetProperty("documentLeftOpen").GetBoolean())
                    throw new InvalidDataException("Проверка завершения содержит ошибки; документ сохранён открытым для разбора.");
                var done = One("uiDefaultCompleted");
                if (done.Sequence <= validation.Sequence || !done.Data.GetProperty("documentLeftOpen").GetBoolean() || done.Data.GetProperty("storedDefaultValueRead").GetBoolean()) throw new InvalidDataException("Нет полного завершения UI-наблюдения.");
                var result = Contract.ReadJson<SessionResult>(Path.Combine(logs, "session-1.result.json"));
                if (result.RunId != m.RunId || result.SessionIndex != 1 || result.Outcome != "uiDefaultObserved" || result.Error != null || result.OutputPath != null || result.FinishedUtc < done.TimestampUtc)
                    throw new InvalidDataException("Нет успешного связанного результата наблюдения.");
            });
        }
        catch (Exception ex) { issues.Add(ex.Message); }
        return new(issues.Count == 0, issues.Distinct().ToArray(), matching, samplesObserved, documentOpened, allOpen, modified, hashUnchanged);
    }
    public static void CheckInventory(UiDefaultSample sample)
    {
        if (sample.Controls is { } controls && (controls.Length > 512 || controls.Any(c => c.Pid != sample.Pid || c.Handle <= 0 || c.Style is < 0 or > uint.MaxValue || c.ButtonState is < 0 or > uint.MaxValue || (c.Style != null || c.ButtonState != null) && c.ClassName != "Button" || c.Text.Length > 512 || c.ClassName.Length > 128 || c.Text != "" && c.ClassName is not ("Static" or "Button"))))
            throw new InvalidDataException("Чужой или чрезмерный список нативных элементов окна.");
        if (sample.Accessibility is not { } a) return;
        UiDialogVisualProof.Validate(a.DialogVisual, sample.Pid, sample.WindowHandle);
        UiOpenMenu.Validate(a.OpenMenu, sample.Pid, sample.WindowHandle);
        if (a.FileSelection is { } f && (f.Pid != sample.Pid || f.ListHandle <= 0 || f.Status is not ("complete" or "unbound" or "unsupported" or "noSingleSelection" or "excluded" or "error") ||
            f.IdentityMethod is not ("native" or "anchoredAlias") || f.Name?.Length > 512 || f.ItemType?.Length > 128 || f.Error?.Length > 2048 || f.CandidateNames.Length > 513 || f.CandidateNames.Any(n => n.Length > 512) ||
            new[] { f.Before, f.After }.Any(c => c != null && (c.FileName.Length > 512 || c.Folder.Items.Length > 32 || c.Folder.Items.Any(n => n.Length > 512)))))
            throw new InvalidDataException("Некорректные метаданные выбранной строки файла.");
        UiContainerMetadata.Validate(a.FileSelection?.ContainerChecks, sample.Pid);
        if (a.Scope is not ("fullTree" or "dialogControls") || a.Pid != sample.Pid || a.WindowHandle != sample.WindowHandle || a.Status is not ("pending" or "complete" or "truncated" or "error") || a.Nodes.Length > 256 ||
            a.Nodes.Where((n, i) => n.Index != i || n.Parent >= i || n.Parent < -1 || n.Pid != sample.Pid || n.ContentExcluded && (n.Name != "" || n.Value != null || n.ExpandCollapseState != null) ||
                n.ExpandCollapseState is not (null or "Collapsed" or "Expanded" or "PartiallyExpanded" or "LeafNode") || n.ExpandCollapseState != null && n.ControlType is not ("ControlType.Button" or "ControlType.ComboBox") || n.Name.Length > 512 || n.AutomationId.Length > 512 || n.ClassName.Length > 512 || n.Value?.Length > 512 || n.Value != null && n.ControlType != "ControlType.ComboBox").Any())
            throw new InvalidDataException("Чужое, парольное или некорректное дерево доступности; оно не является доказательством выбора.");
    }
}
