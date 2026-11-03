using System.Text.Json;

namespace RevitBatch.Core;

public sealed record UiSelectionReview(bool Passed, string[] Issues, int TargetSamples, bool DefaultValueVerified = false, bool ProposedAllObserved = false,
    int SamplesObserved = 0, bool StableTargetObserved = false, int ProposedAllSamples = 0, bool SourceHashUnchanged = false,
    int SourceModelsValidated = 0, int? DocumentsAfter = null, bool CollectionCompleted = false, bool SourceHashCompared = false, bool AfterHashPhaseValid = false, int SelectedFileSamples = 0, bool StableSelectedFileObserved = false, int AnchoredAliasSamples = 0, int BoundDialogImages = 0,
    int BoundMenuSamples = 0, bool StableMenuObserved = false, int BoundMenuImages = 0,
    UiMenuProposalReview? MenuProposal = null, int CentralOpenReadySamples = 0);
public static class UiSelection
{
    public const string Operation = "inspect-ui-selection";
    public static UiSelectionReview Review(string directory, bool choice = false, bool menu = false)
    {
        choice |= menu;
        var samples = 0; var observed = 0; var proposals = 0; var stable = false; var proposalStable = false; var hash = false; var models = 0; int? documents = null; var complete = false; var hashCompared = false; var hashPhase = false; var selectedFiles = 0; var selectedStable = false; var aliases = 0;
        var issues = new List<string>();
        var images = 0; var imageAttempts = 0;
        var menuSamples = 0; var menuImages = 0; var menuAttempts = 0; var menuStable = false;
        DiagnosticEvent? previousMenu = null; string? menuIdentity = null;
        var menuProposal = menu ? new UiMenuProposal() : null;
        var centralReady = 0;
        void Check(Action check) { try { check(); } catch (Exception ex) { issues.Add(ex.Message); } }
        try
        {
            var logs = Path.Combine(directory, "_logs"); var m = Contract.ReadJson<SessionManifest>(Path.Combine(logs, "session-1.manifest.json"));
            m.Validate(m.Token, Contract.BuildId, Path.Combine(logs, "session-1.manifest.json"));
            var operation = menu ? UiOpenMenu.Operation : choice ? UiChoice.Operation : Operation;
            if (m.Operation != operation || !VerificationTarget.SamePath(directory, m.RunDirectory)) throw new InvalidDataException("Другая операция/папка осмотра выбора.");
            var p = Contract.ReadJson<JsonElement>(Path.Combine(logs, "run-plan.json")); var t = m.SavedFailures!; var model = t.Models[0];
            if (p.GetProperty("operation").GetString() != operation || p.GetProperty("runId").GetString() != m.RunId || p.GetProperty("buildId").GetString() != m.BuildId ||
                !VerificationTarget.SamePath(p.GetProperty("runDirectory").GetString()!, directory) || p.GetProperty("source").GetString() != m.SourcePath ||
                p.GetProperty("mode").GetString() != "detach" || p.GetProperty("audit").GetBoolean() || !p.GetProperty("openAllWorksets").GetBoolean() ||
                p.GetProperty("savedFailures").GetRawText() != JsonSerializer.SerializeToElement(t, Contract.Json).GetRawText()) throw new InvalidDataException("План осмотра не связан с источником.");
            var launcher = ParallelProbeReview.Events(directory, m.RunId, "launcher");
            if (launcher.Count(e => e.Type == "launcherStarting") != 1 || launcher.Single(e => e.Type == "launcherStarting").Data.GetProperty("command").GetString() != (menu ? "--inspect-open-menu" : choice ? "--inspect-workset-choice" : "--inspect-ui-selection")) throw new InvalidDataException("Команда запуска не соответствует осмотру.");
            var es = ParallelProbeReview.Events(directory, m.RunId, "session-1");
            DiagnosticEvent One(string type)
            {
                var matches = es.Where(e => e.Type == type).ToArray();
                if (matches.Length != 1) throw new InvalidDataException($"Ожидалось одно событие «{type}», получено: {matches.Length}.");
                return matches[0];
            }
            var id = Contract.ReadJson<ProcessIdentity>(Path.Combine(logs, "session-1.pid.json")); var claim = Contract.ReadJson<SessionClaim>(Path.Combine(logs, "session-1.claim.json"));
            var boot = One("bootstrapValidated"); var ready = One("ready");
            if (id.Pid <= 0 || claim != new SessionClaim(m.RunId, 1, m.BuildId, id.Pid, id.StartedUtc) || es.Any(e => e.Pid != id.Pid || e.SessionIndex != 1 || e.SchemaVersion != Contract.SchemaVersion) ||
                boot.Sequence >= ready.Sequence || boot.Data.GetProperty("pid").GetInt32() != id.Pid || boot.Data.GetProperty("processStart").GetDateTimeOffset() != id.StartedUtc || boot.Data.GetProperty("fileVersion").GetString() != Contract.RevitVersion ||
                ready.Data.GetProperty("pid").GetInt32() != id.Pid || ready.Data.GetProperty("versionBuild").GetString() != Contract.RevitVersion || ready.Data.GetProperty("buildId").GetString() != m.BuildId || ready.Data.GetProperty("username").GetString() != t.RevitUser ||
                !Path.IsPathFullyQualified(ready.Data.GetProperty("journalPath").GetString()!) || es.Zip(es.Skip(1)).Any(x => x.First.TimestampUtc > x.Second.TimestampUtc || x.First.ElapsedMs > x.Second.ElapsedMs)) throw new InvalidDataException("Нет строгой идентичности процесса/времени.");
            // Partial facts below require bound source/process/command, but never turn a failed gate into a pass.
            var known = new HashSet<string>(["bootstrapValidated", "applicationInitialized", "ready", "externalEventRaised", "uiDefaultStarted", "uiDefaultFileBefore", "uiDefaultOpenRequested", "uiDefaultOpenPosted", "uiDefaultSample", "uiSelectionCancelled", "uiDefaultFileAfter", "uiDefaultSourceValidated", "uiSelectionCompleted"]);
            foreach (var e in es.Where(e => !known.Contains(e.Type)))
                issues.Add(e.Type == "uiDefaultDialog" ? "Наблюдалось дополнительное окно: " + (e.Data.ValueKind == JsonValueKind.Object && e.Data.TryGetProperty("dialogId", out var dialogId) && dialogId.ValueKind == JsonValueKind.String ? dialogId.GetString() : "неизвестное") + "; отмена этого окна не доказывает отмену исходного «Открыть»." : "Недопустимое событие: " + e.Type + "; этап " + e.Stage + ".");
            var start = One("uiDefaultStarted"); var before = One("uiDefaultFileBefore"); var request = One("uiDefaultOpenRequested"); var posted = One("uiDefaultOpenPosted");
            if (!(ready.Sequence < start.Sequence && start.Sequence < before.Sequence && before.Sequence < request.Sequence && request.Sequence < posted.Sequence) ||
                start.Data.GetProperty("sourceRunId").GetString() != t.RunId || !VerificationTarget.SamePath(start.Data.GetProperty("outputPath").GetString()!, model.OutputPath) ||
                start.Data.GetProperty("documentsBefore").GetInt32() != 0 || start.Data.GetProperty("expectedUiValue").GetString() != (menu ? "menuInspection" : "Все") || start.Data.GetProperty("automaticResponses").GetBoolean() ||
                start.Data.GetProperty("saveOrSynchronize").GetBoolean() || start.Data.GetProperty("apiOpenOptionsUsed").GetBoolean() || start.Data.GetProperty("storedDefaultValueRead").GetBoolean()) throw new InvalidDataException("Начальные условия/фазы осмотра не подтверждены.");
            foreach (var e in new[] { request, posted }) if (e.Data.GetProperty("command").GetString() != "OpenProject" || e.Data.GetProperty("commandId").GetString() != "ID_APPMENU_PROJECT_OPEN") throw new InvalidDataException("Другая команда UI.");
            if (!VerificationTarget.SamePath(request.Data.GetProperty("outputPath").GetString()!, model.OutputPath)) throw new InvalidDataException("Другая цель UI.");
            bool FileMatches(DiagnosticEvent e) => VerificationTarget.SamePath(e.Data.GetProperty("outputPath").GetString()!, model.OutputPath) && e.Data.GetProperty("length").GetInt64() == model.Length && e.Data.GetProperty("sha256").GetString() == model.Sha256;
            if (!FileMatches(before)) throw new InvalidDataException("Начальный хеш не связан с источником.");
            var cancels = es.Where(e => e.Type == "uiSelectionCancelled").ToArray();
            var cancelSequence = cancels.Length == 1 ? cancels[0].Sequence : long.MaxValue;
            Check(() =>
            {
                var after = One("uiDefaultFileAfter");
                if (!VerificationTarget.SamePath(after.Data.GetProperty("outputPath").GetString()!, model.OutputPath)) throw new InvalidDataException("Завершающий хеш относится к другому файлу.");
                var value = after.Data.GetProperty("sha256").GetString(); var length = after.Data.GetProperty("length").GetInt64();
                if (value == null || value.Length != 64 || !value.All(Uri.IsHexDigit) || length < 0) throw new InvalidDataException("Завершающий размер или SHA-256 некорректен.");
                hashCompared = true; hash = FileMatches(after);
                if (!hash) throw new InvalidDataException("Записанные размер/SHA-256 исходного файла до и после различаются.");
            });
            Check(() =>
            {
                var cancel = One("uiSelectionCancelled"); var after = One("uiDefaultFileAfter");
                if (!(posted.Sequence < cancel.Sequence && cancel.Sequence < after.Sequence)) throw new InvalidDataException("Завершающий хеш получен вне требуемой фазы после отмены.");
                hashPhase = true;
            });
            Check(() => { var validated = One("uiDefaultSourceValidated"); if (validated.Sequence <= One("uiDefaultFileAfter").Sequence || validated.Data.GetProperty("sourceRunId").GetString() != t.RunId || validated.Data.GetProperty("modelsValidated").GetInt32() != t.Models.Length) throw new InvalidDataException("Повторная проверка источника не подтверждена."); models = t.Models.Length; });
            DiagnosticEvent? previous = null; long previousWindow = 0; DiagnosticEvent? previousProposal = null; string? previousChoice = null; DiagnosticEvent? previousSelected = null; string? selectedIdentity = null;
            foreach (var e in es.Where(e => e.Type == "uiDefaultSample")) Check(() =>
            {
                observed++; var s = e.Data.Deserialize<UiDefaultSample>(Contract.Json)!;
                if (e.Sequence <= posted.Sequence || e.Sequence >= cancelSequence || s.Pid != id.Pid || s.WindowHandle <= 0 || s.ClassName != "#32770") throw new InvalidDataException("Чужой или поздний снимок.");
                UiDefault.CheckInventory(s);
                if (s.Accessibility?.DialogVisual is { } visual)
                {
                    if (menu || !choice || ++imageAttempts > 2) throw new InvalidDataException("Изображение окна вне своего режима или превышен предел двух попыток.");
                    if (UiDialogVisualProof.Bound(visual, s, model.OutputPath, id.Pid)) images++;
                    else if (visual.Status == "complete") throw new InvalidDataException("Изображение не связано с текущим выбранным файлом/окном.");
                }
                if (s.Accessibility?.OpenMenu is { } popup)
                {
                    if (!menu || popup.Status != "absent" && ++menuAttempts > 2) throw new InvalidDataException("Сведения меню вне своего режима или превышен предел двух попыток.");
                    if (UiOpenMenu.Bound(popup, s, model.OutputPath, id.Pid))
                    {
                        menuSamples++; menuImages++;
                        var identity = JsonSerializer.Serialize(new { popup.Before, popup.DialogBefore, popup.ContextBefore,
                            runtimeId = s.Accessibility.FileSelection?.ContainerChecks?.FirstOrDefault()?.List?.RuntimeId }, Contract.Json);
                        if (previousMenu != null && identity == menuIdentity && e.ElapsedMs - previousMenu.ElapsedMs >= 300) menuStable = true;
                        previousMenu = e; menuIdentity = identity;
                        menuProposal!.Observe(e, model.OutputPath, id.Pid);
                        try { UiCentralOpenReadiness.Check(s, model.OutputPath, id.Pid); centralReady++; }
                        catch (InvalidDataException) { /* Partial observation: the original inspection verdict is unchanged. */ }
                    }
                    else if (popup.Status == "complete") throw new InvalidDataException("Меню не связано с текущим выбранным файлом/окном.");
                }
                if (!s.Complete || string.IsNullOrWhiteSpace(s.FilePath) || !Path.IsPathFullyQualified(s.FilePath) || !VerificationTarget.SamePath(s.FilePath, model.OutputPath)) return;
                if (s.FilePathSource is not ("standardCommonDialog" or "revitFilename13006.edit1001") && !(choice && s.FilePathSource is "revitFilename13006.edit1001+folder13001" or "revitFilename13006.edit1001+selectedFile")) throw new InvalidDataException("Путь не получен из текущего поля/выбранной строки.");
                if (choice && s.FilePathSource == "revitFilename13006.edit1001+folder13001" && (s.FileNameText == null || UiChoice.ResolveFile(s.FileNameText, s.Combos.Single(c => c.ControlId == 13001), model.OutputPath) != s.FilePath)) throw new InvalidDataException("Иерархия папки и текущее имя не подтверждают путь.");
                if (choice && s.FilePathSource == "revitFilename13006.edit1001+selectedFile" && UiFileSelectionProof.FromSample(s, model.OutputPath, id.Pid) != s.FilePath) throw new InvalidDataException("Выбранная строка/контекст/единственный файл не подтверждают путь.");
                samples++;
                if (previous != null && previousWindow == s.WindowHandle && e.ElapsedMs - previous.ElapsedMs >= 300) stable = true;
                previous = e; previousWindow = s.WindowHandle;
                if (!choice) return;
                if (s.Accessibility?.FileSelection is { } selection && UiFileSelectionProof.FromSample(s, model.OutputPath, id.Pid) == model.OutputPath)
                {
                    selectedFiles++; if (selection.IdentityMethod == "anchoredAlias") aliases++;
                    var identity = JsonSerializer.Serialize(new { s.WindowHandle, selection.ListHandle, selection.IdentityMethod,
                        runtimeId = selection.ContainerChecks?.FirstOrDefault()?.List?.RuntimeId }, Contract.Json);
                    if (previousSelected != null && identity == selectedIdentity && e.ElapsedMs - previousSelected.ElapsedMs >= 300) selectedStable = true;
                    previousSelected = e; selectedIdentity = identity;
                }
                if (menu) return;
                if (!UiChoice.ProposedAll(s, model.OutputPath, id.Pid)) throw new InvalidDataException("Нет видимого выбранного «Все» в поле рабочих наборов 2389.");
                var currentChoice = JsonSerializer.Serialize(UiDefault.SelectedAll(s, model.OutputPath, id.Pid), Contract.Json);
                proposals++;
                if (previousProposal != null && previousChoice == currentChoice && e.ElapsedMs - previousProposal.ElapsedMs >= 300 && previousProposal.Data.GetProperty("windowHandle").GetInt64() == s.WindowHandle) proposalStable = true;
                previousChoice = currentChoice; previousProposal = e;
            });
            if (observed > 128 || !stable) issues.Add("Нет двух устойчивых собственных снимков полного пути выбранного RVT.");
            if (choice && !menu && !proposalStable) issues.Add("Нет двух устойчивых наблюдений видимого предложенного «Все».");
            if (menu && (!menuStable || !selectedStable)) issues.Add("Нет двух устойчивых снимков собственного меню и выбранного файла; верните частичный TXT без повтора.");
            Check(() =>
            {
                var cancel = One("uiSelectionCancelled"); var after = One("uiDefaultFileAfter"); var validated = One("uiDefaultSourceValidated"); var done = One("uiSelectionCompleted");
                var callbacks = es.Where(e => e.Type == "externalEventRaised").ToArray();
                if (!(posted.Sequence < cancel.Sequence && cancel.Sequence < after.Sequence && after.Sequence < validated.Sequence && validated.Sequence < done.Sequence) ||
                    callbacks.Length != 2 || callbacks.Any(e => e.Data.GetProperty("result").GetString() != "Accepted") || callbacks[0].Sequence >= ready.Sequence || callbacks[1].Sequence <= cancel.Sequence || callbacks[1].Sequence >= after.Sequence ||
                    done.Data.GetProperty("defaultValueVerified").GetBoolean() || done.Data.GetProperty("localFileOperation").GetBoolean()) throw new InvalidDataException("Нет полных фаз завершения/двух callbacks/ограничений осмотра.");
                documents = done.Data.GetProperty("documentsAfter").GetInt32();
                if (documents != 0) throw new InvalidDataException("После осмотра остались открытые документы.");
                var r = Contract.ReadJson<SessionResult>(Path.Combine(logs, "session-1.result.json"));
                if (r.RunId != m.RunId || r.SessionIndex != 1 || r.Outcome != (menu ? "uiOpenMenuInspected" : "uiSelectionInspected") || r.OutputPath != null || r.Error != null || r.FinishedUtc < done.TimestampUtc) throw new InvalidDataException("Нет связанного результата осмотра.");
                complete = true;
            });
        }
        catch (Exception ex) { issues.Add(ex.Message); }
        return new(issues.Count == 0, issues.Distinct().ToArray(), samples, false, choice && !menu && proposalStable, observed, stable, proposals, hash, models, documents, complete, hashCompared, hashPhase, selectedFiles, selectedStable, aliases, images, menuSamples, menuStable, menuImages,
            menuProposal?.Finish(issues.Count == 0), centralReady);
    }
}
