// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

namespace System.Windows.Markup;

/// <summary>Describes the current CLR type through the public construction contract.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "TypeDescriptor instantiates this internal converter through TypeExtension's TypeConverterAttribute.")]
internal sealed class TypeExtensionConverter : TypeConverter
{
    /// <summary>The fixed public constructor contains no extension instance or user service roots.</summary>
    private static readonly ConstructorInfo TypeConstructor = typeof(TypeExtension).GetConstructor([typeof(Type)])
        ?? throw new MissingMethodException(typeof(TypeExtension).FullName, ".ctor(Type)");

    /// <summary>Initializes a new instance of the <see cref="TypeExtensionConverter"/> class for public descriptor discovery.</summary>
    [SuppressMessage("Style", "SST1433", Justification = "Public parameterless construction is discovered by TypeDescriptor although the converter type is internal.")]
    public TypeExtensionConverter()
    {
    }

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (destinationType != typeof(InstanceDescriptor))
        {
            return base.ConvertTo(context, culture, value, destinationType);
        }

        if (value is not TypeExtension extension)
        {
            throw new ArgumentException("'value' must be of type 'TypeExtension'.");
        }

        return new InstanceDescriptor(TypeConstructor, new object?[] { extension.Type });
    }
}
