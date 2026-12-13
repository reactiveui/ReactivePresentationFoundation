// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace RPF.Baml.Tests;

/// <summary>A markup extension that has a property with a type converter that is not a known type, for the tests of the converter records.</summary>
public sealed class BamlTestConvertedExtension : MarkupExtension
{
    /// <summary>Gets or sets a value that a type converter attribute of the property converts.</summary>
    [TypeConverter(typeof(BamlTestValueConverter))]
    public object? Value { get; set; }

    /// <summary>Gets or sets a number.</summary>
    public int Count { get; set; }

    /// <summary>Gets or sets a length.</summary>
    public double Size { get; set; }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider) => Value ?? string.Empty;
}
