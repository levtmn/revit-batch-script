using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal static class BatchLocalCommand
{
    public static Task<int> Run(string? supplied, TextReader input, TextWriter output, DateTimeOffset started, bool options = false, bool rules = false, bool ruleRemoval = false, bool parallelRules = false, bool failureRules = false, bool batchSaveFaultTest = false) =>
        PrepareRunCommand.Run(supplied, input, output, startedLocal: started, execute: context => Launch(context, output, options: options), additionalGuard: settings =>
        {
            Installer.RequireCurrentBuild();
            if (settings.ReadinessWarningSeconds < 1) throw new InvalidDataException("readinessWarningSeconds должен быть положительным числом.");
        }, selectExecutionOptions: options, useDialogRules: rules, ruleRemoval: ruleRemoval, parallelRules: parallelRules, failureRules: failureRules, batchSaveFaultTest: batchSaveFaultTest);

    internal static async Task<int> Launch(PreparationLaunch context, TextWriter output,
        Func<ParallelProbePlan, SessionManifest[], EventWriter, Task<ParallelProbeReview>>? run = null, bool options = false)
    {
        var directory = context.Directory;
        var log = new EventWriter(Path.Combine(directory, "_logs"), context.RunId, "batch-launcher");
        try
        {
            context.Stop.ThrowIfCancellationRequested();
            if (run == null)
            {
                Installer.RequireCurrentBuild();
                if (!EnvironmentProbe.IsTarget(EnvironmentProbe.FindRevit(context.Settings)))
                    throw new InvalidOperationException("Сборка Revit изменилась после подготовки; запуск отменён.");
            }
            BatchLocal.Create(context.RunId, context.Plan, options, context.DialogRules, context.RuleRemovalSource, context.ParallelRules, context.DimensionRules, context.CoordinationRules, context.BatchSaveFaultTest).Validate();
            directory = ParallelRunDirectory.Create(context.Plan.OutputRoot, context.Plan.StartedLocal);
            var logs = Path.Combine(directory, "_logs");
            log = new EventWriter(logs, context.RunId, "batch-launcher");
            Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = context.RunId, buildId = Contract.BuildId,
                operation = context.DimensionRules != null ? BatchFailures.Operation : context.DialogRules != null ? BatchLocal.RulesOperation : options ? BatchLocal.OptionsOperation : BatchLocal.Operation, runDirectory = directory, diagnosticOnly = true, batchSaveFaultTest = context.BatchSaveFaultTest });
            Contract.WriteJson(Path.Combine(context.Directory, "_logs", "run-location.json"), new RunLocation(context.RunId, directory));
            foreach (var file in Directory.EnumerateFiles(Path.Combine(context.Directory, "_logs")))
                if (Path.GetFileName(file) is not ("run-plan.json" or "run-location.json")) File.Copy(file, Path.Combine(logs, Path.GetFileName(file)));
            if (run == null) log.Write("batchInstallationChecked", "environment", new { installedAddin = Installer.Inventory() });
            var outputPlan = BatchOutputPlanner.Create(context.Document, context.Plan.OutputRoot, context.Plan.StartedLocal, context.Plan.Mode, context.Plan.Audit, context.Plan.OpenAllWorksets,
                context.Plan.WindowsUser, context.Plan.MaxResultPathLength, context.Plan.SessionWarningThreshold, selectedDirectory: directory);
            Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = context.RunId, buildId = Contract.BuildId,
                operation = context.DimensionRules != null ? BatchFailures.Operation : context.DialogRules != null ? BatchLocal.RulesOperation : options ? BatchLocal.OptionsOperation : BatchLocal.Operation, runDirectory = directory, diagnosticOnly = true, outputPlan, serverCheck = context.Check, dialogRules = context.DialogRules, ruleRemovalSource = context.RuleRemovalSource, parallelRules = context.ParallelRules, dimensionRules = context.DimensionRules, coordinationRules = context.CoordinationRules, batchSaveFaultTest = context.BatchSaveFaultTest });
            log.Write("batchDirectoryReserved", "output", new { proposedDirectory = context.Plan.RunDirectory, actualDirectory = directory, outputPlan });
            if (!outputPlan.Valid) throw new IOException("После выбора свободной папки пути стали слишком длинными. Сеансы не запущены; см. TXT.");
            if (!VerificationTarget.SamePath(context.Plan.RunDirectory, directory)) output.WriteLine("Предварительная папка занята; выбрана свободная папка: " + directory);
            var plan = BatchLocal.Create(context.RunId, outputPlan, options, context.DialogRules, context.RuleRemovalSource, context.ParallelRules, context.DimensionRules, context.CoordinationRules, context.BatchSaveFaultTest); plan.Validate();
            var manifests = Enumerable.Range(1, plan.SessionCount).Select(plan.Manifest).ToArray();
            // The full plan and every manifest exist before the first process is started.
            if (context.DialogRules != null) File.WriteAllBytes(Path.Combine(logs, "dialog-rules.snapshot.json"), context.DialogRules.Bytes());
            if (context.DimensionRules != null) Contract.WriteJson(Path.Combine(logs,"dimension-rule.snapshot.json"),context.DimensionRules);
            if (context.CoordinationRules != null) Contract.WriteJson(Path.Combine(logs,"coordination-rule.snapshot.json"),context.CoordinationRules);
            if (context.RuleRemovalSource != null) Contract.WriteJson(Path.Combine(logs, "rule-removal-source.json"), context.RuleRemovalSource);
            if (plan.ParallelRules) Contract.WriteJson(Path.Combine(logs, ParallelRuleProbe.MarkerFile), new { plan.RunId, plan.BuildId, parallelRules = true });
            Contract.WriteJson(Path.Combine(logs, "parallel-plan.json"), plan);
            foreach (var manifest in manifests) Contract.WriteJson(Path.Combine(logs, manifest.SessionName + ".manifest.json"), manifest);
            log.Write("batchPlanCommitted", "startup", new { groups = plan.SessionCount, models = outputPlan.ModelCount, plan.BuildId });
            if (plan.BatchSaveFaultTest) log.Write("testFaultInjectionEnabled", "testFaultInjection", new { modelIndex = BatchSaveFault.ModelIndex, mode = outputPlan.Mode, automaticRetry = false });
            output.WriteLine("Папка задания: " + directory);
            output.WriteLine("Закрытие Launcher оставляет запущенные Revit работающими; ещё не запущенные сеансы не запускаются.");
            var monitor = new EventWriter(logs, context.RunId, "parallel-monitor");
            var review = run != null ? await run(plan, manifests, monitor) : await ParallelProbeRunner.Run(plan, manifests,
                EnvironmentProbe.FindRevit(context.Settings)!, context.Settings.ReadinessWarningSeconds, monitor, output, context.Stop);
            var summary = BatchOutcomeSummary.Create(plan, review);
            foreach (var session in summary.Sessions)
            {
                output.WriteLine($"[Сеанс {session.SessionIndex}] Всего: {session.Planned}; подтверждено: {session.Confirmed}; не подтверждено: {session.Unconfirmed}.");
                if (session.Reason != null) output.WriteLine($"[Сеанс {session.SessionIndex}, PID {session.Pid}] {session.Reason}");
                if (session.InterruptedApi is { } interrupted) output.WriteLine($"[Сеанс {session.SessionIndex}] У модели {interrupted.SourcePath} начата операция {interrupted.Stage}, её возврат не записан. Состояние результата не подтверждено.");
                foreach (var model in session.Models)
                {
                    output.WriteLine($"[Сеанс {session.SessionIndex}] {model.Index}/{session.Planned} {model.SourcePath} — {(model.Status == "confirmed" ? "Готово: " + model.OutputPath : "Не подтверждено; см. отчёт")}");
                    if (model.ReportedOutcome == "failed") output.WriteLine("  Контрольная точка сообщает об ошибке (не проверено): " + (model.ReportedError ?? "причина не записана"));
                    else if (model.ReportedOutcome == "savedVerified") output.WriteLine("  Контрольная точка сообщает о сохранении; независимая проверка сеанса не завершена.");
                }
            }
            output.WriteLine($"Всего моделей: {summary.Planned}; подтверждено: {summary.Confirmed}; не подтверждено: {summary.Unconfirmed}.");
            if (plan.BatchSaveFaultTest) output.WriteLine("Тестовый отказ: неполный итог очереди и ExitCode 1 ожидаемы. Это не подтверждение успеха опыта; передайте TXT для разбора.");
            output.WriteLine(review.Passed ? "Обработка списка завершена. Все результаты сохранены, модели остаются открытыми." : "Обработка списка подтверждена не полностью. Причины и результаты сеансов сохранены в TXT; запущенные Revit не закрываются.");
            output.WriteLine("Отчёт: " + ReportExporter.Export(directory));
            return review.Passed ? 0 : 1;
        }
        catch (OperationCanceledException ex) { log.Write("batchLaunchCancelled", "startup", new { reason = ex.Message }); output.WriteLine("Запуск отменён; ранее запущенные Revit продолжают работу."); }
        catch (Exception ex) { log.Write("batchLaunchFailed", "startup", new { exception = ex.ToString() }); output.WriteLine("Ошибка запуска по списку: " + ex.Message); }
        output.WriteLine("Отчёт: " + ReportExporter.Export(directory));
        return 1;
    }
}
