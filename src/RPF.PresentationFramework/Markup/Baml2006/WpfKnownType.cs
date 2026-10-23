// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Xaml;

namespace System.Windows.Baml2006;

/// <summary>Describes a framework type whose canonical XAML content differs from its CLR attribute.</summary>
internal sealed class WpfKnownType : WpfXamlType
{
    /// <summary>The canonical member receiving implicit XAML content.</summary>
    private readonly string _contentPropertyName;

    /// <summary>Initializes a new instance of the <see cref="WpfKnownType"/> class.</summary>
    /// <param name="type">The exact framework CLR type.</param>
    /// <param name="schema">The schema owning the cached descriptor.</param>
    /// <param name="contentPropertyName">The canonical content member name.</param>
    internal WpfKnownType(Type type, XamlSchemaContext schema, string contentPropertyName)
        : base(type, schema)
    {
        _contentPropertyName = contentPropertyName;
    }

    /// <summary>Resolves the known content member through the normal WPF member pipeline.</summary>
    /// <returns>The member receiving the deferred template subtree.</returns>
    protected override XamlMember LookupContentProperty() => GetMember(_contentPropertyName);
}
