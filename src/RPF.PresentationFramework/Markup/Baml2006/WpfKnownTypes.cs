// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Windows.Controls;
using System.Windows.Documents;

#nullable disable annotations

namespace System.Windows.Baml2006;

/// <summary>Supplies canonical metadata and runtime factories for implemented framework known types.</summary>
internal static class WpfKnownTypes
{
    /// <summary>The exact CLR identities represented by this slice of the WPF known-type table.</summary>
    private static readonly Dictionary<Type, string> _contentProperties = new()
    {
        [typeof(FrameworkTemplate)] = nameof(FrameworkTemplate.Template),
        [typeof(ControlTemplate)] = nameof(FrameworkTemplate.Template),
        [typeof(DataTemplate)] = nameof(FrameworkTemplate.Template),
    };

    /// <summary>The directly callable default constructors for the supported runtime XAML cohort.</summary>
    private static readonly Dictionary<Type, Func<object>> _runtimeFactories = new()
    {
        [typeof(TextBlock)] = static () => new TextBlock(),
        [typeof(FlowDocument)] = static () => new FlowDocument(),
        [typeof(Paragraph)] = static () => new Paragraph(),
        [typeof(Run)] = static () => new Run(),
    };

    /// <summary>Looks up content metadata without applying known metadata to custom derived types.</summary>
    /// <param name="type">The validated runtime CLR type.</param>
    /// <param name="contentPropertyName">The canonical content member name, when present.</param>
    /// <returns>Whether the exact type has known content metadata.</returns>
    internal static bool TryGetContentProperty(Type type, out string contentPropertyName) =>
        _contentProperties.TryGetValue(type, out contentPropertyName);

    /// <summary>Looks up a direct constructor without substituting a framework instance for a custom derived type.</summary>
    /// <param name="type">The exact runtime CLR type.</param>
    /// <param name="factory">The direct default constructor, when present.</param>
    /// <returns>Whether the exact type has a runtime factory.</returns>
    internal static bool TryGetRuntimeFactory(Type type, out Func<object> factory) =>
        _runtimeFactories.TryGetValue(type, out factory);
}
