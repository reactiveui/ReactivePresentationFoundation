// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

/// <summary>Builds a typed array from a mutable ordered list of markup values.</summary>
[TypeForwardedFrom("PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
[ContentProperty("Items")]
[MarkupExtensionReturnType(typeof(Array))]
public class ArrayExtension : MarkupExtension
{
    /// <summary>The current array element type, including null before one is supplied.</summary>
    private Type? _type;

    /// <summary>The stable mutable item list, allocated on its first use.</summary>
    private ArrayList? _items;

    /// <summary>Initializes a new instance of the <see cref="ArrayExtension"/> class.</summary>
    public ArrayExtension()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ArrayExtension"/> class by copying the supplied elements.</summary>
    /// <param name="elements">The array whose element type and current values are copied.</param>
#nullable disable annotations
    public ArrayExtension(Array elements)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(elements);
        _type = elements.GetType().GetElementType();
        _items = new(elements);
    }

    /// <summary>Initializes a new instance of the <see cref="ArrayExtension"/> class with an element type.</summary>
    /// <param name="arrayType">The element type for arrays produced by this extension.</param>
#nullable disable annotations
    public ArrayExtension(Type arrayType)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(arrayType);
        _type = arrayType;
    }

    /// <summary>Gets or sets the element type; null leaves the extension without an array type.</summary>
    [ConstructorArgument("type")]
    [SuppressMessage("Usage", "SST2487", Justification = "Canonical WPF metadata uses type while its public constructor parameter is named arrayType.")]
#nullable disable annotations
    public Type Type
#nullable restore annotations
    {
        get => _type;
        set => _type = value;
    }

    /// <summary>Gets the stable mutable ordered item list.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
#nullable disable annotations
    public IList Items => _items ??= new ArrayList();
#nullable restore annotations

    /// <summary>Appends a value, including null, to the item list.</summary>
    /// <param name="value">The value to append.</param>
#nullable disable annotations
    public void AddChild(object value) => Items.Add(value);
#nullable restore annotations

    /// <summary>Appends the supplied text without trimming or filtering null.</summary>
    /// <param name="text">The text to append.</param>
#nullable disable annotations
    public void AddText(string text) => Items.Add(text);
#nullable restore annotations

    /// <summary>Copies the current items into a fresh array using the selected element type.</summary>
    /// <param name="serviceProvider">The unused markup service provider.</param>
    /// <returns>A fresh array containing the current item references or values.</returns>
#nullable disable annotations
    public override object ProvideValue(IServiceProvider serviceProvider)
#nullable restore annotations
    {
        var type = _type ?? throw new InvalidOperationException("Must set Type before calling ProvideValue on ArrayExtension.");

        // Materialize the stable list before BCL type callbacks, including on an empty first call.
        var items = _items ??= new ArrayList();
        try
        {
            return RuntimeFeature.IsDynamicCodeSupported && RPF.XamlArrayRegistry.DynamicCodeFallbackEnabled
                ? items.ToArray(type)
                : RPF.XamlArrayRegistry.Create(type, items);
        }
        catch (InvalidCastException)
        {
            // Conversion selected its type before callbacks; diagnostics consume the CURRENT type.
            // Its public Name getter may mutate state or throw. Do not retry, unwrap or restore state.
            throw new InvalidOperationException($"Items in the array must be type '{_type!.Name}'. One or more items cannot be cast to this type.");
        }
    }
}
