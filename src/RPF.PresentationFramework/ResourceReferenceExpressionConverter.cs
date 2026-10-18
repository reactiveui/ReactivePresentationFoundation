// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace System.Windows.Markup;

#nullable disable annotations
/// <summary>Converts a resource reference expression to its dynamic resource markup extension.</summary>
public class ResourceReferenceExpressionConverter : ExpressionConverter
{
    /// <summary>The retained official diagnostic template and its localized translations.</summary>
    private static readonly ResourceManager _resources = new(typeof(ResourceReferenceExpressionConverter));

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1181", Justification = "WPF declares this override, so its metadata slot must be retained.")]
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        return destinationType == typeof(MarkupExtension) || base.CanConvertTo(context, destinationType);
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1181", Justification = "WPF declares this override, so its metadata slot must be retained.")]
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) => base.ConvertFrom(context, culture, value);

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (value is not ResourceReferenceExpression expression)
        {
            throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, _resources.GetString("MustBeOfType", CultureInfo.CurrentUICulture)!, "value", "ResourceReferenceExpression"));
        }

        ArgumentNullException.ThrowIfNull(destinationType);
        return destinationType == typeof(MarkupExtension)
            ? new DynamicResourceExtension(expression.ResourceKey)
            : base.ConvertTo(context, culture, value, destinationType);
    }
}
#nullable restore annotations
