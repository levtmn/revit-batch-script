using System.Diagnostics;
using System.Xml.Linq;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal static class Installer
{
    private static string InstallRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RevitBatch", "Diagnostics", "addin");
    private static string ManifestPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Autodesk", "Revit", "Addins", "2025", "RevitBatch.Diagnostics.addin");
    private static readonly string[] OwnedFiles = ["RevitBatch.Addin.dll", "RevitBatch.Addin.deps.json", "RevitBatch.Core.dll", "build-info.json"];
    public static object Inventory() => new { installRoot = InstallRoot, manifestPath = ManifestPath, files = OwnedFiles.Select(n => EnvironmentProbe.FileInfo(Path.Combine(InstallRoot, n))).ToArray() };

    internal static void ValidateInstalledFiles(string source, string destination)
    {
        foreach (var name in OwnedFiles)
            if (!File.Exists(Path.Combine(source, name)) || !File.Exists(Path.Combine(destination, name)) ||
                Contract.Hash(Path.Combine(source, name)) != Contract.Hash(Path.Combine(destination, name)))
                throw new InvalidDataException("Add-in не соответствует этому пакету. Закройте Revit и выполните Install-Addin.cmd из этой папки.");
        using var info = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(destination, "build-info.json")));
        if (info.RootElement.GetProperty("buildId").GetString() != Contract.BuildId) throw new InvalidDataException("BuildId установленного add-in не совпадает с Launcher.");
    }
    public static void RequireCurrentBuild()
    {
        ValidateInstalledFiles(Path.Combine(AppContext.BaseDirectory, "addin"), InstallRoot);
        var manifest = XDocument.Load(ManifestPath);
        var entry = manifest.Descendants("AddIn").Single();
        if (entry.Element("AddInId")?.Value != Contract.AddinId || entry.Element("FullClassName")?.Value != "RevitBatch.Addin.DiagnosticApplication" ||
            !VerificationTarget.SamePath(entry.Element("Assembly")?.Value ?? "", Path.Combine(InstallRoot, "RevitBatch.Addin.dll")))
            throw new InvalidDataException("Манифест установленного add-in не соответствует Launcher; выполните Install-Addin.cmd из этого пакета.");
    }

    public static void Change(bool uninstall)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Установка add-in выполняется на Windows.");
        using var current = Process.GetCurrentProcess();
        var processes = Process.GetProcessesByName("Revit");
        try { if (processes.Length > 0) throw new InvalidOperationException("Перед установкой/удалением закройте сеансы Revit."); }
        finally { foreach (var p in processes) p.Dispose(); }
        if (File.Exists(ManifestPath))
        {
            var doc = XDocument.Load(ManifestPath);
            if (doc.Descendants("AddInId").SingleOrDefault()?.Value != Contract.AddinId) throw new InvalidOperationException("Существующий .addin не принадлежит этому инструменту.");
        }
        if (uninstall)
        {
            if (File.Exists(ManifestPath)) File.Delete(ManifestPath);
            foreach (var name in OwnedFiles)
            {
                var path = Path.Combine(InstallRoot, name);
                if (File.Exists(path)) File.Delete(path);
            }
            Console.WriteLine("Файлы диагностического add-in удалены. Журналы сохранены.");
            return;
        }
        var source = Path.Combine(AppContext.BaseDirectory, "addin");
        foreach (var name in OwnedFiles) if (!File.Exists(Path.Combine(source, name))) throw new FileNotFoundException("Неполный пакет add-in: " + name);
        Directory.CreateDirectory(InstallRoot);
        foreach (var name in OwnedFiles) File.Copy(Path.Combine(source, name), Path.Combine(InstallRoot, name), true);
        var manifest = new XDocument(new XElement("RevitAddIns", new XElement("AddIn", new XAttribute("Type", "Application"),
            new XElement("Name", "RevitBatch Diagnostics"), new XElement("Assembly", Path.Combine(InstallRoot, "RevitBatch.Addin.dll")),
            new XElement("AddInId", Contract.AddinId), new XElement("FullClassName", "RevitBatch.Addin.DiagnosticApplication"),
            new XElement("VendorId", "RBTD"), new XElement("VendorDescription", "Revit Batch diagnostic prototype"),
            new XElement("AllowLoadIntoExistingSession", "False"))));
        Directory.CreateDirectory(Path.GetDirectoryName(ManifestPath)!);
        var temp = ManifestPath + ".tmp";
        manifest.Save(temp);
        File.Move(temp, ManifestPath, true);
        Console.WriteLine("Add-in установлен: " + ManifestPath);
        Console.WriteLine("Один раз запустите Revit 2025 вручную и выберите «Всегда загружать». Затем закройте его перед проверкой.");
    }
}
