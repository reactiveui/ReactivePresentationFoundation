// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Reflection;
using System.Xaml;
using System.Xaml.Schema;

namespace System.Windows.Baml2006;

/// <summary>Preserves the native known member's typed access to ResourceDictionary.Source.</summary>
/// <param name="property">The canonical CLR property, including its reflected metadata.</param>
/// <param name="schemaContext">The schema context that owns the member.</param>
internal sealed class WpfResourceDictionarySourceMember(PropertyInfo property, XamlSchemaContext schemaContext)
    : XamlMember(property, schemaContext)
{
    /// <summary>Creates the native known member's direct property invoker.</summary>
    /// <returns>The invoker with typed owner and source casts.</returns>
    protected override XamlMemberInvoker LookupInvoker() => new SourceMemberInvoker(this);

    /// <summary>Invokes the canonical accessors without reflection argument conversion.</summary>
    /// <param name="member">The canonical source member.</param>
    private sealed class SourceMemberInvoker(XamlMember member) : XamlMemberInvoker(member)
    {
        /// <summary>Reads the source using the native known member's owner cast.</summary>
        /// <param name="instance">The dictionary supplying the source.</param>
        /// <returns>The dictionary's source.</returns>
        public override object? GetValue(object instance) => ((ResourceDictionary)instance).Source;

        /// <summary>Assigns the source using the native known member's value cast.</summary>
        /// <param name="instance">The dictionary receiving the source.</param>
        /// <param name="value">The proposed source URI.</param>
        public override void SetValue(object instance, object value) => ((ResourceDictionary)instance).Source = (Uri)value;
    }
}
