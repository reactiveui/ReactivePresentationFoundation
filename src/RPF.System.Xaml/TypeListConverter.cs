// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable
using System.ComponentModel;
using System.Globalization;

namespace System.Xaml.Replacements;

/// <summary>Converts the legacy CLR type list representation.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "XamlValueConverter instantiates this canonical internal converter through reflection.")]
internal sealed class TypeListConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) => context is not null && value is string
        ? Array.Empty<Type>()
        : base.ConvertFrom(context, culture, value);
}
