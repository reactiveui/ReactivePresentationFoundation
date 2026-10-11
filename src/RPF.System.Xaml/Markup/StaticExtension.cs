// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

/// <summary>Produces a static field, property, or enumeration value using the supplied markup services.</summary>
[TypeForwardedFrom("PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
[TypeConverter(typeof(StaticExtensionConverter))]
[MarkupExtensionReturnType(typeof(object))]
#nullable disable annotations
public class StaticExtension : MarkupExtension
{
#nullable enable annotations
    /// <summary>Stores the current member text without retaining a service provider or result.</summary>
    private string? _member;

    /// <summary>Stores an explicitly supplied defining type.</summary>
    private Type? _memberType;
#nullable disable annotations

    /// <summary>Initializes a new instance of the <see cref="StaticExtension"/> class without a member or defining type.</summary>
    public StaticExtension()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StaticExtension"/> class with the member text to evaluate.</summary>
    /// <param name="member">The member text, optionally including its qualified defining type.</param>
    public StaticExtension(string member)
    {
        ArgumentNullException.ThrowIfNull(member);
        _member = member;
    }

    /// <summary>Gets or sets the current member text.</summary>
    [ConstructorArgument("member")]
    public string Member
    {
        get => _member;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _member = value;
        }
    }

    /// <summary>Gets or sets the explicitly supplied defining type.</summary>
    [DefaultValue((string)null)]
    public Type MemberType
    {
        get => _memberType;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _memberType = value;
        }
    }

    /// <summary>Evaluates the selected enumeration, public static field, or public static property.</summary>
    /// <param name="serviceProvider">Services that supply a type resolver when the defining type was not set.</param>
    /// <returns>The selected static value, including a null field or property value.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (_member is null)
        {
            throw new InvalidOperationException("StaticExtension must have Member property set before ProvideValue can be called.");
        }

        var type = _memberType;
        string member;
        string typeNameForError = null;
        if (type is null)
        {
            var delimiter = _member.IndexOf('.');
            if (delimiter <= 0)
            {
                throw UnresolvedMember();
            }

            var typeName = _member.Substring(0, delimiter);
            ArgumentNullException.ThrowIfNull(serviceProvider);
            if (serviceProvider.GetService(typeof(IXamlTypeResolver)) is not IXamlTypeResolver resolver)
            {
                throw new ArgumentException($"Markup extension '{GetType().Name}' requires 'IXamlTypeResolver' be implemented in the IServiceProvider for ProvideValue.");
            }

            type = resolver.Resolve(typeName);

            // Provider/resolver callbacks may change Member. Keep the initial
            // delimiter and type selection while consuming the current suffix.
            member = _member.Substring(delimiter + 1);
        }
        else
        {
            member = _member;
            typeNameForError = type.FullName;
        }

        var resolvedType = type!;
        if (resolvedType.IsEnum)
        {
            return Enum.Parse(resolvedType, member);
        }

        var field = RPF.XamlStaticMemberRegistry.GetField(resolvedType, member);
        if (field is not null)
        {
            return field.GetValue(null);
        }

        var property = RPF.XamlStaticMemberRegistry.GetProperty(resolvedType, member);
        if (property is not null)
        {
            return property.GetValue(null, null);
        }

        throw UnresolvedMember(typeNameForError);
    }

    /// <summary>Creates the common unresolved-member error without changing extension state.</summary>
    /// <param name="typeName">The captured explicit type name, or null for qualified lookup.</param>
    /// <returns>A parameterless argument error for the current member text.</returns>
    private ArgumentException UnresolvedMember(string typeName = null) =>
        new($"'{(typeName is null ? _member : $"{typeName}.{_member}")}' StaticExtension value cannot be resolved to an enumeration, static field, or static property.");
}
#nullable restore annotations
