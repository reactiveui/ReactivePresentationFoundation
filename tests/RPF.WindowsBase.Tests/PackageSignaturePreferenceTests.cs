// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Configuration;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Tests WPF-compatible package signature preference resolution.</summary>
public sealed class PackageSignaturePreferenceTests
{
    /// <summary>Valid application settings take precedence over the registry.</summary>
    /// <param name="setting">The application setting.</param>
    /// <param name="expected">The expected preference.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("true", true)]
    [Arguments(" False ", false)]
    [Arguments("TRUE", true)]
    public async Task ReadValidAppSettingDoesNotReadRegistry(string setting, bool expected)
    {
        var registryRead = false;
        var result = BaseCompatibilityPreferences.PackageSignaturePreference.Read(() => setting, () =>
        {
            registryRead = true;
            return 1;
        });

        await Assert.That(result).IsEqualTo(expected);
        await Assert.That(registryRead).IsFalse();
    }

    /// <summary>Invalid and absent application settings fall back to the registry.</summary>
    /// <param name="setting">The application setting.</param>
    /// <param name="registryValue">The registry DWORD.</param>
    /// <param name="expected">The expected preference.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null, null, true)]
    [Arguments("", 0, false)]
    [Arguments("1", 1, true)]
    [Arguments("invalid", 2, false)]
    [Arguments(null, -1, false)]
    public async Task ReadInvalidAppSettingUsesRegistryOrDefault(string? setting, int? registryValue, bool expected)
    {
        var result = BaseCompatibilityPreferences.PackageSignaturePreference.Read(() => setting, () => registryValue);
        await Assert.That(result).IsEqualTo(expected);
    }

    /// <summary>Configuration errors leave the registry fallback available.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadConfigurationErrorUsesRegistry()
    {
        var result = BaseCompatibilityPreferences.PackageSignaturePreference.Read(static () => throw new ConfigurationErrorsException(), static () => 0);
        await Assert.That(result).IsFalse();
    }

    /// <summary>Registry failures and absent platform readers retain WPF's true default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadRegistryUnavailableUsesDefault()
    {
        await Assert.That(BaseCompatibilityPreferences.PackageSignaturePreference.Read(static () => null, null)).IsTrue();
        await Assert.That(BaseCompatibilityPreferences.PackageSignaturePreference.Read(static () => null, static () => throw new UnauthorizedAccessException())).IsTrue();
    }
}
