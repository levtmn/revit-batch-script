using System.Text.Json;

namespace RevitBatch.Core;

public sealed record ParallelQueueCheckpoint(string RunId, int SessionIndex, ProbeQueueModel[] Models,
    ProbeModelResult[] Results, bool IsComplete, bool AllSavesVerified);

// Fixed Stage 1 queues, not the general list-driven launcher.
public static class ParallelQueueProbe
{
    public const string Operation = "probe-parallel-queue";
    public const string ThreeOperation = "probe-three-queues";
    public static string[] Sources(int index) => index switch
    {
        1 => ["RSN://revit/Test/Test_S2_R25.rvt", "RSN://revit/Test/Test_S1_R25.rvt"],
        2 => ["RSN://revit/Test/AR/Test_S1_AR_R25.rvt", "RSN://revit/Test/AR/Test_S2_AR_R25.rvt"],
        3 => ["RSN://revit/Test/AR/AR1/Test_S1_AR1_R25.rvt", "RSN://revit/Test/AR/AR1/Test_S2_AR1_R25.rvt"],
        _ => throw new InvalidDataException("Параллельные очереди допускают только сеансы 1–3.")
    };

    public static void Verify(ParallelProbePlan plan, int index, IReadOnlyList<DiagnosticEvent> events,
        DiagnosticEvent ready, SessionResult result, ParallelQueueCheckpoint progress)
    {
        var user = ready.Data.GetProperty("username").GetString();
        if (string.IsNullOrWhiteSpace(user)) throw new InvalidDataException("Не подтверждено имя пользователя Revit для очереди.");
        var sources = plan.Sources(index);
        var models = plan.Batch != null ? BatchLocal.Models(plan, index, user) : new ProbeQueue(sources, user).Models.ToArray();
        var count = models.Length;
        var planned = events.Single(e => e.Type == "sequencePlanned");
        var started = events.Single(e => e.Type == "parallelQueueStarted");
        if (started.Data.GetProperty("documentsBefore").GetInt32() != 0 ||
            !started.Data.GetProperty("sequenceSources").Deserialize<string[]>(Contract.Json)!.SequenceEqual(sources) || started.Sequence <= ready.Sequence || planned.Sequence <= started.Sequence ||
            planned.Data.GetProperty("revitUser").GetString() != user || planned.Data.GetProperty("automaticDialogActions").GetBoolean() ||
            !planned.Data.GetProperty("models").Deserialize<ProbeQueueModel[]>(Contract.Json)!.SequenceEqual(models))
            throw new InvalidDataException("План очереди или начальное состояние сеанса не подтверждены.");
        if (progress.RunId != plan.RunId || progress.SessionIndex != index || !progress.IsComplete || !progress.AllSavesVerified ||
            !progress.Models.SequenceEqual(models) || progress.Results.Length != count ||
            result.RunId != plan.RunId || result.SessionIndex != index || result.Outcome != "sequenceVerified" || result.Error != null || result.OutputPath != null)
            throw new InvalidDataException("Очередь не завершена либо её результат/контрольная точка не соответствуют сеансу.");
        var raises = events.Where(e => e.Type == "externalEventRaised").ToArray();
        if (raises.Length != count || raises.Any(e => e.Data.GetProperty("result").GetString() != "Accepted") || raises[0].Sequence >= ready.Sequence ||
            events.Count(e => e.Type == "options") != count || events.Count(e => e.Type == "sequenceModelStarting") != count ||
            events.Count(e => e.Type == "sequenceModelFinished") != count || events.Count(e => e.Type == "modelVerified") != count ||
            events.Count(e => e.Type == "apiStarting") != count * 3 || events.Count(e => e.Type == "apiReturned") != count * 3 ||
            events.Count(e => e.Type == "documentSnapshot" && e.Stage == "afterSave") != count)
            throw new InvalidDataException("Не подтверждены отдельные callback и все модели очереди.");
        if (plan.Batch != null)
        {
            var claims = events.Where(e => e.Type == "batchOutputReserved").ToArray();
            if (claims.Length != count || models.Any(m => claims.Count(e => e.Data.GetProperty("runId").GetString() == plan.RunId &&
                e.Data.GetProperty("sessionIndex").GetInt32() == index && e.Data.GetProperty("modelIndex").GetInt32() == m.Index &&
                e.Data.GetProperty("revitUser").GetString() == user && VerificationTarget.SamePath(e.Data.GetProperty("outputPath").GetString()!, Path.Combine(plan.RunDirectory, m.OutputFileName))) != 1))
                throw new InvalidDataException("Не подтверждено резервирование выходных имён своего сеанса.");
        }
        var previous = planned.Sequence;
        for (var i = 0; i < count; i++)
        {
            var model = models[i]; var path = Path.Combine(plan.RunDirectory, model.OutputFileName); var row = progress.Results[i];
            DiagnosticEvent ModelEvent(string type) => events.Single(e => e.Type == type && e.Data.GetProperty("modelIndex").GetInt32() == i + 1);
            var begin = ModelEvent("sequenceModelStarting"); var end = ModelEvent("sequenceModelFinished");
            var options = ModelEvent("options"); var o = options.Data;
            if (plan.Batch != null)
            {
                var claim = ModelEvent("batchOutputReserved");
                if (claim.Sequence <= begin.Sequence || claim.Sequence >= options.Sequence)
                    throw new InvalidDataException("Выходное имя не закреплено перед открытием модели.");
            }
            if (i > 0 && (raises[i].Sequence <= previous || raises[i].Sequence >= begin.Sequence))
                throw new InvalidDataException("Модель не запущена отдельным callback после предыдущей.");
            if (begin.Sequence <= previous || options.Sequence <= begin.Sequence || begin.Data.GetProperty("sourcePath").GetString() != model.SourcePath ||
                row.Model != model || row.Outcome != "savedVerified" || row.Error != null || row.OutputPath == null || !VerificationTarget.SamePath(row.OutputPath, path) ||
                row.StartedUtc > row.FinishedUtc || (i > 0 && row.StartedUtc < progress.Results[i - 1].FinishedUtc) ||
                o.GetProperty("sourcePath").GetString() != model.SourcePath || o.GetProperty("revitUser").GetString() != user || o.GetProperty("mode").GetString() != "local" ||
                o.GetProperty("audit").GetBoolean() || o.GetProperty("openAllWorksets").GetBoolean() || o.GetProperty("automaticDialogActions").GetBoolean() ||
                !VerificationTarget.SamePath(o.GetProperty("outputPath").GetString()!, path))
                throw new InvalidDataException("Неверные порядок, источник, параметры или результат модели очереди.");
            previous = options.Sequence;
            foreach (var api in new[] { "CreateNewLocal", "OpenAndActivateDocument", "Save" })
            {
                var a = events.Single(e => e.Type == "apiStarting" && e.Stage == api && e.Data.GetProperty("modelIndex").GetInt32() == i + 1);
                var z = events.Single(e => e.Type == "apiReturned" && e.Stage == api && e.Data.GetProperty("modelIndex").GetInt32() == i + 1);
                if (a.Sequence <= previous || z.Sequence <= a.Sequence ||
                    !VerificationTarget.SamePath(a.Data.GetProperty("outputPath").GetString()!, path) || !VerificationTarget.SamePath(z.Data.GetProperty("outputPath").GetString()!, path))
                    throw new InvalidDataException("Не подтверждена последовательная пара API модели очереди: " + api);
                previous = z.Sequence;
            }
            var snapshot = events.Single(e => e.Type == "documentSnapshot" && e.Stage == "afterSave" && e.Data.GetProperty("modelIndex").GetInt32() == i + 1);
            var s = snapshot.Data; var verified = ModelEvent("modelVerified");
            if (snapshot.Sequence <= previous || verified.Sequence <= snapshot.Sequence || end.Sequence <= verified.Sequence ||
                !s.GetProperty("isWorkshared").GetBoolean() || s.GetProperty("isDetached").GetBoolean() || s.GetProperty("isModified").GetBoolean() || s.GetProperty("isReadOnly").GetBoolean() ||
                !VerificationTarget.SamePath(s.GetProperty("pathName").GetString()!, path) ||
                !string.Equals(RsnPath.Parse(s.GetProperty("centralPath").GetString()!).Normalized, model.SourcePath, StringComparison.OrdinalIgnoreCase) ||
                s.GetProperty("worksets").EnumerateArray().Any(w => w.GetProperty("isOpen").GetBoolean()) ||
                verified.Data.GetProperty("length").GetInt64() <= 0 || !VerificationTarget.SamePath(verified.Data.GetProperty("outputPath").GetString()!, path) ||
                end.Data.GetProperty("result").Deserialize<ProbeModelResult>(Contract.Json) != row ||
                row.StartedUtc > begin.TimestampUtc || row.FinishedUtc < verified.TimestampUtc || row.FinishedUtc > end.TimestampUtc)
                throw new InvalidDataException("Сохранённый документ или событие результата модели очереди не подтверждены.");
            previous = end.Sequence;
        }
        var documents = events.Single(e => e.Type == "sequenceDocumentsChecked");
        var rows = documents.Data.GetProperty("documents").Deserialize<ProbeOpenDocument[]>(Contract.Json)!;
        var inventory = events.Single(e => e.Type == "parallelQueueDocumentsChecked");
        var completed = events.Single(e => e.Type == "sequenceCompleted");
        if (documents.Sequence <= previous || inventory.Sequence <= documents.Sequence || completed.Sequence <= inventory.Sequence ||
            inventory.Data.GetProperty("mainDocuments").GetInt32() != count || rows.Length != count || documents.Data.GetProperty("missingSuccessfulModels").GetArrayLength() != 0 ||
            completed.Data.GetProperty("missingSuccessfulModels").GetArrayLength() != 0 || completed.Data.GetProperty("outcome").GetString() != "sequenceVerified" ||
            !completed.Data.GetProperty("results").Deserialize<ProbeModelResult[]>(Contract.Json)!.SequenceEqual(progress.Results) || result.FinishedUtc < completed.TimestampUtc ||
            events.Any(e => e.Type is "sequenceFailed" or "probeFailed" or "failedToStart"))
            throw new InvalidDataException("Не подтверждены открытые документы и завершение очереди.");
        foreach (var model in models)
        {
            var path = Path.Combine(plan.RunDirectory, model.OutputFileName);
            if (rows.Count(d => VerificationTarget.SamePath(d.PathName, path) && d.IsWorkshared && !d.IsDetached && !d.IsModified && !d.IsReadOnly &&
                d.CentralPath != null && string.Equals(RsnPath.Parse(d.CentralPath).Normalized, model.SourcePath, StringComparison.OrdinalIgnoreCase)) != 1)
                throw new InvalidDataException("В конце очереди отсутствует её сохранённая модель или изменилось состояние документа.");
        }
    }
}
