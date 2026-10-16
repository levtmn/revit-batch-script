using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal static class EnvironmentProbe
{
    public static string? FindRevit(Settings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.RevitExePath)) return Path.GetFullPath(settings.RevitExePath);
        var candidate = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Autodesk", "Revit 2025", "Revit.exe");
        return File.Exists(candidate) ? candidate : null;
    }
    public static bool IsTarget(string? path) => path != null && File.Exists(path) && FileVersionInfo.GetVersionInfo(path).FileVersion == Contract.RevitVersion;
    public static object FileInfo(string path)
    {
        if (!File.Exists(path)) return new { path, exists = false };
        try
        {
            var v = FileVersionInfo.GetVersionInfo(path);
            return new { path, exists = true, fileVersion = v.FileVersion, productVersion = v.ProductVersion, sha256 = Contract.Hash(path), length = new System.IO.FileInfo(path).Length };
        }
        catch (Exception ex) { return new { path, error = ex.ToString() }; }
    }
    public static async Task Collect(Settings settings, string logs, EventWriter events)
    {
        events.Write("environmentStarting", "environment");
        var revit = FindRevit(settings);
        var installations = new List<object>();
        foreach (var year in new[] { "2021", "2025" })
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Autodesk", "Revit " + year);
            installations.Add(FileInfo(Path.Combine(folder, "Revit.exe")));
        }
        if (revit != null)
        {
            installations.Add(FileInfo(revit));
            foreach (var dll in new[] { "RevitAPI.dll", "RevitAPIUI.dll" }) installations.Add(FileInfo(Path.Combine(Path.GetDirectoryName(revit)!, dll)));
        }
        var addins = new List<object>();
        foreach (var root in new[] { Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.CommonApplicationData })
        {
            var folder = Path.Combine(Environment.GetFolderPath(root), "Autodesk", "Revit", "Addins", "2025");
            try
            {
                if (Directory.Exists(folder)) foreach (var path in Directory.EnumerateFiles(folder, "*.addin"))
                {
                    try
                    {
                        var content = File.ReadAllText(path);
                        var assemblies = XDocument.Parse(content).Descendants().Where(e => e.Name.LocalName == "Assembly")
                            .Select(e => e.Value.Trim()).Where(p => p.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)
                            .Select(p => FileInfo(Path.GetFullPath(p, folder))).ToArray();
                        addins.Add(new { path, content, assemblies });
                    }
                    catch (Exception ex) { addins.Add(new { path, error = ex.ToString() }); }
                }
            }
            catch (Exception ex) { addins.Add(new { folder, error = ex.ToString() }); }
        }
        var dns = new List<object>();
        foreach (var host in settings.ServerHosts.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try { dns.Add(new { host, addresses = (await Dns.GetHostAddressesAsync(host).WaitAsync(TimeSpan.FromSeconds(5))).Select(a => a.ToString()).ToArray() }); }
            catch (Exception ex) { dns.Add(new { host, error = ex.ToString() }); }
        }
        var ini = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Autodesk", "Revit Server 2025", "Config", "RSN.ini");
        string? iniContent;
        try { iniContent = File.Exists(ini) ? File.ReadAllText(ini) : "Файл отсутствует."; } catch (Exception ex) { iniContent = ex.ToString(); }
        var environment = new
        {
            buildId = Contract.BuildId, os = RuntimeInformation.OSDescription, osVersion = Environment.OSVersion.VersionString,
            architecture = RuntimeInformation.OSArchitecture.ToString(), runtime = RuntimeInformation.FrameworkDescription,
            machine = Environment.MachineName, windowsUser = Environment.UserName, domain = Environment.UserDomainName,
            physicalMemory = PhysicalMemory(), processorCount = Environment.ProcessorCount,
            revitPath = revit, targetBuildFound = IsTarget(revit), installations, addins,
            ownModules = Directory.EnumerateFiles(AppContext.BaseDirectory, "RevitBatch.*").Where(p => p.EndsWith(".dll") || p.EndsWith(".exe")).Select(FileInfo).ToArray(),
            installedAddin = Installer.Inventory(), dns,
            rsnIni = new { path = ini, content = iniContent },
            freeSpace = DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed).Select(d => new { d.Name, d.AvailableFreeSpace }).ToArray()
        };
        Contract.WriteJson(Path.Combine(logs, "environment.json"), environment);
        events.Write("environmentCollected", "environment", new { revit, targetBuildFound = IsTarget(revit) });
        foreach (var host in settings.ServerHosts.Distinct(StringComparer.OrdinalIgnoreCase)) await RestProbe.Request(settings, host, "serverProperties", events);
    }

    private static object PhysicalMemory()
    {
        if (!OperatingSystem.IsWindows()) return new { available = false, reason = "Windows-only probe" };
        var state = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref state) ? new { available = true, totalBytes = state.TotalPhysical, freeBytes = state.AvailablePhysical } : new { available = false, reason = Marshal.GetLastWin32Error().ToString() };
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length, MemoryLoad;
        public ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile, TotalVirtual, AvailableVirtual, AvailableExtendedVirtual;
    }
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus buffer);
}
