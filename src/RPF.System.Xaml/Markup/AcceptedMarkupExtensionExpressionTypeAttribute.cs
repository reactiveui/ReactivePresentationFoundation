// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Declares legacy metadata describing an accepted markup extension expression type.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
[Obsolete("This is not used by the XAML parser. Please look at XamlSetMarkupExtensionAttribute.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1401", Justification = "The canonical WPF attribute is inheritable; sealing it would break derived consumers.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2310", Justification = "WPF public API compatibility requires retaining this obsolete attribute and its exact diagnostic.")]
#nullable disable annotations
public class AcceptedMarkupExtensionExpressionTypeAttribute : Attribute
{
    /// <summary>Stores the accepted expression type.</summary>
    private Type _type;

    /// <summary>Initializes a new instance of the <see cref="AcceptedMarkupExtensionExpressionTypeAttribute"/> class.</summary>
    /// <param name="type">The accepted expression type.</param>
    public AcceptedMarkupExtensionExpressionTypeAttribute(Type type) => _type = type;

    /// <summary>Gets or sets the accepted expression type.</summary>
    public Type Type
    {
        get => _type;
        set => _type = value;
    }
}
#nullable restore annotations
