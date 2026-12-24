using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RevitBatch.Core;

public sealed record DialogRule(string Id, string Mechanism, string DialogId, string Action, int Result, bool Enabled, string Description);
public sealed record DialogRuleFile(int SchemaVersion, DialogRule[] Rules);
public sealed record DialogRulesSnapshot(string SourcePath, string Sha256, string BytesBase64)
{
    public static DialogRulesSnapshot Read(string path)
    {
        var snapshot = Capture(path); snapshot.Parse(); return snapshot;
    }
    public static DialogRulesSnapshot Capture(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return new(Path.GetFullPath(path), Convert.ToHexString(SHA256.HashData(bytes)), Convert.ToBase64String(bytes));
    }
    public byte[] Bytes()
    {
        var bytes = Convert.FromBase64String(BytesBase64);
        if (!Path.IsPathFullyQualified(SourcePath) || Convert.ToHexString(SHA256.HashData(bytes)) != Sha256)
            throw new InvalidDataException("Не совпадает снимок файла правил сообщений.");
        return bytes;
    }
    public DialogRuleFile Parse()
    {
        try { return ParseChecked(); }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException or ArgumentException)
        { throw new InvalidDataException("Не удалось прочитать JSON правил сообщений: " + ex.Message, ex); }
    }
    private DialogRuleFile ParseChecked()
    {
        var bytes = Bytes();
        var json = bytes.AsSpan().StartsWith(new byte[] { 239, 187, 191 }) ? bytes.AsMemory(3) : bytes.AsMemory();
        using var document = JsonDocument.Parse(json);
        static void Fields(JsonElement value, params string[] names)
        {
            if (value.ValueKind != JsonValueKind.Object || !value.EnumerateObject().Select(p => p.Name).Order().SequenceEqual(names.Order()))
                throw new InvalidDataException("Файл правил содержит пропущенные, повторные или неизвестные поля.");
        }
        Fields(document.RootElement, "schemaVersion", "rules");
        foreach (var rule in document.RootElement.GetProperty("rules").EnumerateArray())
            Fields(rule, "id", "mechanism", "dialogId", "action", "result", "enabled", "description");
        var parsed = JsonSerializer.Deserialize<DialogRuleFile>(json.Span, new JsonSerializerOptions(Contract.Json)
            { PropertyNameCaseInsensitive = false, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow })!;
        if (parsed.SchemaVersion != 1 || parsed.Rules.Any(r => string.IsNullOrWhiteSpace(r.Id) || string.IsNullOrWhiteSpace(r.Description) ||
            r.Mechanism != "dialog" || r.Action != "overrideResult" || r.Result <= 0 || r.DialogId == null ||
            !r.DialogId.StartsWith("TaskDialog_", StringComparison.Ordinal) || r.DialogId.Length == "TaskDialog_".Length ||
            r.DialogId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_')) ||
            parsed.Rules.Select(r => r.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != parsed.Rules.Length ||
            parsed.Rules.Select(r => r.DialogId).Distinct(StringComparer.OrdinalIgnoreCase).Count() != parsed.Rules.Length)
            throw new InvalidDataException("Неверная версия, идентификатор, механизм, действие или повтор в файле правил.");
        return parsed;
    }
}

public sealed record DialogActionContext(string Operation, string Stage, bool OwnsClaim, bool Active, bool Executing, bool ApiInProgress, bool Finished,
    int? ModelIndex, string? SourcePath, string? OutputPath)
{
    public bool MayRespond => (Operation is BatchLocal.RulesOperation or BatchFailures.Operation) && Stage == "OpenAndActivateDocument" && OwnsClaim && Active && Executing && ApiInProgress && !Finished &&
        ModelIndex is > 0 && !string.IsNullOrWhiteSpace(SourcePath) && !string.IsNullOrWhiteSpace(OutputPath);
}

// Only exact typed TaskDialogs in the owning model's open call. No document edits or window matching.
public sealed class DialogRuleDispatcher
{
    private readonly DialogRulesSnapshot snapshot;
    private readonly DialogRule[] rules;
    public DialogRuleDispatcher(DialogRulesSnapshot snapshot) { this.snapshot = snapshot; rules = snapshot.Parse().Rules; }
    public bool TryApply(DialogActionContext context, string dialogId, bool taskDialog, string? message, EventWriter log, Func<int, bool> respond)
    {
        if (!context.MayRespond || !taskDialog) return false;
        var rule = rules.SingleOrDefault(r => r.Enabled && r.DialogId == dialogId);
        if (rule == null) return false;
        var actionId = Guid.NewGuid().ToString("N");
        var data = new { actionId, ruleId = rule.Id, rulesSha256 = snapshot.Sha256, dialogId, resultCode = rule.Result,
            action = rule.Action, argsType = "TaskDialogShowingEventArgs", context.ModelIndex, context.SourcePath, context.OutputPath, message };
        // A durable primary intent must exist before invoking the API. A failed intent leaves the dialog manual.
        if (!log.WriteConfirmed("dialogActionRequested", context.Stage, data)) return false;
        bool accepted;
        try { accepted = respond(rule.Result); }
        catch (Exception ex)
        {
            log.Write("dialogActionResult", context.Stage, new { actionId, ruleId = rule.Id, rulesSha256 = snapshot.Sha256,
                context.ModelIndex, context.SourcePath, context.OutputPath, dialogId, resultCode = rule.Result, accepted = false, exception = ex.ToString() });
            return false;
        }
        log.Write("dialogActionResult", context.Stage, new { actionId, ruleId = rule.Id, rulesSha256 = snapshot.Sha256,
            context.ModelIndex, context.SourcePath, context.OutputPath, dialogId, resultCode = rule.Result, accepted, exception = (string?)null });
        return accepted;
    }
}

public static class DialogRulesProof
{
    public static void Verify(ParallelProbePlan plan, IReadOnlyList<DiagnosticEvent> events, ProbeQueueModel[] models)
    {
        if (!plan.ParallelRules && events.Any(e => e.Type.StartsWith("ruleParallel", StringComparison.Ordinal)))
            throw new InvalidDataException("События диагностической паузы переданы обычному заданию.");
        var loaded = events.Where(e => e.Type == "dialogRulesLoaded").ToArray();
        var requests = events.Where(e => e.Type == "dialogActionRequested").ToArray();
        var results = events.Where(e => e.Type == "dialogActionResult").ToArray();
        if (plan.DialogRules == null)
        {
            if (loaded.Length + requests.Length + results.Length != 0) throw new InvalidDataException("Автоответы обнаружены в ручном задании.");
            return;
        }
        var rules = plan.DialogRules.Parse().Rules;
        if (loaded.Length != 1 || loaded[0].Sequence >= events.Single(e => e.Type == "ready").Sequence ||
            loaded[0].Data.GetProperty("sha256").GetString() != plan.DialogRules.Sha256 || loaded[0].Data.GetProperty("ruleCount").GetInt32() != rules.Length ||
            !loaded[0].Data.GetProperty("enabledRuleIds").Deserialize<string[]>(Contract.Json)!.SequenceEqual(rules.Where(r => r.Enabled).Select(r => r.Id)))
            throw new InvalidDataException("Не подтверждена загрузка согласованного снимка правил.");
        if (requests.Length != results.Length || requests.Select(e => e.Data.GetProperty("actionId").GetString()).Distinct().Count() != requests.Length)
            throw new InvalidDataException("Не все попытки автоответов имеют отдельные результаты.");
        foreach (var request in requests)
        {
            var a = request.Data;
            if (!Guid.TryParseExact(a.GetProperty("actionId").GetString(), "N", out _)) throw new InvalidDataException("Неверный идентификатор автоответа.");
            var rule = rules.Single(r => r.Enabled && r.Id == a.GetProperty("ruleId").GetString());
            var model = models.Single(m => m.Index == a.GetProperty("modelIndex").GetInt32());
            var result = results.Single(e => e.Data.GetProperty("actionId").GetString() == a.GetProperty("actionId").GetString());
            var z = result.Data;
            var open = events.Single(e => e.Type == "apiStarting" && e.Stage == "OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32() == model.Index);
            var returned = events.Single(e => e.Type == "apiReturned" && e.Stage == "OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32() == model.Index);
            if (request.Stage != "OpenAndActivateDocument" || result.Stage != request.Stage || request.Sequence <= open.Sequence || result.Sequence <= request.Sequence || result.Sequence >= returned.Sequence ||
                a.GetProperty("action").GetString() != "overrideResult" || a.GetProperty("argsType").GetString() != "TaskDialogShowingEventArgs" ||
                !z.GetProperty("accepted").GetBoolean() || z.GetProperty("exception").ValueKind != JsonValueKind.Null)
                throw new InvalidDataException("Не подтверждён принятый автоответ внутри открытия своей модели.");
            foreach (var data in new[] { a, z })
                if (data.GetProperty("rulesSha256").GetString() != plan.DialogRules.Sha256 || data.GetProperty("ruleId").GetString() != rule.Id ||
                    data.GetProperty("dialogId").GetString() != rule.DialogId || data.GetProperty("resultCode").GetInt32() != rule.Result ||
                    data.GetProperty("modelIndex").GetInt32() != model.Index || data.GetProperty("sourcePath").GetString() != model.SourcePath ||
                    !VerificationTarget.SamePath(data.GetProperty("outputPath").GetString()!, Path.Combine(plan.RunDirectory, model.OutputFileName)))
                    throw new InvalidDataException("Автоответ не соответствует правилу, модели или выходному пути.");
        }
    }
}
