// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks validation of captured X11 parent identities.</summary>
public sealed class GtkX11ParentTests
{
    /// <summary>Invalid identities are rejected before accessing GTK.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapturedIdentityMustHaveValidWidgetWindowAndDisplay()
    {
        var parent = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.GtkX11Parent", throwOnError: true)!;
        var method = parent.GetMethod("Apply", BindingFlags.Static | BindingFlags.NonPublic, [typeof(nint), typeof(ulong), typeof(string)])!;
        var apply = method.CreateDelegate<Action<nint, ulong, string?>>();

        await Assert.That(() => apply(0, 1, ":0")).Throws<InvalidOperationException>();
        await Assert.That(() => apply(1, 0, ":0")).Throws<InvalidOperationException>();
        await Assert.That(() => apply(1, (ulong)uint.MaxValue + 1, ":0")).Throws<InvalidOperationException>();
        await Assert.That(() => apply(1, 1, null)).Throws<InvalidOperationException>();
        await Assert.That(() => apply(1, 1, string.Empty)).Throws<InvalidOperationException>();
        await Assert.That(() => apply(1, 1, ":0\0other")).Throws<InvalidOperationException>();
    }

    /// <summary>A valid identity reaches the platform check without a host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapturedIdentityReachesPlatformCheck()
    {
        if (OperatingSystem.IsLinux())
        {
            Skip.Test("A valid identity requires a real GTK widget on Linux.");
            return;
        }

        var parent = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.GtkX11Parent", throwOnError: true)!;
        var method = parent.GetMethod("Apply", BindingFlags.Static | BindingFlags.NonPublic, [typeof(nint), typeof(ulong), typeof(string)])!;
        var apply = method.CreateDelegate<Action<nint, ulong, string?>>();
        await Assert.That(() => apply(1, uint.MaxValue, ":0")).Throws<PlatformNotSupportedException>();
    }
}
