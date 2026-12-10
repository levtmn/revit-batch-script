using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RevitBatch.Core;

public sealed record UiPixelRect(int Left, int Top, int Right, int Bottom);
public sealed record UiDialogVisualFrame(UiNativeListAnchor Anchor, UiNativeControl Open, UiNativeControl Worksets,
    UiPixelRect Bounds, UiPixelRect OpenBounds, UiPixelRect WorksetBounds, int Dpi, int CheckedChildren,
    [property: JsonRequired] bool ContentAllowed);
public sealed record UiDialogVisual(string Status, string Method, UiDialogVisualFrame? Before, UiDialogVisualFrame? After,
    UiChoiceContext? ContextBefore, UiChoiceContext? ContextAfter, int Width, int Height, int ByteLength,
    string? Sha256, string? PngBase64, string? Error);
public sealed record UiPngPayload(int Width, int Height, int ByteLength, string Sha256, string PngBase64);

// Diagnostic pixels only. No image, geometry or button style can certify a workset choice.
public static class UiDialogVisualProof
{
    public const int MaxBytes = 1024 * 1024, MaxWidth = 2048, MaxHeight = 1536;
    public static void Validate(UiDialogVisual? image, int pid, long window)
    {
        if (image == null) return;
        if (image.Method != "PrintWindow" || image.Status is not ("complete" or "error") || image.Error?.Length > 512)
            throw new InvalidDataException("Некорректный тип снимка окна.");
        foreach (var f in new[] { image.Before, image.After })
        {
            if (f == null) continue;
            var a = f.Anchor;
            if (!f.ContentAllowed || f.CheckedChildren is < 1 or > 512 || f.Dpi is < 48 or > 768 ||
                a.Window.Handle != window || a.Window.Pid != pid || a.Window.ClassName != "#32770" || !a.Window.Visible || !a.Window.Enabled ||
                a.Parent.ParentHandle != window || a.Parent.ClassName != "SHELLDLL_DefView" || a.List.ParentHandle != a.Parent.Handle || a.List.ClassName != "SysListView32" || a.List.ControlId != 1 ||
                new[] { a.Window, a.Parent, a.List, f.Open, f.Worksets }.Any(n => n.Pid != pid || n.Handle <= 0 || n.Text.Length > 512 || n.ClassName.Length > 128) ||
                !a.Parent.Visible || !a.Parent.Enabled || !a.List.Visible || !a.List.Enabled ||
                f.Open.ParentHandle != window || f.Open.ControlId != 1 || f.Open.ClassName != "Button" || !f.Open.Visible || !f.Open.Enabled ||
                f.Open.Text.Replace("&", "", StringComparison.Ordinal).Trim() is not ("Открыть" or "Open") ||
                f.Worksets.ParentHandle != window || f.Worksets.ControlId != 2389 || f.Worksets.ClassName != "ComboBox" || f.Worksets.Text != "" ||
                !Dimensions(f.Bounds) || !Inside(f.OpenBounds, f.Bounds) || !Dimensions(f.WorksetBounds) || f.Worksets.Visible && !Inside(f.WorksetBounds, f.Bounds) ||
                new[] { a.Window.Handle, a.Parent.Handle, a.List.Handle, f.Open.Handle, f.Worksets.Handle }.Distinct().Count() != 5)
                throw new InvalidDataException("Снимок не ограничен собственным окном открытия и проверенными элементами.");
        }
        foreach (var c in new[] { image.ContextBefore, image.ContextAfter })
            if (c != null && (c.FileName.Length > 512 || c.Folder.Items.Length > 32 || c.Folder.Items.Any(n => n.Length > 512)))
                throw new InvalidDataException("Чрезмерный контекст снимка окна.");
        if (image.Status != "complete")
        {
            if (string.IsNullOrEmpty(image.Error) || image.PngBase64 != null || image.Sha256 != null || image.ByteLength != 0 || image.Width != 0 || image.Height != 0)
                throw new InvalidDataException("Незавершённый снимок не должен содержать изображение.");
            return;
        }
        if (image.Error != null || image.Before == null || image.After == null || image.Before != image.After ||
            image.ContextBefore == null || image.ContextAfter == null || JsonSerializer.Serialize(image.ContextBefore, Contract.Json) != JsonSerializer.Serialize(image.ContextAfter, Contract.Json) ||
            image.Width != image.Before.Bounds.Right - image.Before.Bounds.Left || image.Height != image.Before.Bounds.Bottom - image.Before.Bounds.Top ||
            image.ByteLength is < 57 or > MaxBytes || image.PngBase64 == null || image.PngBase64.Length > (MaxBytes + 2) / 3 * 4)
            throw new InvalidDataException("Нет устойчивых границ/контекста/ограниченного PNG окна.");
        ValidatePng(new(image.Width, image.Height, image.ByteLength, image.Sha256!, image.PngBase64));
    }
    public static void ValidatePng(UiPngPayload image)
    {
        if (image.Width is < 1 or > MaxWidth || image.Height is < 1 or > MaxHeight || image.ByteLength is < 57 or > MaxBytes ||
            image.PngBase64 == null || image.PngBase64.Length > (MaxBytes + 2) / 3 * 4) throw new InvalidDataException("Превышены границы PNG окна.");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(image.PngBase64); }
        catch (FormatException) { throw new InvalidDataException("Неверная кодировка PNG окна."); }
        if (bytes.Length != image.ByteLength || Convert.ToHexString(SHA256.HashData(bytes)) != image.Sha256 || !Png(bytes, image.Width, image.Height))
            throw new InvalidDataException("Размер, SHA-256 или структура PNG окна не совпадают.");
    }
    public static bool Bound(UiDialogVisual image, UiDefaultSample sample, string expected, int pid)
    {
        Validate(image, pid, sample.WindowHandle);
        if (image.Status != "complete" || !sample.Complete || sample.ClassName != "#32770" || !VerificationTarget.SamePath(sample.FilePath, expected) ||
            sample.Accessibility?.Status != "complete" || sample.Accessibility.Nodes.Any(n => n.ContentExcluded) ||
            UiFileSelectionProof.FromSample(sample, expected, pid) != expected || image.Before!.Anchor.List.Handle != sample.Accessibility.FileSelection!.ListHandle ||
            UiFileSelectionProof.Resolve(sample.Accessibility.FileSelection, image.ContextBefore!, expected, pid) != expected ||
            JsonSerializer.Serialize(image.ContextBefore, Contract.Json) != JsonSerializer.Serialize(sample.Accessibility.FileSelection.After, Contract.Json)) return false;
        var f = image.Before;
        return sample.Controls != null && new[] { f.Anchor.Parent, f.Anchor.List, f.Open, f.Worksets }.All(n =>
            sample.Controls.Count(c => c == n) == 1);
    }
    private static bool Dimensions(UiPixelRect r) => (long)r.Right - r.Left is > 0 and <= MaxWidth && (long)r.Bottom - r.Top is > 0 and <= MaxHeight;
    private static bool Inside(UiPixelRect r, UiPixelRect outer) => r.Left >= outer.Left && r.Top >= outer.Top && r.Right <= outer.Right && r.Bottom <= outer.Bottom && r.Right > r.Left && r.Bottom > r.Top;
    private static bool Png(byte[] bytes, int width, int height)
    {
        if (!bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return false;
        var position = 8; var header = false; var data = false;
        while (position <= bytes.Length - 12)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(position, 4));
            if (length > bytes.Length - position - 12) return false;
            var size = (int)length; var type = System.Text.Encoding.ASCII.GetString(bytes, position + 4, 4);
            var chunk = bytes.AsSpan(position + 4, size + 4); uint crc = uint.MaxValue;
            foreach (var b in chunk) { crc ^= b; for (var bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xEDB88320u : 0); }
            if (~crc != BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(position + 8 + size, 4))) return false;
            if (!header && type != "IHDR") return false;
            if (type == "IHDR")
            {
                if (header || size != 13 || BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(position + 8, 4)) != width || BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(position + 12, 4)) != height ||
                    bytes[position + 16] != 8 || bytes[position + 17] != 2 || bytes[position + 18] != 0 || bytes[position + 19] != 0 || bytes[position + 20] != 0) return false;
                header = true;
            }
            if (type == "IDAT") data |= size > 0;
            if (type == "IEND") return size == 0 && header && data && position + 12 == bytes.Length;
            position += size + 12;
        }
        return false;
    }
}
