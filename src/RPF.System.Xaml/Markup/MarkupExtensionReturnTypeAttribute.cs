// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Reports the type returned by a markup extension.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
#nullable disable annotations
public sealed partial class MarkupExtensionReturnTypeAttribute : Attribute
{
    /// <summary>Describes the legacy constructor's public WPF diagnostic.</summary>
    private const string ObsoleteConstructorMessage = "The expressionType argument is not used by the XAML parser. "
        + "To specify the expected return type, use MarkupExtensionReturnTypeAttribute(Type). "
        + "To specify custom handling for expression types, use XamlSetMarkupExtensionAttribute.";

    /// <summary>Describes the legacy property's public WPF diagnostic.</summary>
    private const string ObsoleteExpressionMessage = "This is not used by the XAML parser. Please look at XamlSetMarkupExtensionAttribute.";

#nullable enable annotations
    /// <summary>Stores the declared return type, if supplied.</summary>
    private readonly Type? _returnType;

    /// <summary>Stores legacy expression metadata, if supplied.</summary>
    private readonly Type? _expressionType;
#nullable disable annotations

    /// <summary>Initializes a new instance of the <see cref="MarkupExtensionReturnTypeAttribute"/> class without type metadata.</summary>
    public MarkupExtensionReturnTypeAttribute()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MarkupExtensionReturnTypeAttribute"/> class with a reported return type.</summary>
    /// <param name="returnType">The type reported by the attribute.</param>
    public MarkupExtensionReturnTypeAttribute(Type returnType) => _returnType = returnType;

    /// <summary>Gets the markup extension's reported return type.</summary>
    public Type ReturnType => _returnType;
}
#nullable restore annotations
