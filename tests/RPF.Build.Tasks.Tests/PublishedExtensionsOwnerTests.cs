// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Build.Utilities;
using RPF.System.Xaml.Build;
using Task = System.Threading.Tasks.Task;

namespace RPF.Build.Tasks.Tests;

/// <summary>Checks where a published application may keep System.Windows.Extensions.</summary>
public sealed class PublishedExtensionsOwnerTests
{
    /// <summary>The assembly that only RPF.System.Xaml may supply.</summary>
    private const string ExtensionsFile = "System.Windows.Extensions.dll";

    /// <summary>The path of the assembly beside the publish directory of a macOS application.</summary>
    private const string BundlePath = "../App.app/Contents/MonoBundle/System.Windows.Extensions.dll";

    /// <summary>The assembly lies beside the application, or inside the bundle of a macOS application.</summary>
    /// <param name="framework">The target framework.</param>
    /// <param name="relativePath">The published path.</param>
    /// <param name="accepted">Whether the check accepts the path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("net11.0", ExtensionsFile, true)]
    [Arguments("net11.0-macos", ExtensionsFile, true)]
    [Arguments("net11.0-macos", BundlePath, true)]
    [Arguments("net11.0", BundlePath, false)]
    [Arguments("net11.0-macos", "../App.app/Contents/Resources/System.Windows.Extensions.dll", false)]
    public async Task PublishAcceptsTheApplicationDirectoryOnly(string framework, string relativePath, bool accepted)
    {
        var directory = Directory.CreateTempSubdirectory("rpf-published-owner-");
        try
        {
            const string asset = $"lib/net11.0/{ExtensionsFile}";
            var provider = Path.Combine(directory.FullName, "rpf.system.xaml", "1.0.0", asset);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(provider)!);
            File.Copy(Path.Combine(AppContext.BaseDirectory, ExtensionsFile), provider);
            var assets = Path.Combine(directory.FullName, "project.assets.json");
            await File.WriteAllTextAsync(assets, $$"""
                {
                  "targets": { "{{framework}}": { "RPF.System.Xaml/1.0.0": { "compile": { "{{asset}}": {} }, "runtime": { "{{asset}}": {} } } } },
                  "libraries": { "RPF.System.Xaml/1.0.0": { "type": "package", "path": "rpf.system.xaml/1.0.0" } },
                  "packageFolders": { "{{directory.FullName.Replace('\\', '/')}}": {} }
                }
                """);
            var engine = new ProjectRuntimeIdentityTestSupport.RecordingBuildEngine();
            var published = new TaskItem(provider, new Dictionary<string, string> { ["RelativePath"] = relativePath });
            var task = new ValidateExtensionsOwner
            {
                BuildEngine = engine,
                AssetsFile = assets,
                TargetFramework = framework,
                Backend = "Portable",
                Phase = "Publish",
                Files = [published],
            };
            await Assert.That(task.Execute()).IsEqualTo(accepted).Because(engine.FirstError);
            await Assert.That(engine.FirstError.Contains("must be app-local", StringComparison.Ordinal)).IsEqualTo(!accepted);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
