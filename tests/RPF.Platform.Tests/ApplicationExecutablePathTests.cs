// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks how the host finds the apphost whose icon a DLL-based application shows.</summary>
public sealed class ApplicationExecutablePathTests
{
    /// <summary>The extension of the apphost.</summary>
    private const string ExecutableExtension = ".exe";

    /// <summary>The apphost is named after the assembly and sits in the application directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExecutableIsNamedAfterTheAssemblyInTheApplicationDirectory()
    {
        var assembly = typeof(ApplicationExecutablePathTests).Assembly;

        var path = PlatformWpfWindow.GetApplicationExecutablePath(assembly);

        await Assert.That(path).IsEqualTo(Path.Combine(AppContext.BaseDirectory, $"{assembly.GetName().Name}{ExecutableExtension}"));
        await Assert.That(Path.GetFileName(path)).IsEqualTo($"RPF.Platform.Tests{ExecutableExtension}");
    }
}
