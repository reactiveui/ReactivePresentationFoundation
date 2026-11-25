// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks repository-wide build infrastructure contracts.</summary>
public sealed class BuildInfrastructureTests
{
    /// <summary>The shared build target filename.</summary>
    private const string BuildTargetsFile = "Directory.Build.targets";

    /// <summary>The MSBuild property group element name.</summary>
    private const string PropertyGroupElement = "PropertyGroup";

    /// <summary>The unwanted host's PATH directory.</summary>
    private const string DecoyDirectory = "decoy";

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
        await Assert.That(command).Contains("$(RPFGeneratedWpfEventApi)");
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
        var generatorRoot = propertyGroup?.Element("RPFWpfGeneratorRoot")?.Value ?? string.Empty;
        var generatorDirectory = propertyGroup?.Element("RPFWpfGeneratorDirectory")?.Value ?? string.Empty;

        await Assert.That(generatorRoot).Contains("artifacts/generators");
        await Assert.That(generatorDirectory).StartsWith("$(RPFWpfGeneratorRoot)/");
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
            var output = Path.Combine(root, "generated", "WpfEventApi.g.cs");
            var project = Path.Combine(root, "RPF.System.Xaml.proj");
            var document = CreateGeneratorProject(root, output);
            await File.WriteAllTextAsync(project, document.ToString(), cancellationToken);
            using var process = CreateGeneratorProcess(root, project, selectedHost, fallback);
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
                await Assert.That(File.Exists(Path.Combine(root, "selected-host-invoked"))).IsTrue();
                await Assert.That(await File.ReadAllTextAsync(output, cancellationToken)).Contains("// <auto-generated/>");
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

    /// <summary>Ensures template source mapping follows an arbitrarily relocated generated output.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventApiGeneratorResolvesRelocatedTemplatePath()
    {
        var root = FindRoot();
        var generator = await File.ReadAllTextAsync(Path.Combine(root, "tools", "GenerateWpfEventApi.cs"));
        var template = await File.ReadAllTextAsync(Path.Combine(root, "schema", "browser-core-api.cs.template"));

        await Assert.That(generator).Contains("Path.GetRelativePath(Path.GetDirectoryName(destination)!, templatePath)");
        await Assert.That(generator).Contains("Replace(TemplatePathToken, templateSourcePath, StringComparison.Ordinal)");
        await Assert.That(template).Contains("#line 53 \"{{RPF_TEMPLATE_PATH}}\"");
        await Assert.That(template).DoesNotContain("../../../../../schema/browser-core-api.cs.template");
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
        process.StartInfo.Environment["RPF_TEST_HOST_MARKER"] = Path.Combine(root, "selected-host-invoked");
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
            new XElement("RPFWpfGeneratorRoot", Path.Combine(root, "generator cache")));
        var import = new XElement("Import", new XAttribute("Project", Path.Combine(FindRoot(), BuildTargetsFile)));
        return new(new XElement("Project", properties, import));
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
