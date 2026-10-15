using System.Text.Json;

internal static class Gates
{
internal static bool FailurePass(CallRecord call)
{
    if (call.ExitCode != 0) return false;
    var value = call.Result.GetProperty("result");
    var phase = value.GetProperty("phase").GetString();
    var template = value.GetProperty("template").GetBoolean();
    var initialRaw = template && phase != "hidden" ? "<UnsetValue>" : "10";
    if (!State(value.GetProperty("initial"), 20, initialRaw)) return false;
    var after = phase is "newer" ? 40 : phase is "pending" ? 30 : 20;
    var fresh = phase == "coercion" && call.Phase == "before" ? 10 : phase == "unset" ? 30 : after;
    var raw = phase is "coercion" or "validation" or "hidden" ? initialRaw : template ? "<UnsetValue>" : "30";
    if (!State(value.GetProperty("after"), after, raw) || !State(value.GetProperty("afterFreshCoercion"), fresh, raw)) return false;
    if (phase is "coercion" or "validation") return value.GetProperty("originalFailurePreserved").GetBoolean() && value.GetProperty("error").GetString() == typeof(InvalidOperationException).FullName;
    return phase != "hidden" || value.GetProperty("revealed").GetInt32() == 30;
}

internal static bool RetirementPass(CallRecord call)
{
    if (call.ExitCode != 0) return false;
    var value = call.Result.GetProperty("result");
    if (call.Name.StartsWith("RetirementRpf-", StringComparison.Ordinal))
    {
        var expected = call.Name.Contains("Control", StringComparison.Ordinal) || call.Phase == "after" ? 2 : 1;
        return value.GetProperty("effectiveAfterFreshCoercion").GetInt32() == expected;
    }
    var rejected = value.GetProperty("rejected").GetBoolean();
    return value.GetProperty("before").GetInt32() == 2 && value.GetProperty("raw").GetInt32() == 1 && value.GetProperty("effectiveAfterOuter").GetInt32() == 2 &&
        value.GetProperty("effectiveAfterFreshCoercion").GetInt32() == (rejected || call.Phase == "after" ? 2 : 1) &&
        (rejected || value.GetProperty("originalLookupFailurePreserved").GetBoolean());
}

internal static bool PendingPass(CallRecord call)
{
    if (call.ExitCode != 0) return false;
    var value = call.Result.GetProperty("result");
    if (!value.GetProperty("reentered").GetBoolean()) return false;
    foreach (var key in new[] { "initial", "afterStyle", "afterStyleClear", "afterCoerce" })
        if (!TextState(value.GetProperty(key), "current", "source-initial", true)) return false;
    var oneTime = call.Name.EndsWith("OneTime", StringComparison.Ordinal);
    return TextState(value.GetProperty("afterSourceChange"), oneTime ? "current" : "source-next", oneTime ? "source-initial" : "source-next", true) && TextState(value.GetProperty("afterBindingClear"), "default", "<UnsetValue>", false);
}

internal static bool AllocationPass(CallRecord call)
{
    if (call.ExitCode != 0) return false;
    var value = call.Result.GetProperty("result");
    if (!value.GetProperty("sameThread").GetBoolean()) return false;
    return call.Name switch
    {
        "measure-construction" => value.GetProperty("bytesPerOperation").GetDouble() == 120,
        "measure-get-value" => value.GetProperty("bytes").GetInt64() == 0,
        "measure-warm-replacement" => value.GetProperty("bytesPerOperation").GetDouble() == 56,
        "measure-allocation-control" => value.GetProperty("bytesPerOperation").GetDouble() >= 4096,
        _ when call.Name.StartsWith("cold-", StringComparison.Ordinal) => value.GetProperty("valuePublicationStackBytes").GetInt32() == 80 && value.GetProperty("sourceStampStackBytes").GetInt32() == 24,
        _ => value.GetProperty("bytes").GetInt64() > 0,
    };
}

internal static bool State(JsonElement state, int effective, string raw) => state.GetProperty("effective").GetInt32() == effective && state.GetProperty("raw").ToString() == raw && state.GetProperty("expressionPreserved").GetBoolean();
internal static bool TextState(JsonElement state, string effective, string raw, bool expression) => state.GetProperty("effective").GetString() == effective && state.GetProperty("raw").GetString() == raw && state.GetProperty("expressionPreserved").GetBoolean() == expression;

}
