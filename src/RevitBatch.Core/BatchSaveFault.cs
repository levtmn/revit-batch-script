namespace RevitBatch.Core;

// The destructive fault is confined to the new output of model 2 in this fixed test queue.
public static class BatchSaveFault
{
    public const int ModelIndex = 2;
    public static IReadOnlyList<string> Sources { get; } = Array.AsReadOnly(new[] { "RSN://revit/Test/Test_S1_R25.rvt", "RSN://revit/Test/Test_S2_R25.rvt", "RSN://revit/Test/AR/Test_S1_AR_R25.rvt" });

    public static void ValidateDocument(BatchListDocument document)
    {
        if (!document.Accepted || document.Groups.Length != 1 || !document.Groups[0].Models.Select(m => m.SourcePath).SequenceEqual(Sources))
            throw new InvalidDataException("Тест отказа допускает только одну группу из трёх заданных тестовых моделей.");
    }

    public static void ValidatePlan(ParallelProbePlan plan)
    {
        if (!plan.BatchSaveFaultTest) return;
        if (plan.Batch == null || plan.JobOperation != BatchFailures.Operation || plan.Batch.Audit || plan.Batch.OpenAllWorksets ||
            plan.Batch.Groups.Length != 1 || !plan.Sources(1).SequenceEqual(Sources))
            throw new InvalidDataException("Тестовый отказ разрешён только второй модели фиксированного тестового задания без Audit и с закрытыми наборами.");
    }
}
