// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Markup;

#nullable disable annotations

/// <summary>Provides type conversion behavior for component resource keys.</summary>
public class ComponentResourceKeyConverter : ExpressionConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        ArgumentNullException.ThrowIfNull(sourceType);
        return false;
    }

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        return false;
    }

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) => throw GetConvertFromException(value);

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (value is not ComponentResourceKey)
        {
            throw new ArgumentException("'value' must be of type 'ComponentResourceKey'.");
        }

        ArgumentNullException.ThrowIfNull(destinationType);
        return false;
    }
}
