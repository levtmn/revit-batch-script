using System.Text.Json;

namespace RevitBatch.Core;

public sealed record BatchContentResult(bool Passed, string[] Issues, VerificationComparison? Comparison);

// Independent review of a batch-bound use of the existing temporary detached verifier.
public static class BatchContentReview
{
    public static BatchContentResult Review(string directory)
    {
        List<string> issues = []; VerificationComparison? comparison = null;
        try
        {
            var logs = Path.Combine(directory, "_logs");
            var manifestPath = Path.Combine(logs, "session-1.manifest.json");
            var manifest = Contract.ReadJson<SessionManifest>(manifestPath);
            manifest.Validate(manifest.Token, Contract.BuildId, manifestPath);
            var target = manifest.Verification ?? throw new InvalidDataException("Нет цели сравнения.");
            if (manifest.Operation != "verify-detach" || target.Batch == null || !VerificationTarget.SamePath(directory, manifest.RunDirectory))
                throw new InvalidDataException("Проверка не связана с пакетным результатом.");
            using var plan = JsonDocument.Parse(File.ReadAllText(Path.Combine(logs, "run-plan.json")));
            var p = plan.RootElement;
            if (p.GetProperty("runId").GetString() != manifest.RunId || p.GetProperty("buildId").GetString() != manifest.BuildId ||
                p.GetProperty("operation").GetString() != manifest.Operation || p.GetProperty("verification").GetRawText() != JsonSerializer.SerializeToElement(target, Contract.Json).GetRawText())
                throw new InvalidDataException("План сравнения не совпадает с манифестом.");
            var launcher = ParallelProbeReview.Events(directory, manifest.RunId, "launcher");
            if (launcher.Count(e => e.Type == "launcherStarting" && e.Data.GetProperty("command").GetString() == "--verify-batch-content") != 1)
                throw new InvalidDataException("Нет команды пакетного сравнения.");
            var events = ParallelProbeReview.Events(directory, manifest.RunId, "session-1");
            var id = Contract.ReadJson<ProcessIdentity>(Path.Combine(logs, "session-1.pid.json"));
            var claim = Contract.ReadJson<SessionClaim>(Path.Combine(logs, "session-1.claim.json"));
            DiagnosticEvent One(string type) => events.Single(e => e.Type == type);
            var boot = One("bootstrapValidated"); var initialized = One("applicationInitialized"); var ready = One("ready"); var options = One("verificationOptions");
            var callbacks = events.Where(e => e.Type == "externalEventRaised").ToArray();
            if (claim != new SessionClaim(manifest.RunId, 1, manifest.BuildId, id.Pid, id.StartedUtc) || id.Pid <= 0 ||
                events.Any(e => e.Pid != id.Pid || e.SessionIndex != 1 || e.SchemaVersion != Contract.SchemaVersion) ||
                boot.Data.GetProperty("pid").GetInt32() != id.Pid || boot.Data.GetProperty("fileVersion").GetString() != Contract.RevitVersion ||
                boot.Data.GetProperty("processStart").GetDateTimeOffset() != id.StartedUtc || ready.Data.GetProperty("pid").GetInt32() != id.Pid ||
                ready.Data.GetProperty("username").GetString() != target.RevitUser || ready.Data.GetProperty("buildId").GetString() != manifest.BuildId ||
                ready.Data.GetProperty("versionBuild").GetString() != Contract.RevitVersion || !Path.IsPathFullyQualified(ready.Data.GetProperty("journalPath").GetString()!) ||
                callbacks.Length != 1 || callbacks[0].Data.GetProperty("result").GetString() != "Accepted" ||
                !(boot.Sequence < initialized.Sequence && initialized.Sequence < callbacks[0].Sequence && callbacks[0].Sequence < ready.Sequence && ready.Sequence < options.Sequence) ||
                events.Zip(events.Skip(1)).Any(x => x.First.TimestampUtc > x.Second.TimestampUtc || x.First.ElapsedMs > x.Second.ElapsedMs))
                throw new InvalidDataException("Не подтверждены процесс, пользователь или порядок событий.");
            string[] known = ["bootstrapValidated", "applicationInitialized", "externalEventRaised", "ready", "verificationOptions", "verificationOpening", "apiStarting", "apiReturned", "verificationSnapshot", "verificationInventoryWritten", "verificationDocumentsClosed", "verificationCompared", "verificationCompleted"];
            if (events.Any(e => !known.Contains(e.Type)) || options.Data.GetProperty("runId").GetString() != target.RunId ||
                options.Data.GetProperty("sourcePath").GetString() != target.SourcePath || !VerificationTarget.SamePath(options.Data.GetProperty("outputPath").GetString()!, target.OutputPath) ||
                options.Data.GetProperty("sha256").GetString() != target.Sha256 || options.Data.GetProperty("audit").GetBoolean() != target.Audit ||
                options.Data.GetProperty("openAllWorksets").GetBoolean() != target.OpenAllWorksets || options.Data.GetProperty("saveOrSynchronize").GetBoolean() ||
                !options.Data.GetProperty("temporarySourceDetached").GetBoolean() || options.Data.GetProperty("storedUiDefaultTested").GetBoolean() || options.Data.GetProperty("sourceComparison").GetString() != "current server state")
                throw new InvalidDataException("Обнаружены неизвестные действия или неверные параметры сравнения.");
            var roles = target.OpenAllWorksets ? new[] { "source", "controlled" } : new[] { "source", "controlled", "result-all-open" };
            long previous = options.Sequence;
            foreach (var role in roles)
            {
                var open = events.Single(e => e.Type == "verificationOpening" && e.Stage == role);
                var start = events.Single(e => e.Type == "apiStarting" && e.Stage == "Verify." + role + ".OpenDocumentFile");
                var returned = events.Single(e => e.Type == "apiReturned" && e.Stage == "Verify." + role + ".OpenDocumentFile");
                var snapshot = events.Single(e => e.Type == "verificationSnapshot" && e.Stage == role);
                var close = events.Single(e => e.Type == "apiStarting" && e.Stage == "Verify." + role + ".CloseWithoutSaving");
                var closed = events.Single(e => e.Type == "apiReturned" && e.Stage == "Verify." + role + ".CloseWithoutSaving");
                if (!(previous < open.Sequence && open.Sequence < start.Sequence && start.Sequence < returned.Sequence && returned.Sequence < snapshot.Sequence && snapshot.Sequence < close.Sequence && close.Sequence < closed.Sequence))
                    throw new InvalidDataException("Нарушен порядок открытия и закрытия " + role);
                if (open.Data.GetProperty("detach").GetBoolean() != (role == "source") || !open.Data.GetProperty("background").GetBoolean() ||
                    open.Data.GetProperty("all").GetBoolean() != (role != "controlled" || target.OpenAllWorksets) ||
                    open.Data.GetProperty("audit").GetBoolean() != (role == "source" && target.Audit))
                    throw new InvalidDataException("Неверные параметры открытия " + role);
                var path = open.Data.GetProperty("path").GetString()!;
                if (role == "source" ? RsnPath.Parse(path).Normalized != target.SourcePath : !VerificationTarget.SamePath(path, target.OutputPath))
                    throw new InvalidDataException("Открыт не тот файл " + role);
                previous = closed.Sequence;
            }
            if (events.Count(e => e.Type == "verificationOpening") != roles.Length || events.Count(e => e.Type == "verificationSnapshot") != roles.Length ||
                events.Count(e => e.Type is "apiStarting" or "apiReturned") != roles.Length * 4 ||
                One("verificationDocumentsClosed").Data.GetProperty("documentsAfter").GetInt32() != 0 || One("verificationDocumentsClosed").Sequence <= previous)
                throw new InvalidDataException("Лишние API-вызовы или открытые документы после сравнения.");
            ModelInventory Read(string name)
            {
                var file = Path.Combine(logs, name); var item = events.Single(e => e.Type == "verificationInventoryWritten" && e.Data.GetProperty("name").GetString() == name);
                if (item.Data.GetProperty("sha256").GetString() != Contract.Hash(file) || item.Data.GetProperty("length").GetInt64() != new FileInfo(file).Length)
                    throw new InvalidDataException("Инвентаризация изменилась: " + name);
                var inventory = Contract.ReadJson<ModelInventory>(file);
                if (inventory.Snapshot.Worksets.Select(w => w.Id).Distinct().Count() != inventory.Snapshot.Worksets.Length || inventory.Elements.Select(w => w.Id).Distinct().Count() != inventory.Elements.Length)
                    throw new InvalidDataException("Повтор рабочих наборов в инвентаризации.");
                if (!inventory.Elements.Select(e => e.Id).Order().SequenceEqual(inventory.Snapshot.Worksets.Where(w => w.Content != null).Select(w => w.Id).Order()))
                    throw new InvalidDataException("Лишние или отсутствующие элементы набора.");
                foreach (var w in inventory.Snapshot.Worksets.Where(w => w.Content != null))
                {
                    var entry = inventory.Elements.Single(e => e.Id == w.Id);
                    if (entry.UniqueIds.Distinct(StringComparer.Ordinal).Count() != entry.UniqueIds.Length || ContentFingerprint.Create(entry.UniqueIds) != w.Content)
                        throw new InvalidDataException("Идентификаторы элементов не совпадают с хешем.");
                }
                var snapshot = events.Single(e => e.Type == "verificationSnapshot" && e.Stage == inventory.Snapshot.Role);
                if (snapshot.Data.GetRawText() != JsonSerializer.SerializeToElement(inventory.Snapshot, Contract.Json).GetRawText() || item.Sequence <= snapshot.Sequence)
                    throw new InvalidDataException("Снимок не совпадает с инвентаризацией: " + name);
                return inventory;
            }
            var source = Read("verification-source.json"); var controlled = Read("verification-controlled.json"); var output = Read("verification-output.json");
            if (source.Snapshot.Role != "source" || controlled.Snapshot.Role != "controlled" ||
                output.Snapshot.Role != (target.OpenAllWorksets ? "controlled" : "result-all-open"))
                throw new InvalidDataException("Роли инвентаризаций не соответствуют плану.");
            if (events.Count(e => e.Type == "verificationInventoryWritten") != 3 ||
                events.Where(e => e.Type == "verificationInventoryWritten").Any(e => e.Sequence >= One("verificationDocumentsClosed").Sequence))
                throw new InvalidDataException("Лишняя или поздняя инвентаризация.");
            var expectedModel = target.Batch.Models.Single(m => VerificationTarget.SamePath(m.OutputPath, target.OutputPath));
            var expectedWorksets = expectedModel.Worksets.Select(w => (w.Id, w.Name)).OrderBy(w => w.Id).ToArray();
            foreach (var inventory in new[] { source, controlled, output })
                if (!inventory.Snapshot.Worksets.Select(w => (w.Id, w.Name)).OrderBy(w => w.Id).SequenceEqual(expectedWorksets))
                    throw new InvalidDataException("Состав наборов не соответствует сохранённому заданию.");
            using var summary = JsonDocument.Parse(File.ReadAllText(Path.Combine(logs, "verification-summary.json")));
            var root = summary.RootElement;
            if (root.GetProperty("target").GetRawText() != JsonSerializer.SerializeToElement(target, Contract.Json).GetRawText()) throw new InvalidDataException("Цель итога изменилась.");
            var finalHash = root.GetProperty("finalSha256").GetString();
            comparison = VerificationComparison.Compare(source, controlled.Snapshot, output, target.OpenAllWorksets, target.OutputPath, finalHash == target.Sha256 && Contract.Hash(target.OutputPath) == target.Sha256);
            if (JsonSerializer.SerializeToElement(comparison, Contract.Json).GetRawText() != root.GetProperty("comparison").GetRawText() ||
                JsonSerializer.SerializeToElement(comparison, Contract.Json).GetRawText() != One("verificationCompared").Data.GetRawText() || !comparison.Passed)
                throw new InvalidDataException("Сравнение содержимого не подтвердилось.");
            if (One("verificationCompared").Sequence <= One("verificationDocumentsClosed").Sequence)
                throw new InvalidDataException("Сравнение выполнено до закрытия документов.");
            var done = One("verificationCompleted"); var result = Contract.ReadJson<SessionResult>(Path.Combine(logs, "session-1.result.json"));
            if (done.Sequence <= One("verificationCompared").Sequence || done.Data.GetProperty("outcome").GetString() != "contentVerified" ||
                !VerificationTarget.SamePath(done.Data.GetProperty("outputPath").GetString()!, target.OutputPath) || result.RunId != manifest.RunId || result.SessionIndex != 1 || result.Outcome != "contentVerified" || result.Error != null ||
                result.OutputPath == null || !VerificationTarget.SamePath(result.OutputPath, target.OutputPath) || result.FinishedUtc < done.TimestampUtc)
                throw new InvalidDataException("Нет полного результата сравнения.");
            var monitor = ParallelProbeReview.Events(directory, manifest.RunId, "session-launcher");
            var confirmed = monitor.Single(e => e.Type == "confirmed"); var starting = monitor.Single(e => e.Type == "processStarting");
            var started = monitor.Single(e => e.Type == "processStarted"); var finished = monitor.Single(e => e.Type == "sessionFinished");
            if (monitor.Count != 4 || monitor.Any(e => e.Pid != launcher[0].Pid || e.SessionIndex != 0) ||
                !(confirmed.Sequence < starting.Sequence && starting.Sequence < started.Sequence && started.Sequence < finished.Sequence) ||
                !VerificationTarget.SamePath(confirmed.Data.GetProperty("runDirectory").GetString()!, directory) ||
                !VerificationTarget.SamePath(starting.Data.GetProperty("exe").GetString()!, boot.Data.GetProperty("exe").GetString()!) ||
                started.Data.GetProperty("pid").GetInt32() != id.Pid || started.Data.GetProperty("startedUtc").GetDateTimeOffset() != id.StartedUtc ||
                finished.TimestampUtc < result.FinishedUtc || finished.Data.GetProperty("result").Deserialize<SessionResult>(Contract.Json) != result)
                throw new InvalidDataException("Launcher не подтвердил собственный процесс и итог.");
        }
        catch (Exception ex) { issues.Add(ex.Message); }
        return new(issues.Count == 0, issues.ToArray(), comparison);
    }
}
