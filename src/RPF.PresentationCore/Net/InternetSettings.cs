// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Holds the provider of the operating system's Internet settings that the framework's web requests use.</summary>
public static class InternetSettings
{
    /// <summary>The registered provider.</summary>
    private static IInternetSettingsProvider? _provider;

    /// <summary>Gets or sets the provider of the user agent, the cookies and the security zones, or null to use the managed defaults.</summary>
    public static IInternetSettingsProvider? Provider
    {
        get => Volatile.Read(ref _provider);
        set => Volatile.Write(ref _provider, value);
    }
}
