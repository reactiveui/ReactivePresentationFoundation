// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml.Replacements;
using MS.Internal.Serialization;

namespace System.Xaml;

/// <summary>Creates the converters that the XAML schema itself selects, without reflection.</summary>
internal static class XamlFrameworkConverters
{
    /// <summary>Maps each converter type selected by the schema to a construction call that the compiler can see.</summary>
    private static readonly Dictionary<Type, Func<object>> Factories = new()
    {
        [typeof(StringConverter)] = static () => new StringConverter(),
        [typeof(BooleanConverter)] = static () => new BooleanConverter(),
        [typeof(ByteConverter)] = static () => new ByteConverter(),
        [typeof(SByteConverter)] = static () => new SByteConverter(),
        [typeof(Int16Converter)] = static () => new Int16Converter(),
        [typeof(UInt16Converter)] = static () => new UInt16Converter(),
        [typeof(Int32Converter)] = static () => new Int32Converter(),
        [typeof(UInt32Converter)] = static () => new UInt32Converter(),
        [typeof(Int64Converter)] = static () => new Int64Converter(),
        [typeof(UInt64Converter)] = static () => new UInt64Converter(),
        [typeof(SingleConverter)] = static () => new SingleConverter(),
        [typeof(DoubleConverter)] = static () => new DoubleConverter(),
        [typeof(DecimalConverter)] = static () => new DecimalConverter(),
        [typeof(CharConverter)] = static () => new CharConverter(),
        [typeof(TimeSpanConverter)] = static () => new TimeSpanConverter(),
        [typeof(GuidConverter)] = static () => new GuidConverter(),
        [typeof(CultureInfoConverter)] = static () => new CultureInfoConverter(),
        [typeof(UriTypeConverter)] = static () => new UriTypeConverter(),
        [typeof(DateTimeConverter2)] = static () => new DateTimeConverter2(),
        [typeof(DateTimeOffsetConverter2)] = static () => new DateTimeOffsetConverter2(),
        [typeof(TypeTypeConverter)] = static () => new TypeTypeConverter(),
        [typeof(Replacements.TypeListConverter)] = static () => new Replacements.TypeListConverter(),
        [typeof(EventConverter)] = static () => new EventConverter(),
        [typeof(StringValueSerializer)] = static () => new StringValueSerializer(),
    };

    /// <summary>Creates a converter that the schema selects by itself.</summary>
    /// <param name="type">The requested converter type.</param>
    /// <param name="instance">The new converter, or null when the type is not one the schema selects.</param>
    /// <returns>Whether the type is one the schema selects.</returns>
    internal static bool TryCreate(Type type, out object? instance)
    {
        if (Factories.TryGetValue(type, out var create))
        {
            instance = create();
            return true;
        }

        instance = null;
        return false;
    }
}
