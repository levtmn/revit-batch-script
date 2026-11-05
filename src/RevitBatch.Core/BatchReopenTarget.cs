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
    private const string SupportedCampaign40 = "0.1.0+bf135660e53c.bf135660e53c386d496cddf13d2de5e6c921fc93";
    private const string SupportedCampaign47 = "0.1.0+1c88ed2dcb4f.1c88ed2dcb4fa977dc3ea1bb756da5d39fbdc52f";
    private const string SupportedCampaign48 = "0.1.0+aef7eefa2b70.aef7eefa2b70f536886e78d49f3455191a5a26c2";
    private const string SupportedCampaign49 = "0.1.0+74c8ffd125c5.74c8ffd125c5b03d36d08bfe1a3f1b62c6185b56";
    private const string SupportedCampaign50 = "0.1.0+5a17e594ae86.5a17e594ae864e3850fcdaed14eed66bddfadbd8";
    private const string SupportedCampaign51 = "0.1.0+cb63023c6116.cb63023c61168185439aafa64bd9dcb35d824e31";
    private const string SupportedCampaign52 = "0.1.0+db92076573bc.db92076573bc156de796c0fff4871d31c3783077";
    private const string SupportedCampaign53 = "0.1.0+4cd00b12b3f9.4cd00b12b3f964e1a7744d99a9ee06a9a1dc1b66";
    private const string SupportedCampaign54 = "0.1.0+fa4073e8ca19.fa4073e8ca19178771a63204019b2a5ad65629ab";

    public static BatchReopenTarget Load(string directory)
    {
        directory = Path.GetFullPath(directory);
        if (directory.StartsWith(@"\\") || directory.StartsWith("//"))
            throw new InvalidDataException("Для повторного открытия нужна локальная папка результатов.");
        var sourcePlan = Contract.ReadJson<ParallelProbePlan>(Path.Combine(directory, "_logs", "parallel-plan.json"));
        if (sourcePlan.BuildId != Contract.BuildId && sourcePlan.BuildId != SupportedCampaign40 && sourcePlan.BuildId != SupportedCampaign47 && sourcePlan.BuildId != SupportedCampaign48 && sourcePlan.BuildId != SupportedCampaign49 && sourcePlan.BuildId != SupportedCampaign50 && sourcePlan.BuildId != SupportedCampaign51 && sourcePlan.BuildId != SupportedCampaign52 && sourcePlan.BuildId != SupportedCampaign53 && sourcePlan.BuildId != SupportedCampaign54)
            throw new InvalidDataException("Сборка исходного задания не поддерживается этой проверкой.");
        var plan = ParallelProbePlan.LoadBuild(directory, sourcePlan.BuildId);
        if (!BatchLocal.IsOperation(plan.JobOperation) || !plan.Queued || plan.Batch == null)
            throw new InvalidDataException("Требуется завершённое пакетное задание.");
        var review = ParallelProbeReview.EvaluateBuild(directory, plan.BuildId);
        if (!review.Passed || review.Sessions.Length != plan.SessionCount || review.Sessions.Any(s => !s.Passed || string.IsNullOrWhiteSpace(s.RevitUser)) ||
            review.Sessions.Select(s => s.RevitUser).Distinct(StringComparer.Ordinal).Count() != 1)
            throw new InvalidDataException("Пакетное задание не подтверждено полностью; сохраните частичный отчёт.");
        var models = new List<BatchReopenModel>();
        foreach (var session in review.Sessions.OrderBy(s => s.SessionIndex))
        {
            var expected = BatchLocal.Models(plan, session.SessionIndex, session.RevitUser!);
            if (session.Models.Length != expected.Length) throw new InvalidDataException("Не совпадает число результатов сеанса.");
            var events = ParallelProbeReview.ReadEvents(directory, plan.RunId, "session-" + session.SessionIndex, plan.BuildId);
            if (events.Any(e => e.Type == "observerFailed"))
                throw new InvalidDataException("В исходном задании есть ошибка наблюдателя.");
            foreach (var failure in events.Where(e => e.Type == "failureObserved"))
            {
                var index = failure.Data.GetProperty("modelIndex").GetInt32();
                var model = expected.Single(m => m.Index == index);
                var output = Path.Combine(directory, model.OutputFileName);
                var opened = events.Single(e => e.Type == "apiStarting" && e.Stage == "OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32() == index);
                var returned = events.Single(e => e.Type == "apiReturned" && e.Stage == "OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32() == index);
                if (failure.Stage != "OpenAndActivateDocument" || failure.Data.GetProperty("failureDefinitionId").GetString() != "3d983f31-9ee3-4c3a-bed8-663b32cecec5" ||
                    failure.Data.GetProperty("severity").GetString() != "Warning" || failure.Data.GetProperty("action").GetString() != "manual" ||
                    failure.Data.GetProperty("sourcePath").GetString() != model.SourcePath || !VerificationTarget.SamePath(failure.Data.GetProperty("outputPath").GetString()!, output) ||
                    !(opened.Sequence < failure.Sequence && failure.Sequence < returned.Sequence) ||
                    !events.Any(e => e.Type == "awaitingUser" && e.Stage == "OpenAndActivateDocument" && e.Sequence > failure.Sequence && e.Sequence < returned.Sequence &&
                        e.Data.GetProperty("modelIndex").GetInt32() == index && e.Data.GetProperty("dialogId").GetString() == "Dialog_Revit_DocWarnDialog"))
                    throw new InvalidDataException("В исходном задании есть неподтверждённое предупреждение.");
            }
            foreach (var dialog in events.Where(e => e.Type == "awaitingUser"))
            {
                var index = dialog.Data.GetProperty("modelIndex").GetInt32();
                var model = expected.Single(m => m.Index == index); var output = Path.Combine(directory, model.OutputFileName);
                var opened = events.Single(e => e.Type == "apiStarting" && e.Stage == "OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32() == index);
                var returned = events.Single(e => e.Type == "apiReturned" && e.Stage == "OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32() == index);
                var dialogId = dialog.Data.GetProperty("dialogId").GetString();
                var knownCoordination = dialogId == "Dialog_Revit_DocWarnDialog" && events.Any(e => e.Type == "failureObserved" && e.Stage == "OpenAndActivateDocument" &&
                    e.Sequence > opened.Sequence && e.Sequence < dialog.Sequence && e.Data.GetProperty("modelIndex").GetInt32() == index &&
                    e.Data.GetProperty("failureDefinitionId").GetString() == "3d983f31-9ee3-4c3a-bed8-663b32cecec5");
                if ((dialogId != "TaskDialog_Unresolved_References" && !knownCoordination) || dialog.Stage != "OpenAndActivateDocument" || dialog.Data.GetProperty("action").GetString() != "manual" ||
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
