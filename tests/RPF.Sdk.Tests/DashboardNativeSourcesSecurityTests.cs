// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks that linked dashboard inputs stay inside their source and destination workspaces.</summary>
public sealed class DashboardNativeSourcesSecurityTests
{
    /// <summary>The source sample directory name.</summary>
    private const string Samples = "samples";

    /// <summary>The tests sibling directory name.</summary>
    private const string Tests = "tests";

    /// <summary>Shared test fixtures.</summary>
    private const string Shared = "Shared";

    /// <summary>The destination baseline directory name.</summary>
    private const string Baseline = "baseline";

    /// <summary>The linked source directory name.</summary>
    private const string Linked = "Linked";

    /// <summary>The ordinary linked source filename.</summary>
    private const string GoodSource = "Good.cs";

    /// <summary>The linked source filename used by symbolic-link cases.</summary>
    private const string LinkedSource = "Link.cs";

    /// <summary>The content an attack tries to copy.</summary>
    private const string Attack = "ATTACK";

    /// <summary>The content an attack must not replace.</summary>
    private const string Keep = "KEEP";

    /// <summary>A minimal valid MSBuild project.</summary>
    private const string EmptyProject = "<Project />";

    /// <summary>A linked source cannot read outside the repository or overwrite outside the baseline workspace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentTraversalCannotEscapeWorkspaces()
    {
        var fixture = await CreateFixtureAsync("../../../../outside/payload.txt");
        var outsideSource = Path.Combine(fixture.Scratch, "outside", "payload.txt");
        var outsideDestination = Path.Combine(fixture.Scratch, Baseline, "outside", "payload.txt");
        try
        {
            await PutAsync(outsideSource, Attack);
            await PutAsync(outsideDestination, Keep);

            _ = await Assert.That(() => RPF.BuildTools.DashboardNativeSources.Copy(fixture.Repository, fixture.Baseline)).ThrowsExactly<InvalidDataException>();
            await Assert.That(await File.ReadAllTextAsync(outsideDestination)).IsEqualTo(Keep);
        }
        finally
        {
            Directory.Delete(fixture.Scratch, recursive: true);
        }
    }

    /// <summary>A linked source file cannot be a symbolic link to a file outside the repository.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceFileLinkCannotReadOutsideRepository()
    {
        var fixture = await CreateFixtureAsync("../../Linked/Link.cs");
        var secret = Path.Combine(fixture.Scratch, "secret.txt");
        var link = Path.Combine(fixture.Repository, Samples, Linked, LinkedSource);
        try
        {
            await PutAsync(secret, "SECRET");
            _ = Directory.CreateDirectory(Path.GetDirectoryName(link)!);
            CreateLinkOrSkip(File.CreateSymbolicLink, link, secret);

            _ = await Assert.That(() => RPF.BuildTools.DashboardNativeSources.Copy(fixture.Repository, fixture.Baseline)).ThrowsExactly<InvalidDataException>();
            await Assert.That(File.Exists(Path.Combine(fixture.Baseline, Linked, LinkedSource))).IsFalse();
        }
        finally
        {
            File.Delete(link);
            Directory.Delete(fixture.Scratch, recursive: true);
        }
    }

    /// <summary>A linked source directory cannot redirect enumeration outside the repository.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceDirectoryLinkCannotReadOutsideRepository()
    {
        var fixture = await CreateFixtureAsync("../../Linked/Link.cs");
        var outside = Path.Combine(fixture.Scratch, "outside-source-directory");
        var link = Path.Combine(fixture.Repository, Samples, Linked);
        try
        {
            await PutAsync(Path.Combine(outside, LinkedSource), "SECRET");
            CreateLinkOrSkip(Directory.CreateSymbolicLink, link, outside);

            _ = await Assert.That(() => RPF.BuildTools.DashboardNativeSources.Copy(fixture.Repository, fixture.Baseline)).ThrowsExactly<InvalidDataException>();
            await Assert.That(File.Exists(Path.Combine(fixture.Baseline, Linked, LinkedSource))).IsFalse();
        }
        finally
        {
            if (Directory.Exists(link))
            {
                Directory.Delete(link);
            }

            Directory.Delete(fixture.Scratch, recursive: true);
        }
    }

    /// <summary>A preexisting destination file link cannot redirect an overwrite outside the baseline workspace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DestinationFileLinkCannotOverwriteOutsideWorkspace()
    {
        var fixture = await CreateFixtureAsync("../../Linked/Good.cs");
        var source = Path.Combine(fixture.Repository, Samples, Linked, GoodSource);
        var outside = Path.Combine(fixture.Scratch, "outside-write.txt");
        var link = Path.Combine(fixture.Baseline, Linked, GoodSource);
        try
        {
            await PutAsync(source, Attack);
            await PutAsync(outside, Keep);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(link)!);
            CreateLinkOrSkip(File.CreateSymbolicLink, link, outside);

            _ = await Assert.That(() => RPF.BuildTools.DashboardNativeSources.Copy(fixture.Repository, fixture.Baseline)).ThrowsExactly<InvalidDataException>();
            await Assert.That(await File.ReadAllTextAsync(outside)).IsEqualTo(Keep);
        }
        finally
        {
            File.Delete(link);
            Directory.Delete(fixture.Scratch, recursive: true);
        }
    }

    /// <summary>A destination directory link cannot redirect copies outside the baseline workspace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DestinationDirectoryLinkCannotOverwriteOutsideWorkspace()
    {
        var fixture = await CreateFixtureAsync("../../Linked/Good.cs");
        var source = Path.Combine(fixture.Repository, Samples, Linked, GoodSource);
        var outside = Path.Combine(fixture.Scratch, "outside-directory");
        var link = Path.Combine(fixture.Baseline, Linked);
        try
        {
            await PutAsync(source, Attack);
            await PutAsync(Path.Combine(outside, GoodSource), Keep);
            _ = Directory.CreateDirectory(fixture.Baseline);
            CreateLinkOrSkip(Directory.CreateSymbolicLink, link, outside);

            _ = await Assert.That(() => RPF.BuildTools.DashboardNativeSources.Copy(fixture.Repository, fixture.Baseline)).ThrowsExactly<InvalidDataException>();
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(outside, GoodSource))).IsEqualTo(Keep);
        }
        finally
        {
            if (Directory.Exists(link))
            {
                Directory.Delete(link);
            }

            Directory.Delete(fixture.Scratch, recursive: true);
        }
    }

    /// <summary>The dashboard can use shared test fixtures as linked inputs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedTestFixtureIsCopiedInsideWorkspace()
    {
        var fixture = await CreateFixtureAsync("../../../tests/Shared/Linked/Allowed.cs");
        try
        {
            await PutAsync(Path.Combine(fixture.Repository, Tests, Shared, Linked, "Allowed.cs"), "VALID");

            RPF.BuildTools.DashboardNativeSources.Copy(fixture.Repository, fixture.Baseline);

            var copy = Path.Combine(fixture.Scratch, Baseline, "dashboard", Tests, Shared, Linked, "Allowed.cs");
            await Assert.That(await File.ReadAllTextAsync(copy)).IsEqualTo("VALID");
        }
        finally
        {
            Directory.Delete(fixture.Scratch, recursive: true);
        }
    }

    /// <summary>Creates a complete synthetic repository for the native dashboard copy helper.</summary>
    /// <param name="include">The linked project source to copy.</param>
    /// <returns>The isolated fixture paths.</returns>
    private static async Task<(string Scratch, string Repository, string Baseline)> CreateFixtureAsync(string include)
    {
        var scratch = Directory.CreateTempSubdirectory("rpf-native-copy-security-").FullName;
        var repository = Path.Combine(scratch, "source");
        var baseline = Path.Combine(scratch, Baseline, "dashboard", Samples);
        var project = Path.Combine(repository, Samples, "OperationsDashboard", "OperationsDashboard.App", "OperationsDashboard.App.csproj.before");
        await PutAsync(project, $"<Project><ItemGroup><Compile Include=\"{include}\" /></ItemGroup></Project>");
        await PutAsync(Path.Combine(repository, Samples, "CompatibilityControls", "CompatibilityControls.csproj.before"), EmptyProject);
        await PutAsync(Path.Combine(repository, Samples, "CompatibilityControls", "Themes", "Colors.xaml"), "<ResourceDictionary />");
        await PutAsync(Path.Combine(repository, Samples, "Directory.Build.props"), EmptyProject);
        await PutAsync(Path.Combine(repository, Tests, "BitmapSignedComponentResources", "BitmapSignedComponentResources.csproj"), EmptyProject);
        await PutAsync(Path.Combine(repository, Tests, "BitmapSignedComponentResources", "SignedBitmapMarker.cs"), "// marker");
        await PutAsync(Path.Combine(repository, Tests, Shared, "Imaging", "ApplicationBitmap.g.resources"), "marker");
        await PutAsync(Path.Combine(repository, "build", "keys", "microsoft-wpf-public.snk"), "marker");
        return (scratch, repository, baseline);
    }

    /// <summary>Writes one fixture file after creating its parent directory.</summary>
    /// <param name="path">The fixture path.</param>
    /// <param name="content">The fixture content.</param>
    /// <returns>The asynchronous write.</returns>
    private static async Task PutAsync(string path, string content)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, content);
    }

    /// <summary>Creates a symbolic link, skipping the test where Windows withholds the privilege.</summary>
    /// <param name="create">Creates the link.</param>
    /// <param name="link">The link path.</param>
    /// <param name="target">The link target.</param>
    private static void CreateLinkOrSkip(Func<string, string, FileSystemInfo> create, string link, string target)
    {
        try
        {
            _ = create(link, target);
        }
        catch (IOException) when (OperatingSystem.IsWindows())
        {
            Skip.Test("Creating symbolic links needs the Windows symlink privilege.");
        }
    }
}
