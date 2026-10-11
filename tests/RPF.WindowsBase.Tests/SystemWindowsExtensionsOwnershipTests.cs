// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xaml;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the actual consumer runtime closure for the implementation owned by System.Xaml.</summary>
public sealed class SystemWindowsExtensionsOwnershipTests
{
    /// <summary>The reviewed .NET 10 implementation also used by .NET 11.</summary>
    private const string ApprovedHash = "54163AEF0B78412550C50FFE0826E53B6F39DD3CC718D1EB9D16B73C27FD75F9";

    /// <summary>The copied root asset must work on every operating system, independently of RID selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConsumerCopiesApprovedImplementation()
    {
        await using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "System.Windows.Extensions.dll"));
        await Assert.That(Convert.ToHexString(await SHA256.HashDataAsync(file))).IsEqualTo(ApprovedHash);
    }

    /// <summary>The loaded implementation must expose the portable access-level behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadedImplementationPreservesAccessLevelBehavior()
    {
        var accessType = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel")!.PropertyType;
        await using var file = File.OpenRead(accessType.Assembly.Location);
        await Assert.That(Convert.ToHexString(await SHA256.HashDataAsync(file))).IsEqualTo(ApprovedHash);
        var assembly = typeof(PackageDigitalSignatureManager).Assembly;
        var access = accessType.GetMethod("AssemblyAccessTo", [typeof(Assembly)])!.Invoke(null, [assembly]);
        var name = (AssemblyName)accessType.GetProperty("AssemblyAccessToAssemblyName")!.GetValue(access)!;
        await Assert.That(name.FullName).IsEqualTo(assembly.FullName);
    }

    /// <summary>The consumer dependency manifest must not reintroduce the competing official package.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConsumerHasNoCompetingExtensionsPackage()
    {
        var dependencyPath = Path.ChangeExtension(typeof(SystemWindowsExtensionsOwnershipTests).Assembly.Location, ".deps.json");
        using var dependencies = JsonDocument.Parse(await File.ReadAllTextAsync(dependencyPath));
        var competingProviders = new List<string>();
        foreach (var library in dependencies.RootElement.GetProperty("libraries").EnumerateObject())
        {
            if (library.Name.StartsWith("System.Windows.Extensions/", StringComparison.Ordinal)
                && library.Value.GetProperty("type").GetString() == "package")
            {
                competingProviders.Add(library.Name);
            }
        }

        await Assert.That(competingProviders).IsEmpty();
    }
}
