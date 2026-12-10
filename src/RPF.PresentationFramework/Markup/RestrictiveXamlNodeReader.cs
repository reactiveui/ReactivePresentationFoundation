// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Documents.DocumentStructures;
using System.Windows.Navigation;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Filters a composed node reader using the WPF restrictive-reader allow list.</summary>
/// <remarks>
/// This internal foundation is not connected to public loading entry points. A loader must supply
/// trusted policy and handle unknown proxy types before it can use this filter. Registry policy
/// acquisition is deliberately separate from this platform-independent node filter.
/// </remarks>
internal sealed class RestrictiveXamlNodeReader : System.Xaml.XamlReader, IXamlLineInfo
{
    /// <summary>The namespaces whose directives require filtering.</summary>
    private static readonly HashSet<string> AllXamlNamespaces = new(XamlLanguage.XamlNamespaces, StringComparer.Ordinal);

    /// <summary>The owned input reader.</summary>
    private readonly System.Xaml.XamlReader _reader;

    /// <summary>The trusted configuration snapshot.</summary>
    private readonly HashSet<string> _configuredTypeNames;

    /// <summary>The explicit allow list and cached implicit safe types.</summary>
    private readonly HashSet<Type> _safeTypes =
    [
        typeof(ResourceDictionary), typeof(StaticResourceExtension), typeof(FigureStructure),
        typeof(ListItemStructure), typeof(ListStructure), typeof(NamedElement), typeof(ParagraphStructure),
        typeof(SectionStructure), typeof(StoryBreak), typeof(StoryFragment), typeof(StoryFragments),
        typeof(TableCellStructure), typeof(TableRowGroupStructure), typeof(TableRowStructure),
        typeof(TableStructure), typeof(LinkTarget),
    ];

    /// <summary>Initializes a new instance of the <see cref="RestrictiveXamlNodeReader"/> class.</summary>
    /// <param name="reader">The composed input reader.</param>
    /// <param name="safeTypes">Additional types supplied by trusted loader code.</param>
    /// <param name="configuredTypeNames">A trusted snapshot of configured full type names.</param>
    internal RestrictiveXamlNodeReader(System.Xaml.XamlReader reader, IEnumerable<Type>? safeTypes = null, IEnumerable<string>? configuredTypeNames = null)
    {
        ArgumentNullException.ThrowIfNull(reader);
        _reader = reader;
        _configuredTypeNames = [with(comparer: StringComparer.Ordinal)];
        if (configuredTypeNames is not null)
        {
            _configuredTypeNames.UnionWith(configuredTypeNames);
        }

        if (safeTypes is null)
        {
            return;
        }

        _safeTypes.UnionWith(safeTypes);
    }

    /// <inheritdoc/>
    public override XamlNodeType NodeType => _reader.NodeType;

    /// <inheritdoc/>
    public override bool IsEof => _reader.IsEof;

    /// <inheritdoc/>
    public override NamespaceDeclaration Namespace => _reader.Namespace;

    /// <inheritdoc/>
    public override XamlType Type => _reader.Type;

    /// <inheritdoc/>
    public override object Value => _reader.Value;

    /// <inheritdoc/>
    public override XamlMember Member => _reader.Member;

    /// <inheritdoc/>
    public override XamlSchemaContext SchemaContext => _reader.SchemaContext;

    /// <inheritdoc/>
    public bool HasLineInfo => (_reader as IXamlLineInfo)?.HasLineInfo ?? false;

    /// <inheritdoc/>
    public int LineNumber => (_reader as IXamlLineInfo)?.LineNumber ?? 0;

    /// <inheritdoc/>
    public int LinePosition => (_reader as IXamlLineInfo)?.LinePosition ?? 0;

    /// <inheritdoc/>
    public override bool Read()
    {
        int skippingDepth = 0;
        while (_reader.Read())
        {
            if (skippingDepth == 0)
            {
                if (IsForbiddenNode())
                {
                    skippingDepth = 1;
                }
                else
                {
                    return true;
                }
            }
            else if (NodeType is XamlNodeType.StartObject or XamlNodeType.StartMember or XamlNodeType.GetObject)
            {
                skippingDepth++;
            }
            else if (NodeType is XamlNodeType.EndObject or XamlNodeType.EndMember)
            {
                skippingDepth--;
            }
        }

        return false;
    }

    /// <summary>Creates a filter from trusted loader policy without loading or constructing XAML objects.</summary>
    /// <param name="reader">The composed input reader.</param>
    /// <param name="safeTypes">Additional trusted types.</param>
    /// <param name="configuredTypeNames">The trusted configured full names.</param>
    /// <returns>A restrictive node reader.</returns>
    internal static System.Xaml.XamlReader Create(System.Xaml.XamlReader reader, IEnumerable<Type>? safeTypes = null, IEnumerable<string>? configuredTypeNames = null) =>
        new RestrictiveXamlNodeReader(reader, safeTypes, configuredTypeNames);

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _reader.Close();
        }

        base.Dispose(disposing);
    }

    /// <summary>Checks whether any directive namespace is a XAML language namespace.</summary>
    /// <param name="directive">The directive to check.</param>
    /// <returns>True when any namespace overlaps.</returns>
    private static bool HasXamlNamespace(XamlDirective directive)
    {
        foreach (string ns in directive.GetXamlNamespaces())
        {
            if (AllXamlNamespaces.Contains(ns))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks primitive types and DependencyObject subclasses from trusted WPF assemblies.</summary>
    /// <param name="type">The resolved type.</param>
    /// <returns>True for an implicit safe type.</returns>
    private static bool IsImplicitlyAllowedType(Type type)
    {
        bool validNamespace = type.Namespace is string ns &&
            (ns.Equals("System.Windows", StringComparison.Ordinal) || ns.StartsWith("System.Windows.", StringComparison.Ordinal));
        return type.IsPrimitive ||
            (validNamespace && IsTrustedWpfAssembly(type) && type.IsSubclassOf(typeof(DependencyObject)));
    }

    /// <summary>Authenticates the assemblies that define the core WPF DependencyObject type families.</summary>
    /// <param name="type">The resolved type.</param>
    /// <returns>True when the type is defined by WindowsBase, PresentationCore or PresentationFramework.</returns>
    private static bool IsTrustedWpfAssembly(Type type) =>
        ReferenceEquals(type.Assembly, typeof(DependencyObject).Assembly) ||
        ReferenceEquals(type.Assembly, typeof(UIElement).Assembly) ||
        ReferenceEquals(type.Assembly, typeof(FrameworkElement).Assembly);

    /// <summary>Checks whether a type is blocked by the navigation type restriction.</summary>
    /// <param name="type">The resolved type.</param>
    /// <returns>True when the type is a navigator host, web browser or media element and the restriction is not opted out of.</returns>
    private static bool IsBlockedNavigationType(Type type) =>
        !NavigationTypeRestrictionSwitch.OptOutOfNavigationTypeRestrictiveXamlBlock &&
        (typeof(INavigatorHost).IsAssignableFrom(type) ||
         typeof(WebBrowser).IsAssignableFrom(type) ||
         typeof(MediaElement).IsAssignableFrom(type));

    /// <summary>Checks whether the current node opens a forbidden scope.</summary>
    /// <returns>True when the complete scope must be skipped.</returns>
    private bool IsForbiddenNode() =>
        (NodeType == XamlNodeType.StartObject && !IsAllowedType(Type.UnderlyingType)) ||
        (NodeType == XamlNodeType.StartMember && Member is XamlDirective directive && !IsAllowedDirective(directive));

    /// <summary>Checks the exhaustive allowed XAML directives and foreign namespace passthrough.</summary>
    /// <param name="directive">The directive to check.</param>
    /// <returns>True when the directive is allowed.</returns>
    private bool IsAllowedDirective(XamlDirective directive)
    {
        if (_configuredTypeNames.Contains("*") || !HasXamlNamespace(directive))
        {
            return true;
        }

        return directive.Name == XamlLanguage.Items.Name || directive.Name == XamlLanguage.Key.Name ||
            directive.Name == XamlLanguage.Name.Name || Member == XamlLanguage.PositionalParameters;
    }

    /// <summary>Checks the explicit and implicit WPF type allow lists.</summary>
    /// <param name="type">The resolved type, or null for an unresolved proxy.</param>
    /// <returns>True when the type can pass this filter.</returns>
    private bool IsAllowedType(Type? type)
    {
        // WPF allows unresolved proxies here; a production loader must validate them elsewhere.
        if (type is null || _configuredTypeNames.Contains("*") || _safeTypes.Contains(type) ||
            (type.FullName is string fullName && _configuredTypeNames.Contains(fullName)))
        {
            return true;
        }

        if (!IsImplicitlyAllowedType(type) || IsBlockedNavigationType(type))
        {
            return false;
        }

        _ = _safeTypes.Add(type);
        return true;
    }
}
