// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Distribution = RPF.Tools.ServoDistribution;

namespace RPF.Browser.Servo.Tests;

/// <summary>Tests manifest-driven staging of Servo distributions.</summary>
public sealed class ServoDistributionTests : IDisposable
{
    /// <summary>The configured RID.</summary>
    private const string Rid = "win-x64";

    /// <summary>The engine fixture name.</summary>
    private const string Engine = "servo_capi.dll";

    /// <summary>The engine fixture content.</summary>
    private const string EngineContent = "engine fixture contents";

    /// <summary>The nested plugin path.</summary>
    private const string Plugin = "lib/gstreamer-1.0/codec.dll";

    /// <summary>The destination directory name.</summary>
    private const string Output = "distribution";

    /// <summary>The staged asset directory name.</summary>
    private const string Assets = "assets";

    /// <summary>The isolated test directory.</summary>
    private readonly string _root = CreateRoot();

    /// <summary>Stages the exact inventory and emits the SDK tree item.</summary>
    /// <param name="rid">The target runtime identifier.</param>
    /// <param name="engine">The engine filename for the target.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("win-x64", "servo_capi.dll")]
    [Arguments("linux-x64", "libservo_capi.so")]
    [Arguments("linux-arm64", "libservo_capi.so")]
    public async Task StageCopiesReviewedLayoutAndWritesSdkImport(string rid, string engine)
    {
        var output = Path.Combine(_root, Output);
        var manifest = PrepareInput(EngineContent, engine);
        Distribution.Stage(rid, _root, manifest, output);

        var import = XDocument.Load(Path.Combine(output, "ServoDistribution.props"));
        var root = await Assert.That(import.Root).IsNotNull();
        var tree = root.Element("ItemGroup")!.Element("RPFOptionalNativeTreeFile")!;
        await Assert.That(root.Element("PropertyGroup")!.Attribute(nameof(Condition))!.Value).IsEqualTo($"'$(RuntimeIdentifier)' == '{rid}'");
        await Assert.That(root.Element("Target")!.Attribute(nameof(Condition))!.Value).Contains($"'$(RuntimeIdentifier)' != '{rid}'");
        await Assert.That(tree.Element("DestinationPath")!.Value).IsEqualTo(Plugin);
        await Assert.That(tree.Attribute("Include")!.Value).IsEqualTo($"$(MSBuildThisFileDirectory)assets/{rid}/{Plugin}");
        await Assert.That(File.Exists(Path.Combine(output, Assets, rid, engine))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(output, Assets, rid, Plugin))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(output, "notices", "PROVENANCE.md"))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(output, Assets, Rid, "unreviewed.dll"))).IsFalse();
    }

    /// <summary>Rejects a modified input and leaves no distribution directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StageRejectsDigestMismatch()
    {
        var output = Path.Combine(_root, Output);
        var manifest = PrepareInput("modified contents");

        await Assert.That(() => Distribution.Stage(Rid, _root, manifest, output)).Throws<InvalidDataException>();
        await Assert.That(Directory.Exists(output)).IsFalse();
    }

    /// <summary>Retains an executable Linux helper's mode in an ARM64 distribution.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StagePreservesLinuxExecutablePermissions()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix file modes require a Unix host.");
            return;
        }

        const string LinuxEngine = "libservo_capi.so";
        const string LinuxRid = "linux-arm64";
        const string Scanner = "libexec/gstreamer-1.0/gst-plugin-scanner";
        const string ScannerContent = "scanner fixture contents";
        var manifest = PrepareInput(EngineContent, LinuxEngine);
        var source = Path.Combine(_root, Scanner);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(source)!);
        await File.WriteAllTextAsync(source, ScannerContent);
        await File.AppendAllLinesAsync(manifest, [Entry(ScannerContent, Scanner)]);
        File.SetUnixFileMode(source, File.GetUnixFileMode(source) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute);
        var output = Path.Combine(_root, Output);

        Distribution.Stage(LinuxRid, _root, manifest, output);
        var mode = File.GetUnixFileMode(Path.Combine(output, Assets, LinuxRid, Scanner));

        const UnixFileMode Expected = UnixFileMode.UserExecute | UnixFileMode.GroupExecute;
        await Assert.That(mode & Expected).IsEqualTo(Expected);
    }

    /// <summary>Rejects unsafe or conflicting destination paths.</summary>
    /// <param name="path">The invalid path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("../outside.dll")]
    [Arguments("lib/gstreamer-1.0/Codec.dll")]
    [Arguments("LIB/extra.dll")]
    [Arguments("lib/gstreamer-1.0")]
    [Arguments("licenses/optional-native")]
    [Arguments("lib/NUL.dll")]
    public async Task StageRejectsUnsafeInventoryPath(string path)
    {
        var output = Path.Combine(_root, Output);
        var manifest = PrepareInput(EngineContent);
        await File.AppendAllLinesAsync(manifest, [Entry(EngineContent, path)]);

        await Assert.That(() => Distribution.Stage(Rid, _root, manifest, output)).Throws<InvalidDataException>();
        await Assert.That(Directory.Exists(output)).IsFalse();
    }

    /// <inheritdoc/>
    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>Creates the fixture directory under a path without links.</summary>
    /// <returns>The absolute directory.</returns>
    private static string CreateRoot()
    {
        // macOS reports its temporary directory through the /var link, which staging rejects.
        var root = Directory.CreateTempSubdirectory("servo-distribution-").FullName;
        return OperatingSystem.IsMacOS() && root.StartsWith("/var/", StringComparison.Ordinal) ? $"/private{root}" : root;
    }

    /// <summary>Formats a fixture as an inventory row.</summary>
    /// <param name="content">The file contents.</param>
    /// <param name="path">The relative file path.</param>
    /// <returns>The digest and path in inventory format.</returns>
    private static string Entry(string content, string path) => $"{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)))}\t{path}";

    /// <summary>Creates the fixture sources and the corresponding inventory.</summary>
    /// <param name="engineContent">The engine fixture contents.</param>
    /// <param name="engine">The target engine filename.</param>
    /// <returns>The path to the fixture inventory.</returns>
    private string PrepareInput(string engineContent, string engine = Engine)
    {
        const string Provenance = "notices/PROVENANCE.md";
        const string Licenses = "notices/LICENSES.md";
        const string NoticeContent = "review evidence";
        const string PluginContent = "plugin fixture contents";

        _ = Directory.CreateDirectory(Path.Combine(_root, "notices"));
        _ = Directory.CreateDirectory(Path.Combine(_root, "lib", "gstreamer-1.0"));
        File.WriteAllText(Path.Combine(_root, engine), engineContent);
        File.WriteAllText(Path.Combine(_root, Plugin), PluginContent);
        File.WriteAllText(Path.Combine(_root, Provenance), NoticeContent);
        File.WriteAllText(Path.Combine(_root, Licenses), NoticeContent);
        File.WriteAllText(Path.Combine(_root, "unreviewed.dll"), "excluded file");

        var path = Path.Combine(_root, "inventory.tsv");
        File.WriteAllLines(path, [Entry(EngineContent, engine), Entry(PluginContent, Plugin), Entry(NoticeContent, Provenance), Entry(NoticeContent, Licenses)]);
        return path;
    }
}
