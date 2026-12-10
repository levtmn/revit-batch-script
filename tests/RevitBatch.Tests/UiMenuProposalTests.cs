using System.Text.Json;
using RevitBatch.Core;

internal static partial class UiDefaultTests
{
    private static IEnumerable<(string Name, Func<Task> Run)> MenuProposalCases()
    {
        foreach (var kind in new[] { "valid", "spaces", "missingHeading", "extraItem", "reordered", "duplicateAll", "wrongId", "otherHeading", "otherLabel", "accelerator", "unicodeSpace", "allUnchecked", "editableChecked", "twoChecked", "headingEnabled", "headingChecked", "allDisabled", "allHighlighted", "otherDisabled", "otherHighlighted", "otherType", "separator", "submenu", "changedAfter", "noImage", "wrongFile", "foreign", "hidden", "pending", "wrongSelection" })
            yield return Case("Checked All requires the exact native menu catalog and file proof: " + kind, dir =>
            {
                var (menu, sample) = ProposalFixture(); var items = menu.Before!.Items.ToArray();
                if (kind == "spaces") items = items.Select(n => n with { Text = " " + n.Text + " " }).ToArray();
                if (kind == "missingHeading") items = items.Skip(1).ToArray();
                if (kind == "extraItem") items = [.. items, items[4] with { Index = 5, Id = 999 }];
                if (kind == "reordered") (items[1], items[2]) = (items[2], items[1]);
                if (kind == "duplicateAll") items[2] = items[1] with { Index = 2 };
                if (kind == "wrongId") items[1] = items[1] with { Id = 999 };
                if (kind == "otherHeading") items[0] = items[0] with { Text = "Other:" };
                if (kind == "otherLabel") items[4] = items[4] with { Text = "Задать" };
                if (kind == "accelerator") items[1] = items[1] with { Text = "&Все" };
                if (kind == "unicodeSpace") items[1] = items[1] with { Text = "\u00a0Все" };
                if (kind == "allUnchecked") items[1] = items[1] with { State = 0 };
                if (kind == "editableChecked") { items[1] = items[1] with { State = 0 }; items[2] = items[2] with { State = 8 }; }
                if (kind == "twoChecked") items[2] = items[2] with { State = 8 };
                if (kind == "headingEnabled") items[0] = items[0] with { State = 0 };
                if (kind == "headingChecked") items[0] = items[0] with { State = 10 };
                if (kind == "allDisabled") items[1] = items[1] with { State = 10 };
                if (kind == "allHighlighted") items[1] = items[1] with { State = 136 };
                if (kind == "otherDisabled") items[2] = items[2] with { State = 2 };
                if (kind == "otherHighlighted") items[2] = items[2] with { State = 128 };
                if (kind == "otherType") items[1] = items[1] with { Type = 512 };
                if (kind == "separator") items[0] = items[0] with { Type = 2048 };
                if (kind == "submenu") items[4] = items[4] with { SubMenu = 999 };
                var frame = menu.Before with { Items = items };
                menu = menu with { Before = frame, After = frame };
                if (kind == "changedAfter") menu = menu with { After = frame with { Items = items.Select(n => n with { State = 0 }).ToArray() } };
                if (kind == "noImage") menu = menu with { Image = null };
                if (kind == "foreign") menu = menu with { Before = frame with { Pid = 999 } };
                if (kind == "hidden") menu = menu with { Before = frame with { Visible = false } };
                if (kind == "pending") sample = sample with { Accessibility = sample.Accessibility! with { Status = "pending" } };
                if (kind == "wrongSelection") sample = sample with { Accessibility = sample.Accessibility! with { FileSelection = null } };
                if (kind == "wrongFile") sample = sample with { FilePath = @"C:\Other.rvt" };
                if (kind is "valid" or "spaces") Check(UiMenuProposal.CheckedAll(menu, sample, @"C:\revittest\Run\File.rvt", 2001).Length > 0);
                else Throws(() => UiMenuProposal.CheckedAll(menu, sample, @"C:\revittest\Run\File.rvt", 2001));
            });
        foreach (var kind in new[] { "valid", "boundary300", "fast299", "one", "none", "third", "duplicate", "reverse", "elapsedReverse", "changedMenu", "badCatalog", "wrongPid", "wrongSession", "wrongEvent", "incompleteInspection" })
            yield return Case("Menu proposal requires two stable samples and the separate inspection verdict: " + kind, dir =>
            {
                var (_, sample) = ProposalFixture(); var proof = new UiMenuProposal();
                DiagnosticEvent Event(long sequence, long elapsed) => new(Contract.SchemaVersion, Contract.BuildId, new string('a', 32), 1, "session-1", 2001, sequence,
                    DateTimeOffset.UnixEpoch.AddMilliseconds(elapsed), elapsed, "uiDefaultSample", "ui", JsonSerializer.SerializeToElement(sample, Contract.Json));
                if (kind != "none") proof.Observe(Event(10, 1000), @"C:\revittest\Run\File.rvt", 2001);
                if (kind is not ("none" or "one"))
                {
                    if (kind == "changedMenu")
                    {
                        var menu = sample.Accessibility!.OpenMenu!; var frame = menu.Before! with { Menu = 301 };
                        sample = sample with { Accessibility = sample.Accessibility with { OpenMenu = menu with { Before = frame, After = frame } } };
                    }
                    if (kind == "badCatalog")
                    {
                        var menu = sample.Accessibility!.OpenMenu!; var frame = menu.Before! with { Items = menu.Before.Items.Select(n => n with { State = 0 }).ToArray() };
                        sample = sample with { Accessibility = sample.Accessibility with { OpenMenu = menu with { Before = frame, After = frame } } };
                    }
                    var e = Event(kind == "duplicate" ? 10 : kind == "reverse" ? 9 : 11, kind == "boundary300" ? 1300 : kind == "fast299" ? 1299 : kind == "elapsedReverse" ? 999 : 2000);
                    if (kind == "wrongPid") e = e with { Pid = 999 };
                    if (kind == "wrongSession") e = e with { SessionIndex = 2 };
                    if (kind == "wrongEvent") e = e with { Type = "uiDefaultOpened" };
                    proof.Observe(e, @"C:\revittest\Run\File.rvt", 2001);
                    if (kind == "third") proof.Observe(Event(12, 3000), @"C:\revittest\Run\File.rvt", 2001);
                }
                var r = proof.Finish(kind != "incompleteInspection");
                Check(r.VisibleAllObserved == (kind is "valid" or "boundary300") && !r.DefaultValueVerified);
                Check(r.VisibleAllObserved == (r.Issues.Length == 0));
                var copy = JsonSerializer.Deserialize<UiMenuProposalReview>(JsonSerializer.Serialize(r, Contract.Json), Contract.Json)!;
                Check(copy.VisibleAllObserved == r.VisibleAllObserved && copy.MatchingSamples == r.MatchingSamples && !copy.DefaultValueVerified);
            });
    }

    private static (UiOpenMenuObservation Menu, UiDefaultSample Sample) ProposalFixture()
    {
        var (menu, sample) = MenuFixture();
        var names = new[] { "Рабочий набор:", "    Все", "    Редактируемые", "    Последний просмотренный", "    Задать..." };
        var ids = new uint[] { 3271, 3193, 3179, 3180, 3181 };
        var items = names.Select((name, i) => new UiMenuItem(i, ids[i], 0, i == 0 ? 2u : i == 1 ? 8u : 0u, 0, name, new(0, 10 + i * 4, 32, 14 + i * 4))).ToArray();
        var frame = menu.Before! with { Items = items };
        menu = menu with { Before = frame, After = frame };
        return (menu, sample with { Accessibility = sample.Accessibility! with { OpenMenu = menu } });
    }
}
