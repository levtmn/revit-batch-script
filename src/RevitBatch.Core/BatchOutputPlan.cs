using System.Globalization;
using System.Text;

namespace RevitBatch.Core;

public sealed record OutputNameParts(string BaseName, string Mode, string CollisionSuffix)
{
    public bool NeedsUserSuffix => Mode == "local";
    public string DisplayName => BaseName + (NeedsUserSuffix ? "_<пользователь Revit>" : "_отсоединено") + CollisionSuffix + ".rvt";
    public string Compose(string? revitUser, string windowsUser)
    {
        if (Mode is not ("local" or "detach")) throw new InvalidDataException("Неизвестный режим имени результата.");
        var user = string.IsNullOrWhiteSpace(revitUser) ? windowsUser : revitUser;
        var name = new RsnPath("unused", [BaseName + ".rvt"]).OutputName(Mode, user);
        return name[..^4] + CollisionSuffix + ".rvt";
    }
}

public sealed record OutputPathEstimate(string ResultPath, string BackupDirectory, int BackupChildNameLength,
    int ResultLength, int BackupDirectoryLength, int BackupFileLength);
public sealed record OutputPlanIssue(int SessionIndex, int LineNumber, string SourcePath, string Reason,
    int Length, int Limit);
public sealed record OutputPlanModel(int LineNumber, string SourcePath, OutputNameParts Name,
    string EstimatedFileName, OutputPathEstimate Paths);
public sealed record OutputPlanGroup(int SessionIndex, OutputPlanModel[] Models);
public sealed record BatchOutputPlan(string ListFilePath, string? ListSha256, DateTimeOffset StartedLocal,
    string OutputRoot, string RunDirectory, string Mode, bool Audit, bool OpenAllWorksets, string WindowsUser,
    int MaxResultPathLength, int SessionWarningThreshold, OutputPlanGroup[] Groups, OutputPlanIssue[] Issues)
{
    public bool Valid => Issues.Length == 0;
    public int ModelCount => Groups.Sum(g => g.Models.Length);
}

// Stage 2 planning only: reads occupation through an injected predicate, never reserves a path.
public static class BatchOutputPlanner
{
    public static BatchOutputPlan Create(BatchListDocument document, string outputRoot, DateTimeOffset startedLocal,
        string mode, bool audit, bool allWorksets, string windowsUser, int maxResultPathLength = 250,
        int sessionWarningThreshold = 4, Func<string, bool>? occupied = null, string? selectedDirectory = null)
    {
        if (!document.Accepted) throw new InvalidDataException("Для расчёта нужен принятый список без ошибок.");
        if (mode is not ("local" or "detach")) throw new InvalidDataException("Неизвестный режим расчёта.");
        ValidateLimits(maxResultPathLength, sessionWarningThreshold);
        if (string.IsNullOrWhiteSpace(outputRoot)) throw new InvalidDataException("Не указана папка результатов.");
        occupied ??= p => Directory.Exists(p) || File.Exists(p);
        var folderBase = "Revit_Batch_" + startedLocal.ToString("yyyy.MM.dd.HH.mm.ss", CultureInfo.InvariantCulture);
        var directory = selectedDirectory ?? Join(outputRoot, folderBase);
        if (selectedDirectory == null)
            for (var suffix = 2; occupied(directory); suffix++) directory = Join(outputRoot, folderBase + "_" + suffix.ToString("D2", CultureInfo.InvariantCulture));
        else if (directory != Join(outputRoot, folderBase))
        {
            var prefix = Join(outputRoot, folderBase) + "_";
            if (!directory.StartsWith(prefix, StringComparison.Ordinal) || !int.TryParse(directory[prefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var ordinal) ||
                ordinal < 2 || directory[prefix.Length..] != ordinal.ToString("D2", CultureInfo.InvariantCulture))
                throw new InvalidDataException("Папка задания не соответствует корню и времени запуска.");
        }
        HashSet<string> displayed = new(StringComparer.OrdinalIgnoreCase), estimated = new(StringComparer.OrdinalIgnoreCase);
        List<OutputPlanIssue> issues = [];
        var groups = document.Groups.Select(group => new OutputPlanGroup(group.SessionIndex, group.Models.Select(model =>
        {
            var path = RsnPath.Parse(model.SourcePath);
            var name = new OutputNameParts(path.FileName[..^4], mode, "");
            for (var suffix = 2; displayed.Contains(name.DisplayName) || estimated.Contains(name.Compose(null, windowsUser)); suffix++)
                name = name with { CollisionSuffix = "_" + suffix.ToString("D2", CultureInfo.InvariantCulture) };
            var fileName = name.Compose(null, windowsUser);
            displayed.Add(name.DisplayName); estimated.Add(fileName);
            var paths = Measure(directory, fileName);
            void Check(string reason, int length, int limit)
            { if (length > limit) issues.Add(new(group.SessionIndex, model.LineNumber, model.SourcePath, reason, length, limit)); }
            Check("путь RVT", paths.ResultLength, maxResultPathLength);
            Check("папка резервных копий", paths.BackupDirectoryLength, Math.Min(247, maxResultPathLength));
            Check("путь файла внутри резервных копий (оценка)", paths.BackupFileLength, maxResultPathLength);
            Check("имя RVT", fileName.Length, 255);
            Check("имя папки резервных копий", fileName.Length - 4 + "_backup".Length, 255);
            return new OutputPlanModel(model.LineNumber, model.SourcePath, name, fileName, paths);
        }).ToArray())).ToArray();
        return new(document.FilePath, document.Sha256, startedLocal, outputRoot, directory, mode, audit, allWorksets,
            windowsUser, maxResultPathLength, sessionWarningThreshold, groups, issues.ToArray());
    }

    public static void ValidateLimits(int maxResultPathLength, int sessionWarningThreshold)
    {
        if (maxResultPathLength is < 1 or > 259) throw new InvalidDataException("maxResultPathLength должен быть от 1 до 259.");
        if (sessionWarningThreshold < 1) throw new InvalidDataException("sessionWarningThreshold должен быть положительным числом.");
    }

    public static OutputPathEstimate Measure(string directory, string fileName)
    {
        var stem = fileName[..^4];
        var backup = Join(directory, stem + "_backup");
        // Returned revittest7 backup includes <stem>.slog and fixed names up to 27 characters.
        // 32 is a conservative floor, not a verified bound for every future Revit backup variant.
        var child = Math.Max(32, stem.Length + ".slog".Length);
        var result = Join(directory, fileName);
        return new(result, backup, child, result.Length, backup.Length, backup.Length + 1 + child);
    }

    private static string Join(string root, string name) => root.TrimEnd('/', '\\') +
        (root.StartsWith('/') ? "/" : "\\") + name;

    public static string Summary(BatchOutputPlan plan, string availabilitySummary, bool forExecution = false)
    {
        if (!plan.Valid) throw new InvalidDataException("Сводка требует план без ошибок путей.");
        var text = new StringBuilder();
        text.AppendLine("Файл списка: " + plan.ListFilePath);
        text.AppendLine($"Режим: {(plan.Mode == "local" ? "Создать новый локальный" : "Отсоединить от файла хранилища")}; проверка моделей (Audit): {(plan.Audit ? "Да" : "Нет")}; рабочие наборы: {(plan.OpenAllWorksets ? "Все" : "Редактируемые")}");
        text.AppendLine(availabilitySummary);
        text.AppendLine("Папка результатов (предварительно; не создана): " + plan.RunDirectory);
        if (forExecution) text.AppendLine($"Будет запущено сеансов Revit: {plan.Groups.Length}; моделей: {plan.ModelCount}.");
        else text.AppendLine($"Предусмотрено сеансов Revit: {plan.Groups.Length}; моделей: {plan.ModelCount}. В этом режиме сеансы не запускаются.");
        foreach (var group in plan.Groups)
        {
            text.AppendLine($"Сеанс {group.SessionIndex} (моделей: {group.Models.Length}):");
            foreach (var model in group.Models)
                text.AppendLine($"  строка {model.LineNumber}: {model.SourcePath} -> {model.Name.DisplayName}");
        }
        if (plan.Mode == "local") text.AppendLine("Оценка длины использует имя пользователя Windows: " + plan.WindowsUser + ". Фактическое имя пользователя Revit станет известно после запуска.");
        if (plan.Groups.Length > plan.SessionWarningThreshold)
            text.AppendLine($"Внимание: одновременно будет запущено сеансов Revit: {plan.Groups.Length} (рекомендуется не более {plan.SessionWarningThreshold}). Каждый сеанс держит открытыми все свои модели; возможна нехватка оперативной памяти и замедление работы компьютера.");
        if (forExecution) text.AppendLine("После подтверждения будут созданы папка результатов и новые сеансы Revit. Все диалоги обрабатываются вручную.");
        else text.AppendLine("Это предварительный расчёт. Revit не запускался; папка результатов не создавалась, обработка моделей не выполнялась.");
        return text.ToString();
    }
}
