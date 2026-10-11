// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

/// <summary>Returns a supplied CLR type or resolves a type name through the active service provider.</summary>
[MarkupExtensionReturnType(typeof(Type))]
[TypeConverter(typeof(TypeExtensionConverter))]
[TypeForwardedFrom("PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
public class TypeExtension : MarkupExtension
{
    /// <summary>The explicitly assigned or successfully resolved type.</summary>
    private Type? _type;

    /// <summary>The supplied name, retained after successful resolution until a setter replaces it.</summary>
    private string? _typeName;

    /// <summary>Initializes a new instance of the <see cref="TypeExtension"/> class without a type or name.</summary>
    public TypeExtension()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TypeExtension"/> class with an unresolved name.</summary>
    /// <param name="typeName">The type name to pass unchanged to the resolver.</param>
#nullable disable annotations
    public TypeExtension(string typeName)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(typeName);
        _typeName = typeName;
    }

    /// <summary>Initializes a new instance of the <see cref="TypeExtension"/> class with a CLR type.</summary>
    /// <param name="type">The CLR type to return.</param>
#nullable disable annotations
    public TypeExtension(Type type)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(type);
        _type = type;
    }

    /// <summary>Gets or sets the explicit or resolved CLR type; assigning a type clears the name.</summary>
    [DefaultValue((string?)null)]
    [ConstructorArgument("type")]
#nullable disable annotations
    public Type Type
#nullable restore annotations
    {
        get => _type;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _type = value;
            _typeName = null;
        }
    }

    /// <summary>Gets or sets the unresolved name; assigning a name invalidates the current type.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
#nullable disable annotations
    public string TypeName
#nullable restore annotations
    {
        get => _typeName;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _typeName = value;
            _type = null;
        }
    }

    /// <summary>Returns the current type or resolves and caches the name through <see cref="IXamlTypeResolver"/>.</summary>
    /// <param name="serviceProvider">The provider used when a name still requires resolution.</param>
    /// <returns>The supplied or resolved CLR type.</returns>
#nullable disable annotations
    public override object ProvideValue(IServiceProvider serviceProvider)
#nullable restore annotations
    {
        if (_type is not null)
        {
            return _type;
        }

        if (_typeName is null)
        {
            throw new InvalidOperationException("TypeExtension must have TypeName property set before ProvideValue can be called.");
        }

        ArgumentNullException.ThrowIfNull(serviceProvider);
        if (serviceProvider.GetService(typeof(IXamlTypeResolver)) is not IXamlTypeResolver resolver)
        {
            throw new InvalidOperationException("Markup extension 'TypeExtension' requires 'IXamlTypeResolver' be implemented in the IServiceProvider for ProvideValue.");
        }

        _type = resolver.Resolve(_typeName);
        return _type ?? throw new InvalidOperationException($"'{_typeName}' string is not valid for type.");
    }
}
