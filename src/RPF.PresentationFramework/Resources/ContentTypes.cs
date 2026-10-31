// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Resources;

/// <summary>Provides content type strings used by WPF resources.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1432", Justification = "WPF ContentTypes is a sealed class with a public constructor; the WPF API wins.")]
public sealed class ContentTypes
{
    /// <summary>The content type for XAML. The value matches WPF exactly, including its spelling.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST2311", Justification = "WPF ContentTypes.XamlContentType is a public const; the WPF API wins.")]
    public const string XamlContentType = "applicaton/xaml+xml";
}
