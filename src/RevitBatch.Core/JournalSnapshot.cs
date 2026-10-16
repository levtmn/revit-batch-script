using System.Security.Cryptography;
using System.Text;

namespace RevitBatch.Core;

public sealed record JournalSnapshot(long FileLength, long ByteOffset, byte[] Bytes, string EncodingDescription, string Text)
{
    public string Sha256 => Convert.ToHexString(SHA256.HashData(Bytes));

    public static JournalSnapshot Read(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var length = file.Length;
        var prefix = new byte[Math.Min(4L, length)];
        file.ReadExactly(prefix);
        Encoding? encoding = prefix.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE }) ? new UnicodeEncoding(false, true, true)
            : prefix.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF }) ? new UnicodeEncoding(true, true, true)
            : prefix.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }) ? new UTF8Encoding(true, true) : null;
        var start = Math.Max(0, length - 2 * 1024 * 1024);
        if (encoding?.CodePage is 1200 or 1201 && start % 2 != 0) start++;
        file.Position = start;
        var bytes = new byte[checked((int)(length - start))];
        file.ReadExactly(bytes);
        var skip = start == 0 ? encoding?.GetPreamble().Length ?? 0 : SkipPartialLine(bytes, encoding?.CodePage);
        var content = bytes.AsSpan(skip);
        string text, description;
        if (encoding != null)
        {
            description = encoding.WebName + " (BOM)";
            try { text = encoding.GetString(content); }
            catch (DecoderFallbackException ex)
            {
                text = "Текст не декодирован: " + ex.Message + ". Исходные байты сохранены ниже.";
                description += "; ошибка декодирования";
            }
        }
        else
        {
            try { text = new UTF8Encoding(false, true).GetString(content); description = "utf-8 (без BOM, строгая проверка)"; }
            catch (DecoderFallbackException)
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                text = Encoding.GetEncoding(1251).GetString(content);
                description = "windows-1251 (предположение после отказа строгого UTF-8; исходные байты сохранены)";
            }
        }
        return new JournalSnapshot(length, start, bytes, description, string.Join('\n', text.Split('\n').TakeLast(1000)));
    }

    private static int SkipPartialLine(byte[] bytes, int? codePage)
    {
        if (codePage is 1200 or 1201)
        {
            for (var i = 0; i + 1 < bytes.Length; i += 2)
                if (codePage == 1200 ? bytes[i] == 10 && bytes[i + 1] == 0 : bytes[i] == 0 && bytes[i + 1] == 10) return i + 2;
            return bytes.Length;
        }
        var newline = Array.IndexOf(bytes, (byte)10);
        return newline < 0 ? bytes.Length : newline + 1;
    }
}
