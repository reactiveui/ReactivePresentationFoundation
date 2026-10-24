// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using TUnit.Assertions;
using TUnit.Core;

public sealed class RestoreHistoryTests
{
    private static readonly Lazy<Task<string>> RestoreTool = new(BuildRestoreTool);

    [Test]
    public async Task ValidManifestEntryIsRestoredExactly()
    {
        using var fixture = await HistoryFixture.Create("cohort/file.txt", "expected bytes");

        var result = await fixture.Restore("cohort");

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(await File.ReadAllTextAsync(fixture.Target("cohort/file.txt"))).IsEqualTo("expected bytes");
    }

    [Test]
    public async Task TraversalEntryIsRejectedWithoutWritingOutsideValidation()
    {
        using var fixture = await HistoryFixture.Create("../escape.dll", "unsafe bytes");

        var result = await fixture.Restore();

        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(File.Exists(fixture.Target("../escape.dll"))).IsFalse();
    }

    [Test]
    public async Task HashMismatchIsRejectedWithoutRestoringEntry()
    {
        using var fixture = await HistoryFixture.Create("cohort/file.txt", "bad hash", "00");

        var result = await fixture.Restore();

        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(File.Exists(fixture.Target("cohort/file.txt"))).IsFalse();
    }

    [Test]
    public async Task DifferingExistingFileIsRejectedAndLeftUntouched()
    {
        using var fixture = await HistoryFixture.Create("cohort/file.txt", "archived bytes");
        Directory.CreateDirectory(Path.GetDirectoryName(fixture.Target("cohort/file.txt"))!);
        await File.WriteAllTextAsync(fixture.Target("cohort/file.txt"), "existing bytes");

        var result = await fixture.Restore();

        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(await File.ReadAllTextAsync(fixture.Target("cohort/file.txt"))).IsEqualTo("existing bytes");
    }

    private static async Task<string> BuildRestoreTool()
    {
        var sourceRoot = CleanupSafetyTests.FindRepositoryRoot();
        var output = Path.Combine(Path.GetTempPath(), $"restore-history-safety-{Guid.NewGuid():N}");
        Directory.CreateDirectory(output);
        var source = Path.Combine(output, "RestoreHistory.cs");
        File.Copy(Path.Combine(sourceRoot, "validation", "RestoreHistory.cs"), source);
        var build = await Run(CleanupSafetyTests.DotnetExecutable, output, "build", source, "--output", output, "--verbosity", "quiet", $"-p:TargetFramework={CleanupSafetyTests.ToolTargetFramework}");
        if (build.ExitCode != 0)
        {
            throw new InvalidOperationException($"Failed to build RestoreHistory.cs: {build.Output}{build.Error}");
        }

        return Path.Combine(output, "RestoreHistory.dll");
    }

    private sealed class HistoryFixture : IDisposable
    {
        private HistoryFixture(string root, string tool)
        {
            Root = root;
            Tool = tool;
            Directory.CreateDirectory(Path.Combine(Root, "validation"));
        }

        private string Root { get; }
        private string Tool { get; }

        internal static async Task<HistoryFixture> Create(string entry, string content, string? manifestHash = null)
        {
            var root = Path.Combine(Path.GetTempPath(), $"restore-history-fixture-{Guid.NewGuid():N}");
            Directory.CreateDirectory(root);
            var fixture = new HistoryFixture(root, await RestoreTool.Value);
            var bytes = System.Text.Encoding.UTF8.GetBytes(content);
            using (var archive = ZipFile.Open(Path.Combine(root, "validation", "history.zip"), ZipArchiveMode.Create))
            {
                var archiveEntry = archive.CreateEntry(entry);
                await using var stream = archiveEntry.Open();
                await stream.WriteAsync(bytes);
            }

            var hash = manifestHash ?? Convert.ToHexString(SHA256.HashData(bytes));
            await File.WriteAllTextAsync(Path.Combine(root, "validation", "history-manifest.tsv"), $"path\tbytes\tsha256\n{entry}\t{bytes.Length}\t{hash}\n");
            return fixture;
        }

        internal string Target(string relative) => Path.Combine(Root, "validation", relative.Replace('/', Path.DirectorySeparatorChar));

        internal Task<CommandResult> Restore(params string[] args)
        {
            var arguments = new List<string> { Tool };
            arguments.AddRange(args);
            return Run(CleanupSafetyTests.DotnetExecutable, Root, arguments.ToArray());
        }

        public void Dispose() => CleanupSafetyTests.DeleteTree(Root);
    }

    private sealed record CommandResult(int ExitCode, string Output, string Error);

    private static async Task<CommandResult> Run(string executable, string workingDirectory, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Could not start {executable}.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return new CommandResult(process.ExitCode, await output, await error);
    }
}
