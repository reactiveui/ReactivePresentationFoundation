// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Loader;
using RPF.Wpf.Compatibility;
using Assembly = System.Reflection.Assembly;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks how the compatibility host runs an application from a macOS application bundle, as this test host is one.</summary>
public sealed class MacBundleContextNativeTests
{
    /// <summary>The exit code that the entry method returns.</summary>
    private const int EntryResult = 7;

    /// <summary>The application runs in the default context, so the assembly and its Objective-C types load once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ABundledApplicationRunsInTheDefaultContext()
    {
        await Assert.That(await RunEntryAsync()).IsEqualTo(EntryResult);
    }

    /// <summary>A reference to a newer version, as Microsoft's compiler writes it, reaches the bundled assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ABundledApplicationAcceptsReferencesToAnotherVersion()
    {
        _ = await RunEntryAsync();
        var loaded = Assembly.Load(new System.Reflection.AssemblyName("PresentationFramework, Version=99.0.0.0, PublicKeyToken=31bf3856ad364e35"));

        await Assert.That(ReferenceEquals(loaded, typeof(Window).Assembly)).IsTrue();
        await Assert.That(static () => Assembly.Load(new System.Reflection.AssemblyName("RPF.Missing, Version=1.0.0.0"))).Throws<FileNotFoundException>();
    }

    /// <summary>Starts the entry method through the host, as the generated entry point of an application does.</summary>
    /// <returns>The exit code.</returns>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The test host keeps every assembly whole.")]
    private static Task<int> RunEntryAsync()
    {
        var type = typeof(MacBundleContextNativeTests);
        return WpfCompatibilityHost.RunAsync(type.Assembly.Location, type.FullName!, nameof(Enter));
    }

    /// <summary>Stands for the entry method of an application.</summary>
    /// <returns>The expected exit code in the default context, and 0 in any other.</returns>
    private static int Enter() =>
        ReferenceEquals(AssemblyLoadContext.GetLoadContext(typeof(MacBundleContextNativeTests).Assembly), AssemblyLoadContext.Default) ? EntryResult : 0;
}
