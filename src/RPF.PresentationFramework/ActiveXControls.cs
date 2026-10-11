// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Holds the provider that creates the ActiveX controls of <see cref="System.Windows.Interop.ActiveXHost"/>. This type is an RPF addition to WPF.</summary>
public static class ActiveXControls
{
    /// <summary>The registered provider.</summary>
    private static IActiveXControlProvider? _provider;

    /// <summary>Gets or sets the provider of ActiveX controls, or null where the platform has none; hosting a control then throws <see cref="PlatformNotSupportedException"/>.</summary>
    public static IActiveXControlProvider? Provider
    {
        get => Volatile.Read(ref _provider);
        set => Volatile.Write(ref _provider, value);
    }
}
