// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Xaml.Schema;

namespace System.Xaml;

/// <summary>Describes a directive in a XAML namespace.</summary>
public class XamlDirective : XamlMember
{
    /// <summary>Stores the namespaces state.</summary>
    private readonly IList<string> _namespaces;

    /// <summary>Stores the allowedLocation state.</summary>
    private readonly AllowedMemberLocations _allowedLocation;

    /// <summary>Initializes a new instance of the <see cref="XamlDirective"/> class.</summary>
    /// <param name="xamlNamespace">The xamlNamespace value.</param>
    /// <param name="name">The name value.</param>
    public XamlDirective(string xamlNamespace, string name)
        : base(name, XamlLanguage.Object, null, true)
    {
        ArgumentNullException.ThrowIfNull(xamlNamespace);
        string[] namespaces = [xamlNamespace];
        _namespaces = Array.AsReadOnly(namespaces);
        _allowedLocation = AllowedMemberLocations.Any;
    }

    /// <summary>Initializes a new instance of the <see cref="XamlDirective"/> class.</summary>
    /// <param name="xamlNamespaces">The xamlNamespaces value.</param>
    /// <param name="name">The name value.</param>
    /// <param name="xamlType">The xamlType value.</param>
    /// <param name="typeConverter">The typeConverter value.</param>
    /// <param name="allowedLocation">The allowedLocation value.</param>
    public XamlDirective(IEnumerable<string> xamlNamespaces, string name, XamlType xamlType, XamlValueConverter<TypeConverter> typeConverter, AllowedMemberLocations allowedLocation)
        : base(name, xamlType, typeConverter, false)
    {
        ArgumentNullException.ThrowIfNull(xamlType);
        ArgumentNullException.ThrowIfNull(xamlNamespaces);
        var namespaces = new List<string>(xamlNamespaces);
        foreach (string ns in namespaces)
        {
            if (ns is null)
            {
                throw new ArgumentException("Namespaces cannot contain null.", nameof(xamlNamespaces));
            }
        }

        _namespaces = namespaces.AsReadOnly();
        _allowedLocation = allowedLocation;
    }

    /// <summary>Initializes a new instance of the <see cref="XamlDirective"/> class.</summary>
    /// <param name="namespaces">The namespaces value.</param>
    /// <param name="name">The name value.</param>
    /// <param name="xamlType">The xamlType value.</param>
    /// <param name="converter">The converter value.</param>
    /// <param name="allowedLocation">The allowedLocation value.</param>
    /// <param name="isUnknown">The isUnknown value.</param>
    internal XamlDirective(IList<string> namespaces, string name, XamlType xamlType, XamlValueConverter<TypeConverter> converter, AllowedMemberLocations allowedLocation, bool isUnknown)
        : base(name, xamlType, converter, isUnknown)
    {
        _namespaces = new List<string>(namespaces).AsReadOnly();
        _allowedLocation = allowedLocation;
    }

    /// <summary>Gets the locations where this directive may occur.</summary>
    public AllowedMemberLocations AllowedLocation => _allowedLocation;

    /// <inheritdoc/>
    public override IList<string> GetXamlNamespaces() => _namespaces;

    /// <inheritdoc/>
    public override string ToString() => _namespaces.Count == 0 ? Name : $"{{{_namespaces[0]}}}{Name}";

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        int hash = Name?.GetHashCode(StringComparison.Ordinal) ?? 0;
        foreach (string ns in _namespaces)
        {
            hash ^= ns.GetHashCode(StringComparison.Ordinal);
        }

        return hash;
    }

    /// <summary>Compares the immutable namespace sequences supplied to the constructors.</summary>
    /// <param name="first">The first directive.</param>
    /// <param name="second">The second directive.</param>
    /// <returns>Whether the namespace sequences are equal in order.</returns>
    internal static bool NamespacesAreEqual(XamlDirective first, XamlDirective second) => first._namespaces.SequenceEqual(second._namespaces);

    /// <inheritdoc/>
    protected sealed override bool LookupIsAmbient() => false;

    /// <inheritdoc/>
    protected sealed override bool LookupIsEvent() => false;

    /// <inheritdoc/>
    protected sealed override bool LookupIsReadOnly() => false;

    /// <inheritdoc/>
    protected sealed override bool LookupIsReadPublic() => true;

    /// <inheritdoc/>
    protected sealed override bool LookupIsUnknown() => IsUnknown;

    /// <inheritdoc/>
    protected sealed override bool LookupIsWriteOnly() => false;

    /// <inheritdoc/>
    protected sealed override bool LookupIsWritePublic() => true;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST2306", Justification = "The canonical directive lookup returns null; DependsOn supplies its public empty collection.")]
    protected sealed override IList<XamlMember> LookupDependsOn() => null;

    /// <inheritdoc/>
    protected sealed override ICustomAttributeProvider LookupCustomAttributeProvider() => null;

    /// <inheritdoc/>
    protected sealed override MemberInfo LookupUnderlyingMember() => null;

    /// <inheritdoc/>
    protected sealed override MethodInfo LookupUnderlyingGetter() => null;

    /// <inheritdoc/>
    protected sealed override MethodInfo LookupUnderlyingSetter() => null;

    /// <inheritdoc/>
    protected sealed override XamlMemberInvoker LookupInvoker() => XamlMemberInvoker.DirectiveInvoker;

    /// <inheritdoc/>
    protected sealed override XamlValueConverter<TypeConverter> LookupTypeConverter() => TypeConverter;

    /// <inheritdoc/>
    protected sealed override XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader() => null;

    /// <inheritdoc/>
    protected sealed override XamlType LookupTargetType() => null;

    /// <inheritdoc/>
    protected sealed override XamlType LookupType() => Type;
}
