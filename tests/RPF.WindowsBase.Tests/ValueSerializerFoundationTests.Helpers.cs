// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides actual application subclasses and callback contexts for serializer tests.</summary>
public sealed partial class ValueSerializerFoundationTests
{
    /// <summary>Obtains the real CLR descriptor used by the property selection tests.</summary>
    /// <param name="name">The requested CLR property name.</param>
    /// <returns>The real descriptor.</returns>
    private static PropertyDescriptor Property(string name) => TypeDescriptor.GetProperties(typeof(PropertyHost))[name] ?? throw new InvalidOperationException(name);

    /// <summary>Captures the actual first error without substituting it.</summary>
    /// <param name="action">The actual request.</param>
    /// <returns>The original error or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Supplies an actual property override of the value type's serializer.</summary>
    public sealed class PropertyHost
    {
        /// <summary>Gets or sets the custom value.</summary>
        [ValueSerializer(typeof(PropertySerializer))]
        public Parcel Value { get; set; } = new(SampleUnits);
    }

    /// <summary>A real user serializer with lossless invariant text conversion.</summary>
    public class ParcelSerializer : ValueSerializer
    {
        /// <inheritdoc/>
        public override bool CanConvertFromString(string? value, IValueSerializerContext? context) => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);

        /// <inheritdoc/>
        public override bool CanConvertToString(object? value, IValueSerializerContext? context) => value is Parcel;

        /// <inheritdoc/>
        public override object ConvertFromString(string? value, IValueSerializerContext? context) =>
            new Parcel(int.Parse(value ?? throw new FormatException("Missing parcel units."), CultureInfo.InvariantCulture));

        /// <inheritdoc/>
        public override string ConvertToString(object? value, IValueSerializerContext? context) =>
            value is Parcel parcel ? parcel.Units.ToString(CultureInfo.InvariantCulture) : throw GetConvertToException(value, typeof(string));

        /// <inheritdoc/>
        public override IEnumerable<Type> TypeReferences(object? value, IValueSerializerContext? context) => [typeof(Parcel)];
    }

    /// <summary>A distinct property serializer selected ahead of type metadata.</summary>
    public sealed class PropertySerializer : ParcelSerializer;

    /// <summary>Exposes the actual protected base error helpers.</summary>
    public sealed class BaseProbe : ValueSerializer
    {
        /// <summary>Gets the unsupported input error.</summary>
        /// <param name="value">The unsupported value.</param>
        /// <returns>The constructed error.</returns>
        public Exception FromError(object? value) => GetConvertFromException(value);

        /// <summary>Gets the unsupported output error.</summary>
        /// <param name="value">The unsupported value.</param>
        /// <param name="type">The requested type.</param>
        /// <returns>The constructed error.</returns>
        public Exception ToError(object? value, Type? type) => GetConvertToException(value, type);
    }

    /// <summary>Detects accidental object formatting on an unsupported path.</summary>
    public sealed class UnsupportedValue
    {
        /// <summary>Gets the number of actual formatting callbacks.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public override string ToString()
        {
            Calls++;
            return "unexpected-format";
        }
    }

    /// <summary>Provides serializer selection callbacks without a fake property engine.</summary>
    public sealed class CallbackContext : IValueSerializerContext
    {
        /// <summary>Gets or sets the context-owned serializer.</summary>
        public ValueSerializer? Selected { get; set; }

        /// <summary>Gets or sets an actual callback used for reentry or failure tests.</summary>
        public Action? BeforeSelection { get; set; }

        /// <summary>Gets the number of type requests.</summary>
        public int TypeCalls { get; private set; }

        /// <summary>Gets the number of property requests.</summary>
        public int PropertyCalls { get; private set; }

        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IValueSerializerContext) ? this : null;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public ValueSerializer? GetValueSerializerFor(Type? type)
        {
            TypeCalls++;
            BeforeSelection?.Invoke();
            return Selected;
        }

        /// <inheritdoc/>
        public ValueSerializer? GetValueSerializerFor(PropertyDescriptor? descriptor)
        {
            PropertyCalls++;
            BeforeSelection?.Invoke();
            return Selected;
        }
    }

    /// <summary>Represents an invalid abstract serializer declaration.</summary>
    public abstract class AbstractSerializer : ValueSerializer
    {
        /// <inheritdoc/>
        public abstract override object ConvertFromString(string? value, IValueSerializerContext? context);
    }

    /// <summary>Throws the exact error whose identity must be preserved.</summary>
    public sealed class ThrowingSerializer : ValueSerializer
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingSerializer"/> class.</summary>
        public ThrowingSerializer() => throw Failure;

        /// <summary>Gets the user callback error.</summary>
        public static Exception Failure { get; } = new InvalidOperationException("serializer-constructor");
    }

    /// <summary>Captures synchronous callback checks for awaited assertions on the test context.</summary>
    private sealed class CallbackObservations
    {
        /// <summary>The concrete conditions observed by this test's callbacks.</summary>
        private readonly ConcurrentQueue<(bool Condition, string Message)> _observations = new();

        /// <summary>Records a condition at the point where the callback observes it.</summary>
        /// <param name="condition">The already evaluated condition.</param>
        /// <param name="message">The original assertion message.</param>
        public void Record(bool condition, string message) => _observations.Enqueue((condition, message));

        /// <summary>Asserts every captured condition after the synchronous callbacks finish.</summary>
        /// <returns>The completed assertions.</returns>
        public async Task VerifyAsync()
        {
            while (_observations.TryDequeue(out var observation))
            {
                await Assert.That(observation.Condition).IsTrue().Because(observation.Message);
            }
        }
    }

    /// <summary>A value with an actual serializer attribute.</summary>
    /// <param name="Units">The real value.</param>
    [ValueSerializer(typeof(ParcelSerializer))]
    public sealed record Parcel(int Units);

    /// <summary>Declares an invalid serializer base type.</summary>
    /// <param name="Units">The real value.</param>
    [ValueSerializer(typeof(string))]
    public sealed record InvalidValue(int Units);

    /// <summary>Declares a serializer that cannot be constructed.</summary>
    /// <param name="Units">The real value.</param>
    [ValueSerializer(typeof(AbstractSerializer))]
    public sealed record AbstractValue(int Units);

    /// <summary>Declares a serializer whose actual constructor fails.</summary>
    /// <param name="Units">The real value.</param>
    [ValueSerializer(typeof(ThrowingSerializer))]
    public sealed record ThrowingValue(int Units);

    /// <summary>Exercises the BCL attribute's public assembly-qualified string constructor.</summary>
    /// <param name="Units">The real value.</param>
    [ValueSerializer("RPF.WindowsBase.Tests.ValueSerializerFoundationTests+ParcelSerializer, RPF.WindowsBase.Tests")]
    public sealed record NamedValue(int Units);

    /// <summary>Distinguishes unresolved names from deliberately null serializer metadata.</summary>
    /// <param name="Units">The real value.</param>
    [ValueSerializer("RPF.WindowsBase.Tests.ValueSerializerFoundationTests+MissingSerializer, RPF.WindowsBase.Tests")]
    public sealed record UnresolvedValue(int Units);
}
