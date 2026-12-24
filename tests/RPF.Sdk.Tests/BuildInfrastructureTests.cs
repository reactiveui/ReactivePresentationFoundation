// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;

namespace RPF.Sdk.Tests;

/// <summary>Checks repository-wide build infrastructure contracts.</summary>
public sealed class BuildInfrastructureTests
{
    /// <summary>The event generator source.</summary>
    private const string GeneratorFile = "GenerateWpfEventApi.cs";

    /// <summary>The file-based application option.</summary>
    private const string FileOption = "--file";

    /// <summary>The output isolation option.</summary>
    private const string ArtifactsOption = "--artifacts-path";

    /// <summary>The shared build target filename.</summary>
    private const string BuildTargetsFile = "Directory.Build.targets";

    /// <summary>The MSBuild property group element name.</summary>
    private const string PropertyGroupElement = "PropertyGroup";

    /// <summary>The unwanted host's PATH directory.</summary>
    private const string DecoyDirectory = "decoy";

    /// <summary>The generator cache override property.</summary>
    private const string GeneratorRootProperty = "RPFWpfGeneratorRoot";

    /// <summary>The MSBuild project element name.</summary>
    private const string ProjectElement = "Project";

    /// <summary>The captured argument file suffix.</summary>
    private const string ArgumentsSuffix = ".args";

    /// <summary>The selected host's invocation marker.</summary>
    private const string HostMarker = "selected-host-invoked";

    /// <summary>The nested generator's managed execution option.</summary>
    private const string ManagedGeneratorOption = "-p:PublishAot=false";

    /// <summary>The parent project's native AOT option.</summary>
    private const string ParentAotOption = "-p:PublishAot=true";

    /// <summary>Checks that every external dashboard source is copied into the native WPF baseline.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeDashboardBaselineIncludesLinkedSources()
    {
        var root = FindRoot();
        var workspace = Path.Combine(Path.GetTempPath(), $"rpf-dashboard-baseline-{Guid.NewGuid():N}");
        var destination = Path.Combine(workspace, "samples");
        try
        {
            RPF.BuildTools.DashboardNativeSources.Copy(root, destination);
            var samples = Path.Combine(root, "samples");
            var projectDirectory = Path.Combine(samples, "OperationsDashboard", "OperationsDashboard.App");
            var document = XDocument.Load(Path.Combine(projectDirectory, "OperationsDashboard.App.csproj.before"));
            foreach (var include in ExternalIncludes(document))
            {
                var source = Path.GetFullPath(Path.Combine(projectDirectory, include));
                var directory = Path.GetDirectoryName(source) ?? throw new InvalidDataException("Linked source has no directory.");
                var files = Directory.GetFiles(directory, Path.GetFileName(source));
                await Assert.That(files).IsNotEmpty();
                foreach (var file in files)
                {
                    var copy = Path.Combine(destination, Path.GetRelativePath(samples, file));
                    await Assert.That(File.Exists(copy)).IsTrue().Because($"Missing native baseline source: {file}");
                    await Assert.That(await File.ReadAllTextAsync(copy)).IsEqualTo(await File.ReadAllTextAsync(file));
                }
            }

            var nativeProject = Path.Combine(destination, "CompatibilityControls", "CompatibilityControls.csproj");
            await Assert.That(XDocument.Load(nativeProject).Root?.Attribute("Sdk")?.Value).IsEqualTo("Microsoft.NET.Sdk");
            await Assert.That(File.Exists(Path.Combine(destination, "CompatibilityControls", "Themes", "Colors.xaml"))).IsTrue();

            string[] fixtureInputs =
            [
                "validation/BitmapSignedComponentResources/BitmapSignedComponentResources.csproj",
                "validation/BitmapSignedComponentResources/SignedBitmapMarker.cs",
                "validation/BitmapSourcePixelOracle/ApplicationBitmap.g.resources",
                "build/keys/microsoft-wpf-public.snk",
            ];
            foreach (var relative in fixtureInputs)
            {
                var copied = await File.ReadAllBytesAsync(Path.Combine(workspace, relative));
                var original = await File.ReadAllBytesAsync(Path.Combine(root, relative));
                await Assert.That(copied.SequenceEqual(original)).IsTrue();
            }

            var refreshedSource = Path.Combine(destination, "ContentAlignmentCard", "AlignmentView.xaml");
            await File.WriteAllTextAsync(refreshedSource, "stale baseline");
            RPF.BuildTools.DashboardNativeSources.Copy(root, destination);
            await Assert.That(await File.ReadAllTextAsync(refreshedSource)).IsEqualTo(await File.ReadAllTextAsync(Path.Combine(samples, "ContentAlignmentCard", "AlignmentView.xaml")));
        }
        finally
        {
            if (Directory.Exists(workspace))
            {
                Directory.Delete(workspace, recursive: true);
            }
        }
    }

    /// <summary>Ensures generated source output remains valid when the SDK supplies an absolute intermediate path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventApiGeneratorUsesResolvedIntermediatePath()
    {
        var document = XDocument.Load(Path.Combine(FindRoot(), BuildTargetsFile));
        var target = FindGeneratorTarget(document)
            ?? throw new InvalidDataException("RPFGenerateWpfEventApi was not found.");
        var propertyGroup = target.Element(PropertyGroupElement);
        var output = propertyGroup?.Element("RPFGeneratedWpfEventApi")?.Value ?? string.Empty;
        var command = target.Element("Exec")?.Attribute("Command")?.Value ?? string.Empty;

        await Assert.That(output).Contains("System.IO.Path]::GetFullPath");
        await Assert.That(output).Contains("$(IntermediateOutputPath)WpfEventApi.g.cs");
        await Assert.That(target.Element("Exec")?.Attribute("EnvironmentVariables")?.Value).Contains("$(RPFGeneratedWpfEventApi)");
        await Assert.That(command).DoesNotContain("$(MSBuildProjectDirectory)/$(RPFGeneratedWpfEventApi)");
    }

    /// <summary>Ensures validation builds can isolate file-based generator caches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventApiGeneratorAllowsIsolatedCacheRoot()
    {
        var document = XDocument.Load(Path.Combine(FindRoot(), BuildTargetsFile));
        var target = FindGeneratorTarget(document)
            ?? throw new InvalidDataException("RPFGenerateWpfEventApi was not found.");
        var propertyGroup = target.Element(PropertyGroupElement);
        var generatorRootElement = propertyGroup?.Element(GeneratorRootProperty) ?? throw new InvalidDataException("Generator root was not found.");
        var generatorRoot = generatorRootElement.Value;
        var generatorDirectory = propertyGroup?.Element("RPFWpfGeneratorDirectory")?.Value ?? string.Empty;

        await Assert.That(generatorRoot).Contains("artifacts/generators");
        await Assert.That(generatorRoot).Contains("StableStringHash");
        await Assert.That(generatorRootElement.Attribute("Condition")?.Value).IsEqualTo("'$(RPFWpfGeneratorRoot)' == ''");
        await Assert.That(generatorDirectory).StartsWith("$(RPFWpfGeneratorRoot)/");
    }

    /// <summary>Runs concurrent SDK targets and checks isolated artifacts, compiler policy, and disabled generator AOT publishing.</summary>
    /// <param name="sharedCompilation">The parent's compiler server policy.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("false")]
    [Arguments("true")]
    public async Task EventApiGeneratorIsolatesArtifactsAndForwardsCompilerPolicy(string sharedCompilation, CancellationToken cancellationToken)
    {
        var root = Directory.CreateTempSubdirectory("rpf generator isolation ").FullName;
        try
        {
            var project = Path.Combine(root, "RPF.System.Xaml.csproj");
            var document = new XDocument(new XElement(
                ProjectElement,
                new XAttribute("Sdk", "Microsoft.NET.Sdk"),
                new XElement(PropertyGroupElement, new XElement("TargetFramework", "net10.0"), new XElement("GenerateWpfApi", "true")),
                new XElement("Import", new XAttribute(ProjectElement, Path.Combine(FindRoot(), BuildTargetsFile)))));
            await File.WriteAllTextAsync(project, document.ToString(), cancellationToken);
            var selectedHost = await CreateCaptureHost(root, cancellationToken);
            var specialPath = OperatingSystem.IsWindows() ? "%RPF_TEST_TOKEN%" : "$RPF_TEST_TOKEN `printf bad`";
            var firstArtifacts = Path.Combine(root, $"first's artifacts{specialPath}");
            var secondArtifacts = Path.Combine(root, $"second's artifacts{specialPath}");
            using var first = CreateGeneratorProcess(root, project, selectedHost, fallback: false);
            using var second = CreateGeneratorProcess(root, project, selectedHost, fallback: false);
            ConfigureInvocation(first, firstArtifacts);
            ConfigureInvocation(second, secondArtifacts);
            await Task.WhenAll(RunGeneratorProcess(first, cancellationToken), RunGeneratorProcess(second, cancellationToken));
            var firstArguments = await File.ReadAllLinesAsync($"{firstArtifacts}{ArgumentsSuffix}", cancellationToken);
            var secondArguments = await File.ReadAllLinesAsync($"{secondArtifacts}{ArgumentsSuffix}", cancellationToken);
            if (OperatingSystem.IsWindows())
            {
                firstArguments = Array.ConvertAll(firstArguments, static argument => argument["RPF_CAPTURE_ARG=".Length..]);
                secondArguments = Array.ConvertAll(secondArguments, static argument => argument["RPF_CAPTURE_ARG=".Length..]);
            }

            await Assert.That(firstArguments).Contains($"-p:UseSharedCompilation={sharedCompilation}");
            await Assert.That(secondArguments).Contains($"-p:UseSharedCompilation={sharedCompilation}");
            await Assert.That(firstArguments).Contains(ManagedGeneratorOption);
            await Assert.That(secondArguments).Contains(ManagedGeneratorOption);
            await Assert.That(Array.IndexOf(firstArguments, ManagedGeneratorOption) < Array.IndexOf(firstArguments, "--")).IsTrue();
            await Assert.That(Array.IndexOf(secondArguments, ManagedGeneratorOption) < Array.IndexOf(secondArguments, "--")).IsTrue();
            await Assert.That(firstArguments).DoesNotContain(ParentAotOption);
            await Assert.That(secondArguments).DoesNotContain(ParentAotOption);
            await ValidateGeneratorPaths(firstArguments, secondArguments, firstArtifacts, secondArtifacts, cancellationToken);

            void ConfigureInvocation(Process process, string artifacts)
            {
                process.StartInfo.ArgumentList[0] = "build";
                process.StartInfo.ArgumentList.Add("--no-restore");
                process.StartInfo.ArgumentList.Add(ArtifactsOption);
                process.StartInfo.ArgumentList.Add(artifacts.Replace("%", "%25", StringComparison.Ordinal).Replace(";", "%3B", StringComparison.Ordinal));
                process.StartInfo.ArgumentList.Add($"-p:UseSharedCompilation={sharedCompilation}");
                process.StartInfo.ArgumentList.Add(ParentAotOption);
                process.StartInfo.Environment["RPF_TEST_HOST_MARKER"] = $"{artifacts}{ArgumentsSuffix}";
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Ensures nested generation uses the parent SDK host even when PATH selects another installation.</summary>
    /// <param name="fallback">Whether the SDK host property is empty and PATH must supply the host.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EventApiGeneratorUsesParentDotNetHost(bool fallback, CancellationToken cancellationToken)
    {
        var root = Directory.CreateTempSubdirectory("rpf generator host ").FullName;
        try
        {
            var marker = Path.Combine(root, DecoyDirectory, "decoy-invoked");
            var selectedHost = await CreateHostScripts(root, cancellationToken);
            var output = Path.Combine(root, "generated's", "WpfEventApi.g.cs");
            var project = Path.Combine(root, "RPF.System.Xaml.proj");
            var document = CreateGeneratorProject(root, output);
            if (!fallback)
            {
                document.Root?.Element(PropertyGroupElement)?.Element(GeneratorRootProperty)?.Remove();
            }

            await File.WriteAllTextAsync(project, document.ToString(), cancellationToken);
            using var process = CreateGeneratorProcess(root, project, selectedHost, fallback);
            process.StartInfo.ArgumentList.Add(ParentAotOption);
            if (!fallback)
            {
                process.StartInfo.ArgumentList.Add("-p:UseSharedCompilation=false");
            }

            _ = process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
            try
            {
#if NET11_0_OR_GREATER
                var status = await process.WaitForExitStatusAsync(cancellationToken);
                var succeeded = status.Signal is null && !status.Canceled && status.ExitCode == 0;
#else
                await process.WaitForExitAsync(cancellationToken);
                var succeeded = process.ExitCode == 0;
#endif
                await Assert.That(succeeded).IsTrue().Because(await stdout + await stderr);
                await Assert.That(File.Exists(marker)).IsFalse();
                await Assert.That(File.Exists(Path.Combine(root, HostMarker))).IsTrue();
                await Assert.That(await File.ReadAllTextAsync(output, cancellationToken)).Contains("// <auto-generated/>");
                if (fallback)
                {
                    await AssertManagedGeneratorAssets(root, cancellationToken);
                }
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync(CancellationToken.None);
                }
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Overriding the generated path cannot overwrite an unrelated source file.</summary>
    /// <param name="cancellationToken">Cancellation of the nested build.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventApiGeneratorRejectsUnrelatedOutput(CancellationToken cancellationToken)
    {
        var root = Directory.CreateTempSubdirectory("rpf generator boundary ").FullName;
        try
        {
            var generator = Path.Combine(root, GeneratorFile);
            File.Copy(Path.Combine(FindRoot(), "tools", GeneratorFile), generator);
            var output = Path.Combine(root, "Unrelated.cs");
            const string Original = "// user source";
            await File.WriteAllTextAsync(output, Original, cancellationToken);
            using var process = new Process
            {
                StartInfo = new(FindDotNetHost())
                {
                    WorkingDirectory = root,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    ArgumentList =
                    {
                        "run", FileOption, generator, ArtifactsOption, Path.Combine(root, "build"), "-p:PublishAot=false",
                        "--", Path.Combine(FindRoot(), "schema", "wpf-events.json"), "RPF.System.Xaml", output,
                    },
                },
            };
            var diagnostics = await RunGeneratorProcess(process, cancellationToken, expectSuccess: false);

            await Assert.That(diagnostics).Contains("Expected an unlinked WpfEventApi.g.cs output file.");
            await Assert.That(await File.ReadAllTextAsync(output, cancellationToken)).IsEqualTo(Original);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Ensures template source mapping follows an arbitrarily relocated generated output.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventApiGeneratorResolvesRelocatedTemplatePath()
    {
        var root = FindRoot();
        var generator = await File.ReadAllTextAsync(Path.Combine(root, "tools", GeneratorFile));
        var template = await File.ReadAllTextAsync(Path.Combine(root, "schema", "browser-core-api.cs.template"));

        await Assert.That(generator).Contains("Path.GetRelativePath(Path.GetDirectoryName(destination)!, templatePath)");
        await Assert.That(generator).Contains("Replace(TemplatePathToken, templateSourcePath, StringComparison.Ordinal)");
        await Assert.That(template).Contains("#line 53 \"{{RPF_TEMPLATE_PATH}}\"");
        await Assert.That(template).DoesNotContain("../../../../../schema/browser-core-api.cs.template");
    }

    /// <summary>Checks the real nested generator's restore graph for unnecessary AOT compiler packages.</summary>
    /// <param name="root">The isolated generator workspace.</param>
    /// <param name="cancellationToken">Cancellation of source reads.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertManagedGeneratorAssets(string root, CancellationToken cancellationToken)
    {
        var cache = Path.Combine(root, OperatingSystem.IsWindows() ? "generator cache %RPF_TEST_TOKEN%" : "generator cache $RPF_TEST_TOKEN `printf bad`");
        var assets = new List<string>();
        foreach (var path in Directory.GetFiles(cache, "project.assets.json", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(Path.GetDirectoryName(path)) == GeneratorFile)
            {
                assets.Add(path);
            }
        }

        await Assert.That(assets.Count).IsEqualTo(1);
        using var document = JsonDocument.Parse(await File.ReadAllTextAsync(assets[0], cancellationToken));
        foreach (var library in document.RootElement.GetProperty("libraries").EnumerateObject())
        {
            await Assert.That(library.Name.StartsWith("Microsoft.DotNet.ILCompiler/", StringComparison.Ordinal)).IsFalse();
            await Assert.That(library.Name.Contains(".Microsoft.DotNet.ILCompiler/", StringComparison.Ordinal)).IsFalse();
        }
    }

    /// <summary>Checks that nested caches are independent and generated outputs retain the caller's artifacts paths.</summary>
    /// <param name="firstArguments">The first nested command arguments.</param>
    /// <param name="secondArguments">The second nested command arguments.</param>
    /// <param name="firstArtifacts">The first caller's artifacts root.</param>
    /// <param name="secondArtifacts">The second caller's artifacts root.</param>
    /// <param name="cancellationToken">Cancellation of source reads.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task ValidateGeneratorPaths(string[] firstArguments, string[] secondArguments, string firstArtifacts, string secondArtifacts, CancellationToken cancellationToken)
    {
        foreach (var option in new[] { FileOption, ArtifactsOption })
        {
            var firstPath = firstArguments[Array.IndexOf(firstArguments, option) + 1];
            var secondPath = secondArguments[Array.IndexOf(secondArguments, option) + 1];
            var cacheRoot = Path.Combine(FindRoot(), "artifacts", "generators") + Path.DirectorySeparatorChar;
            await Assert.That(Path.GetFullPath(firstPath)).StartsWith(cacheRoot);
            await Assert.That(Path.GetFullPath(secondPath)).StartsWith(cacheRoot);
            await Assert.That(firstPath).IsNotEqualTo(secondPath);
            if (option == FileOption)
            {
                await Assert.That(await File.ReadAllTextAsync(firstPath, cancellationToken)).IsEqualTo(await File.ReadAllTextAsync(secondPath, cancellationToken));
            }
        }

        await Assert.That(Path.GetFullPath(firstArguments[^1])).StartsWith(firstArtifacts + Path.DirectorySeparatorChar);
        await Assert.That(Path.GetFullPath(secondArguments[^1])).StartsWith(secondArtifacts + Path.DirectorySeparatorChar);
    }

    /// <summary>Runs a target fixture and preserves its diagnostics on failure.</summary>
    /// <param name="process">The configured parent SDK process.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <param name="expectSuccess">Whether the target should accept the supplied input.</param>
    /// <returns>The invocation's diagnostics.</returns>
    private static async Task<string> RunGeneratorProcess(Process process, CancellationToken cancellationToken, bool expectSuccess = true)
    {
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(cancellationToken);
            var succeeded = status.Signal is null && !status.Canceled && status.ExitCode == 0;
#else
            await process.WaitForExitAsync(cancellationToken);
            var succeeded = process.ExitCode == 0;
#endif
            var diagnostics = await stdout + await stderr;
            await Assert.That(succeeded).IsEqualTo(expectSuccess).Because(diagnostics);
            return diagnostics;
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }
    }

    /// <summary>Creates a host fixture that records each nested argument without executing the generator.</summary>
    /// <param name="root">The fixture directory.</param>
    /// <param name="cancellationToken">Cancellation of fixture creation.</param>
    /// <returns>The capturing host path.</returns>
    private static async Task<string> CreateCaptureHost(string root, CancellationToken cancellationToken)
    {
        var host = Path.Combine(root, OperatingSystem.IsWindows() ? "capture.cmd" : "capture");
        var script = OperatingSystem.IsWindows()
            ? "@echo off\r\n:capture\r\nif \"%~1\"==\"\" exit /b 0\r\nset \"RPF_CAPTURE_ARG=%~1\"\r\nset RPF_CAPTURE_ARG>>\"%RPF_TEST_HOST_MARKER%\"\r\nshift\r\ngoto capture\r\n"
            : "#!/bin/sh\nprintf '%s\\n' \"$@\" > \"$RPF_TEST_HOST_MARKER\"\n";
        await File.WriteAllTextAsync(host, script, cancellationToken);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(host, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        return host;
    }

    /// <summary>Configures a real SDK parent with a different host first on PATH.</summary>
    /// <param name="root">The isolated fixture directory.</param>
    /// <param name="project">The target invocation project.</param>
    /// <param name="selectedHost">The host expected to run the generator.</param>
    /// <param name="fallback">Whether PATH supplies the host.</param>
    /// <returns>The unstarted parent process.</returns>
    private static Process CreateGeneratorProcess(string root, string project, string selectedHost, bool fallback)
    {
        var host = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? FindDotNetHost();
        var process = new Process
        {
            StartInfo = new(host)
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            },
        };
        var searchPath = Path.Combine(root, DecoyDirectory) + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");
        var selectedSearchPath = Path.GetDirectoryName(selectedHost);
        if (OperatingSystem.IsWindows())
        {
            selectedSearchPath = $"\"{selectedSearchPath}\"";
        }

        process.StartInfo.Environment["PATH"] = fallback ? selectedSearchPath + Path.PathSeparator + searchPath : searchPath;
        process.StartInfo.Environment["RPF_TEST_REAL_HOST"] = host;

        // Version discovery is unrelated to the nested host contract and can scan the entire repository.
        process.StartInfo.Environment["MinVerVersionOverride"] = "0.1.0-test";
        process.StartInfo.Environment["RPF_TEST_HOST_MARKER"] = Path.Combine(root, HostMarker);
        process.StartInfo.Environment["RPF_TEST_TOKEN"] = "incorrect-shell-expansion";
        process.StartInfo.ArgumentList.Add("msbuild");
        process.StartInfo.ArgumentList.Add(project);
        process.StartInfo.ArgumentList.Add("-t:RPFGenerateWpfEventApi");
        process.StartInfo.ArgumentList.Add("-v:minimal");
        var escapedHost = selectedHost.Replace("%", "%25", StringComparison.Ordinal).Replace(";", "%3B", StringComparison.Ordinal);
        process.StartInfo.ArgumentList.Add($"-p:DOTNET_HOST_PATH={(fallback ? string.Empty : escapedHost)}");
        return process;
    }

    /// <summary>Creates an unwanted PATH host and a forwarding host whose directory contains shell metacharacters.</summary>
    /// <param name="root">The isolated fixture directory.</param>
    /// <param name="cancellationToken">Cancellation of fixture creation.</param>
    /// <returns>The forwarding host path.</returns>
    private static async Task<string> CreateHostScripts(string root, CancellationToken cancellationToken)
    {
        var executable = OperatingSystem.IsWindows() ? "dotnet.cmd" : "dotnet";
        var decoy = Path.Combine(Directory.CreateDirectory(Path.Combine(root, DecoyDirectory)).FullName, executable);
        var decoyScript = OperatingSystem.IsWindows()
            ? "@echo off\r\necho invoked>\"%~dp0decoy-invoked\"\r\nexit /b 97\r\n"
            : "#!/bin/sh\nprintf invoked > \"$(dirname \"$0\")/decoy-invoked\"\nexit 97\n";
        var specialDirectory = OperatingSystem.IsWindows() ? "host's;%RPF_TEST_TOKEN%" : "host's;$RPF_TEST_TOKEN `printf bad`";
        var selectedDirectory = Directory.CreateDirectory(Path.Combine(root, specialDirectory)).FullName;
        var selectedHost = Path.Combine(selectedDirectory, executable);
        var selectedScript = OperatingSystem.IsWindows()
            ? "@echo off\r\necho invoked>\"%RPF_TEST_HOST_MARKER%\"\r\n\"%RPF_TEST_REAL_HOST%\" %*\r\nexit /b %errorlevel%\r\n"
            : "#!/bin/sh\nprintf invoked > \"$RPF_TEST_HOST_MARKER\"\nexec \"$RPF_TEST_REAL_HOST\" \"$@\"\n";
        await File.WriteAllTextAsync(decoy, decoyScript, cancellationToken);
        await File.WriteAllTextAsync(selectedHost, selectedScript, cancellationToken);
        if (!OperatingSystem.IsWindows())
        {
            const UnixFileMode ExecutableMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
            File.SetUnixFileMode(decoy, ExecutableMode);
            File.SetUnixFileMode(selectedHost, ExecutableMode);
        }

        return selectedHost;
    }

    /// <summary>Finds the host beside the runtime installation when no SDK host environment variable exists.</summary>
    /// <returns>The absolute dotnet executable path.</returns>
    private static string FindDotNetHost()
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var executable = OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";
        return Path.GetFullPath(Path.Combine(runtime, "..", "..", "..", executable));
    }

    /// <summary>Creates an isolated project that runs the repository's actual generation target.</summary>
    /// <param name="root">The isolated fixture directory.</param>
    /// <param name="output">The expected generated source path.</param>
    /// <returns>The project document.</returns>
    private static XDocument CreateGeneratorProject(string root, string output)
    {
        var properties = new XElement(
            PropertyGroupElement,
            new XElement("TargetFramework", "net10.0"),
            new XElement("GenerateWpfApi", "true"),
            new XElement("IntermediateOutputPath", Path.GetDirectoryName(output) + Path.DirectorySeparatorChar),
            new XElement(GeneratorRootProperty, Path.Combine(root, OperatingSystem.IsWindows() ? "generator cache %RPF_TEST_TOKEN%" : "generator cache $RPF_TEST_TOKEN `printf bad`")));
        var import = new XElement("Import", new XAttribute(ProjectElement, Path.Combine(FindRoot(), BuildTargetsFile)));
        return new(new XElement(ProjectElement, properties, import));
    }

    /// <summary>Finds linked source and asset inputs outside the dashboard tree.</summary>
    /// <param name="document">The native WPF project.</param>
    /// <returns>The external source patterns.</returns>
    private static IEnumerable<string> ExternalIncludes(XDocument document)
    {
        foreach (var element in document.Descendants())
        {
            if (element.Name.LocalName is not ("Compile" or "Page" or "None"))
            {
                continue;
            }

            foreach (var include in (element.Attribute("Include")?.Value ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                if (include.StartsWith("../../", StringComparison.Ordinal))
                {
                    yield return include;
                }
            }
        }
    }

    /// <summary>Finds the generated event API build target.</summary>
    /// <param name="document">The repository build targets document.</param>
    /// <returns>The target element, or <see langword="null" /> when it is missing.</returns>
    private static XElement? FindGeneratorTarget(XDocument document)
    {
        foreach (var element in document.Root?.Elements("Target") ?? [])
        {
            if (element.Attribute("Name")?.Value == "RPFGenerateWpfEventApi")
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Finds the repository root containing the RPF solution.</summary>
    /// <returns>The repository root path.</returns>
    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("RPF.slnx was not found.");
    }
}
