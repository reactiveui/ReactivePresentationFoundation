// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using TUnit.Assertions;
using TUnit.Core;

public sealed class CleanupSafetyTests
{
    private static readonly Lazy<Task<string>> CleanupTool = new(Fixture.BuildCleanupTool);
#if NET11_0_OR_GREATER
    internal const string ToolTargetFramework = "net11.0";
#else
    internal const string ToolTargetFramework = "net10.0";
#endif
    internal static string DotnetExecutable => Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet";

    internal static string FindRepositoryRoot()
    {
        var configuredRoot = Environment.GetEnvironmentVariable("CLEANUP_SOURCE_ROOT");
        if (!string.IsNullOrWhiteSpace(configuredRoot) && File.Exists(Path.Combine(configuredRoot, "tools", "CleanUp.cs")))
        {
            return Path.GetFullPath(configuredRoot);
        }

        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "tools", "CleanUp.cs")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate CleanUp.cs from the test output directory.");
    }

    [Test]
    public async Task SolutionModuleSelectionIncludesToolingTests()
    {
        using var fixture = new TemporaryDirectory();
        var solution = Path.Combine(fixture.Path, "RPF.slnx");
        File.WriteAllText(solution, "<Solution><Project Path='tests/Framework.Tests/Framework.Tests.csproj' /><Project Path='tools/Signing.Tests/Signing.Tests.csproj' /><Project Path='src/Library/Library.csproj' /></Solution>");
        foreach (var project in new[] { "tests/Framework.Tests", "tools/Signing.Tests" })
        {
            var output = Path.Combine(fixture.Path, project, "bin", "Release", "net10.0");
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, $"{Path.GetFileName(project)}.dll"), "module placeholder");
        }

        var arguments = RPF.Tools.BuildTestModules.CreateArguments(fixture.Path, solution, true, Path.Combine(fixture.Path, "results"));
        var modules = arguments[Array.IndexOf(arguments, "--test-modules") + 1];
        await Assert.That(modules).IsEqualTo("tests/Framework.Tests/bin/Release/*/Framework.Tests.dll;tools/Signing.Tests/bin/Release/*/Signing.Tests.dll");
    }

    [Test]
    public async Task DryRunReportsGeneratedFilesWithoutChangingThem()
    {
        using var fixture = await Fixture.Create();
        var binary = fixture.Write("bin/Debug/net10.0/generated.dll");
        var source = fixture.Write("bin/Debug/net10.0/notes.txt");

        var result = await fixture.Cleanup(verbose: true);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("Would delete");
        await Assert.That(File.Exists(binary)).IsTrue();
        await Assert.That(File.Exists(source)).IsTrue();
    }

    [Test]
    public async Task ApplyDeletesGeneratedBinaryAndPreservesTrackedAndUnknownFiles()
    {
        using var fixture = await Fixture.Create();
        var headTracked = fixture.Write("bin/Debug/net10.0/head.dll");
        var stagedTracked = fixture.Write("bin/Debug/net10.0/staged.dll");
        var unknown = fixture.Write("bin/Debug/net10.0/unknown.txt");
        var generated = fixture.Write("bin/Debug/net10.0/generated.dll");
        var profilingTrace = fixture.Write("BenchmarkDotNet.Artifacts/run.speedscope.json");
        var coverageReport = fixture.Write("artifacts/results/run.cobertura.xml");
        var coverageSource = fixture.Write("docs/example.cobertura.xml");
        var pairedXml = fixture.Write("bin/Debug/net10.0/generated.xml");
        var standaloneXml = fixture.Write("bin/Debug/net10.0/standalone.xml");
        var downloadedTool = fixture.Write("artifacts/toolchains/tool.dll");
        var localLinuxHost = fixture.Write("artifacts/local-linux/host/tool.dll");
        _ = fixture.Write("artifacts/verification-packages/example/1.0/.nupkg.metadata");
        var restoredPackage = fixture.Write("artifacts/verification-packages/example/1.0/lib/net10.0/input.dll");
        var cargoTag = fixture.Write("native/example/target/CACHEDIR.TAG");
        File.WriteAllText(cargoTag, "Signature: 8a477f597d28d172789f06886806bc55\n");
        _ = fixture.Write("native/example/target/.rustc_info.json");
        var cargoBinary = fixture.Write("native/example/target/debug/deps/test-host");
        File.WriteAllBytes(cargoBinary, [0x7f, 0x45, 0x4c, 0x46]);
        var cargoGraph = fixture.Write("native/example/target/debug/incremental/dep-graph.bin");
        var cargoNote = fixture.Write("native/example/target/debug/notes.txt");
        _ = fixture.Write("native/unverified/target/CACHEDIR.TAG");
        _ = fixture.Write("native/unverified/target/.rustc_info.json");
        var unverifiedCargoGraph = fixture.Write("native/unverified/target/debug/dep-graph.bin");
        var unknownBinary = fixture.Write("artifacts/input.bin");
        await fixture.Git("add", "bin/Debug/net10.0/head.dll", "bin/Debug/net10.0/staged.dll");
        await fixture.Git("commit", "-m", "track generated outputs");
        await fixture.Git("rm", "--cached", "bin/Debug/net10.0/staged.dll");
        var indexOnly = fixture.Write("bin/Debug/net10.0/index-only.dll");
        await fixture.Git("add", "bin/Debug/net10.0/index-only.dll");

        var result = await fixture.Cleanup(apply: true);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(File.Exists(headTracked)).IsTrue();
        await Assert.That(File.Exists(stagedTracked)).IsTrue();
        await Assert.That(File.Exists(indexOnly)).IsTrue();
        await Assert.That(File.Exists(unknown)).IsTrue();
        await Assert.That(File.Exists(generated)).IsFalse();
        await Assert.That(File.Exists(profilingTrace)).IsFalse();
        await Assert.That(File.Exists(coverageReport)).IsFalse();
        await Assert.That(File.Exists(coverageSource)).IsTrue();
        await Assert.That(File.Exists(pairedXml)).IsFalse();
        await Assert.That(File.Exists(standaloneXml)).IsTrue();
        await Assert.That(File.Exists(downloadedTool)).IsTrue();
        await Assert.That(File.Exists(localLinuxHost)).IsTrue();
        await Assert.That(File.Exists(restoredPackage)).IsTrue();
        await Assert.That(File.Exists(cargoBinary)).IsFalse();
        await Assert.That(File.Exists(cargoGraph)).IsFalse();
        await Assert.That(File.Exists(cargoNote)).IsTrue();
        await Assert.That(File.Exists(unverifiedCargoGraph)).IsTrue();
        await Assert.That(File.Exists(unknownBinary)).IsTrue();
    }

    [Test]
    [RunOn(TUnit.Core.Enums.OS.Windows)]
    public async Task LockedOutputIsReportedAndDoesNotPreventOtherOutputCleanup()
    {
        using var fixture = await Fixture.Create();
        var locked = fixture.Write("bin/locked.dll");
        var removable = fixture.Write("bin/removable.dll");
        using var heldFile = File.Open(locked, FileMode.Open, FileAccess.Read, FileShare.None);

        var result = await fixture.Cleanup(apply: true);

        await Assert.That(result.ExitCode).IsEqualTo(1);
        await Assert.That(File.Exists(locked)).IsTrue();
        await Assert.That(File.Exists(removable)).IsFalse();
        await Assert.That(result.Error).Contains("locked.dll");
        await Assert.That(result.Output).Contains("Unremoved files: 1");
    }

    [Test]
    public async Task NonGitRootFailsClosedWithoutDeletingFiles()
    {
        using var fixture = await Fixture.Create(initializeGit: false);
        var binary = fixture.Write("bin/output.dll");

        var result = await fixture.Cleanup();

        await Assert.That(result.ExitCode).IsEqualTo(1);
        await Assert.That(File.Exists(binary)).IsTrue();
    }

    [Test]
    public async Task NestedRepositoryOutputsAreSkipped()
    {
        using var fixture = await Fixture.Create();
        var nested = Directory.CreateDirectory(Path.Combine(fixture.Root, "nested")).FullName;
        await Fixture.Run("git", nested, "init", "-q");
        var binary = Path.Combine(nested, "bin", "nested.dll");
        Directory.CreateDirectory(Path.GetDirectoryName(binary)!);
        await File.WriteAllTextAsync(binary, "nested output");

        var result = await fixture.Cleanup(apply: true);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(File.Exists(binary)).IsTrue();
    }

    [Test]
    public async Task LinkToExternalDirectoryIsSkippedAndExternalFileSurvives()
    {
        using var fixture = await Fixture.Create();
        using var external = new TemporaryDirectory();
        var externalFile = Path.Combine(external.Path, "keep.dll");
        await File.WriteAllTextAsync(externalFile, "must survive");
        var link = Path.Combine(fixture.Root, "bin", "linked");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        Directory.CreateSymbolicLink(link, external.Path);

        var result = await fixture.Cleanup(apply: true);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(File.Exists(externalFile)).IsTrue();
    }

    [Test]
    public async Task CaseInsensitiveTrackedPathProtectionPreservesCaseCollision()
    {
        using var fixture = await Fixture.Create();
        var tracked = fixture.Write("bin/Case.dll");
        await fixture.Git("add", "bin/Case.dll");
        await fixture.Git("commit", "-m", "track case collision");
        var collision = OperatingSystem.IsWindows() ? tracked : fixture.Write("bin/case.DLL");
        var result = await fixture.Cleanup(apply: true);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(File.Exists(tracked)).IsTrue();
        await Assert.That(File.Exists(collision)).IsTrue();
    }

    private sealed class Fixture : IDisposable
    {
        private Fixture(string root, string cleanupDll)
        {
            Root = root;
            CleanupDll = cleanupDll;
        }

        internal string Root { get; }
        private string CleanupDll { get; }

        internal static async Task<Fixture> Create(bool initializeGit = true)
        {
            var root = new TemporaryDirectory();
            var fixture = new Fixture(root.Path, await CleanupTool.Value);
            if (initializeGit)
            {
                await fixture.Git("init", "-q");
                await fixture.Git("config", "user.email", "cleanup-test@example.invalid");
                await fixture.Git("config", "user.name", "Cleanup Safety Test");
                await fixture.Git("config", "commit.gpgsign", "false");
                fixture.Write("README.md");
                await fixture.Git("add", "README.md");
                await fixture.Git("commit", "-m", "fixture");
            }

            return fixture;
        }

        internal static async Task<string> BuildCleanupTool()
        {
            var sourceRoot = FindRepositoryRoot();
            var toolDir = Path.Combine(Path.GetTempPath(), $"cleanup-safety-tool-{Guid.NewGuid():N}");
            Directory.CreateDirectory(toolDir);
            var source = Path.Combine(toolDir, "CleanUp.cs");
            File.Copy(Path.Combine(sourceRoot, "tools", "CleanUp.cs"), source);
            var build = await Run(DotnetExecutable, toolDir, "build", source, "--output", toolDir, "--verbosity", "quiet", $"-p:TargetFramework={ToolTargetFramework}");
            if (build.ExitCode != 0)
            {
                throw new InvalidOperationException($"Failed to build CleanUp.cs: {build.Output}{build.Error}");
            }

            return Path.Combine(toolDir, "CleanUp.dll");
        }

        internal string Write(string relative)
        {
            var path = Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "fixture content");
            return path;
        }

        internal Task<CommandResult> Git(params string[] args) => Run("git", Root, args);

        internal Task<CommandResult> Cleanup(bool apply = false, bool verbose = false)
        {
            var arguments = new List<string> { CleanupDll, "--root", Root };
            if (apply)
            {
                arguments.Add("--apply");
            }

            if (verbose)
            {
                arguments.Add("--verbose");
            }

            return Run(DotnetExecutable, Root, arguments.ToArray());
        }

        public void Dispose() => DeleteTree(Root);

        internal static async Task<CommandResult> Run(string executable, string workingDirectory, params string[] arguments)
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

    private sealed record CommandResult(int ExitCode, string Output, string Error);

    private sealed class TemporaryDirectory : IDisposable
    {
        internal TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"cleanup-safety-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        internal string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                DeleteTree(Path);
            }
        }
    }

    internal static void DeleteTree(string root)
    {
        foreach (var entry in Directory.EnumerateFileSystemEntries(root))
        {
            var attributes = File.GetAttributes(entry);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                if ((attributes & FileAttributes.Directory) != 0)
                {
                    Directory.Delete(entry);
                }
                else
                {
                    File.Delete(entry);
                }
            }
            else if ((attributes & FileAttributes.Directory) != 0)
            {
                DeleteTree(entry);
            }
            else
            {
                File.SetAttributes(entry, FileAttributes.Normal);
                File.Delete(entry);
            }
        }

        Directory.Delete(root, recursive: true);
    }
}
