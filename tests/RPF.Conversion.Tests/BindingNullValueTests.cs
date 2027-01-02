// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Data.SqlTypes;
using System.Windows;
using System.Windows.Data;

namespace RPF.Validation;

/// <summary>Checks binding null representations with Native AOT metadata registration.</summary>
public sealed class BindingNullValueTests
{
    /// <summary>Every built-in SQL null is created without registering its metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BuiltInSqlTypesProduceTypedNulls()
    {
        Type[] types =
        [
            typeof(SqlBinary), typeof(SqlBoolean), typeof(SqlByte), typeof(SqlBytes),
            typeof(SqlChars), typeof(SqlDateTime), typeof(SqlDecimal), typeof(SqlDouble),
            typeof(SqlGuid), typeof(SqlInt16), typeof(SqlInt32), typeof(SqlInt64),
            typeof(SqlMoney), typeof(SqlSingle), typeof(SqlString), typeof(SqlXml),
        ];

        foreach (var type in types)
        {
            var result = BindingNullValue.ForType(type);
            await Assert.That(result?.GetType()).IsEqualTo(type);
            await Assert.That(result is INullable { IsNull: true }).IsTrue();
            await Assert.That(BindingNullValue.IsNull(result)).IsTrue();
        }
    }

    /// <summary>Registered custom SQL types expose both static fields and static properties.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredCustomTypesResolveNullMembers()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(FieldNullable));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(PropertyNullable));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(NoNullMember));

        await Assert.That(BindingNullValue.ForType(typeof(FieldNullable))).IsSameReferenceAs(FieldNullable.Null);
        await Assert.That(BindingNullValue.ForType(typeof(PropertyNullable))).IsSameReferenceAs(PropertyNullable.Null);
        await Assert.That(BindingNullValue.ForType(typeof(NoNullMember))).IsNull();
    }

    /// <summary>Unregistered custom types report the missing metadata in registered-only mode.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CustomTypeRequiresRegistrationWithoutReflectionFallback()
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(BindingNullValue.ForType(typeof(UnregisteredNullable))).IsSameReferenceAs(UnregisteredNullable.Null);
        }
        else
        {
            var error = await Assert.That(static () => BindingNullValue.ForType(typeof(UnregisteredNullable)))
                .Throws<RuntimeTypeRegistrationException>();
            await Assert.That(error!.Message).Contains("RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T))");
        }
    }

    /// <summary>CLR and database nulls are classified and represented according to their declared type.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClrAndDatabaseNullsUseExpectedRepresentations()
    {
        await Assert.That(BindingNullValue.IsNull(null)).IsTrue();
        await Assert.That(BindingNullValue.IsNull(DBNull.Value)).IsTrue();
        await Assert.That(BindingNullValue.IsNull(new SqlInt32(1))).IsFalse();
        await Assert.That(BindingNullValue.IsNull("value")).IsFalse();
        await Assert.That(BindingNullValue.ForType(typeof(string))).IsNull();
        await Assert.That(BindingNullValue.ForType(typeof(int?))).IsNull();
        await Assert.That(BindingNullValue.ForType(typeof(int))).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Provides a static field for registered metadata lookup.</summary>
    public sealed class FieldNullable : INullable
    {
        /// <summary>The custom null value.</summary>
        public static readonly FieldNullable Null = new();

        /// <summary>Gets whether this value is null.</summary>
        public bool IsNull => true;
    }

    /// <summary>Provides a static property for registered metadata lookup.</summary>
    public sealed class PropertyNullable : INullable
    {
        /// <summary>Gets the custom null value.</summary>
        public static PropertyNullable Null { get; } = new();

        /// <summary>Gets whether this value is null.</summary>
        public bool IsNull => true;
    }

    /// <summary>Provides a registered type without a null member.</summary>
    public sealed class NoNullMember : INullable
    {
        /// <summary>Gets whether this value is null.</summary>
        public bool IsNull => false;
    }

    /// <summary>Provides a custom null type intentionally omitted from the registry.</summary>
    public sealed class UnregisteredNullable : INullable
    {
        /// <summary>Gets the custom null value.</summary>
        public static UnregisteredNullable Null { get; } = new();

        /// <summary>Gets whether this value is null.</summary>
        public bool IsNull => true;
    }
}
