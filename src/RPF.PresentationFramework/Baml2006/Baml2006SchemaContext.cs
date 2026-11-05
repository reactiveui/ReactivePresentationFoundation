// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;
using System.Xaml.Schema;

namespace System.Windows.Baml2006;

/// <summary>Preserves the assembly and parent schema used by a BAML document.</summary>
/// <remarks>
/// Metadata queries delegate to the parent so WPF type and member identities remain shared.
/// Binary record integration still requires document assembly, type, property, string and
/// XML namespace tables, negative known-ID resolution and deferred-record parsing.
/// This context does not decode BAML records.
/// </remarks>
internal sealed class Baml2006SchemaContext : XamlSchemaContext
{
    /// <summary>The schema that owns resolved type and directive descriptors.</summary>
    private readonly XamlSchemaContext _parentSchemaContext;

    /// <summary>Initializes a new instance of the <see cref="Baml2006SchemaContext"/> class using the shared WPF schema.</summary>
    /// <param name="localAssembly">The document's local assembly, when known.</param>
    internal Baml2006SchemaContext(Assembly? localAssembly)
        : this(localAssembly, WpfSharedXamlSchemaContext.Instance)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Baml2006SchemaContext"/> class preserving a reader's parent schema.</summary>
    /// <param name="localAssembly">The document's local assembly, when known.</param>
    /// <param name="parentSchemaContext">The schema that resolves document metadata.</param>
    internal Baml2006SchemaContext(Assembly? localAssembly, XamlSchemaContext parentSchemaContext)
        : base([])
    {
        ArgumentNullException.ThrowIfNull(parentSchemaContext);
        LocalAssembly = localAssembly;
        _parentSchemaContext = parentSchemaContext;
    }

    /// <summary>Gets the local assembly captured from the document reader.</summary>
    internal Assembly? LocalAssembly { get; }

    /// <summary>Gets or sets the backend that reads deferred records using this document schema.</summary>
    internal ResourceDictionary.IBamlDeferredContentReader? DeferredContentReader { get; set; }

    /// <summary>Resolves a compatible namespace through the parent schema.</summary>
    /// <param name="xamlNamespace">The requested namespace URI.</param>
    /// <param name="compatibleNamespace">The compatible namespace, when found.</param>
    /// <returns>Whether the namespace is supported.</returns>
    public override bool TryGetCompatibleXamlNamespace(string xamlNamespace, out string compatibleNamespace)
        => _parentSchemaContext.TryGetCompatibleXamlNamespace(xamlNamespace, out compatibleNamespace);

    /// <summary>Gets a directive owned by the parent schema.</summary>
    /// <param name="xamlNamespace">The directive namespace.</param>
    /// <param name="name">The directive name.</param>
    /// <returns>The directive, or null when it is unknown.</returns>
    public override XamlDirective GetXamlDirective(string xamlNamespace, string name)
        => _parentSchemaContext.GetXamlDirective(xamlNamespace, name);

    /// <summary>Gets the parent schema's namespace snapshot.</summary>
    /// <returns>The known namespaces.</returns>
    public override IEnumerable<string> GetAllXamlNamespaces()
        => _parentSchemaContext.GetAllXamlNamespaces();

    /// <summary>Gets the parent schema's type descriptors for a namespace.</summary>
    /// <param name="xamlNamespace">The requested namespace.</param>
    /// <returns>The parent's type descriptors.</returns>
    public override ICollection<XamlType> GetAllXamlTypes(string xamlNamespace)
        => _parentSchemaContext.GetAllXamlTypes(xamlNamespace);

    /// <summary>Gets the parent schema's preferred namespace prefix.</summary>
    /// <param name="xmlns">The namespace URI.</param>
    /// <returns>The preferred prefix.</returns>
    public override string GetPreferredPrefix(string xmlns)
        => _parentSchemaContext.GetPreferredPrefix(xmlns);

    /// <summary>Gets the parent schema's cached CLR type descriptor.</summary>
    /// <param name="type">The CLR type.</param>
    /// <returns>The parent's descriptor.</returns>
    public override XamlType GetXamlType(Type type)
        => _parentSchemaContext.GetXamlType(type);

    /// <summary>Resolves a qualified type name through the parent schema.</summary>
    /// <param name="xamlNamespace">The namespace URI.</param>
    /// <param name="name">The local type name.</param>
    /// <param name="typeArguments">The optional generic type arguments.</param>
    /// <returns>The parent's descriptor, or null when the type is unknown.</returns>
    protected internal override XamlType GetXamlType(string xamlNamespace, string name, params XamlType[] typeArguments)
    {
        ArgumentNullException.ThrowIfNull(xamlNamespace);
        ArgumentNullException.ThrowIfNull(name);
        var fullTypeName = new XamlTypeName(xamlNamespace, name);
        if (typeArguments is not null)
        {
            foreach (XamlType argument in typeArguments)
            {
                fullTypeName.TypeArguments.Add(new(argument));
            }
        }

        return _parentSchemaContext.GetXamlType(fullTypeName);
    }
}
