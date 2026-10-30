// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks every additional nullable whitelist slot in private factory delegates.</summary>
/// <remarks>
/// Source-derived from DynamicMethodRuntime.LoadArguments and Emit_CastTo at
/// dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d: fixed nullable slots
/// use unbox.any. Runtime nullable unboxing accepts null or an exact underlying box.
/// These expectations are not native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Null and exact underlying boxes survive all additional nullable fixed slots.</summary>
    /// <param name="kind">The underlying whitelist type.</param>
    /// <param name="nullValue">Whether the nullable slot has no value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Byte", false)]
    [Arguments("Byte", true)]
    [Arguments("SByte", false)]
    [Arguments("SByte", true)]
    [Arguments("Short", false)]
    [Arguments("Short", true)]
    [Arguments("UShort", false)]
    [Arguments("UShort", true)]
    [Arguments("UInt", false)]
    [Arguments("UInt", true)]
    [Arguments("Long", false)]
    [Arguments("Long", true)]
    [Arguments("ULong", false)]
    [Arguments("ULong", true)]
    [Arguments("Char", false)]
    [Arguments("Char", true)]
    [Arguments("Float", false)]
    [Arguments("Float", true)]
    [Arguments("Double", false)]
    [Arguments("Double", true)]
    [Arguments("Decimal", false)]
    [Arguments("Decimal", true)]
    [Arguments("DateTime", false)]
    [Arguments("DateTime", true)]
    [Arguments("Guid", false)]
    [Arguments("Guid", true)]
    [Arguments("IntPtr", false)]
    [Arguments("IntPtr", true)]
    [Arguments("UIntPtr", false)]
    [Arguments("UIntPtr", true)]
    [Arguments("TimeSpan", false)]
    [Arguments("TimeSpan", true)]
    public async Task ElevatedPrivateFactoryPreservesAdditionalNullableValue(string kind, bool nullValue)
    {
        var original = nullValue ? null : GetPrimitiveFactoryValue(kind);
        var state = new PrimitiveFactoryCallState();
        using var writer = await CreateNullableMatrixFactoryWriter();

        try
        {
            StartNullableMatrixFactory(writer, kind, original, state);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<NullableMatrixFactoryRoot>();
            var result = (NullableMatrixFactoryRoot)writer.Result!;
            await Assert.That(result.Value).IsEqualTo(original);
            await Assert.That(result.Box).IsSameReferenceAs(original);
            await Assert.That(state.Calls).IsEqualTo(1);

            await AssertNullableMatrixValue(original, result.Value);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Checks nullness and the representation of an unboxed nullable value.</summary>
    /// <param name="original">The original null or underlying box.</param>
    /// <param name="value">The value returned by the factory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertNullableMatrixValue(object? original, object? value)
    {
        if (original is null)
        {
            await Assert.That(value).IsNull();
        }
        else
        {
            await Assert.That(value).IsNotNull();
            await AssertPrimitiveRepresentation(original, value!);
        }
    }

    /// <summary>Grants private access to the exact nullable factory owner.</summary>
    /// <returns>The configured writer.</returns>
    private static async Task<XamlObjectWriter> CreateNullableMatrixFactoryWriter()
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var method = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(method).IsNotNull();
        var permission = method!.Invoke(null, [typeof(NullableMatrixFactoryRoot)]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
        return new(new(), settings);
    }

    /// <summary>Writes the same original box to nullable and object slots.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="kind">The typed factory suffix.</param>
    /// <param name="original">The original null or underlying box.</param>
    /// <param name="state">The invocation state.</param>
    private static void StartNullableMatrixFactory(XamlObjectWriter writer, string kind, object? original, PrimitiveFactoryCallState state)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(NullableMatrixFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue($"Create{kind}");
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(original);
        writer.WriteValue(original);
        writer.WriteValue(state);
        writer.WriteEndMember();
    }

    /// <summary>Provides typed private factories behind incompatible public candidates.</summary>
    public sealed class NullableMatrixFactoryRoot
    {
        /// <summary>The error raised if an incompatible public candidate runs.</summary>
        private const string IncompatiblePublicCandidateMessage = "Incompatible public candidate must not run.";

        /// <summary>Initializes a new instance of the <see cref="NullableMatrixFactoryRoot"/> class.</summary>
        /// <param name="value">The unboxed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        private NullableMatrixFactoryRoot(object? value, object? box, PrimitiveFactoryCallState state)
        {
            state.Calls++;
            Value = value;
            Box = box;
        }

        /// <summary>Gets the value after the typed call.</summary>
        public object? Value { get; }

        /// <summary>Gets the accompanying original box.</summary>
        public object? Box { get; }

        /// <summary>Roots the private byte overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateByte()
        {
            _ = (Func<byte?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateByte;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private sbyte overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateSByte()
        {
            _ = (Func<sbyte?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateSByte;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private short overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateShort()
        {
            _ = (Func<short?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateShort;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private ushort overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateUShort()
        {
            _ = (Func<ushort?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateUShort;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private uint overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateUInt()
        {
            _ = (Func<uint?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateUInt;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private long overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateLong()
        {
            _ = (Func<long?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateLong;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private ulong overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateULong()
        {
            _ = (Func<ulong?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateULong;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private char overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateChar()
        {
            _ = (Func<char?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateChar;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private float overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateFloat()
        {
            _ = (Func<float?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateFloat;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private double overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateDouble()
        {
            _ = (Func<double?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateDouble;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private decimal overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateDecimal()
        {
            _ = (Func<decimal?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateDecimal;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private DateTime overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateDateTime()
        {
            _ = (Func<DateTime?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateDateTime;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private Guid overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateGuid()
        {
            _ = (Func<Guid?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateGuid;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private IntPtr overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateIntPtr()
        {
            _ = (Func<IntPtr?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateIntPtr;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private UIntPtr overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateUIntPtr()
        {
            _ = (Func<UIntPtr?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateUIntPtr;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private TimeSpan overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static NullableMatrixFactoryRoot CreateTimeSpan()
        {
            _ = (Func<TimeSpan?, object?, PrimitiveFactoryCallState, NullableMatrixFactoryRoot>)CreateTimeSpan;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Boxes the typed value after the factory invocation has entered its body.</summary>
        /// <typeparam name="T">The fixed factory parameter type.</typeparam>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateTyped<T>(T? value, object? box, PrimitiveFactoryCallState state)
            where T : struct => new(value, box, state);

        /// <summary>Accepts the original byte value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateByte(byte? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original sbyte value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateSByte(sbyte? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original short value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateShort(short? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original ushort value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateUShort(ushort? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original uint value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateUInt(uint? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original long value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateLong(long? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original ulong value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateULong(ulong? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original char value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateChar(char? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original float value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateFloat(float? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original double value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateDouble(double? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original decimal value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateDecimal(decimal? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original DateTime value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateDateTime(DateTime? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original Guid value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateGuid(Guid? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original IntPtr value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateIntPtr(IntPtr? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original UIntPtr value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateUIntPtr(UIntPtr? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original TimeSpan value through a fixed nullable parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static NullableMatrixFactoryRoot CreateTimeSpan(TimeSpan? value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);
    }
}
