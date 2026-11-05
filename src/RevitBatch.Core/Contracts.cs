using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RevitBatch.Core;

public static class Contract
{
    public const int SchemaVersion = 1;
    public const string RevitVersion = "25.1.0.44";
    public const string AddinId = "5E906CA2-5ED2-4D57-90D3-E9EFD25FE71C";
    public const string ManifestVariable = "REVIT_BATCH_DIAGNOSTIC_MANIFEST";
    public const string TokenVariable = "REVIT_BATCH_DIAGNOSTIC_TOKEN";
    public static string BuildId => typeof(Contract).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
    public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All) };
    public static string LocalLogs => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RevitBatch", "logs");
    public static string Hash(string path) { using var f = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(f)); }
    public static void WriteJson(string path, object value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(f, value, Json);
            f.Flush(true);
        }
        File.Move(temp, path, true);
    }
    public static T ReadJson<T>(string path) => JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) ?? throw new InvalidDataException("Пустой JSON: " + path);
}

public sealed record Settings
{
    public string? RevitExePath { get; init; }
    public string TestModel { get; init; } = "RSN://revit/Test/Test_S1_R25.rvt";
    public string[] ServerHosts { get; init; } = ["revit", "revit.vertikal.local", "192.168.0.99"];
    public string RestEndpointTemplate { get; init; } = "http://{server}/RevitServerAdminRESTService2025/AdminRESTService.svc";
    public Dictionary<string, string> RestEndpointTemplates { get; init; } = [];
    public string[] RestCredentialHosts { get; init; } = [];
    public int RestTimeoutSeconds { get; init; } = 8;
    public bool RestUseProxy { get; init; }
    public int ReadinessWarningSeconds { get; init; } = 180;
    public int MaxResultPathLength { get; init; } = 250;
    public int SessionWarningThreshold { get; init; } = 4;
    public string RulesFile { get; init; } = "dialog-rules.json";
}

public sealed record SessionManifest
{
    public int SchemaVersion { get; init; } = Contract.SchemaVersion;
    public string BuildId { get; init; } = Contract.BuildId;
    public string RunId { get; init; } = Guid.NewGuid().ToString("N");
    public int SessionIndex { get; init; } = 1;
    public string Token { get; init; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public required string RunDirectory { get; init; }
    public required string SourcePath { get; init; }
    public string Mode { get; init; } = "local";
    public bool Audit { get; init; }
    public bool OpenAllWorksets { get; init; }
    public string Operation { get; init; } = "probe";
    public string[] SequenceSources { get; init; } = [];
    public int? SaveFailureModelIndex { get; init; }
    public VerificationTarget? Verification { get; init; }
    public SavedFailureTarget? SavedFailures { get; init; }
    public BatchReopenTarget? BatchReopen { get; init; }
    public DialogRulesSnapshot? DialogRules { get; init; }
    public DialogRulesSnapshot? CoordinationRules { get; init; }
    public DialogRulesSnapshot? DimensionRules { get; init; }
    public DialogRulesSnapshot? RuleRemovalSource { get; init; }
    public bool ParallelRules { get; init; }
    public string LogsDirectory => Path.Combine(RunDirectory, "_logs");
    [System.Text.Json.Serialization.JsonIgnore] public string SessionName => "session-" + SessionIndex.ToString(System.Globalization.CultureInfo.InvariantCulture);
    public void Validate(string token, string actualBuildId, string? manifestPath = null)
    {
        if (SchemaVersion != Contract.SchemaVersion || BuildId != actualBuildId) throw new InvalidDataException("Несовместимая версия задания или сборки.");
        if (!Guid.TryParseExact(RunId, "N", out _) || (ParallelProbePlan.IsParallelOperation(Operation) ? SessionIndex < 1 || !BatchLocal.IsOperation(Operation) && SessionIndex > (Operation is ParallelQueueProbe.ThreeOperation or BackgroundProbe.Operation ? 3 : 2) : SessionIndex != 1)) throw new InvalidDataException("Неверный идентификатор задания или сеанса.");
        if (Token.Length != 64 || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Token), Encoding.UTF8.GetBytes(token))) throw new InvalidDataException("Неверный токен задания.");
        if (Mode is not ("local" or "detach")) throw new InvalidDataException("Неизвестный режим.");
        if (Operation is not ("probe" or "verify-detach" or RevitBatch.Core.SavedFailures.Operation or BatchReopenCheck.Operation or UiDefault.Operation or UiSelection.Operation or UiChoice.Operation or UiOpenMenu.Operation or "probe-sequence" or "probe-save-failure" or "probe-saveas-failure" or "probe-parallel" or "probe-parallel-queue" or MessageInspection.Operation or DimensionResolution.Operation or CoordinationResolution.Operation or ParallelQueueProbe.ThreeOperation or BackgroundProbe.Operation or BatchLocal.Operation or BatchLocal.OptionsOperation or BatchLocal.RulesOperation or BatchFailures.Operation)) throw new InvalidDataException("Неизвестная операция задания.");
        MessageInspection.Validate(this);
        if ((DimensionRules != null) != (Operation is DimensionResolution.Operation or CoordinationResolution.Operation or BatchFailures.Operation)) throw new InvalidDataException("Правило размеров передано другой операции.");
        if (DimensionRules != null) DimensionResolution.Parse(DimensionRules);
        if ((CoordinationRules != null) != (Operation is CoordinationResolution.Operation or BatchFailures.Operation)) throw new InvalidDataException("Правило координаций передано другой операции.");
        if (CoordinationRules != null) CoordinationResolution.Parse(CoordinationRules);
        if ((DialogRules != null) != (Operation is BatchLocal.RulesOperation or BatchFailures.Operation)) throw new InvalidDataException("Правила сообщений переданы другой операции задания.");
        DialogRules?.Parse();
        if (ParallelRules && (Operation != BatchLocal.RulesOperation || DialogRules == null || RuleRemovalSource != null))
            throw new InvalidDataException("Опыт двух автоответов передан другой операции.");
        if (RuleRemovalSource != null)
        {
            RuleRemovalProbe.ValidateSource(RuleRemovalSource);
            if (Operation != BatchLocal.RulesOperation || DialogRules == null) throw new InvalidDataException("Исходные правила опыта переданы другой операции.");
        }
        if (Operation is "probe-save-failure" or "probe-saveas-failure" ? SaveFailureModelIndex != 1 :
            Operation == BatchFailures.Operation ? SaveFailureModelIndex is not (null or BatchSaveFault.ModelIndex) : SaveFailureModelIndex != null)
            throw new InvalidDataException("Тестовый отказ сохранения разрешён только отдельному связанному тестовому заданию.");
        if (Operation is "probe-sequence" or "probe-save-failure" or "probe-saveas-failure" or ParallelQueueProbe.Operation or ParallelQueueProbe.ThreeOperation or BackgroundProbe.Operation)
        {
            ProbeQueue.ValidateSources(SequenceSources);
            if (Mode != (Operation == "probe-saveas-failure" ? "detach" : "local") || Audit || OpenAllWorksets || SourcePath != SequenceSources[0])
                throw new InvalidDataException("Режим, параметры или первый путь последовательного опыта не согласованы с его командой.");
        }
        else if (BatchLocal.IsOperation(Operation))
        {
            if (Operation == BatchLocal.Operation && (Mode != "local" || Audit || OpenAllWorksets) || SequenceSources == null || SequenceSources.Length == 0 || SourcePath != SequenceSources[0])
                throw new InvalidDataException("Неверные параметры задания из списка.");
        }
        else if (SequenceSources == null || SequenceSources.Length != 0) throw new InvalidDataException("Очередь передана другой операции задания.");
        if (Operation == "verify-detach")
        {
            if (Verification == null || Mode != "detach" || SourcePath != Verification.SourcePath || OpenAllWorksets != Verification.OpenAllWorksets || Audit != Verification.Audit)
                throw new InvalidDataException("Неполные или несогласованные данные проверки.");
            Verification.Validate();
            if (VerificationTarget.SamePath(RunDirectory, Verification.RunDirectory)) throw new InvalidDataException("Проверка требует отдельной папки журналов.");
        }
        else if (Verification != null) throw new InvalidDataException("Проверочные данные переданы обычному Probe.");
        if (UiDefault.IsSavedOperation(Operation))
        {
            if (SavedFailures == null || Mode != "detach" || Audit || !OpenAllWorksets || SourcePath != SavedFailures.Models.FirstOrDefault()?.SourcePath ||
                VerificationTarget.SamePath(RunDirectory, SavedFailures.RunDirectory)) throw new InvalidDataException("Неполные данные повторного открытия результатов.");
            SavedFailures.Validate();
        }
        else if (SavedFailures != null) throw new InvalidDataException("Цель повторного открытия передана другой операции.");
        if (Operation == BatchReopenCheck.Operation)
        {
            if (BatchReopen == null || BatchReopen.Models.Length == 0 || Mode != BatchReopen.Mode || Audit || OpenAllWorksets != BatchReopen.OpenAllWorksets ||
                SourcePath != BatchReopen.Models[0].SourcePath || VerificationTarget.SamePath(RunDirectory, BatchReopen.RunDirectory))
                throw new InvalidDataException("Параметры повторного открытия не соответствуют пакетному заданию.");
            BatchReopen.Validate();
        }
        else if (BatchReopen != null) throw new InvalidDataException("Пакетная цель передана другой операции.");
        _ = RsnPath.Parse(SourcePath);
        if (!Path.IsPathFullyQualified(RunDirectory) || !Directory.Exists(LogsDirectory)) throw new InvalidDataException("Папка задания недоступна.");
        if (!ParallelProbePlan.IsParallelOperation(Operation) && File.Exists(Path.Combine(LogsDirectory, "parallel-plan.json")))
            throw new InvalidDataException("Операция не соответствует двухпроцессному заданию.");
        if (ParallelProbePlan.IsParallelOperation(Operation))
        {
            if (manifestPath == null || !VerificationTarget.SamePath(manifestPath, Path.Combine(LogsDirectory, SessionName + ".manifest.json")))
                throw new InvalidDataException("Путь манифеста не соответствует своему сеансу.");
            ParallelProbePlan.Load(RunDirectory).ValidateBinding(this, manifestPath);
        }
    }
}

public sealed record SessionResult(string RunId, int SessionIndex, string Outcome, string? OutputPath, string? Error, DateTimeOffset FinishedUtc);

public sealed record RsnPath(string Host, string[] Segments)
{
    public string FileName => Segments[^1];
    public string Normalized => "RSN://" + Host + "/" + string.Join('/', Segments);
    public string RestFolder => Segments.Length == 1 ? "|" : string.Join('|', Segments[..^1].Select(Uri.EscapeDataString));
    public static RsnPath Parse(string value)
    {
        var s = value.Trim(' ', '\t').Trim('"').Replace('\\', '/');
        if (!s.StartsWith("RSN://", StringComparison.OrdinalIgnoreCase)) throw new FormatException("Требуется полный путь RSN://<сервер>/.../<модель>.rvt.");
        var parts = s[6..].Split('/');
        if (parts.Length < 2 || Uri.CheckHostName(parts[0]) == UriHostNameType.Unknown) throw new FormatException("Неверное имя сервера.");
        if (parts.Skip(1).Any(p => p.Length == 0 || p is "." or ".." || p.Any(c => c < 32 || "<>:\"|?*".Contains(c)))) throw new FormatException("Недопустимый компонент RSN-пути.");
        if (!parts[^1].EndsWith(".rvt", StringComparison.OrdinalIgnoreCase) || parts[^1].Length <= 4) throw new FormatException("Имя модели должно оканчиваться на .rvt.");
        return new(parts[0], parts[1..]);
    }
    public string OutputName(string mode, string user)
    {
        var clean = new string(user.Select(c => c < 32 || "<>:\"/\\|?*".Contains(c) ? '_' : c).ToArray()).TrimEnd(' ', '.');
        if (clean.Length == 0) clean = "user";
        return FileName[..^4] + (mode == "detach" ? "_отсоединено" : "_" + clean) + ".rvt";
    }
}
