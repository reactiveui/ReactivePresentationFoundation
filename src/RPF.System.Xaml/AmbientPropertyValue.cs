// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Associates an ambient XAML property with its retrieved value.</summary>
#nullable disable annotations
public class AmbientPropertyValue
{
    /// <summary>The ambient property supplied by the caller.</summary>
    private readonly XamlMember _property;

    /// <summary>The ambient value supplied by the caller.</summary>
    private readonly object _value;

    /// <summary>Initializes a new instance of the <see cref="AmbientPropertyValue"/> class.</summary>
    /// <param name="property">The ambient property associated with the value.</param>
    /// <param name="value">The retrieved ambient value.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "An explicit constructor preserves the public reference constructor metadata.")]
    public AmbientPropertyValue(XamlMember property, object value)
    {
        _property = property;
        _value = value;
    }

    /// <summary>Gets the ambient property associated with the value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public XamlMember RetrievedProperty
    {
        get => _property;
    }

    /// <summary>Gets the retrieved ambient value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public object Value
    {
        get => _value;
    }
}
#nullable restore annotations
