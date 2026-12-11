// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Wpf.Compatibility.Tests;

/// <summary>Checks that the host tells trimming and Native AOT analysis that it loads the application by path.</summary>
public sealed class NativeAotAnnotationTests
{
    /// <summary>The full name of the load context that resolves the application closure.</summary>
    private const string LoadContextName = "RPF.Wpf.Compatibility.CompatibilityLoadContext";

    /// <summary>Checks that each public entry point warns callers that trimmed and Native AOT applications cannot use it.</summary>
    /// <param name="name">The entry point name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(WpfCompatibilityHost.Launch))]
    [Arguments(nameof(WpfCompatibilityHost.LaunchAsync))]
    [Arguments(nameof(WpfCompatibilityHost.Run))]
    [Arguments(nameof(WpfCompatibilityHost.RunAsync))]
    public async Task EntryPointsRequireUnreferencedCodeAndAssemblyFiles(string name)
    {
        var method = typeof(WpfCompatibilityHost).GetMethod(name) ?? throw new InvalidOperationException(name);
        await Assert.That(method.GetCustomAttributes(typeof(RequiresUnreferencedCodeAttribute), inherit: false).Length).IsEqualTo(1);
        await Assert.That(method.GetCustomAttributes(typeof(RequiresAssemblyFilesAttribute), inherit: false).Length).IsEqualTo(1);
    }

    /// <summary>Checks that the load context, which overrides a base member that cannot carry the attribute, is annotated as a whole.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadContextRequiresUnreferencedCode()
    {
        var type = typeof(WpfCompatibilityHost).Assembly.GetType(LoadContextName, throwOnError: true)!;
        await Assert.That(type.GetCustomAttributes(typeof(RequiresUnreferencedCodeAttribute), inherit: false).Length).IsEqualTo(1);
    }
}
