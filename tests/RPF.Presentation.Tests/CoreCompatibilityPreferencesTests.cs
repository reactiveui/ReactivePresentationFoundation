// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the public contract of <see cref="CoreCompatibilityPreferences"/>, including sealing.</summary>
public sealed class CoreCompatibilityPreferencesTests
{
    /// <summary>Verifies defaults, writes and sealing in WPF order.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task DefaultsWritesAndSealingFollowWpfOrder()
    {
        await Assert.That(CoreCompatibilityPreferences.IsAltKeyRequiredInAccessKeyDefaultScope).IsFalse();
        await Assert.That(CoreCompatibilityPreferences.EnableMultiMonitorDisplayClipping).IsNull();

        CoreCompatibilityPreferences.IsAltKeyRequiredInAccessKeyDefaultScope = true;
        CoreCompatibilityPreferences.EnableMultiMonitorDisplayClipping = false;

        await Assert.That(CoreCompatibilityPreferences.IsAltKeyRequiredInAccessKeyDefaultScope).IsTrue();
        await Assert.That(CoreCompatibilityPreferences.EnableMultiMonitorDisplayClipping).IsFalse();

        // The framework seals the preferences when it reads them internally.
        var readAltKey = typeof(CoreCompatibilityPreferences).GetMethod(
            "GetIsAltKeyRequiredInAccessKeyDefaultScope",
            BindingFlags.NonPublic | BindingFlags.Static);
        var readClipping = typeof(CoreCompatibilityPreferences).GetMethod(
            "GetEnableMultiMonitorDisplayClipping",
            BindingFlags.NonPublic | BindingFlags.Static);

        await Assert.That(readAltKey).IsNotNull();
        await Assert.That(readClipping).IsNotNull();
        await Assert.That((bool)readAltKey!.Invoke(null, null)!).IsTrue();
        await Assert.That((bool?)readClipping!.Invoke(null, null)).IsFalse();

        var altKeyException = await Assert.That(static () => CoreCompatibilityPreferences.IsAltKeyRequiredInAccessKeyDefaultScope = false).ThrowsExactly<InvalidOperationException>();
        await Assert.That(altKeyException!.Message).IsEqualTo("The property 'IsAltKeyRequiredInAccessKeyDefaultScope' cannot be changed. The 'CoreCompatibilityPreferences' class has been sealed.");

        var clippingException = await Assert.That(static () => CoreCompatibilityPreferences.EnableMultiMonitorDisplayClipping = null).ThrowsExactly<InvalidOperationException>();
        await Assert.That(clippingException!.Message).IsEqualTo("The property 'DisableMultimonDisplayClipping' cannot be changed. The 'CoreCompatibilityPreferences' class has been sealed.");
    }
}
