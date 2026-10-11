// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net.Cache;

namespace System.Windows.Media;

#nullable disable annotations
/// <summary>Converts request cache policies to and from their cache level names.</summary>
public sealed class RequestCachePolicyConverter : TypeConverter
{
    /// <summary>Provides localized conversion error messages.</summary>
    private static readonly System.Resources.ResourceManager s_resources = new(typeof(RequestCachePolicyConverter));

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter names.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter names.")]
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t) => t == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter names.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter names.")]
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) => destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter names.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter names.")]
    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo ci, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        if (value is not string text)
        {
            throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, s_resources.GetString("General_BadType", CultureInfo.CurrentUICulture)!, "ConvertFrom"), nameof(value));
        }

        return new HttpRequestCachePolicy(Enum.Parse<HttpRequestCacheLevel>(text, true));
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter names.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter names.")]
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is HttpRequestCachePolicy httpPolicy)
        {
            if (destinationType == typeof(string))
            {
                return httpPolicy.Level.ToString();
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                return new InstanceDescriptor(typeof(HttpRequestCachePolicy).GetConstructor([typeof(HttpRequestCachePolicy)]), new object[] { httpPolicy.Level });
            }
        }

        if (value is RequestCachePolicy policy)
        {
            if (destinationType == typeof(string))
            {
                return policy.Level.ToString();
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                return new InstanceDescriptor(typeof(RequestCachePolicy).GetConstructor([typeof(RequestCachePolicy)]), new object[] { policy.Level });
            }
        }

        throw GetConvertToException(value, destinationType);
    }
}
