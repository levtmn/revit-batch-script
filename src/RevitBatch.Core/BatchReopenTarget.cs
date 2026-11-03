using System.Security.Cryptography;
using System.Text.Json;

namespace RevitBatch.Core;

public sealed record BatchReopenWorkset(int Id, string Name, bool WasOpen);
public sealed record BatchReopenModel(int SessionIndex, int ModelIndex, string SourcePath, string OutputPath,
    long Length, string Sha256, BatchReopenWorkset[] Worksets);

// This captures files after the batch. The batch log currently records length, not a save-time hash.
public sealed record BatchReopenTarget(string RunDirectory, string RunId, string BuildId, string RevitUser,
    string Mode, bool Audit, bool OpenAllWorksets, BatchReopenModel[] Models)
{
    public static BatchReopenTarget Load(string directory)
    {
        directory = Path.GetFullPath(directory);
        if (directory.StartsWith(@"\\") || directory.StartsWith("//"))
            throw new InvalidDataException("Для повторного открытия нужна локальная папка результатов.");
        var plan = ParallelProbePlan.Load(directory);
        if (!BatchLocal.IsOperation(plan.JobOperation) || !plan.Queued || plan.Batch == null)
            throw new InvalidDataException("Требуется завершённое пакетное задание.");
        var review = ParallelProbeReview.Evaluate(directory);
        if (!review.Passed || review.Sessions.Length != plan.SessionCount || review.Sessions.Any(s => !s.Passed || string.IsNullOrWhiteSpace(s.RevitUser)) ||
            review.Sessions.Select(s => s.RevitUser).Distinct(StringComparer.Ordinal).Count() != 1)
            throw new InvalidDataException("Пакетное задание не подтверждено полностью; сохраните частичный отчёт.");
        var models = new List<BatchReopenModel>();
        foreach (var session in review.Sessions.OrderBy(s => s.SessionIndex))
        {
            var expected = BatchLocal.Models(plan, session.SessionIndex, session.RevitUser!);
            if (session.Models.Length != expected.Length) throw new InvalidDataException("Не совпадает число результатов сеанса.");
            var events = ParallelProbeReview.Events(directory, plan.RunId, "session-" + session.SessionIndex);
            if (events.Any(e => e.Type is "observerFailed" or "failureObserved"))
                throw new InvalidDataException("В исходном задании есть непроверенное сообщение или ошибка наблюдателя.");
            foreach (var dialog in events.Where(e => e.Type == "awaitingUser"))
            {
                var index = dialog.Data.GetProperty("modelIndex").GetInt32();
                var model = expected.Single(m => m.Index == index); var output = Path.Combine(directory, model.OutputFileName);
                var opened = events.Single(e => e.Type == "apiStarting" && e.Stage == "OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32() == index);
                var returned = events.Single(e => e.Type == "apiReturned" && e.Stage == "OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32() == index);
                if (dialog.Data.GetProperty("dialogId").GetString() != "TaskDialog_Unresolved_References" || dialog.Data.GetProperty("action").GetString() != "manual" ||
                    dialog.Data.GetProperty("sourcePath").GetString() != model.SourcePath || !VerificationTarget.SamePath(dialog.Data.GetProperty("outputPath").GetString()!, output) ||
                    !(opened.Sequence < dialog.Sequence && dialog.Sequence < returned.Sequence))
                    throw new InvalidDataException("В исходном задании есть неизвестное окно или окно вне открытия модели.");
            }
            foreach (var model in expected)
            {
                var row = session.Models.Single(r => r.Model.Index == model.Index);
                var path = Path.Combine(directory, model.OutputFileName);
                if (row.Model != model || row.Outcome != "savedVerified" || row.Error != null || row.OutputPath == null ||
                    !VerificationTarget.SamePath(row.OutputPath, path) || !VerificationTarget.SamePath(Path.GetDirectoryName(path)!, directory) ||
                    !string.Equals(Path.GetExtension(path), ".rvt", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Результат не соответствует подтверждённой модели и папке задания.");
                var verified = events.Single(e => e.Type == "modelVerified" && e.Data.GetProperty("modelIndex").GetInt32() == model.Index);
                var finalStage = events.Any(e => e.Type == "documentSnapshot" && e.Stage == "afterRelinquish" && e.Data.GetProperty("modelIndex").GetInt32() == model.Index) ? "afterRelinquish" : "afterSave";
                var snapshot = events.Single(e => e.Type == "documentSnapshot" && e.Stage == finalStage && e.Data.GetProperty("modelIndex").GetInt32() == model.Index);
                if (!VerificationTarget.SamePath(snapshot.Data.GetProperty("pathName").GetString()!, path) ||
                    !VerificationTarget.SamePath(verified.Data.GetProperty("outputPath").GetString()!, path))
                    throw new InvalidDataException("Снимок и сохранённый файл относятся к разным моделям.");
                var worksets = snapshot.Data.GetProperty("worksets").EnumerateArray().Select(w => new BatchReopenWorkset(
                    w.GetProperty("id").GetInt32(), w.GetProperty("name").GetString() ?? "", w.GetProperty("isOpen").GetBoolean())).ToArray();
                if (worksets.Any(w => w.Id < 0 || string.IsNullOrWhiteSpace(w.Name) || w.WasOpen != plan.Batch.OpenAllWorksets) ||
                    worksets.Select(w => w.Id).Distinct().Count() != worksets.Length)
                    throw new InvalidDataException("Снимок рабочих наборов неполон или противоречит параметрам задания.");
                if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                    throw new InvalidDataException("Результат должен быть обычным локальным RVT.");
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                var length = file.Length;
                if (length <= 0 || length != verified.Data.GetProperty("length").GetInt64()) throw new InvalidDataException("Размер результата изменился после задания.");
                var hash = Convert.ToHexString(SHA256.HashData(file));
                if (file.Length != length) throw new IOException("Размер результата изменился во время чтения.");
                models.Add(new(session.SessionIndex, model.Index, model.SourcePath, path, length, hash, worksets));
            }
        }
        if (models.Count == 0 || models.Select(m => m.OutputPath).Distinct(StringComparer.OrdinalIgnoreCase).Count() != models.Count)
            throw new InvalidDataException("Нет уникальных сохранённых результатов.");
        return new(directory, plan.RunId, plan.BuildId, review.Sessions[0].RevitUser!, plan.Batch.Mode, plan.Batch.Audit, plan.Batch.OpenAllWorksets, models.ToArray());
    }

    public void Validate()
    {
        if (JsonSerializer.Serialize(Load(RunDirectory), Contract.Json) != JsonSerializer.Serialize(this, Contract.Json))
            throw new InvalidDataException("Задание или сохранённые файлы изменились после выбора.");
    }
}
