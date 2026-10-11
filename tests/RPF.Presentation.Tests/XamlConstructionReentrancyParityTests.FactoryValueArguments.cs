// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks fixed primitive arguments on elevated factory invocation.</summary>
/// <remarks>
/// Source-derived from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d:
/// ClrObjectRuntime.GetFactoryMethod binds public candidates before the elevated retry;
/// DynamicMethodRuntime.LoadArguments unboxes each original value argument with unbox.any.
/// These expectations are not native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>A non-default integer value used in factory arguments.</summary>
    private const int ValueFactoryNumber = 137;

    /// <summary>Exact grants preserve primitive values and the identity of an accompanying boxed argument.</summary>
    /// <param name="privateFactory">Whether the selected factory is private.</param>
    /// <param name="enabled">The Boolean argument.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ElevatedFactoryPreservesFixedPrimitiveArguments(bool privateFactory, bool enabled)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureValueFactoryAccess(settings, privateFactory);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            object boxedNumber = ValueFactoryNumber;
            object boxedBoolean = enabled;
            StartValueFactory(writer, privateFactory ? "CreatePrivate" : "CreateInternal", boxedNumber, boxedBoolean, boxedNumber, boxedBoolean);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<ValueArgumentFactoryRoot>();
            var result = (ValueArgumentFactoryRoot)writer.Result!;
            await Assert.That(result.Number).IsEqualTo(ValueFactoryNumber);
            await Assert.That(result.Enabled).IsEqualTo(enabled);
            await Assert.That(result.BoxedNumber).IsSameReferenceAs(boxedNumber);
            await Assert.That(result.BoxedBoolean).IsSameReferenceAs(boxedBoolean);
            await Assert.That(result.Selected).IsEqualTo(privateFactory ? "private" : "internal");
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Unboxing a null primitive argument propagates the critical null-reference failure.</summary>
    /// <param name="privateFactory">Whether the selected factory is private.</param>
    /// <param name="nullNumber">Whether the integer slot is null instead of the Boolean slot.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ElevatedFactoryRejectsNullPrimitiveArgument(bool privateFactory, bool nullNumber)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureValueFactoryAccess(settings, privateFactory);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            StartValueFactory(writer, privateFactory ? "CreatePrivate" : "CreateInternal", nullNumber ? null : ValueFactoryNumber, nullNumber ? true : null, null, null);
            await Assert.That(() => writer.WriteEndObject()).Throws<NullReferenceException>();
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Configures the exact private owner or its assembly.</summary>
    /// <param name="settings">The settings receiving access.</param>
    /// <param name="privateFactory">Whether private access is required.</param>
    /// <returns>The assertion task.</returns>
    private static async Task ConfigureValueFactoryAccess(XamlObjectWriterSettings settings, bool privateFactory)
    {
        if (!privateFactory)
        {
            await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
            return;
        }

        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var method = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(method).IsNotNull();
        var permission = method!.Invoke(null, [typeof(ValueArgumentFactoryRoot)]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
    }

    /// <summary>Writes the original arguments for a value factory.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="method">The factory name.</param>
    /// <param name="number">The integer argument.</param>
    /// <param name="enabled">The Boolean argument.</param>
    /// <param name="boxedNumber">The boxed integer identity marker.</param>
    /// <param name="boxedBoolean">The boxed Boolean identity marker.</param>
    private static void StartValueFactory(XamlObjectWriter writer, string method, object? number, object? enabled, object? boxedNumber, object? boxedBoolean)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ValueArgumentFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(method);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(number);
        writer.WriteValue(enabled);
        writer.WriteValue(boxedNumber);
        writer.WriteValue(boxedBoolean);
        writer.WriteEndMember();
    }

    /// <summary>A fixed-arity primitive factory owner with incompatible public candidates.</summary>
    public sealed class ValueArgumentFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ValueArgumentFactoryRoot"/> class.</summary>
        /// <param name="selected">The selected factory.</param>
        /// <param name="number">The integer value.</param>
        /// <param name="enabled">The Boolean value.</param>
        /// <param name="boxedNumber">The integer box.</param>
        /// <param name="boxedBoolean">The Boolean box.</param>
        private ValueArgumentFactoryRoot(string selected, int number, bool enabled, object? boxedNumber, object? boxedBoolean)
        {
            Selected = selected;
            Number = number;
            Enabled = enabled;
            BoxedNumber = boxedNumber;
            BoxedBoolean = boxedBoolean;
        }

        /// <summary>Gets the selected factory.</summary>
        public string Selected { get; }

        /// <summary>Gets the integer value.</summary>
        public int Number { get; }

        /// <summary>Gets the Boolean value.</summary>
        public bool Enabled { get; }

        /// <summary>Gets the integer box.</summary>
        public object? BoxedNumber { get; }

        /// <summary>Gets the Boolean box.</summary>
        public object? BoxedBoolean { get; }

        /// <summary>Provides an incompatible public candidate.</summary>
        /// <returns>A public marker.</returns>
        public static ValueArgumentFactoryRoot CreateInternal() => new("public", 0, false, null, null);

        /// <summary>Preserves the private candidate while providing an incompatible public candidate.</summary>
        /// <returns>A public marker.</returns>
        public static ValueArgumentFactoryRoot CreatePrivate()
        {
            _ = (Func<int, bool, object?, object?, ValueArgumentFactoryRoot>)CreatePrivate;
            return CreateInternal();
        }

        /// <summary>Accepts primitive values under assembly access.</summary>
        /// <param name="number">The integer value.</param>
        /// <param name="enabled">The Boolean value.</param>
        /// <param name="boxedNumber">The integer box.</param>
        /// <param name="boxedBoolean">The Boolean box.</param>
        /// <returns>The original values and references.</returns>
        internal static ValueArgumentFactoryRoot CreateInternal(int number, bool enabled, object? boxedNumber, object? boxedBoolean) => new("internal", number, enabled, boxedNumber, boxedBoolean);

        /// <summary>Accepts primitive values under private access.</summary>
        /// <param name="number">The integer value.</param>
        /// <param name="enabled">The Boolean value.</param>
        /// <param name="boxedNumber">The integer box.</param>
        /// <param name="boxedBoolean">The Boolean box.</param>
        /// <returns>The original values and references.</returns>
        private static ValueArgumentFactoryRoot CreatePrivate(int number, bool enabled, object? boxedNumber, object? boxedBoolean) => new("private", number, enabled, boxedNumber, boxedBoolean);
    }
}
