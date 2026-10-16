// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Small application-owned types used by serializer behavior contracts.</summary>
public sealed partial class DateTimeValueSerializerTests
{
    /// <summary>The bounded physical-thread wait.</summary>
    private const int WorkerTimeoutSeconds = 10;

    /// <summary>A full-precision sample fraction.</summary>
    private const int FractionTicks = 1_234_567;

    /// <summary>The fraction whose trailing zeros should be omitted.</summary>
    private const int TrailingFractionTicks = 1_200_000;

    /// <summary>The explicit lexical offset in minutes.</summary>
    private const int SampleOffsetMinutes = 150;

    /// <summary>The number of physical culture workers.</summary>
    private const int WorkerCount = 2;

    /// <summary>The number of explicit context requests in the reentry contract.</summary>
    private const int ExpectedContextCalls = 2;

    /// <summary>A deliberately malformed input.</summary>
    private const string InvalidText = "invalid";

    /// <summary>The invariant full-precision sample text.</summary>
    private const string CanonicalText = "2026-10-16T12:34:56.1234567Z";

    /// <summary>Gets the full-precision UTC sample.</summary>
    private static DateTime UtcValue => new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Utc).AddTicks(FractionTicks);

    /// <summary>Reads through the public serializer API.</summary>
    /// <param name="serializer">The selected serializer.</param>
    /// <param name="text">The input text.</param>
    /// <param name="context">Optional application services.</param>
    /// <returns>The parsed value.</returns>
    private static DateTime Parse(ValueSerializer serializer, string text, IValueSerializerContext? context = null) => (DateTime)serializer.ConvertFromString(text, context);

    /// <summary>Captures the actual exception identity.</summary>
    /// <param name="action">The public operation.</param>
    /// <returns>The original exception, if any.</returns>
    private static Exception? Capture(Func<object?> action)
    {
        try
        {
            _ = action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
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

    /// <summary>Detects accidental user formatting.</summary>
    private sealed class HostileValue
    {
        /// <summary>Gets the number of attempted user callbacks.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        [SuppressMessage("StyleSharp", "SST1485", Justification = "The hostile callback proves that unsupported values are never formatted.")]
        public override string ToString()
        {
            Calls++;
            throw new InvalidOperationException("User formatting must not run.");
        }
    }

    /// <summary>Provides metadata with different precedence.</summary>
    private sealed class DateHost
    {
        /// <summary>Gets or sets an ordinary date.</summary>
        public DateTime Plain { get; set; }

        /// <summary>Gets or sets an attributed date.</summary>
        [ValueSerializer(typeof(SelectedSerializer))]
        public DateTime Attributed { get; set; }

        /// <summary>Gets or sets a date with a declared property converter.</summary>
        [TypeConverter(typeof(DatePropertyConverter))]
        public DateTime Converted { get; set; }
    }

    /// <summary>Supplies an application serializer through reflection.</summary>
    private sealed class SelectedSerializer : ValueSerializer;

    /// <summary>Supplies a real property converter before the built-in type serializer.</summary>
    private sealed class DatePropertyConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            value is string ? DateTime.MinValue : base.ConvertFrom(context, culture, value);

        /// <inheritdoc/>
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => "property-converter";
    }

    /// <summary>Either selects an application serializer or rejects any unexpected callback.</summary>
    /// <param name="selected">The optional application-owned selection.</param>
    private sealed class DateContext(ValueSerializer? selected = null) : IValueSerializerContext
    {
        /// <summary>Gets the number of attempted callbacks.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets or sets an application callback used by factory discovery.</summary>
        public Func<ValueSerializer>? Selection { get; set; }

        /// <inheritdoc/>
        public IContainer? Container => throw Failure();

        /// <inheritdoc/>
        public object? Instance => throw Failure();

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => throw Failure();

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => throw Failure();

        /// <inheritdoc/>
        public bool OnComponentChanging() => throw Failure();

        /// <inheritdoc/>
        public void OnComponentChanged() => throw Failure();

        /// <inheritdoc/>
        public ValueSerializer GetValueSerializerFor(Type type)
        {
            Calls++;
            return Selection?.Invoke() ?? selected ?? throw new InvalidOperationException("Unexpected type selection.");
        }

        /// <inheritdoc/>
        public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor)
        {
            Calls++;
            return Selection?.Invoke() ?? selected ?? throw new InvalidOperationException("Unexpected property selection.");
        }

        /// <summary>Records an unexpected conversion-service callback.</summary>
        /// <returns>The original failure.</returns>
        private InvalidOperationException Failure()
        {
            Calls++;
            return new("A direct conversion must not consult context services.");
        }
    }
}
