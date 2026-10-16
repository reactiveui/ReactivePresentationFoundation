using System.Security.Cryptography;
using System.Text.Json;

if (args is not [var rawPath, var inputsPath, var fixturePath, var expectedFramework, var expectedRuntime, var outputPath])
{
    throw new ArgumentException("Use RAW-PAIRED-COMPARISON.json INPUTS.sha256 UNCHANGED-ACTOR EXPECTED-TFM EXPECTED-RUNTIME NEW.json");
}

using var document = JsonDocument.Parse(File.ReadAllBytes(rawPath));
var root = document.RootElement;
var expected = File.ReadAllLines(inputsPath).Select(line => line.Split("  ", 2, StringSplitOptions.None))
    .ToDictionary(parts => Path.GetFullPath(parts[1]), parts => parts[0], StringComparer.Ordinal);
foreach (var input in expected)
{
    Evidence.Check(Evidence.Hash(input.Key) == input.Value, "A pinned input changed.");
}

var actor = Path.GetFullPath(fixturePath);
var actorHash = Evidence.Hash(actor);
Evidence.Check(root.GetProperty("runtime").GetString() == expectedRuntime && root.GetProperty("tieredCompilation").GetString() == "0",
    "The actual benchmark runtime/tiered setting differs.");
var contexts = root.GetProperty("contexts").EnumerateArray().ToArray();
Evidence.Check(contexts.Length == 4, "Expected four candidate/noise contexts.");
var firstProducts = contexts[0].GetProperty("products").EnumerateObject().ToDictionary(item => item.Name, item => item.Value.GetString());
Evidence.Check(contexts[0].GetProperty("epoch").GetString() == "before" && contexts[1].GetProperty("epoch").GetString() == "after",
    "The selected context epochs differ.");
Evidence.Check(contexts[2].GetProperty("epoch").GetString() == "noise-before" && contexts[3].GetProperty("epoch").GetString() == "noise-after",
    "The identical-before noise context labels differ.");
var byNameBefore = firstProducts.ToDictionary(item => Path.GetFileName(item.Key), item => item.Value);
var byNameAfter = contexts[1].GetProperty("products").EnumerateObject().ToDictionary(item => Path.GetFileName(item.Name), item => item.Value.GetString());
Evidence.Check(byNameBefore.Count == 12 && byNameAfter.Count == 12 && byNameBefore.Keys.Order().SequenceEqual(byNameAfter.Keys.Order()),
    "The selected closure families differ.");
foreach (var item in byNameBefore)
{
    Evidence.Check(item.Key.StartsWith("RPF.WindowsBase.", StringComparison.Ordinal) || item.Value == byNameAfter[item.Key],
        "A non-WB dependency changed between epochs.");
}
Evidence.Check(byNameBefore["RPF.WindowsBase.dll"] != byNameAfter["RPF.WindowsBase.dll"], "The candidate WB is unchanged.");
foreach (var context in contexts)
{
    Evidence.Check(context.GetProperty("fixture").GetString() == actor && context.GetProperty("fixtureHash").GetString() == actorHash,
        "The unchanged physical actor path/hash differs.");
    var products = context.GetProperty("products").EnumerateObject().ToArray();
    Evidence.Check(products.Length == 12 && products.All(item => expected.TryGetValue(item.Name, out var hash) && hash == item.Value.GetString()),
        "The selected9base+3dependency inputs differ.");
    if (context.GetProperty("epoch").GetString()!.StartsWith("noise-", StringComparison.Ordinal))
        Evidence.Check(products.All(item => firstProducts.TryGetValue(item.Name, out var hash) && hash == item.Value.GetString()),
            "The noise contexts are not the identical before closure.");
    var loaded = context.GetProperty("loaded").EnumerateArray().ToArray();
    Evidence.Check(loaded.Any(item => item.GetProperty("Location").GetString() == actor), "The actual frozen actor owner is absent.");
    Evidence.Check(loaded.Any(item => Path.GetFileName(item.GetProperty("Location").GetString()) == "RPF.WindowsBase.dll"), "The private WB owner is absent.");
    foreach (var assembly in loaded)
    {
        var path = assembly.GetProperty("Location").GetString()!;
        var hash = assembly.GetProperty("sha256").GetString();
        Evidence.Check(assembly.GetProperty("targetFramework").GetString() == expectedFramework, "An actually loaded private owner TFM differs.");
        if (path == actor)
        {
            Evidence.Check(hash == actorHash, "The actual actor hash differs.");
        }
        else
        {
            var selected = products.Single(item => Evidence.Canonical(item.Name) == Evidence.Canonical(path));
            Evidence.Check(hash == expected[selected.Name] && Evidence.Hash(path) == hash, "An actual private owner path/hash differs.");
        }
    }
}

foreach (var warmup in root.GetProperty("warmups").EnumerateArray())
{
    Evidence.Check(warmup.GetProperty("Result").GetProperty("warmed").GetBoolean(), "A warmup did not complete.");
    Evidence.Check(warmup.GetProperty("Thread").GetInt32() == warmup.GetProperty("Result").GetProperty("thread").GetInt32(), "Warm owner identity differs.");
}

foreach (var clock in root.GetProperty("clocks").EnumerateArray())
{
    Evidence.Check(clock.GetProperty("Result").GetProperty("pairs").GetInt32() == 4096 &&
        clock.GetProperty("Result").GetProperty("elapsed").GetInt64() > 0, "The separate empty-clock diagnostic is not positive.");
}

var rows = root.GetProperty("observations").EnumerateArray().ToArray();
Evidence.Check(rows.Length == 180, "Expected5modes times9batches times4contexts.");
var parsed = new List<Sample>();
for (var index = 0; index < rows.Length; index++)
{
    var row = rows[index];
    var method = row.GetProperty("Method").GetString()!;
    var arguments = row.GetProperty("Arguments").EnumerateArray().ToArray();
    var result = row.GetProperty("result");
    var owner = row.GetProperty("Thread").GetInt32();
    var batch = row.GetProperty("batch").GetInt32();
    var epoch = row.GetProperty("epoch").GetString()!;
    var epochs = batch % 2 == 1 ? new[] { "before", "after", "noise-before", "noise-after" } : new[] { "noise-after", "noise-before", "after", "before" };
    Evidence.Check(batch == (index / 20) + 1 && epoch == epochs[index % 4],
        "The actual interleaved batch order differs.");
    Evidence.Check(owner > 0 && result.GetProperty("ownerThread").GetInt32() == owner && result.GetProperty("physicalCountChecked").GetBoolean(),
        "The actual owner/physical-queue control differs.");
    var state = method == "StateFailureSample";
    var failed = state || arguments[^1].GetBoolean();
    var wins = failed ? 0 : 4096;
    Evidence.Check(result.GetProperty("attempts").GetInt32() == 4096 && result.GetProperty("wins").GetInt32() == wins, "Actual attempts/wins differ.");
    var workers = method == "OwnerSample" ? 0 : arguments[state ? 1 : 1].GetInt32();
    Evidence.Check(workers is 0 or 1 or 2 or 4, "Unexpected participant count.");
    if (state)
    {
        var actualState = arguments[0].GetString();
        Evidence.Check(actualState is "Executing" or "Completed", "Unexpected failed-state control.");
        Evidence.Check(result.GetProperty("state").GetString() == actualState && result.GetProperty("aliasesSingleOperation").GetBoolean() &&
            result.GetProperty("physicalQueueCount").GetInt32() == 0 &&
            result.GetProperty("taskCompletedAtMeasurement").GetBoolean() == (actualState == "Completed"), "Actual failed-state controls differ.");
    }
    else
    {
        Evidence.Check(method is "OwnerSample" or "ForeignSample", "Unexpected benchmark entrypoint.");
        var size = arguments[0].GetInt32();
        Evidence.Check((method == "OwnerSample" && size is 1 or 64 or 4096) || (method == "ForeignSample" && size is 64 or 4096), "Unexpected physical queue size.");
        Evidence.Check(result.GetProperty("queueSize").GetInt32() == size && result.GetProperty("rounds").GetInt32() == 4096 / size &&
            result.GetProperty("alreadyAborted").GetBoolean() == failed, "Round/physical-count/terminal setup differs.");
    }

    long allocated;
    long ticks;
    if (method == "OwnerSample")
    {
        allocated = result.GetProperty("allocated").GetInt64();
        ticks = result.GetProperty("elapsed").GetInt64();
    }
    else
    {
        var samples = result.GetProperty("samples").EnumerateArray().ToArray();
        var participants = workers == 0 ? 1 : workers;
        Evidence.Check(samples.Length == participants, "Actual participant rows differ.");
        var threads = samples.Select(sample => sample.GetProperty("Thread").GetInt32()).ToArray();
        Evidence.Check(threads.Distinct().Count() == participants && threads.All(thread => thread > 0 && (workers == 0 ? thread == owner : thread != owner)),
            "Actual concurrently-live participant identities differ.");
        foreach (var sample in samples)
        {
            Evidence.Check(sample.GetProperty("Failure").ValueKind == JsonValueKind.Null && sample.GetProperty("Attempts").GetInt32() == 4096 / participants &&
                sample.GetProperty("Wins").GetInt32() == wins / participants && sample.GetProperty("Elapsed").GetInt64() > 0 &&
                sample.GetProperty("LastElapsed").GetInt64() > 0 && sample.GetProperty("Allocated").GetInt64() >= 0, "A participant counter/failure differs.");
        }

        allocated = samples.Sum(sample => sample.GetProperty("Allocated").GetInt64());
        ticks = result.GetProperty("sumRoundMaximumParticipantTicks").GetInt64();
        Evidence.Check(!result.TryGetProperty("wallTicks", out _) && ticks <= samples.Sum(sample => sample.GetProperty("Elapsed").GetInt64()),
            "The participant-interval aggregate is mislabeled or exceeds its source intervals.");
    }

    Evidence.Check(allocated >= 0 && ticks > 0 && result.GetProperty("frequency").GetInt64() > 0, "The measured counter/interval is invalid.");
    var mode = method + "|" + JsonSerializer.Serialize(arguments);
    if (index % 4 != 0)
    {
        Evidence.Check(parsed[^1].Mode == mode, "The paired unchanged-actor modes differ.");
    }

    parsed.Add(new(mode, epoch, batch, 4096, wins, allocated, (double)ticks * 1_000_000_000 / result.GetProperty("frequency").GetInt64() / 4096));
}

var groups = parsed.GroupBy(row => row.Mode).ToArray();
Evidence.Check(groups.Length == 5 && groups.All(group => group.Count() == 36 && group.Select(row => (row.Epoch, row.Batch)).Distinct().Count() == 36),
    "The complete5-mode/9batch/4context matrix differs.");
Evidence.Check(parsed.Where(row => row.Wins != 0).Any(row => row.Allocated > 0), "Actual successful-Abort samples do not show a positive allocation counter.");
var requestedModes = new[] { "ForeignSample|[4096,4,false]", "ForeignSample|[4096,4,true]",
    "StateFailureSample|[\"Completed\",0]", "StateFailureSample|[\"Completed\",4]", "StateFailureSample|[\"Executing\",4]" };
Evidence.Check(groups.Select(group => group.Key.Replace("\\u0022", "\"", StringComparison.Ordinal)).Order().SequenceEqual(requestedModes.Order()),
    "The five admitted mode identities differ.");
var summaries = groups.Select(group => new
{
    mode = group.Key, rows = group.Count(), attempts = group.Sum(row => row.Attempts), wins = group.Sum(row => row.Wins),
    minBytesPerAttempt = group.Min(row => (double)row.Allocated / row.Attempts), maxBytesPerAttempt = group.Max(row => (double)row.Allocated / row.Attempts),
    candidate = Pair(group, "before", "after"), noise = Pair(group, "noise-before", "noise-after"),
}).ToArray();
using var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
JsonSerializer.Serialize(output, new
{
    passed = true, scope = "Five targeted modes; nine interleaved paired samples; identical-before noise and actual candidate share SAME physical005 actor. CPU verdict requires root review.",
    rawPath, rawSha256 = Evidence.Hash(rawPath), rows = parsed.Count, modes = groups.Length,
    attempts = parsed.Sum(row => row.Attempts), wins = parsed.Sum(row => row.Wins),
    positiveWinnerRows = parsed.Count(row => row.Wins != 0), zeroWinnerRows = parsed.Count(row => row.Wins == 0),
    summaries, privateInputs = contexts.Select(context => context.GetProperty("products")).ToArray(), actor, actorHash,
    allocationPositive = "Actual successful Abort rows positive; no separate classifier allocation certifies participant instrumentation.",
    intervalPolicy = "Owner summed API intervals or sum of per-round maximum participant intervals; never wall time; empty pairs not subtracted.",
    threadPolicy = "Fresh Thread objects enforced by frozen runner source; managed IDs may be reused after dead threads; live participants checked distinct.",
}, new JsonSerializerOptions { WriteIndented = true });
output.Flush(true);
return 0;

static object Pair(IEnumerable<Sample> group, string before, string after)
{
    var rows = group.ToArray();
    var pairs = Enumerable.Range(1, 9).Select(batch => rows.Single(row => row.Epoch == after && row.Batch == batch).IntervalNsPerAttempt /
        rows.Single(row => row.Epoch == before && row.Batch == batch).IntervalNsPerAttempt).ToArray();
    var firstMedian = rows.Where(row => row.Epoch == before).Select(row => row.IntervalNsPerAttempt).Order().ElementAt(4);
    var secondMedian = rows.Where(row => row.Epoch == after).Select(row => row.IntervalNsPerAttempt).Order().ElementAt(4);
    return new
    {
        beforeEpoch = before, afterEpoch = after,
        before = rows.Where(row => row.Epoch == before).OrderBy(row => row.Batch).ToArray(),
        after = rows.Where(row => row.Epoch == after).OrderBy(row => row.Batch).ToArray(),
        pairedRatios = pairs, ratioOfMedianIntervals = secondMedian / firstMedian, medianOfPairedRatios = pairs.Order().ElementAt(4),
        medianBeforeIntervalNsPerAttempt = firstMedian, medianAfterIntervalNsPerAttempt = secondMedian,
    };
}

/// <summary>Contains only validated raw per-sample counters and their source mode identity.</summary>
internal sealed record Sample(string Mode, string Epoch, int Batch, int Attempts, int Wins, long Allocated, double IntervalNsPerAttempt);

/// <summary>Provides explicit failure predicates and actual input-byte identities.</summary>
internal static class Evidence
{
    /// <summary>Rejects a partial or mismatched report.</summary>
    internal static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    /// <summary>Reads actual SHA256 outside all benchmark intervals.</summary>
    internal static string Hash(string path)
    {
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant();
    }

    /// <summary>Compares the expected actual owner behind an explicitly selected immutable link.</summary>
    internal static string Canonical(string path) => new FileInfo(path).ResolveLinkTarget(true)?.FullName ?? Path.GetFullPath(path);
}
