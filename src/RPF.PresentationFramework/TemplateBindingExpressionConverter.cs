// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows;

/// <summary>Converts a template binding expression to its markup extension.</summary>
public class TemplateBindingExpressionConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(MarkupExtension) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (destinationType != typeof(MarkupExtension))
        {
            return base.ConvertTo(context, culture, value, destinationType);
        }

        return value is TemplateBindingExpression expression
            ? expression.TemplateBindingExtension
            : throw new ArgumentException(TemplateBindingResources.Format("MustBeOfType", "value", nameof(TemplateBindingExpression)));
    }
}
