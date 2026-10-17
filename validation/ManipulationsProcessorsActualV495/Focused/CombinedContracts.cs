using System.Globalization;
using System.Text.Json;
[NotInParallel]
public sealed class CombinedContracts
{
    [Test]
    public void AllThreeCompleteFrozenPublicCallersInOrder()
    {
        string output = Environment.GetEnvironmentVariable("MANIPULATIONS_PROCESSORS_V495_OUTPUT") ?? throw new InvalidOperationException("Independent launcher required.");
        bool inertiaPassed = false, manipulationPassed = false, supplementPassed = false;
        var failures = new List<string>();
        // Every complete corpus runs even when earlier replay or audits fail.
        try { new InertiaProcessorContracts().Run(); inertiaPassed = true; } catch (Exception error) { failures.Add("Inertia: " + error); }
        try { new ManipulationProcessorContracts().Run(); manipulationPassed = true; } catch (Exception error) { failures.Add("Manipulation: " + error); }
        try { new SupplementProcessorContracts().Run(); supplementPassed = true; } catch (Exception error) { failures.Add("Supplement: " + error); }
        string manifest = Environment.GetEnvironmentVariable("MANIPULATIONS_PROCESSORS_V495_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string stat = File.ReadAllText($"/proc/{Environment.ProcessId}/stat");
        long startTicks = long.Parse(stat[(stat.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries)[19], CultureInfo.InvariantCulture);
        int samples = 0;
        foreach (string oracle in new[] { "inertia", "manipulation", "supplement" })
        {
            try { using var receipt = JsonDocument.Parse(File.ReadAllText(output + "." + oracle)); samples += receipt.RootElement.GetProperty("inFlightSamples").GetInt32(); }
            catch (Exception error) { failures.Add(oracle + " receipt: " + error); }
        }
        bool passed = inertiaPassed && manipulationPassed && supplementPassed && failures.Count == 0;
        Guard.Save(output, new { passed, inertiaPassed, manipulationPassed, supplementPassed, rows = 11684,
            processId = Environment.ProcessId, processStartTicks = startTicks, manifestSha256 = Guard.Hash(manifest), inFlightSamples = samples,
            invocationOrder = new[] { Frozen.Caller, ManipFrozen.Caller, ThirdFrozen.Caller }, failures });
        Guard.Require(passed, "All three full ordered frozen corpora must pass; all per-oracle raw receipts retained. " + string.Join("\n", failures));
    }
}
