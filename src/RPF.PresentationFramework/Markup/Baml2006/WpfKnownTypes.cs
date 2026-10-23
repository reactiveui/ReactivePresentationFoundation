// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Windows.Controls;

#nullable disable annotations

namespace System.Windows.Baml2006;

/// <summary>Supplies canonical content metadata for implemented framework known types.</summary>
internal static class WpfKnownTypes
{
    /// <summary>The exact CLR identities represented by this slice of the WPF known-type table.</summary>
    private static readonly Dictionary<Type, string> _contentProperties = new()
    {
        [typeof(FrameworkTemplate)] = nameof(FrameworkTemplate.Template),
        [typeof(ControlTemplate)] = nameof(FrameworkTemplate.Template),
        [typeof(DataTemplate)] = nameof(FrameworkTemplate.Template),
    };

    /// <summary>Looks up content metadata without applying known metadata to custom derived types.</summary>
    /// <param name="type">The validated runtime CLR type.</param>
    /// <param name="contentPropertyName">The canonical content member name, when present.</param>
    /// <returns>Whether the exact type has known content metadata.</returns>
    internal static bool TryGetContentProperty(Type type, out string contentPropertyName) =>
        _contentProperties.TryGetValue(type, out contentPropertyName);
}
