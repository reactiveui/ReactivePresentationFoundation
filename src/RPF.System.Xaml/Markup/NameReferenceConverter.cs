// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Converts XAML object names through the context's name services.</summary>
#nullable disable annotations
public class NameReferenceConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        var provider = context?.GetService(typeof(IXamlNameProvider)) as IXamlNameProvider;
        return provider is not null && destinationType == typeof(string);
    }

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        ArgumentNullException.ThrowIfNull(context);
        var resolver = (IXamlNameResolver)context.GetService(typeof(IXamlNameResolver))
            ?? throw new InvalidOperationException("Service provider is missing the INameResolver service.");

        if (value is not string name || name.Length == 0)
        {
            throw new InvalidOperationException("Reference must have a Name to resolve.");
        }

        return resolver.Resolve(name) ?? resolver.GetFixupToken([name], canAssignDirectly: true);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(context);
        var provider = (IXamlNameProvider)context.GetService(typeof(IXamlNameProvider))
            ?? throw new InvalidOperationException("Service provider is missing the IXamlNameProvider service.");

        return provider.GetName(value);
    }
}
#nullable restore annotations
