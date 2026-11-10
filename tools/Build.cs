#!/usr/bin/env dotnet
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:project RPF.BuildTools/RPF.BuildTools.csproj
#:include BuildProcessLimits.cs
#:include BuildTestModules.cs

using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using RPF.BuildTools;

return await new RPF.Tools.Build().Main(args);

namespace RPF.Tools
{
    /// <summary>Runs repository native, package, and verification commands.</summary>
    internal sealed class Build
    {
        /// <summary>The explicit project selection option.</summary>
        private const string ProjectOption = "--project";

        /// <summary>The DisableBuildServers command or configuration value ("--disable-build-servers").</summary>
        private const string DisableBuildServers = "--disable-build-servers";

        /// <summary>The publish deployment option.</summary>
        private const string SelfContainedOption = "--self-contained";

        /// <summary>The framework-dependent deployment value.</summary>
        private const string FrameworkDependent = "false";

        /// <summary>The native Microsoft WPF backend selection.</summary>
        private const string WindowsBackend = "-p:RPFBackend=WindowsWpf";

        /// <summary>The PackageFeed command or configuration value ("artifacts/packages").</summary>
        private const string PackageFeed = "artifacts/packages";

        /// <summary>The BuildCommand command or configuration value ("build").</summary>
        private const string BuildCommand = "build";

        /// <summary>The DotNet command or configuration value ("dotnet").</summary>
        private const string DotNet = "dotnet";

        /// <summary>The NugetPackages command or configuration value ("NUGET_PACKAGES").</summary>
        private const string NugetPackages = "NUGET_PACKAGES";

        /// <summary>The ReleaseConfiguration command or configuration value ("Release").</summary>
        private const string ReleaseConfiguration = "Release";

        /// <summary>The SmokeApp command or configuration value ("RPF_SMOKE_APP").</summary>
        private const string SmokeApp = "RPF_SMOKE_APP";

        /// <summary>The SmokeOutput command or configuration value ("RPF_SMOKE_OUTPUT").</summary>
        private const string SmokeOutput = "RPF_SMOKE_OUTPUT";

        /// <summary>The reusable control application used by compatibility smoke tests.</summary>
        private const string CompatibilityApp = "RPF_COMPATIBILITY_APP";

        /// <summary>The SDK-switch sample project.</summary>
        private const string WpfSdkSwitchProject = "samples/WpfSdkSwitch/WpfSdkSwitch.csproj";

        /// <summary>The portable SDK backend argument.</summary>
        private const string PortableBackend = "-p:RPFBackend=Portable";

        /// <summary>The package publication command.</summary>
        private const string PublishCommand = "publish";

        /// <summary>The selected managed framework for SDK consumer verification.</summary>
        private const string VerificationFramework = "RPF_VERIFICATION_TFM";

        /// <summary>The managed target used by SDK build-time tools.</summary>
        private const string CompilerHostFramework = "net10.0";

        /// <summary>The SDK selection configuration filename.</summary>
        private const string GlobalJson = "global.json";

        /// <summary>The generated SDK selection configuration for samples.</summary>
        private const string SampleGlobalJson = "samples/global.json";

        /// <summary>The shared project properties filename.</summary>
        private const string BuildProperties = "Directory.Build.props";

        /// <summary>The independent sample project properties.</summary>
        private const string SampleBuildProperties = "samples/Directory.Build.props";

        /// <summary>The explicit framework mapping used only by sample verification.</summary>
        private const string FrameworkVerificationTargets = "artifacts/sdk-framework-verification.targets";

        /// <summary>The early per-project verification output configuration.</summary>
        private const string FrameworkVerificationProperties = "artifacts/sdk-framework-verification.props";

        /// <summary>The replacement WPF SDK name.</summary>
        private const string RpfSdk = "RPF.Sdk";

        /// <summary>The SolutionFile command or configuration value ("RPF.slnx").</summary>
        private const string SolutionFile = "RPF.slnx";

        /// <summary>Indented JSON formatting for generated sample configuration.</summary>
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        /// <summary>The absolute repository directory.</summary>
        private readonly string _root = FindRoot();

        /// <summary>Validates command options and reports command failures.</summary>
        /// <param name = "args">The command followed by its options.</param>
        /// <returns>Zero for success or one for a command failure.</returns>
        internal async Task<int> Main(string[] args)
        {
            Directory.SetCurrentDirectory(_root);
            try
            {
                if (args.Length == 0)
                {
                    throw new ArgumentException("Usage: dotnet run tools/Build.cs -- pack|verify|smoke [options]");
                }

                var options = args[1..];
                ValidateOptions(args[0], options);
                await Dispatch(args[0], options);
                return 0;
            }
            catch (Exception error)
            {
                await Console.Error.WriteLineAsync(error.Message);
                return 1;
            }
        }

        /// <summary>Adds the requested verification TFM to an unchanged WPF sample build.</summary>
        /// <param name="arguments">The sample build arguments.</param>
        /// <param name="native">Whether this is a native Windows WPF leg.</param>
        private static void AddVerificationFramework(List<string> arguments, bool native)
        {
            var framework = Environment.GetEnvironmentVariable(VerificationFramework);
            if (string.IsNullOrEmpty(framework))
            {
                return;
            }

            arguments.Add($"-p:TargetFramework={framework}-windows");
            arguments.Add($"-p:TargetFrameworks={framework}-windows");
            arguments.Add($"-p:RPFVerificationTargetFramework={framework}-windows");
            arguments.Add($"-p:RPFVerificationBackend={(native ? "WindowsWpf" : "Portable")}");
            arguments.Add($"-p:CustomBeforeDirectoryBuildProps={Path.GetFullPath(FrameworkVerificationProperties)}");
            arguments.Add($"-p:CustomAfterMicrosoftCommonTargets={Path.GetFullPath(FrameworkVerificationTargets)}");
        }

        /// <summary>Waits for a normal process exit using the framework's exit-status contract.</summary>
        /// <param name="process">The running process.</param>
        /// <param name="cancellationToken">The wait cancellation token.</param>
        /// <returns>The normal exit code.</returns>
        private static async Task<int> WaitForExit(Process process, CancellationToken cancellationToken)
        {
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(cancellationToken);
            if (status.Canceled)
            {
                throw new OperationCanceledException(cancellationToken);
            }

            if (status.Signal is not null)
            {
                throw new InvalidOperationException($"Process terminated by signal {status.Signal}.");
            }

            return status.ExitCode;
#else
            await process.WaitForExitAsync(cancellationToken);
            return process.ExitCode;
#endif
        }

        /// <summary>Finds the unique SDK package specification.</summary>
        /// <param name="archive">The packed SDK archive.</param>
        /// <returns>The specification entry.</returns>
        private static ZipArchiveEntry FindSpecification(ZipArchive archive)
        {
            ZipArchiveEntry? specification = null;
            foreach (var entry in archive.Entries)
            {
                if (!entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal))
                {
                    continue;
                }

                if (specification is not null)
                {
                    throw new InvalidDataException("SDK package has more than one specification.");
                }

                specification = entry;
            }

            return specification ?? throw new InvalidDataException("SDK package specification is missing.");
        }

        /// <summary>Selects the current operating system and architecture identifier.</summary>
        /// <returns>The current runtime identifier.</returns>
        private static string HostRid()
        {
            var platform = OperatingSystem.IsWindows() ? "win" : "linux";
            if (OperatingSystem.IsMacOS())
            {
                platform = "osx";
            }

            return $"{platform}-{RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant()}";
        }

        /// <summary>Finds the repository containing the current directory.</summary>
        /// <returns>The absolute repository directory.</returns>
        private static string FindRoot()
        {
            var directory = new DirectoryInfo(Environment.CurrentDirectory);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, SolutionFile)))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException("Run this tool from the RPF repository.");
        }

        /// <summary>Runs a command and requires a successful exit code.</summary>
        /// <param name = "executable">The command executable.</param>
        /// <param name = "arguments">The command arguments.</param>
        /// <returns>A task that completes when the operation finishes.</returns>
        private static async Task Run(string executable, IEnumerable<string> arguments) => _ = await Execute(executable, arguments, false);

        /// <summary>Writes repository command progress to standard output.</summary>
        /// <param name = "message">The progress message.</param>
        /// <returns>A task that completes when the operation finishes.</returns>
        private static Task Log(string message) => Console.Out.WriteLineAsync(message);

        /// <summary>Runs a command and captures its standard output.</summary>
        /// <param name = "executable">The command executable.</param>
        /// <param name = "arguments">The command arguments.</param>
        /// <returns>The captured standard output.</returns>
        private static Task<string> Capture(string executable, IEnumerable<string> arguments) => Execute(executable, arguments, true);

        /// <summary>Runs a process with output capture and a bounded deadline.</summary>
        /// <param name = "executable">The command executable.</param>
        /// <param name = "arguments">The command arguments.</param>
        /// <param name = "capture">Whether to capture standard output and error.</param>
        /// <param name = "commandLine">An optional raw command line for cmd.exe quoting.</param>
        /// <returns>The captured standard output, or an empty string when capture is disabled.</returns>
        private static async Task<string> Execute(string executable, IEnumerable<string> arguments, bool capture, string? commandLine = null)
        {
            var info = new ProcessStartInfo(executable)
            {
                UseShellExecute = false,
                RedirectStandardOutput = capture,
                RedirectStandardError = capture
            };
            if (commandLine is not null)
            {
                info.Arguments = commandLine;
            }
            else
            {
                foreach (var argument in arguments)
                {
                    info.ArgumentList.Add(argument);
                }
            }

            BuildProcessLimits.Configure(info, executable == DotNet);
            await Log($"> {executable} {string.Join(' ', info.ArgumentList)}");
            using var process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start {executable}.");
            var stdout = capture ? process.StandardOutput.ReadToEndAsync() : Task.FromResult(string.Empty);
            var stderr = capture ? process.StandardError.ReadToEndAsync() : Task.FromResult(string.Empty);

            // The full suite serializes compiler-backed modules and can exceed an individual build's budget.
            const int ProcessTimeoutMinutes = 15;
            const int TestTimeoutMinutes = 30;
            var processTimeoutMinutes = executable == DotNet && info.ArgumentList.Count > 0 && info.ArgumentList[0] == "test" ? TestTimeoutMinutes : ProcessTimeoutMinutes;
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(processTimeoutMinutes));
            int exitCode;
            try
            {
                exitCode = await WaitForExit(process, timeout.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(true);
#if NET11_0_OR_GREATER
                _ = await process.WaitForExitStatusAsync();
#else
                await process.WaitForExitAsync();
#endif
                throw new TimeoutException($"{executable} exceeded the {processTimeoutMinutes} minute deadline.");
            }

            var result = await stdout;
            var error = await stderr;
            if (exitCode != 0)
            {
                throw new InvalidOperationException($"{executable} failed with exit code {exitCode}. {error}");
            }

            return result;
        }

        /// <summary>Rejects unsupported options and missing option values.</summary>
        /// <param name = "command">The repository command name.</param>
        /// <param name = "options">The validated command options.</param>
        private static void ValidateOptions(string command, string[] options)
        {
            var allowed = GetAllowedOptions(command);
            for (var index = 0; index < options.Length; index++)
            {
                if (Array.IndexOf(allowed, options[index]) < 0)
                {
                    throw new ArgumentException($"Unknown option: {options[index]}");
                }
            }
        }

        /// <summary>Returns the options accepted by a repository command.</summary>
        /// <param name="command">The command name.</param>
        /// <returns>The accepted option names.</returns>
        private static string[] GetAllowedOptions(string command) => command switch
        {
            "pack" or "smoke" => [],
            "verify" => ["--skip-pack"],
            _ => throw new ArgumentException($"Unknown command: {command}")
        };

        /// <summary>Reads the first-party package cohort from the repository central authority.</summary>
        /// <returns>The centrally configured package version.</returns>
        private static async Task<string> ReadCentralPackageVersion()
        {
            var version = (await Capture(DotNet, ["msbuild", "src/RPF.Core/RPF.Core.csproj", "-nologo", "-getProperty:RPFPackageVersion"])).Trim();
            if (string.IsNullOrWhiteSpace(version))
            {
                throw new InvalidDataException("Directory.Packages.props must define RPFPackageVersion for repository verification.");
            }

            return version;
        }

        /// <summary>Resolves a repository-relative path.</summary>
        /// <param name = "path">The native asset or repository-relative path.</param>
        /// <returns>The resolved absolute path.</returns>
        private string Full(string path) => Path.Combine(_root, path.Replace('/', Path.DirectorySeparatorChar));

        /// <summary>Publishes the compiler and packs the first-party NuGet packages.</summary>
        /// <returns>A task that completes when the operation finishes.</returns>
        private async Task Pack()
        {
            var packageVersion = await ReadCentralPackageVersion();

            var feed = Full(PackageFeed);
            _ = Directory.CreateDirectory(feed);
            foreach (var package in Directory.EnumerateFiles(feed, "RPF.*.nupkg"))
            {
                File.Delete(package);
            }

            foreach (var symbols in Directory.EnumerateFiles(feed, "RPF.*.snupkg"))
            {
                File.Delete(symbols);
            }

            var compiler = Full("artifacts/compiler");
            if (Directory.Exists(compiler))
            {
                Directory.Delete(compiler, true);
            }

            await Run(DotNet, [PublishCommand, "src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj", "-c", ReleaseConfiguration, "-o", compiler, DisableBuildServers]);
            _ = Directory.CreateDirectory(Full(PackageFeed));
            await PackProjects(packageVersion, Run);

            await ConfigureSamples();
        }

        /// <summary>Packs the ordered first-party projects using the supplied process runner.</summary>
        /// <param name="packageVersion">The version shared by all packages.</param>
        /// <param name="run">The process runner, awaited before packing the next project.</param>
        /// <returns>The sequential package operation.</returns>
        private async Task PackProjects(string packageVersion, Func<string, IEnumerable<string>, Task> run)
        {
            foreach (var name in PackageProjectMap.PackageIds)
            {
                await run(DotNet, ["pack", PackageProjectMap.GetProjectPath(name), "-c", ReleaseConfiguration, "-o", Full(PackageFeed), DisableBuildServers,
                    $"-p:MinVerVersionOverride={packageVersion}"]);
            }
        }

        /// <summary>Runs verification with a clean repository-local package cache.</summary>
        /// <param name = "action">The verification operation.</param>
        /// <returns>A task that completes when the operation finishes.</returns>
        private async Task WithPackages(Func<Task> action)
        {
            await ConfigureSamples();
            var previous = Environment.GetEnvironmentVariable(NugetPackages);
            try
            {
                var cache = Full("artifacts/verification-packages");
                if (Directory.Exists(cache))
                {
                    foreach (var package in Directory.EnumerateDirectories(cache, "rpf.*"))
                    {
                        var resolved = Path.GetFullPath(package);
                        if (!resolved.StartsWith(cache + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException("The verification package path escaped the repository cache.");
                        }

                        Directory.Delete(resolved, true);
                    }
                }

                Environment.SetEnvironmentVariable(NugetPackages, cache);
                await action();
            }
            finally
            {
                Environment.SetEnvironmentVariable(NugetPackages, previous);
            }
        }

        /// <summary>Writes sample SDK and package versions from the packed SDK specification.</summary>
        /// <returns>A task that completes when the operation finishes.</returns>
        private async Task ConfigureSamples()
        {
            var packages = Directory.GetFiles(Full(PackageFeed), "RPF.Sdk.*.nupkg");
            if (packages.Length != 1)
            {
                throw new InvalidDataException($"Expected one RPF.Sdk package; found {packages.Length}.");
            }

            await using var archive = await ZipFile.OpenReadAsync(packages[0]);
            var nuspec = FindSpecification(archive);
            await using var specification = await nuspec.OpenAsync();
            var xml = XDocument.Load(specification);
            var metadata = xml.Root?.Element(xml.Root.Name.Namespace + "metadata") ?? throw new InvalidDataException("SDK package metadata is missing.");
            var version = metadata.Element(metadata.Name.Namespace + "version")?.Value ?? throw new InvalidDataException("SDK package version is missing.");
            var centralVersion = await ReadCentralPackageVersion();
            if (!string.Equals(version, centralVersion, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"Packed SDK version {version} differs from central RPFPackageVersion {centralVersion}; repack the verification feed.");
            }

            var global = JsonNode.Parse(await File.ReadAllTextAsync(Full(GlobalJson))) ?? throw new InvalidDataException("Repository global.json is empty.");
            global["msbuild-sdks"] = new JsonObject
            {
                [RpfSdk] = version
            };
            await File.WriteAllTextAsync(Full(SampleGlobalJson), global.ToJsonString(JsonOptions));

            await Log($"Samples resolve RPF.Sdk and first-party packages at {version}.");
        }

        /// <summary>Runs portable smoke checks and native WPF checks on Windows.</summary>
        /// <param name = "solution">Whether to test the whole solution.</param>
        /// <returns>A task that completes when the operation finishes.</returns>
        private async Task SmokeBoth(bool solution)
        {
            if (OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable(VerificationFramework) is null or CompilerHostFramework)
            {
                await BuildNativeApplicationBaselines();
            }

            await Smoke(solution, false);
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            await Smoke(false, true);
        }

        /// <summary>Builds the original Microsoft SDK projects against the same application sources.</summary>
        /// <returns>A task representing native baseline verification.</returns>
        private async Task BuildNativeApplicationBaselines()
        {
            foreach (var name in new[] { "ControlGallery", "TaskBoard" })
            {
                var project = $"samples/{name}/{name}.csproj";
                await ValidateSdkOnlySwitch(project);
                var baseline = CopyNativeBaseline(name);
                await Run(DotNet, [BuildCommand, baseline, "-c", ReleaseConfiguration, DisableBuildServers]);
            }

            await Run(DotNet, [BuildCommand, CopyDashboardBaseline(), "-c", ReleaseConfiguration, WindowsBackend, DisableBuildServers]);
        }

        /// <summary>Copies the dashboard source closure into a pure Microsoft SDK baseline.</summary>
        /// <returns>The independent dashboard project path.</returns>
        private string CopyDashboardBaseline()
        {
            var source = Full("samples/OperationsDashboard");
            var output = Full("artifacts/native-baselines/OperationsDashboard");
            ResetPublishedOutput(output);
            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(source, file);
                if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                    || relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                    || relative.EndsWith(".before", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var destination = Path.Combine(output, relative);
                _ = Directory.CreateDirectory(Path.GetDirectoryName(destination) ?? output);
                File.Copy(File.Exists($"{file}.before") ? $"{file}.before" : file, destination);
            }

            File.Copy(Full(SampleBuildProperties), Path.Combine(output, BuildProperties));
            CopyDashboardLinkedSources();
            return Path.Combine(output, "OperationsDashboard.App", "OperationsDashboard.App.csproj");
        }

        /// <summary>Preserves the dashboard's linked sample sources in the native source closure.</summary>
        private void CopyDashboardLinkedSources()
        {
            CopyDashboardLinkedSources(
                "DesktopControlLab",
                ["MainWindow.*", "InteractionWindow.xaml*", "MediaViewportLabWindow*.cs"]);
            CopyDashboardLinkedSources(
                "LayoutControlLab",
                [
                    "LayoutProbeControl.cs",
                    "LayoutSceneGeometry.cs",
                    "IContentLayoutProbe.cs",
                    "ContentLayoutProbe.cs",
                    "UserLayoutProbe.cs",
                    "ItemsLayoutProbe.cs",
                    "HeaderedLayoutProbe.cs",
                    "HeaderedContentLayoutProbe.cs",
                ]);
        }

        /// <summary>Copies one linked sample source set into the independent dashboard baseline.</summary>
        /// <param name="sampleName">The linked sample directory name.</param>
        /// <param name="patterns">The top-level file patterns to copy.</param>
        private void CopyDashboardLinkedSources(string sampleName, IEnumerable<string> patterns)
        {
            var source = Full($"samples/{sampleName}");
            var output = Full($"artifacts/native-baselines/{sampleName}");
            ResetPublishedOutput(output);
            _ = Directory.CreateDirectory(output);
            foreach (var pattern in patterns)
            {
                foreach (var file in Directory.EnumerateFiles(source, pattern, SearchOption.TopDirectoryOnly))
                {
                    File.Copy(file, Path.Combine(output, Path.GetFileName(file)));
                }
            }
        }

        /// <summary>Copies identical sample sources into an isolated Microsoft SDK baseline directory.</summary>
        /// <param name="name">The sample application name.</param>
        /// <returns>The isolated baseline project path.</returns>
        private string CopyNativeBaseline(string name)
        {
            var source = Full($"samples/{name}");
            var output = Full($"artifacts/native-baselines/{name}");
            ResetPublishedOutput(output);
            _ = Directory.CreateDirectory(output);
            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(source, file);
                if (relative.StartsWith($"obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                    || relative.StartsWith($"bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                    || relative.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
                    || relative.EndsWith(".before", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var destination = Path.Combine(output, relative);
                _ = Directory.CreateDirectory(Path.GetDirectoryName(destination) ?? output);
                File.Copy(file, destination);
            }

            var project = Path.Combine(output, $"{name}.csproj");
            File.Copy(Path.Combine(source, $"{name}.csproj.before"), project);
            File.Copy(Full(SampleBuildProperties), Path.Combine(output, BuildProperties));
            return project;
        }

        /// <summary>Builds a probed sample and runs its smoke tests with coverage.</summary>
        /// <param name = "solution">Whether to test the whole solution.</param>
        /// <param name = "native">Whether to test native Windows WPF.</param>
        /// <returns>A task that completes when the operation finishes.</returns>
        private async Task Smoke(bool solution, bool native)
        {
            var output = Full(native ? "artifacts/smoke-windows/Release" : "artifacts/smoke-app/Release");
            ResetPublishedOutput(output);
            var probe = Full(native ? "scripts/WindowsWpfSmokeProbe.cs" : "scripts/WpfSmokeProbe.cs");
            var build = new List<string>
            {
                BuildCommand,
                WpfSdkSwitchProject,
                "-c",
                ReleaseConfiguration,
                $"-p:RPFTestProbeSource={probe}",
                $"-p:RPFTestProbeProject={Full(WpfSdkSwitchProject)}",
                $"-p:OutputPath={output}{Path.DirectorySeparatorChar}",
                DisableBuildServers
            };
            AddVerificationFramework(build, native);
            if (!native)
            {
                build.Add(PortableBackend);
            }

            await Run(DotNet, build);
            await ValidateSdkOnlySwitch("samples/CompatibilityApp/CompatibilityApp.csproj");
            await ValidateSdkOnlySwitch("samples/CompatibilityControls/CompatibilityControls.csproj");
            var compatibilityOutput = Full(native ? "artifacts/compatibility-windows/Release" : "artifacts/compatibility-app/Release");
            ResetPublishedOutput(compatibilityOutput);
            var compatibilityBuild = new List<string>
            {
                PublishCommand, "samples/CompatibilityApp/CompatibilityApp.csproj", "-c", ReleaseConfiguration,
                "-r", HostRid(), SelfContainedOption, FrameworkDependent, "-o", compatibilityOutput,
                $"-p:RPFCompatibilityProbeSource={Full("scripts/CompatibilitySmokeProbe.cs")}",
                DisableBuildServers
            };
            AddVerificationFramework(compatibilityBuild, native);
            if (!native)
            {
                compatibilityBuild.Add(PortableBackend);
            }

            await Run(DotNet, compatibilityBuild);
            var advancedApps = await PublishAdvancedApplications(native);
            await RunSmokeTests(solution, native, output, compatibilityOutput, advancedApps);
        }

        /// <summary>Runs smoke checks with scoped published application paths.</summary>
        /// <param name="solution">Whether to test the whole solution.</param>
        /// <param name="native">Whether to test native WPF.</param>
        /// <param name="output">The basic fixture directory.</param>
        /// <param name="compatibilityOutput">The reusable control fixture directory.</param>
        /// <param name="advancedApps">The complex application paths.</param>
        /// <returns>A task representing smoke verification.</returns>
        private async Task RunSmokeTests(bool solution, bool native, string output, string compatibilityOutput, Dictionary<string, string> advancedApps)
        {
            var previousAdvancedApps = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (var entry in advancedApps)
            {
                previousAdvancedApps.Add(entry.Key, Environment.GetEnvironmentVariable(entry.Key));
            }

            var previousApp = Environment.GetEnvironmentVariable(SmokeApp);
            var previousOutput = Environment.GetEnvironmentVariable(SmokeOutput);
            var previousCompatibilityApp = Environment.GetEnvironmentVariable(CompatibilityApp);
            try
            {
                Environment.SetEnvironmentVariable(SmokeApp, Path.Combine(output, "WpfSdkSwitch.dll"));
                Environment.SetEnvironmentVariable(CompatibilityApp, Path.Combine(compatibilityOutput, "CompatibilityApp.dll"));
                foreach (var entry in advancedApps)
                {
                    Environment.SetEnvironmentVariable(entry.Key, entry.Value);
                }

                var results = native ? "artifacts/test-results/RPF.App.Smoke.Windows.Tests" : "artifacts/test-results/RPF.App.Smoke.Tests";
                Environment.SetEnvironmentVariable(SmokeOutput, Full(results));
                if (!solution)
                {
                    await Run(DotNet, [BuildCommand, "tests/RPF.App.Smoke.Tests/RPF.App.Smoke.Tests.csproj", "-c", ReleaseConfiguration, DisableBuildServers]);
                }

                await Run(DotNet, BuildTestModules.CreateArguments(_root, Full(SolutionFile), solution, Full(solution ? "artifacts/test-results" : results)));
            }
            finally
            {
                Environment.SetEnvironmentVariable(SmokeApp, previousApp);
                Environment.SetEnvironmentVariable(SmokeOutput, previousOutput);
                Environment.SetEnvironmentVariable(CompatibilityApp, previousCompatibilityApp);
                foreach (var entry in previousAdvancedApps)
                {
                    Environment.SetEnvironmentVariable(entry.Key, entry.Value);
                }
            }
        }

        /// <summary>Publishes complex ordinary WPF samples with test-only startup probes.</summary>
        /// <param name="native">Whether to use the native WPF backend.</param>
        /// <returns>The smoke environment variables and application paths.</returns>
        private async Task<Dictionary<string, string>> PublishAdvancedApplications(bool native)
        {
            var applications = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (name, variable) in new[] { ("ControlGallery", "RPF_GALLERY_APP"), ("TaskBoard", "RPF_TASKBOARD_APP") })
            {
                var project = $"samples/{name}/{name}.csproj";
                await ValidateSdkOnlySwitch(project);
                var output = Full($"artifacts/{name.ToLowerInvariant()}-{(native ? "windows" : "portable")}/Release");
                ResetPublishedOutput(output);
                var arguments = new List<string>
                {
                    PublishCommand, project, "-c", ReleaseConfiguration,
                    "-r", HostRid(), SelfContainedOption, FrameworkDependent, "-o", output,
                    $"-p:RPFAdvancedProbeSource={Full("scripts/AdvancedApplicationProbe.cs")}",
                    DisableBuildServers
                };
                AddVerificationFramework(arguments, native);
                if (!native)
                {
                    arguments.Add(PortableBackend);
                }

                await Run(DotNet, arguments);
                applications.Add(variable, Path.Combine(output, $"{name}.dll"));
            }

            applications.Add("RPF_DASHBOARD_APP", await PublishDashboard(native));
            return applications;
        }

        /// <summary>Publishes the multiwindow dashboard with an independent startup probe.</summary>
        /// <param name="native">Whether to use Microsoft WPF.</param>
        /// <returns>The published dashboard assembly.</returns>
        private async Task<string> PublishDashboard(bool native)
        {
            const string Project = "samples/OperationsDashboard/OperationsDashboard.App/OperationsDashboard.App.csproj";
            await ValidateSdkOnlySwitch(Project);
            await ValidateSdkOnlySwitch("samples/OperationsDashboard/OperationsDashboard.Controls/OperationsDashboard.Controls.csproj");
            var output = Full($"artifacts/dashboard-{(native ? "windows" : "portable")}/Release");
            ResetPublishedOutput(output);
            var framework = Environment.GetEnvironmentVariable(VerificationFramework) ?? CompilerHostFramework;
            var arguments = new List<string>
            {
                PublishCommand, Project, "-c", ReleaseConfiguration, "-f", native ? $"{framework}-windows" : framework,
                "-r", HostRid(), SelfContainedOption, FrameworkDependent, "-o", output,
                $"-p:RPFApplicationProbeSource={Full("scripts/DashboardApplicationProbe.cs")}",
                native ? WindowsBackend : PortableBackend,
                DisableBuildServers
            };
            await Run(DotNet, arguments);
            return Path.Combine(output, "OperationsDashboard.App.dll");
        }

        /// <summary>Requires the application project to differ from native WPF only by its SDK name.</summary>
        /// <param name="project">The repository-relative application project.</param>
        /// <returns>A task representing validation.</returns>
        private async Task ValidateSdkOnlySwitch(string project)
        {
            var before = XDocument.Parse(await File.ReadAllTextAsync(Full($"{project}.before")));
            var after = XDocument.Parse(await File.ReadAllTextAsync(Full(project)));
            var root = before.Root ?? throw new InvalidDataException("The baseline project is empty.");
            if (root.Attribute("Sdk")?.Value != "Microsoft.NET.Sdk")
            {
                throw new InvalidDataException($"The baseline for {project} must use Microsoft.NET.Sdk.");
            }

            root.SetAttributeValue("Sdk", RpfSdk);
            if (XNode.DeepEquals(before, after))
            {
                return;
            }

            throw new InvalidDataException($"{project} must change only its SDK from the native WPF baseline.");
        }

        /// <summary>Clears a verified artifact directory before publishing a fresh distribution.</summary>
        /// <param name="output">The absolute publish directory.</param>
        private void ResetPublishedOutput(string output)
        {
            var resolved = Path.GetFullPath(output);
            var artifactRoot = Full("artifacts");
            if (!resolved.StartsWith(artifactRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Publish cleanup must remain within repository artifacts.");
            }

            if (!Directory.Exists(resolved))
            {
                return;
            }

            for (var directory = new DirectoryInfo(resolved); directory is not null; directory = directory.Parent)
            {
                if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidOperationException("Publish cleanup cannot traverse directory links.");
                }

                if (string.Equals(directory.FullName, artifactRoot, StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
            }

            Directory.Delete(resolved, recursive: true);
        }

        /// <summary>Runs the selected repository command.</summary>
        /// <param name = "command">The repository command name.</param>
        /// <param name = "options">The validated command options.</param>
        /// <returns>A task that completes when the operation finishes.</returns>
        private async Task Dispatch(string command, string[] options)
        {
            var operation = command switch
            {
                "pack" => Pack(),
                "smoke" => WithPackages(() => SmokeFrameworks(false)),
                "verify" => Verify(options),
                _ => throw new ArgumentException($"Unknown command: {command}")
            };
            await operation;
        }

        /// <summary>Builds the solution and verifies packed SDK consumers.</summary>
        /// <param name = "options">The validated command options.</param>
        /// <returns>A task that completes when the operation finishes.</returns>
        private async Task Verify(string[] options)
        {
            _ = Directory.CreateDirectory(Full(PackageFeed));
            await Run(DotNet, [BuildCommand, SolutionFile, "-c", ReleaseConfiguration, "-m:2", "-nr:false", DisableBuildServers]);
            if (Array.IndexOf(options, "--skip-pack") < 0)
            {
                await Pack();
            }

            await WithPackages(VerifySamples);
        }

        /// <summary>Runs the headless sample and builds the WPF SDK sample.</summary>
        /// <returns>A task that completes when the operation finishes.</returns>
        private async Task VerifySamples()
        {
            await Run(DotNet, ["run", ProjectOption, "samples/ReactiveFrame", "-c", ReleaseConfiguration, DisableBuildServers, "--", Full("artifacts/reactive-frame.png")]);
            await Run(DotNet, [BuildCommand, WpfSdkSwitchProject, "-c", ReleaseConfiguration, DisableBuildServers]);
            await VerifyBinaryContracts();
            await VerifyGuideLibrary();
            await SmokeFrameworks(true);
        }

        /// <summary>Builds the documented multi-target library configuration using the packed SDK.</summary>
        /// <returns>A task representing portable and available native library builds.</returns>
        private async Task VerifyGuideLibrary()
        {
            var directory = Full("artifacts/sdk-guide-library");
            _ = Directory.CreateDirectory(directory);
            File.Copy(Full(SampleGlobalJson), Path.Combine(directory, GlobalJson), true);
            File.Copy(Full(SampleBuildProperties), Path.Combine(directory, BuildProperties), true);
            var project = Path.Combine(directory, "GuideLibrary.csproj");
            await File.WriteAllTextAsync(project, """
                <Project Sdk="RPF.Sdk">
                  <PropertyGroup>
                    <UseWPF>true</UseWPF>
                    <TargetFramework />
                    <TargetFrameworks Condition="'$(RPFBackend)' != 'Portable'">net10.0-windows;net11.0-windows</TargetFrameworks>
                    <TargetFrameworks Condition="'$(RPFBackend)' == 'Portable'">net10.0;net11.0</TargetFrameworks>
                  </PropertyGroup>
                </Project>
                """);
            await File.WriteAllTextAsync(Path.Combine(directory, "GuideView.xaml"), """
                <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             x:Class="GuideControls.GuideView">
                  <TextBox Text="RPF" />
                </UserControl>
                """);
            await File.WriteAllTextAsync(Path.Combine(directory, "GuideView.xaml.cs"), """
                namespace GuideControls;
                public partial class GuideView : System.Windows.Controls.UserControl
                {
                    public GuideView() => InitializeComponent();
                }
                """);
            var arguments = new List<string>
            {
                BuildCommand, project, "-c", ReleaseConfiguration, DisableBuildServers,
                $"-p:RestoreAdditionalProjectSources={Full(PackageFeed)}", PortableBackend
            };
            await Run(DotNet, arguments);
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            arguments[^1] = WindowsBackend;
            await Run(DotNet, arguments);
        }

        /// <summary>Runs SDK sample applications on each packaged managed framework.</summary>
        /// <param name="solution">Whether to run the full test solution on the first pass.</param>
        /// <returns>A task representing all framework smoke checks.</returns>
        private async Task SmokeFrameworks(bool solution)
        {
            await File.WriteAllTextAsync(Full(FrameworkVerificationProperties), """
                <Project>
                  <PropertyGroup>
                    <BaseIntermediateOutputPath>obj/rpf-verification/$(RPFVerificationBackend)/$(RPFVerificationTargetFramework)/</BaseIntermediateOutputPath>
                    <MSBuildProjectExtensionsPath>$(MSBuildProjectDirectory)/$(BaseIntermediateOutputPath)</MSBuildProjectExtensionsPath>
                    <DefaultItemExcludes>$(DefaultItemExcludes);obj/**;bin/**</DefaultItemExcludes>
                  </PropertyGroup>
                </Project>
                """);
            await File.WriteAllTextAsync(Full(FrameworkVerificationTargets), """
                <Project>
                  <ItemGroup>
                    <ProjectReference Update="@(ProjectReference)">
                      <SetTargetFramework>TargetFramework=$(RPFVerificationTargetFramework)</SetTargetFramework>
                    </ProjectReference>
                  </ItemGroup>
                </Project>
                """);
            var previous = Environment.GetEnvironmentVariable(VerificationFramework);
            try
            {
                foreach (var framework in new[] { CompilerHostFramework, "net11.0" })
                {
                    Environment.SetEnvironmentVariable(VerificationFramework, framework);
                    await SmokeBoth(solution && framework == CompilerHostFramework);
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable(VerificationFramework, previous);
            }
        }

        /// <summary>Compiles SDK libraries against original Microsoft WPF assembly contracts.</summary>
        /// <returns>A task that completes after both binary consumers build.</returns>
        private async Task VerifyBinaryContracts()
        {
            var directory = Full("artifacts/sdk-binary-contracts");
            _ = Directory.CreateDirectory(directory);
            File.Copy(Full(SampleGlobalJson), Path.Combine(directory, GlobalJson), true);
            File.Copy(Full(SampleBuildProperties), Path.Combine(directory, BuildProperties), true);
            foreach (var connector in new[] { false, true })
            {
                var name = connector ? "ConnectorContract" : "DependencyPropertyContract";
                var fixture = connector
                    ? "tests/RPF.Baml.Tests/Fixtures/GenuineWpfFixture.dll"
                    : "tests/RPF.Wpf.Compatibility.Tests/Fixtures/WpfPrecompiledControl.dll";
                var project = Path.Combine(directory, name, $"{name}.csproj");
                _ = Directory.CreateDirectory(Path.GetDirectoryName(project)!);
                new XDocument(new XElement(
                    "Project",
                    new XAttribute("Sdk", RpfSdk),
                    new XElement(
                        "PropertyGroup",
                        new XElement("TargetFramework", "net10.0-windows"),
                        new XElement("UseWPF", true),
                        new XElement("RPFBackend", "Portable")),
                    new XElement("ItemGroup", new XElement(
                        "Reference",
                        new XAttribute("Include", name),
                        new XElement("HintPath", Full(fixture)))))).Save(project);
                var contract = connector ? "System.Windows.Markup.IComponentConnector" : "System.Windows.UIElement";
                await File.WriteAllTextAsync(Path.ChangeExtension(project, ".cs"), $$"""
                    /// <summary>Consumes an original Microsoft WPF control through the replacement SDK.</summary>
                    [System.Runtime.Versioning.SupportedOSPlatform("windows7.0")]
                    public static class BinaryContract
                    {
                        /// <summary>Creates the unchanged precompiled control.</summary>
                        /// <returns>The control using its original assembly contract.</returns>
                        public static {{contract}} Create() => new PrecompiledMicrosoftControl();
                    }
                    """);
                await Run(DotNet, [BuildCommand, project, "-c", ReleaseConfiguration, DisableBuildServers,
                    $"-p:RestoreAdditionalProjectSources={Full(PackageFeed)}"]);
            }
        }
    }
}
