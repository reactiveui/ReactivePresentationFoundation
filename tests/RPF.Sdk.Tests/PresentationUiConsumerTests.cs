// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Exercises PresentationUI through a clean external NuGet consumer.</summary>
[NotInParallel]
public sealed class PresentationUiConsumerTests
{
    /// <summary>The maximum duration of each consumer command.</summary>
    private const int TimeoutMinutes = 10;

    /// <summary>The complete release package count.</summary>
    private const int PackageCount = 40;

    /// <summary>The external consumer project filename.</summary>
    private const string ConsumerProject = "Consumer.csproj";

    /// <summary>The independent TUnit consumer, using only public package APIs.</summary>
    private const string ConsumerSource = """
        using System.Windows;
        using System.Windows.Controls;
        using System.Windows.Documents;
        using TUnit.Core;
        using TUnit.Assertions;
        using TUnit.Assertions.Extensions;
        public sealed class ConsumerTests
        {
            [Test]
            public async Task PresentationUiIdentityAndResource()
            {
                var identity = typeof(PresentationUIStyleResources).Assembly.GetName();
                await Assert.That(identity.Name).IsEqualTo("PresentationUI");
                await Assert.That(Convert.ToHexString(identity.GetPublicKeyToken()!)).IsEqualTo("B77A5C561934E089");
                var style = new FrameworkElement().TryFindResource(new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIFlowDocumentReader")) as Style;
                await Assert.That(style?.TargetType).IsEqualTo(typeof(FlowDocumentReader));
            }
        }
        """;

    /// <summary>Restores, compiles and executes the real packaged resource lookup.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExternalConsumerResolvesCanonicalIdentityAndFlowDocumentReaderStyle(CancellationToken cancellationToken)
    {
        var feed = Environment.GetEnvironmentVariable("RPF_INSPECTION_FEED");
        if (string.IsNullOrWhiteSpace(feed))
        {
            Skip.Test("Set RPF_INSPECTION_FEED to a complete 40-package release feed.");
            return;
        }

        feed = Path.GetFullPath(feed);
        var packages = Directory.GetFiles(feed, "*.nupkg");
        await Assert.That(packages.Length).IsEqualTo(PackageCount);
        var candidates = Directory.GetFiles(feed, "RPF.PresentationUI.*.nupkg");
        await Assert.That(candidates.Length).IsEqualTo(1);
        await using var archive = await ZipFile.OpenReadAsync(candidates[0], cancellationToken);
        var manifest = FindManifest(archive);
        await using var stream = await manifest.OpenAsync(cancellationToken);
        var document = XDocument.Load(stream);
        var root = document.Root ?? throw new InvalidDataException("Package specification has no root.");
        var metadata = root.Element(root.Name.Namespace + "metadata") ?? throw new InvalidDataException("Package metadata is missing.");
        var version = metadata.Element(root.Name.Namespace + "version")?.Value ?? throw new InvalidDataException("Package version is missing.");
        var fixture = Directory.CreateTempSubdirectory("rpf-presentation-ui-consumer-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(fixture.FullName, ConsumerProject), CreateProject(version), cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(fixture.FullName, "ConsumerTests.cs"), ConsumerSource, cancellationToken);
            var sources = new XElement(
                "packageSources",
                new XElement("clear"),
                new XElement("add", new XAttribute("key", "release"), new XAttribute("value", feed)),
                new XElement("add", new XAttribute("key", "nuget.org"), new XAttribute("value", "https://api.nuget.org/v3/index.json")));
            var config = new XDocument(new XElement("configuration", sources));
            await File.WriteAllTextAsync(Path.Combine(fixture.FullName, "NuGet.Config"), config.ToString(), cancellationToken);
            await Run(fixture.FullName, ["restore", ConsumerProject, "--configfile", "NuGet.Config", "--disable-parallel"], cancellationToken);
            await Run(fixture.FullName, ["build", ConsumerProject, "--no-restore", "--disable-build-servers", "-c", "Release"], cancellationToken);
            await Run(
                fixture.FullName,
                [Path.Combine(fixture.FullName, "bin", "Release", "net11.0", "Consumer.dll"), "--minimum-expected-tests", "1", "--zero-tests-policy", "strict"],
                cancellationToken);
        }
        finally
        {
            fixture.Delete(recursive: true);
        }
    }

    /// <summary>Finds the package specification within the archive.</summary>
    /// <param name="archive">The PresentationUI package.</param>
    /// <returns>The specification entry.</returns>
    private static ZipArchiveEntry FindManifest(ZipArchive archive)
    {
        foreach (var entry in archive.Entries)
        {
            if (entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal))
            {
                return entry;
            }
        }

        throw new InvalidDataException("Package specification is missing.");
    }

    /// <summary>Creates an external project with the framework facade removed from references.</summary>
    /// <param name="version">The version read from the actual package manifest.</param>
    /// <returns>The consumer project XML.</returns>
    private static string CreateProject(string version) => $$"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net11.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup>
          <ItemGroup>
            <PackageReference Include="TUnit" Version="1.85.0" />
            <PackageReference Include="RPF.PresentationFramework" Version="{{System.Security.SecurityElement.Escape(version)}}" />
          </ItemGroup>
          <Target Name="RemoveWindowsBaseFacade" BeforeTargets="ResolveAssemblyReferences"
                  DependsOnTargets="ResolveTargetingPackAssets;ResolveLockFileReferences">
            <ItemGroup>
              <Reference Remove="@(Reference)"
                         Condition="'%(Reference.Filename)' == 'WindowsBase' And $([System.String]::Copy('%(Reference.RootDir)%(Reference.Directory)').Contains('microsoft.netcore.app.ref'))" />
            </ItemGroup>
          </Target>
        </Project>
        """;

    /// <summary>Runs a bounded command with isolated caches and signal-aware completion.</summary>
    /// <param name="fixture">The owned external working directory.</param>
    /// <param name="arguments">The dotnet arguments.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task Run(string fixture, string[] arguments, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = fixture,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["NUGET_PACKAGES"] = Path.Combine(fixture, "packages");
        start.Environment["NUGET_HTTP_CACHE_PATH"] = Path.Combine(fixture, "http-cache");
        start.Environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1";
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Consumer process could not start.");
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(TimeoutMinutes));
        try
        {
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(timeout.Token);
            var diagnostics = await stdout + await stderr;
            await Assert.That(status.Canceled).IsFalse().Because(diagnostics);
            await Assert.That(status.Signal).IsNull().Because(diagnostics);
            await Assert.That(status.ExitCode).IsEqualTo(0).Because(diagnostics);
#else
            await process.WaitForExitAsync(timeout.Token);
            var diagnostics = await stdout + await stderr;
            await Assert.That(process.ExitCode).IsEqualTo(0).Because(diagnostics);
#endif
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
}
