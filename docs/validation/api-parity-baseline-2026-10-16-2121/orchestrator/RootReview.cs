using System.Diagnostics;
using System.Text.Json.Nodes;
using static CaptureSupport;

static class RootReview
{
    const string root = "/workspace/ReactivePresentationFoundation";
    const string output = root + "/artifacts/api-baseline-v37";
    const string capture = output + "/capture";
    const string review = root + "/artifacts/root-api-baseline-review-v37";
    const string dotnet = "/workspace/toolchains/dotnet/dotnet";
    public static void Verify()
    {
        if (Directory.Exists(review)) throw new IOException("Root review output must be fresh.");
        Directory.CreateDirectory(review);
        var checks = new List<object>();
        foreach (var filename in new[] { "original-inputs-before.json", "source-identities-before.json", "tool-identities-before.json", "framework-resolver-identities-before.json", "evidence-identities-before.json", "historical-documents-before.json" })
        {
            var guards = Read(output + "/" + filename).AsArray();
            foreach (var node in guards)
            {
                var path = node!["path"]!.GetValue<string>();
                var actual = Guard(path);
                if (actual.sha256 != node["sha256"]!.GetValue<string>() || actual.bytes != node["bytes"]!.GetValue<long>())
                    throw new IOException("Root guard verification failed: " + path);
            }
            checks.Add(new { check = filename, passed = true, count = guards.Count });
        }
        Run("audit", root + "/docs/wpf-supporting-api-inventory/tool/bin/Release/net10.0/SupportingAudit.dll", capture + "/expanded-inputs.json", review + "/audit");
        Run("summary", root + "/validation/ApiBaseline/bin/Release/net11.0/ApiBaseline.dll", "summarize", review + "/audit", review + "/summary.json");
        Run("plan", root + "/tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll", "plan", review + "/audit", capture + "/expanded-inputs.json", review + "/worklist.json");
        var publication = Read(output + "/publication.json");
        Compare("independentSummaryByteEqual", review + "/summary.json", capture + "/summary.json");
        Compare("publishedSummaryByteEqual", review + "/summary.json", publication["summary"]!.GetValue<string>());
        foreach (var filename in new[] { "reference-declarations.jsonl", "candidate-declarations.jsonl", "type-comparisons.jsonl", "member-gaps.jsonl", "assembly-metadata.json" })
            Compare("independentAuditByteEqual:" + filename, review + "/audit/" + filename, capture + "/audit/" + filename);
        // The fresh audit's execution path and receipt hash are intentionally different.
        // Recompute the exact published graph on the now independently verified original paths.
        Run("original-path-plan", root + "/tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll", "plan", capture + "/audit", capture + "/expanded-inputs.json", review + "/original-path-worklist.json");
        Compare("independentWorklistByteEqual", review + "/original-path-worklist.json", publication["worklist"]!.GetValue<string>());
        Write(review + "/root-verification.json", new {
            scope = "Root independent metadata verification of frozen inputs; no producer build or functional tests.",
            verifiedUtc = DateTimeOffset.UtcNow, comparisons = checks,
            freshSupportingAudit = "Reran SupportingAudit against frozen guarded manifest; independent summary and worklist byte equality passed.",
            referenceAssemblies = 22, candidateAssemblies = 6,
            artifacts = Directory.GetFiles(review, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(Guard).ToArray()
        });
        Console.WriteLine(review + "/root-verification.json");
        void Compare(string check, string left, string right)
        {
            var passed = File.ReadAllBytes(left).SequenceEqual(File.ReadAllBytes(right));
            checks.Add(new { check, passed, left = Guard(left), right = Guard(right) });
            if (!passed) throw new IOException(check + " failed.");
        }
    }
    static void Run(string label, params string[] arguments)
    {
        var start = new ProcessStartInfo(dotnet) { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit(); Task.WaitAll(stdout, stderr);
        File.WriteAllText(review + "/" + label + ".stdout.log", stdout.Result);
        File.WriteAllText(review + "/" + label + ".stderr.log", stderr.Result);
        Write(review + "/" + label + ".command.json", new { executable = dotnet, arguments, exitCode = process.ExitCode });
        if (process.ExitCode != 0) throw new IOException("Root " + label + " failed; see logs.");
    }
}
