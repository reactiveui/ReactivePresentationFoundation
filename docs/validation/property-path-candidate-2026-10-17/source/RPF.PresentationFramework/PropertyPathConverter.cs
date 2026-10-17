// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Conversion semantics adapted from MIT-licensed .NET Foundation WPF source.
// The .NET Foundation licenses its contributions under the MIT license.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Windows.Markup;

#nullable disable
namespace System.Windows;

/// <summary>Converts property paths to and from their string representation.</summary>
public sealed class PropertyPathConverter : TypeConverter
{
    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) => destinationType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source is not string text)
        {
            throw new ArgumentException($"Cannot convert type '{source.GetType().FullName}' to '{typeof(PropertyPath)}'.");
        }

        // The explicit params overload intentionally bypasses the historical string overload.
        var path = new PropertyPath(text, []);
        return PropertyPathTextConversion.Normalize(path, typeDescriptorContext);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(destinationType);
        if (destinationType != typeof(string))
        {
            throw new ArgumentException($"Cannot convert type '{typeof(PropertyPath)}' to '{destinationType.FullName}'.");
        }

        if (value is not PropertyPath path)
        {
            throw new ArgumentException($"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(PropertyPath)}'.", nameof(value));
        }

        return path.PathParameters.Count == 0 ? path.Path : Serialize(path, typeDescriptorContext);
    }

    /// <summary>Expands numeric references using the supplied type serializer context.</summary>
    /// <param name="path">The path containing parameters.</param>
    /// <param name="context">The optional serialization context.</param>
    /// <returns>The expanded path text.</returns>
    private static string Serialize(PropertyPath path, ITypeDescriptorContext context)
    {
        var serializerContext = context as IValueSerializerContext;
        var manager = context?.GetService(typeof(XamlDesignerSerializationManager)) as XamlDesignerSerializationManager;
        var serializer = manager is null && serializerContext is not null ? ValueSerializer.GetSerializerFor(typeof(Type), serializerContext) : null;
        var original = path.Path;
        var builder = new StringBuilder();
        var start = 0;
        for (var i = 0; i < original.Length; i++)
        {
            if (!TryReadReference(original, i, out var end, out var index))
            {
                continue;
            }

            _ = builder.Append(original.AsSpan(start, i - start + 1));
            AppendParameter(builder, path.PathParameters[index], serializer, serializerContext);
            i = end;
            start = end + 1;
        }

        if (start < original.Length)
        {
            _ = builder.Append(original.AsSpan(start));
        }

        return builder.ToString();
    }

    /// <summary>Reads a numeric reference at a possible opening parenthesis.</summary>
    /// <param name="text">The original path.</param>
    /// <param name="position">The current position.</param>
    /// <param name="end">The closing parenthesis or end of the text.</param>
    /// <param name="index">The parsed parameter index.</param>
    /// <returns>Whether the position begins a numeric reference.</returns>
    private static bool TryReadReference(string text, int position, out int end, out int index)
    {
        end = position;
        index = 0;
        if (text[position] != '(')
        {
            return false;
        }

        end = text.IndexOf(')', position + 1);
        if (end < 0)
        {
            end = text.Length;
        }

        return int.TryParse(text.AsSpan(position + 1, end - position - 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out index);
    }

    /// <summary>Appends the owner/property or typed value representation of a parameter.</summary>
    /// <param name="builder">The output builder.</param>
    /// <param name="part">The parameter value.</param>
    /// <param name="serializer">The optional type serializer.</param>
    /// <param name="context">The optional serializer context.</param>
    private static void AppendParameter(StringBuilder builder, object part, ValueSerializer serializer, IValueSerializerContext context)
    {
        var (type, name) = DescribeParameter(part);
        _ = builder.Append(serializer is null ? type.Name : serializer.ConvertToString(type, context));
        if (name is not null)
        {
            _ = builder.Append('.').Append(name).Append(')');
            return;
        }

        _ = builder.Append(')').Append(ConvertParameterValue(part, type));
    }

    /// <summary>Finds the type and optional property name for a parameter.</summary>
    /// <param name="part">The parameter value.</param>
    /// <returns>The owner type and property name, or the value type and no property name.</returns>
    private static (Type Type, string Name) DescribeParameter(object part) => part switch
    {
        DependencyProperty property => (property.OwnerType, property.Name),
        PropertyInfo property => (property.DeclaringType, property.Name),
        PropertyDescriptor property => (property.ComponentType, property.Name),
        _ => (part.GetType(), null),
    };

    /// <summary>Converts an indexer value using the canonical current culture behavior.</summary>
    /// <param name="part">The parameter value.</param>
    /// <param name="type">The parameter's type.</param>
    /// <returns>The converted value, or null when conversion is unsupported.</returns>
    private static string ConvertParameterValue(object part, Type type)
    {
        if (part is string text)
        {
            return text;
        }

        var converter = TypeDescriptor.GetConverter(type);
        if (!converter.CanConvertTo(typeof(string)) || !converter.CanConvertFrom(typeof(string)))
        {
            return null;
        }

        try
        {
            // Canonical serialization uses current culture, not the supplied culture argument.
            return converter.ConvertToString(part);
        }
        catch (NotSupportedException)
        {
            // Canonical WPF writes only the type when conversion is unsupported.
            return null;
        }
    }
}
