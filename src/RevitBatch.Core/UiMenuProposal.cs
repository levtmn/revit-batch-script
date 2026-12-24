using System.Text.Json;

namespace RevitBatch.Core;

public sealed record UiMenuProposalReview(bool VisibleAllObserved, string[] Issues, int MatchingSamples,
    bool StableChoiceObserved, bool InspectionPassed, bool DefaultValueVerified = false);

// A projection of already bound menu samples, not a replacement for the inspection receipt.
// Only UiSelection supplies the final inspection/cancel/hash/source/completion verdict.
public sealed class UiMenuProposal
{
    private int samples;
    private bool stable;
    private long previousSequence;
    private long previousElapsed;
    private string? previousIdentity;
    private readonly List<string> issues = [];

    public static string CheckedAll(UiOpenMenuObservation menu, UiDefaultSample sample, string expected, int pid)
    {
        if (!UiOpenMenu.Bound(menu, sample, expected, pid))
            throw new InvalidDataException("Меню не связано с текущим выбранным RVT.");
        // Exact Russian Revit25.1.0.44 catalog observed in a24e03bc; unknown layouts/states fail.
        var ids = new uint[] { 3271, 3193, 3179, 3180, 3181 };
        var names = new[] { "Рабочий набор:", "Все", "Редактируемые", "Последний просмотренный", "Задать..." };
        var states = new uint[] { 2, 8, 0, 0, 0 };
        var items = menu.Before!.Items;
        if (items.Length != ids.Length || items.Where((item, i) => item.Index != i || item.Id != ids[i] ||
            item.Text.Trim(' ') != names[i] || item.Type != 0 || item.State != states[i] || item.SubMenu != 0).Any())
            throw new InvalidDataException("Меню не соответствует наблюдавшемуся каталогу с единственной отметкой «Все».");
        return JsonSerializer.Serialize(new { menu.Before, menu.DialogBefore, menu.ContextBefore,
            runtimeId = sample.Accessibility!.FileSelection!.ContainerChecks?.FirstOrDefault()?.List?.RuntimeId }, Contract.Json);
    }

    public void Observe(DiagnosticEvent e, string expected, int pid)
    {
        try
        {
            if (e.Type != "uiDefaultSample" || e.Pid != pid || e.SessionIndex != 1 || e.Sequence <= 0)
                throw new InvalidDataException("Чужое событие проверки отметки меню.");
            var sample = e.Data.Deserialize<UiDefaultSample>(Contract.Json)!;
            if (sample.Accessibility?.OpenMenu is not { } menu || menu.Status == "absent") return;
            var identity = CheckedAll(menu, sample, expected, pid);
            if (++samples > 2 || previousIdentity != null && (e.Sequence <= previousSequence || e.ElapsedMs < previousElapsed))
                throw new InvalidDataException("Нарушены число или порядок снимков отметки меню.");
            if (previousIdentity == identity && e.ElapsedMs - previousElapsed >= 300) stable = true;
            previousIdentity = identity; previousSequence = e.Sequence; previousElapsed = e.ElapsedMs;
        }
        catch (Exception ex) { issues.Add(ex.Message); }
    }

    public UiMenuProposalReview Finish(bool inspectionPassed)
    {
        var failures = new List<string>(issues);
        if (!inspectionPassed) failures.Add("Осмотр меню или завершающие проверки отмены/хешей/источника не пройдены.");
        if (samples != 2 || !stable) failures.Add("Нет двух устойчивых связанных снимков меню с отметкой «Все».");
        return new(failures.Count == 0, failures.Distinct().ToArray(), samples, stable, inspectionPassed);
    }
}
