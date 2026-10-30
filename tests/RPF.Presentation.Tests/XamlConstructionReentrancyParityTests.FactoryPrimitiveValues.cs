// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks fixed value slots and original boxes during elevated factory calls.</summary>
/// <remarks>
/// Source-derived from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d:
/// DynamicMethodRuntime.LoadArguments and Emit_CastTo emit unbox.any for fixed value slots.
/// These expectations are not native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The distinctive byte supplied to fixed factory slots.</summary>
    private const byte PrimitiveFactoryByteValue = 211;

    /// <summary>Preserves exact values and the accompanying original box.</summary>
    /// <param name="kind">The fixed value parameter type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Byte")]
    [Arguments("SByte")]
    [Arguments("Short")]
    [Arguments("UShort")]
    [Arguments("UInt")]
    [Arguments("Long")]
    [Arguments("ULong")]
    [Arguments("Char")]
    [Arguments("Float")]
    [Arguments("Double")]
    [Arguments("Decimal")]
    [Arguments("DateTime")]
    [Arguments("Guid")]
    [Arguments("IntPtr")]
    [Arguments("UIntPtr")]
    [Arguments("TimeSpan")]
    public async Task ElevatedPrivateFactoryPreservesAdditionalFixedValue(string kind)
    {
        var original = GetPrimitiveFactoryValue(kind);
        var state = new PrimitiveFactoryCallState();
        using var writer = await CreatePrimitiveFactoryWriter();

        try
        {
            StartPrimitiveFactory(writer, kind, original, original, state);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<PrimitiveFactoryRoot>();
            var result = (PrimitiveFactoryRoot)writer.Result!;
            await Assert.That(result.Value).IsEqualTo(original);
            await Assert.That(result.Box).IsSameReferenceAs(original);
            await Assert.That(state.Calls).IsEqualTo(1);
            await AssertPrimitiveRepresentation(original, result.Value);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Null fails unboxing before body entry for primitive and structured values.</summary>
    /// <param name="kind">The fixed value parameter type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Byte")]
    [Arguments("Double")]
    [Arguments("Decimal")]
    [Arguments("DateTime")]
    [Arguments("Guid")]
    [Arguments("IntPtr")]
    [Arguments("UIntPtr")]
    [Arguments("TimeSpan")]
    public async Task ElevatedPrivateFactoryRejectsAdditionalNullValueBeforeBody(string kind)
    {
        var state = new PrimitiveFactoryCallState();
        using var writer = await CreatePrimitiveFactoryWriter();

        try
        {
            StartPrimitiveFactory(writer, kind, null, null, state);
            await Assert.That(() => writer.WriteEndObject()).Throws<NullReferenceException>();
            await Assert.That(state.Calls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A binder-compatible byte cannot be widened by fixed-slot unboxing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedPrivateFactoryRejectsByteToLongWideningBeforeBody()
    {
        var state = new PrimitiveFactoryCallState();
        using var writer = await CreatePrimitiveFactoryWriter();

        try
        {
            object original = PrimitiveFactoryByteValue;
            StartPrimitiveFactory(writer, "Long", original, original, state);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<InvalidCastException>();
            await Assert.That(state.Calls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Checks the representation of values whose equality omits some details.</summary>
    /// <param name="original">The original boxed value.</param>
    /// <param name="actual">The value returned by the factory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertPrimitiveRepresentation(object original, object actual)
    {
        if (original is float single)
        {
            await Assert.That(BitConverter.SingleToInt32Bits((float)actual)).IsEqualTo(BitConverter.SingleToInt32Bits(single));
        }
        else if (original is double number)
        {
            await Assert.That(BitConverter.DoubleToInt64Bits((double)actual)).IsEqualTo(BitConverter.DoubleToInt64Bits(number));
        }
        else if (original is decimal amount)
        {
            await AssertDecimalRepresentation(amount, (decimal)actual);
        }
        else if (original is DateTime instant)
        {
            await Assert.That(((DateTime)actual).ToBinary()).IsEqualTo(instant.ToBinary());
        }
    }

    /// <summary>Checks all decimal bits, including sign and scale.</summary>
    /// <param name="expected">The original decimal.</param>
    /// <param name="actual">The returned decimal.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertDecimalRepresentation(decimal expected, decimal actual)
    {
        var expectedBits = decimal.GetBits(expected);
        var actualBits = decimal.GetBits(actual);

        for (var index = 0; index < expectedBits.Length; index++)
        {
            await Assert.That(actualBits[index]).IsEqualTo(expectedBits[index]);
        }
    }

    /// <summary>Creates distinctive boxed values including signed zero and decimal scale.</summary>
    /// <param name="kind">The parameter type.</param>
    /// <returns>The original box.</returns>
    private static object GetPrimitiveFactoryValue(string kind)
    {
        const sbyte sbyteValue = -107;
        const short shortValue = -30_123;
        const ushort ushortValue = 60_123;
        const uint uintValue = 4_000_000_123U;
        const long longValue = -8_000_000_000_000_000_123L;
        const ulong ulongValue = 18_000_000_000_000_000_123UL;

        return kind switch
        {
            "Byte" => PrimitiveFactoryByteValue,
            "SByte" => sbyteValue,
            "Short" => shortValue,
            "UShort" => ushortValue,
            "UInt" => uintValue,
            "Long" => longValue,
            "ULong" => ulongValue,
            _ => GetOtherPrimitiveFactoryValue(kind),
        };
    }

    /// <summary>Creates nonintegral and structured values for fixed factory parameters.</summary>
    /// <param name="kind">The parameter type.</param>
    /// <returns>The original box.</returns>
    private static object GetOtherPrimitiveFactoryValue(string kind)
    {
        const int decimalLowBits = 12_300;
        const byte decimalScale = 4;
        const long dateTimeTicks = 638_999_999_999_999_999L;

        return kind switch
        {
            "Char" => '\uD834',
            "Float" => BitConverter.Int32BitsToSingle(int.MinValue),
            "Double" => BitConverter.Int64BitsToDouble(long.MinValue),
            "Decimal" => new decimal(decimalLowBits, 0, 0, true, decimalScale),
            "DateTime" => new DateTime(dateTimeTicks, DateTimeKind.Utc),
            "Guid" => new Guid("c52f33b0-621a-4dd4-a76d-891081bfb2d9"),
            _ => GetRemainingPrimitiveFactoryValue(kind),
        };
    }

    /// <summary>Creates portable pointer and duration values for fixed factory parameters.</summary>
    /// <param name="kind">The parameter type.</param>
    /// <returns>The original box.</returns>
    private static object GetRemainingPrimitiveFactoryValue(string kind)
    {
        const int signedPointerValue = -1_234_567;
        const uint unsignedPointerValue = 3_000_000_123U;
        const long timeSpanTicks = -987_654_321_012_345L;

        return kind switch
        {
            "IntPtr" => new IntPtr(signedPointerValue),
            "UIntPtr" => new UIntPtr(unsignedPointerValue),
            "TimeSpan" => new TimeSpan(timeSpanTicks),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
    }

    /// <summary>Grants private access to the exact typed factory owner.</summary>
    /// <returns>The configured writer.</returns>
    private static async Task<XamlObjectWriter> CreatePrimitiveFactoryWriter()
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var method = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(method).IsNotNull();
        var permission = method!.Invoke(null, [typeof(PrimitiveFactoryRoot)]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
        return new(new(), settings);
    }

    /// <summary>Writes the original value and box with call-local body-entry tracking.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="kind">The typed factory suffix.</param>
    /// <param name="value">The original value argument.</param>
    /// <param name="box">The identity marker.</param>
    /// <param name="state">The invocation state.</param>
    private static void StartPrimitiveFactory(XamlObjectWriter writer, string kind, object? value, object? box, PrimitiveFactoryCallState state)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(PrimitiveFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue($"Create{kind}");
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(value);
        writer.WriteValue(box);
        writer.WriteValue(state);
        writer.WriteEndMember();
    }

    /// <summary>Tracks factory entry without shared mutable state.</summary>
    public sealed class PrimitiveFactoryCallState
    {
        /// <summary>Gets or sets the number of entries.</summary>
        public int Calls { get; set; }
    }

    /// <summary>Provides typed private factories behind incompatible public candidates.</summary>
    public sealed class PrimitiveFactoryRoot
    {
        /// <summary>The error raised if an incompatible public candidate runs.</summary>
        private const string IncompatiblePublicCandidateMessage = "Incompatible public candidate must not run.";

        /// <summary>Initializes a new instance of the <see cref="PrimitiveFactoryRoot"/> class.</summary>
        /// <param name="value">The unboxed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        private PrimitiveFactoryRoot(object value, object? box, PrimitiveFactoryCallState state)
        {
            state.Calls++;
            Value = value;
            Box = box;
        }

        /// <summary>Gets the value after the typed call.</summary>
        public object Value { get; }

        /// <summary>Gets the accompanying original box.</summary>
        public object? Box { get; }

        /// <summary>Roots the private byte overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateByte()
        {
            _ = (Func<byte, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateByte;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private sbyte overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateSByte()
        {
            _ = (Func<sbyte, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateSByte;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private short overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateShort()
        {
            _ = (Func<short, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateShort;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private ushort overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateUShort()
        {
            _ = (Func<ushort, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateUShort;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private uint overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateUInt()
        {
            _ = (Func<uint, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateUInt;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private long overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateLong()
        {
            _ = (Func<long, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateLong;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private ulong overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateULong()
        {
            _ = (Func<ulong, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateULong;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private char overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateChar()
        {
            _ = (Func<char, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateChar;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private float overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateFloat()
        {
            _ = (Func<float, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateFloat;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private double overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateDouble()
        {
            _ = (Func<double, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateDouble;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private decimal overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateDecimal()
        {
            _ = (Func<decimal, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateDecimal;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private DateTime overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateDateTime()
        {
            _ = (Func<DateTime, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateDateTime;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private Guid overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateGuid()
        {
            _ = (Func<Guid, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateGuid;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private IntPtr overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateIntPtr()
        {
            _ = (Func<IntPtr, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateIntPtr;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private UIntPtr overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateUIntPtr()
        {
            _ = (Func<UIntPtr, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateUIntPtr;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Roots the private TimeSpan overload and forces public binding failure.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static PrimitiveFactoryRoot CreateTimeSpan()
        {
            _ = (Func<TimeSpan, object?, PrimitiveFactoryCallState, PrimitiveFactoryRoot>)CreateTimeSpan;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Boxes the typed value after the factory invocation has entered its body.</summary>
        /// <typeparam name="T">The fixed factory parameter type.</typeparam>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateTyped<T>(T value, object? box, PrimitiveFactoryCallState state)
            where T : struct => new(value, box, state);

        /// <summary>Accepts the original byte value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateByte(byte value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original sbyte value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateSByte(sbyte value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original short value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateShort(short value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original ushort value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateUShort(ushort value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original uint value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateUInt(uint value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original long value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateLong(long value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original ulong value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateULong(ulong value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original char value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateChar(char value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original float value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateFloat(float value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original double value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateDouble(double value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original decimal value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateDecimal(decimal value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original DateTime value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateDateTime(DateTime value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original Guid value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateGuid(Guid value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original IntPtr value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateIntPtr(IntPtr value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original UIntPtr value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateUIntPtr(UIntPtr value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);

        /// <summary>Accepts the original TimeSpan value through a fixed parameter.</summary>
        /// <param name="value">The typed value.</param>
        /// <param name="box">The original box.</param>
        /// <param name="state">The call-local state.</param>
        /// <returns>The value and original box.</returns>
        private static PrimitiveFactoryRoot CreateTimeSpan(TimeSpan value, object? box, PrimitiveFactoryCallState state) => CreateTyped(value, box, state);
    }
}
