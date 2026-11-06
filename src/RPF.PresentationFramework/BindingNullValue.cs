// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Data.SqlTypes;

namespace System.Windows.Data;

/// <summary>Resolves WPF binding null-like values and their source representations.</summary>
internal static class BindingNullValue
{
    /// <summary>Creates built-in SQL null values without runtime reflection.</summary>
    private static readonly Dictionary<Type, Func<object>> SqlNullFactories = new()
    {
        [typeof(SqlBinary)] = static () => SqlBinary.Null,
        [typeof(SqlBoolean)] = static () => SqlBoolean.Null,
        [typeof(SqlByte)] = static () => SqlByte.Null,
        [typeof(SqlBytes)] = static () => SqlBytes.Null,
        [typeof(SqlChars)] = static () => SqlChars.Null,
        [typeof(SqlDateTime)] = static () => SqlDateTime.Null,
        [typeof(SqlDecimal)] = static () => SqlDecimal.Null,
        [typeof(SqlDouble)] = static () => SqlDouble.Null,
        [typeof(SqlGuid)] = static () => SqlGuid.Null,
        [typeof(SqlInt16)] = static () => SqlInt16.Null,
        [typeof(SqlInt32)] = static () => SqlInt32.Null,
        [typeof(SqlInt64)] = static () => SqlInt64.Null,
        [typeof(SqlMoney)] = static () => SqlMoney.Null,
        [typeof(SqlSingle)] = static () => SqlSingle.Null,
        [typeof(SqlString)] = static () => SqlString.Null,
        [typeof(SqlXml)] = static () => SqlXml.Null,
    };

    /// <summary>Checks whether a value represents a CLR, database, or SQL null.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>Whether the value is null-like.</returns>
    internal static bool IsNull(object? value) => value is null || Convert.IsDBNull(value) || value is INullable { IsNull: true };

    /// <summary>Gets the WPF null representation for a source type.</summary>
    /// <param name="type">The declared source type.</param>
    /// <returns>The typed null, CLR null, or unavailable sentinel.</returns>
    internal static object? ForType(Type type)
    {
        if (typeof(INullable).IsAssignableFrom(type))
        {
            return GetSqlNull(type);
        }

        return !type.IsValueType || Nullable.GetUnderlyingType(type) is not null ? null : DependencyProperty.UnsetValue;
    }

    /// <summary>Gets built-in SQL nulls directly and uses registered metadata for custom SQL types.</summary>
    /// <param name="type">The SQL nullable type.</param>
    /// <returns>The public static Null value, or null when no such member exists.</returns>
    private static object? GetSqlNull(Type type)
    {
        if (SqlNullFactories.TryGetValue(type, out var factory))
        {
            return factory();
        }

        var field = RPF.RuntimeTypeRegistry.GetPublicStaticField(type, "Null");
        return field is not null ? field.GetValue(null) : RPF.RuntimeTypeRegistry.GetPublicStaticProperty(type, "Null")?.GetValue(null);
    }
}
