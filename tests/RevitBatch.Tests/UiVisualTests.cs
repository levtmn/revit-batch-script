using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RevitBatch.Core;

internal static partial class UiDefaultTests
{
    private static IEnumerable<(string Name, Func<Task> Run)> VisualCases()
    {
        foreach (var kind in new[] { "valid", "foreign", "window", "changed", "protected", "tooManyChildren", "wrongButton", "wrongParent", "hiddenOpen", "duplicate", "bounds", "dpi", "width", "hash", "base64", "crc", "oversize", "context", "noAfter", "partialPixels", "missingFlag", "pngDimensions", "trailingBytes", "unsupportedMethod" })
            yield return Case("Owned dialog image rejects unbound or unsafe payloads: " + kind, dir =>
            {
                var (image, sample) = VisualFixture(); var f = image.Before!;
                if (kind == "foreign") f = f with { Open = f.Open with { Pid = 999 } };
                if (kind == "window") f = f with { Anchor = f.Anchor with { Window = f.Anchor.Window with { Handle = 999 } } };
                if (kind == "protected") f = f with { ContentAllowed = false };
                if (kind == "tooManyChildren") f = f with { CheckedChildren = 513 };
                if (kind == "wrongButton") f = f with { Open = f.Open with { Text = "Save" } };
                if (kind == "wrongParent") f = f with { Worksets = f.Worksets with { ParentHandle = 999 } };
                if (kind == "hiddenOpen") f = f with { Open = f.Open with { Visible = false } };
                if (kind == "duplicate") f = f with { Worksets = f.Worksets with { Handle = f.Open.Handle } };
                if (kind == "bounds") f = f with { Bounds = f.Bounds with { Right = 4096 } };
                if (kind == "dpi") f = f with { Dpi = 0 };
                image = image with { Before = f, After = kind == "changed" ? f with { Bounds = f.Bounds with { Left = 1 } } : f };
                if (kind == "width") image = image with { Width = 31 };
                if (kind == "hash") image = image with { Sha256 = new string('0', 64) };
                if (kind == "base64") image = image with { PngBase64 = "???" };
                if (kind == "oversize") image = image with { ByteLength = UiDialogVisualProof.MaxBytes + 1 };
                if (kind == "context") image = image with { ContextAfter = image.ContextAfter! with { FileName = "Other.rvt" } };
                if (kind == "noAfter") image = image with { After = null };
                if (kind == "partialPixels") image = image with { Status = "error", Error = "Unavailable" };
                if (kind == "unsupportedMethod") image = image with { Method = "CopyFromScreen" };
                if (kind is "crc" or "pngDimensions" or "trailingBytes")
                {
                    var bytes = kind == "pngDimensions" ? TestPng(31, 32) : Convert.FromBase64String(image.PngBase64!);
                    if (kind == "crc") bytes[29] ^= 1;
                    if (kind == "trailingBytes") bytes = [.. bytes, 0];
                    image = image with { ByteLength = bytes.Length, PngBase64 = Convert.ToBase64String(bytes), Sha256 = Convert.ToHexString(SHA256.HashData(bytes)) };
                }
                if (kind == "missingFlag")
                {
                    var json = JsonSerializer.Serialize(image, Contract.Json).Replace("\"contentAllowed\":true,", "").Replace(",\"contentAllowed\":true", "");
                    var rejected = false; try { _ = JsonSerializer.Deserialize<UiDialogVisual>(json, Contract.Json); } catch (JsonException) { rejected = true; }
                    Check(rejected); return;
                }
                if (kind == "valid")
                {
                    UiDialogVisualProof.Validate(image, 2001, 100);
                    var json = ReportExporter.Redact(JsonSerializer.Serialize(image, Contract.Json));
                    var restored = JsonSerializer.Deserialize<UiDialogVisual>(json, Contract.Json)!;
                    Check(restored.PngBase64 == image.PngBase64 && restored.Sha256 == image.Sha256);
                    Check(UiDialogVisualProof.Bound(image, sample, @"C:\revittest\Run\File.rvt", 2001));
                }
                else Throws(() => UiDialogVisualProof.Validate(image, 2001, 100));
            });
        foreach (var kind in new[] { "valid", "wrongFile", "wrongFolder", "noSelection", "foreignNative", "changedNative", "noCurrentControl", "wrongWindow", "pending", "incomplete", "protectedNode", "wrongPath", "wrongClass" })
            yield return Case("Diagnostic pixels require current file and native sample binding: " + kind, dir =>
            {
                var (image, sample) = VisualFixture();
                if (kind == "wrongFile") image = image with { ContextBefore = image.ContextBefore! with { FileName = "Other.rvt" }, ContextAfter = image.ContextBefore! with { FileName = "Other.rvt" } };
                if (kind == "wrongFolder") image = image with { ContextBefore = image.ContextBefore! with { Folder = image.ContextBefore.Folder with { CurrentText = "Other" } }, ContextAfter = image.ContextBefore! with { Folder = image.ContextBefore.Folder with { CurrentText = "Other" } } };
                if (kind == "noSelection") sample = sample with { Accessibility = sample.Accessibility! with { FileSelection = null } };
                if (kind == "foreignNative") sample = sample with { Controls = sample.Controls!.Select(c => c with { Pid = 999 }).ToArray() };
                if (kind == "changedNative") sample = sample with { Controls = sample.Controls!.Select(c => c.ControlId == 2389 ? c with { Visible = true } : c).ToArray() };
                if (kind == "noCurrentControl") sample = sample with { Controls = [] };
                if (kind == "wrongWindow") sample = sample with { WindowHandle = 999 };
                if (kind == "pending") sample = sample with { Accessibility = sample.Accessibility! with { Status = "pending" } };
                if (kind == "wrongPath") sample = sample with { FilePath = @"C:\Other.rvt" };
                if (kind == "wrongClass") sample = sample with { ClassName = "Other" };
                if (kind == "incomplete") sample = sample with { Complete = false };
                if (kind == "protectedNode") sample = sample with { Accessibility = sample.Accessibility! with { Nodes = sample.Accessibility.Nodes.Select(n => n.Index == 0 ? n with { ContentExcluded = true } : n).ToArray() } };
                var bound = false; try { bound = UiDialogVisualProof.Bound(image, sample, @"C:\revittest\Run\File.rvt", 2001); } catch (InvalidDataException) { }
                Check(bound == (kind == "valid"));
            });
        yield return Case("Image failures retain bounded metadata without pixels or approval", dir =>
        {
            var (image, sample) = VisualFixture(); image = image with { Status = "error", After = null, ContextAfter = null, Width = 0, Height = 0, ByteLength = 0, PngBase64 = null, Sha256 = null, Error = "Renderer unavailable." };
            UiDialogVisualProof.Validate(image, 2001, 100); Check(!UiDialogVisualProof.Bound(image, sample, @"C:\revittest\Run\File.rvt", 2001));
            Check(UiSelection.Review(SeedSelection(dir).RunDirectory).BoundDialogImages == 0);
        });
        foreach (var count in new[] { 1, 2, 3 }) yield return Case("Independent choice review bounds render attempts without granting All: " + count, dir =>
        {
            var m = SeedSelection(dir) with { Operation = UiChoice.Operation };
            Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.manifest.json"), m);
            Contract.WriteJson(Path.Combine(m.LogsDirectory, "run-plan.json"), new { m.RunId, m.BuildId, m.RunDirectory, m.Operation, source = m.SourcePath, m.Mode, m.Audit, m.OpenAllWorksets, savedFailures = m.SavedFailures });
            var launcherFile = Path.Combine(m.LogsDirectory, "launcher.events.jsonl");
            var launcher = EventReader.Read(launcherFile).Events;
            File.WriteAllLines(launcherFile, launcher.Select(e => JsonSerializer.Serialize(e with { Data = JsonSerializer.SerializeToElement(new { command = "--inspect-workset-choice" }, Contract.Json) }, Contract.Json)));
            var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var events = EventReader.Read(file).Events;
            var source = events.First(e => e.Type == "uiDefaultSample"); events.RemoveAll(e => e.Type == "uiDefaultSample");
            var visual = new UiDialogVisual("error", "PrintWindow", null, null, null, null, 0, 0, 0, null, null, "Renderer unavailable.");
            var sample = source.Data.Deserialize<UiDefaultSample>(Contract.Json)!;
            sample = sample with { Accessibility = new(sample.WindowHandle, 2001, "complete", [], null, "dialogControls", null, visual) };
            var at = events.FindIndex(e => e.Type == "uiSelectionCancelled");
            events.InsertRange(at, Enumerable.Range(0, count).Select(_ => source with { Data = JsonSerializer.SerializeToElement(sample, Contract.Json) })); Write(file, events);
            var review = UiSelection.Review(m.RunDirectory, true);
            Check(review.BoundDialogImages == 0 && !review.ProposedAllObserved && !review.DefaultValueVerified && !review.Passed);
            Check(review.Issues.Any(i => i.Contains("предел двух попыток")) == (count == 3));
            var txt = File.ReadAllText(ReportExporter.Export(m.RunDirectory)); Check(txt.Contains("Renderer unavailable.") && !txt.Contains(m.Token));
        });
        yield return Case("Visual file proof never substitutes a visible native workset value", dir =>
        {
            var (image, sample) = VisualFixture(); UiDefault.CheckInventory(sample);
            Check(UiDialogVisualProof.Bound(image, sample, @"C:\revittest\Run\File.rvt", 2001));
            Throws(() => UiChoice.ProposedAll(sample, @"C:\revittest\Run\File.rvt", 2001));
        });
    }
    private static (UiDialogVisual Image, UiDefaultSample Sample) VisualFixture()
    {
        var (selection, context) = AliasFixture(); var anchor = selection.ContainerChecks![0].Anchor!.Before!;
        var open = new UiNativeControl(130, 100, 2001, 1, "Button", true, true, "От&крыть", 0x50030c0b, 0);
        var worksets = new UiNativeControl(140, 100, 2001, 2389, "ComboBox", false, true, "");
        var frame = new UiDialogVisualFrame(anchor, open, worksets, new(0, 0, 32, 32), new(1, 1, 10, 10), new(10, 10, 20, 20), 96, 40, true);
        var bytes = TestPng(32, 32); var image = new UiDialogVisual("complete", "PrintWindow", frame, frame, context, context, 32, 32, bytes.Length, Convert.ToHexString(SHA256.HashData(bytes)), Convert.ToBase64String(bytes), null);
        UiAccessibleNode[] nodes = [new(0, -1, 2001, 100, "ControlType.Window", "", "#32770", "", null, null, false, false), new(1, 0, 2001, 110, "ControlType.Pane", "", "SHELLDLL_DefView", "", null, null, false, false), new(2, 1, 2001, 120, "ControlType.DataGrid", "1", "SysListView32", "", null, null, false, false)];
        return (image, new(100, 2001, "#32770", @"C:\revittest\Run\File.rvt", [context.Folder], true, [anchor.Parent, anchor.List, open, worksets], new(100, 2001, "complete", nodes, null, "dialogControls", selection, image), "revitFilename13006.edit1001+selectedFile", context.FileName));
    }
    private static byte[] TestPng(int width, int height)
    {
        using var stream = new MemoryStream(); stream.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Chunk(string type, byte[] bytes)
        {
            var size = new byte[4]; BinaryPrimitives.WriteUInt32BigEndian(size, (uint)bytes.Length); stream.Write(size);
            var content = Encoding.ASCII.GetBytes(type).Concat(bytes).ToArray(); stream.Write(content); uint crc = uint.MaxValue;
            foreach (var b in content) { crc ^= b; for (var bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xEDB88320u : 0); }
            BinaryPrimitives.WriteUInt32BigEndian(size, ~crc); stream.Write(size);
        }
        var header = new byte[13]; BinaryPrimitives.WriteUInt32BigEndian(header, (uint)width); BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4), (uint)height); header[8] = 8; header[9] = 2; Chunk("IHDR", header);
        using var compressed = new MemoryStream(); using (var z = new ZLibStream(compressed, CompressionLevel.SmallestSize, true)) z.Write(new byte[(width * 3 + 1) * height]);
        Chunk("IDAT", compressed.ToArray()); Chunk("IEND", []); return stream.ToArray();
    }
}
