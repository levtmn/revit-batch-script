using System.Text.Json;

namespace RevitBatch.Core;

public sealed record BatchInterruptedApi(int ModelIndex, string SourcePath, string Stage);

internal static class BatchInterruptedApiReview
{
    internal static BatchInterruptedApi? Find(ParallelProbePlan plan, ParallelSessionReview session, IReadOnlyList<DiagnosticEvent> monitor)
    {
        try
        {
            if (session.Ready == null || session.Pid == null || string.IsNullOrWhiteSpace(session.RevitUser)) return null;
            var exit = monitor.Single(e => e.Type == "parallelProcessExitedWithoutResult" && e.Data.GetProperty("sessionIndex").GetInt32() == session.SessionIndex);
            if (!exit.Data.GetProperty("readyObserved").GetBoolean()) return null;
            var events = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, "session-" + session.SessionIndex);
            if (events.Any(e => e.Pid != session.Pid || e.SessionIndex != session.SessionIndex || e.TimestampUtc > exit.TimestampUtc)) return null;
            var models = BatchLocal.Models(plan, session.SessionIndex, session.RevitUser);
            DiagnosticEvent? pending = null; var seen = new HashSet<(int, string)>();
            foreach (var e in events.Where(e => e.Type is "apiStarting" or "apiReturned"))
            {
                var index = e.Data.GetProperty("modelIndex").GetInt32();
                if (index < 1 || index > models.Length || e.Stage is not ("CreateNewLocal" or "OpenAndActivateDocument" or "Save" or "SaveAs" or "RelinquishOwnership") ||
                    plan.Batch!.Mode == "local" && e.Stage is ("SaveAs" or "RelinquishOwnership") || plan.Batch.Mode == "detach" && e.Stage is ("CreateNewLocal" or "Save") ||
                    !VerificationTarget.SamePath(e.Data.GetProperty("outputPath").GetString()!, Path.Combine(plan.RunDirectory, models[index - 1].OutputFileName)) ||
                    e.Data.TryGetProperty("sourcePath", out var source) && source.GetString() != models[index - 1].SourcePath) return null;
                if (e.Type == "apiStarting")
                {
                    if (pending != null || !seen.Add((index, e.Stage))) return null;
                    pending = e;
                }
                else
                {
                    if (pending == null || pending.Stage != e.Stage || pending.Data.GetProperty("modelIndex").GetInt32() != index || pending.Sequence >= e.Sequence) return null;
                    pending = null;
                }
            }
            if (pending == null || pending.Sequence <= session.Ready.Sequence) return null;
            var modelIndex = pending.Data.GetProperty("modelIndex").GetInt32();
            return new(modelIndex, models[modelIndex - 1].SourcePath, pending.Stage);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException or FormatException)
        { return null; }
    }
}
