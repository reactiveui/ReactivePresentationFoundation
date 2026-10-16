// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the documented API and explicit date serialization policies.</summary>
[NotInParallel]
public sealed partial class DateTimeValueSerializerTests
{
    /// <summary>Capabilities report supported input kinds without parsing or user formatting.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task CapabilitiesAndUnsupportedValues()
    {
        var serializer = new DateTimeValueSerializer();
        var hostile = new HostileValue();
        await Assert.That(!serializer.CanConvertFromString(null, null)).IsTrue().Because("Null text is unsupported.");
        foreach (var text in new[] { string.Empty, " ", InvalidText, "2026-02-30", CanonicalText })
        {
            await Assert.That(serializer.CanConvertFromString(text, null)).IsTrue().Because("Non-null capability does not validate text contents.");
        }

        await Assert.That(serializer.CanConvertToString(DateTime.MinValue, null)).IsTrue().Because("Boxed DateTime is supported.");
        await Assert.That(!serializer.CanConvertToString(null, null)).IsTrue().Because("Null output is unsupported.");
        await Assert.That(!serializer.CanConvertToString(hostile, null)).IsTrue().Because("Other objects are unsupported.");
        await Assert.That(!serializer.CanConvertToString(DateTimeOffset.MinValue, null)).IsTrue().Because("DateTimeOffset is a different value type.");
        await Assert.That(Capture(() => serializer.ConvertFromString(null, null)) is NotSupportedException).IsTrue().Because("Null parsing uses its documented exception.");
        await Assert.That(Capture(() => serializer.ConvertToString(null, null)) is NotSupportedException).IsTrue().Because("Null formatting uses its documented exception.");
        await Assert.That(Capture(() => serializer.ConvertToString(hostile, null)) is NotSupportedException).IsTrue().Because("Wrong-type formatting uses its documented exception.");
        await Assert.That(hostile.Calls == 0).IsTrue().Because("No capability or error path invokes an application ToString.");
    }

    /// <summary>Normal and boundary values retain full public tick and kind information.</summary>
    /// <param name="kind">The public date kind.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(DateTimeKind.Unspecified)]
    [Arguments(DateTimeKind.Utc)]
    [Arguments(DateTimeKind.Local)]
    public async Task TickAndKindRoundTrips(DateTimeKind kind)
    {
        var serializer = new DateTimeValueSerializer();
        var values = new[]
        {
            new DateTime(DateTime.MinValue.Ticks, kind), new DateTime(DateTime.MaxValue.Ticks, kind),
            new DateTime(2024, 2, 29, 0, 0, 0, kind).AddTicks(1), new DateTime(2026, 10, 16, 12, 34, 56, kind).AddTicks(FractionTicks),
        };
        foreach (var value in values)
        {
            var parsed = (DateTime)serializer.ConvertFromString(serializer.ConvertToString(value, null), null);
            await Assert.That(parsed.Ticks == value.Ticks && parsed.Kind == value.Kind).IsTrue().Because("DateTime equality alone is insufficient: ticks and Kind must both survive.");
        }

        using var references = serializer.TypeReferences(values[0], null).GetEnumerator();
        await Assert.That(!references.MoveNext()).IsTrue().Because("The canonical inherited type-reference behavior remains available.");
    }

    /// <summary>Accepted partial dates, offsets, whitespace and extra precision follow the selected BCL policy.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task LexicalFormsPreserveSpecifiedMeaning()
    {
        var serializer = new DateTimeValueSerializer();
        await Assert.That(
            serializer.ConvertToString(new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Utc).AddTicks(TrailingFractionTicks), null) == "2026-10-16T12:34:56.12Z").IsTrue()
                .Because("The writer trims trailing fraction zeroes.");
        await Assert.That(serializer.ConvertToString(new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Utc).AddTicks(1), null) == "2026-10-16T12:34:56.0000001Z").IsTrue()
            .Because("The writer preserves a single 100-ns tick.");
        await Assert.That(Parse(serializer, "2026").Ticks == new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified).Ticks).IsTrue().Because("Year-only input begins that year.");
        await Assert.That(Parse(serializer, "2026-10").Ticks == new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Unspecified).Ticks).IsTrue().Because("Year-month input begins that month.");
        var dateOnly = Parse(serializer, "2026-10-16");
        await Assert.That(
            dateOnly.Kind == DateTimeKind.Unspecified && dateOnly.Ticks == new DateTime(2026, 10, 16, 0, 0, 0, DateTimeKind.Unspecified).Ticks).IsTrue()
                .Because("A date-only value preserves its calendar date without acquiring a zone.");
        await Assert.That(Parse(serializer, " 2026-10-16T12:34:56.1234567Z ").Ticks == UtcValue.Ticks).IsTrue().Because("Surrounding whitespace is accepted.");
        await Assert.That(Parse(serializer, "2026-10-16T12:34:56.12345678Z").Ticks == UtcValue.Ticks + 1).IsTrue().Because("Additional fraction digits follow BCL rounding.");
        var offset = Parse(serializer, "2026-10-16T12:34:56.1234567+02:30");
        await Assert.That(
            offset.Kind == DateTimeKind.Local && offset.ToUniversalTime().Ticks == UtcValue.AddMinutes(-SampleOffsetMinutes).Ticks).IsTrue()
                .Because("An explicit offset preserves the instant, not the original wall-clock ticks.");
        var wideOffset = Parse(serializer, "2026-10-16T12:34:56+14:01");
        await Assert.That(wideOffset.ToUniversalTime().Ticks == new DateTime(2026, 10, 15, 22, 33, 56, DateTimeKind.Utc).Ticks).IsTrue()
            .Because("The selected BCL parser accepts this offset; it is not strict XML validation.");
        var todayBefore = DateOnly.FromDateTime(DateTime.Today);
        var timeOnly = Parse(serializer, "12:34:56Z");
        var todayAfter = DateOnly.FromDateTime(DateTime.Today);
        var timeOnlyDate = DateOnly.FromDateTime(timeOnly);
        await Assert.That(
            timeOnly.Kind == DateTimeKind.Utc && (timeOnlyDate == todayBefore || timeOnlyDate == todayAfter)).IsTrue()
                .Because("Time-only text depends on today's local calendar date, including a midnight boundary.");
    }

    /// <summary>Malformed text fails at conversion even though string capability is general.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task MalformedTextUsesFormatException()
    {
        var serializer = new DateTimeValueSerializer();
        foreach (var text in new[]
        {
            string.Empty, " ", InvalidText, "2026-02-30T00:00:00Z", "2026-10-16T24:00:01Z", "2026-10-16T24:00:00.0000001Z",
            "2026-10-16T12:34:60Z", "16/10/2026", "2026-10-16t12:34:56z",
        })
        {
            await Assert.That(serializer.CanConvertFromString(text, null)).IsTrue().Because("Capability does not pre-parse malformed text.");
            await Assert.That(Capture(() => serializer.ConvertFromString(text, null)) is FormatException).IsTrue().Because("The original BCL malformed-text exception escapes.");
        }
    }

    /// <summary>End-of-day text follows the corresponding native WPF runtime policy.</summary>
    /// <param name="text">An exact end-of-day timestamp.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("2026-10-16T24:00:00Z")]
    [Arguments("2026-10-16T24:00:00.0000000Z")]
    public async Task EndOfDayTextFollowsRuntimePolicy(string text)
    {
        var serializer = new DateTimeValueSerializer();
        await Assert.That(serializer.CanConvertFromString(text, null)).IsTrue();
#if NET11_0_OR_GREATER
        var parsed = Parse(serializer, text);
        await Assert.That(parsed.Ticks).IsEqualTo(new DateTime(2026, 10, 17, 0, 0, 0, DateTimeKind.Utc).Ticks);
        await Assert.That(parsed.Kind).IsEqualTo(DateTimeKind.Utc);
#else
        await Assert.That(Capture(() => serializer.ConvertFromString(text, null)) is FormatException).IsTrue();
#endif
    }

    /// <summary>Nonexistent local wall times retain the selected BCL normalization rather than a false tick guarantee.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task LocalDstGapNormalizationIsExplicit()
    {
        var serializer = new DateTimeValueSerializer();
        var value = new DateTime(2026, 3, 8, 2, 30, 0, DateTimeKind.Local);
        var parsed = Parse(serializer, serializer.ConvertToString(value, null));
        await Assert.That(parsed.Kind == DateTimeKind.Local).IsTrue().Because("Local kind survives a local offset.");
        if (TimeZoneInfo.Local.Id is "America/New_York" or "Eastern Standard Time")
        {
            await Assert.That(TimeZoneInfo.Local.IsInvalidTime(value)).IsTrue().Because("The dedicated New York gate exercises an actual DST gap.");
            await Assert.That(parsed.Ticks == value.AddHours(1).Ticks).IsTrue().Because("The nonexistent 02:30 normalizes to 03:30 under the accepted BCL policy.");
        }
        else if (!TimeZoneInfo.Local.IsInvalidTime(value))
        {
            await Assert.That(parsed.Ticks == value.Ticks).IsTrue().Because("An ordinary local wall time roundtrips unchanged.");
        }
        else
        {
            await Assert.That(parsed.ToUniversalTime().Ticks == value.ToUniversalTime().Ticks).IsTrue().Because("Other invalid local wall times follow their BCL instant interpretation.");
        }
    }

    /// <summary>The builtin remains subordinate to context, descriptor and current provider metadata.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task DiscoveryPreservesPrecedenceAndSingletonIdentity()
    {
        var properties = TypeDescriptor.GetProperties(new DateHost());
        var converter = new DatePropertyConverter();
        await Assert.That(converter.CanConvertFrom(typeof(string)) && converter.CanConvertTo(typeof(string))).IsTrue().Because("The declared converter supports both actual directions.");
        var plain = properties[nameof(DateHost.Plain)] ?? throw new InvalidOperationException();
        var attributed = properties[nameof(DateHost.Attributed)] ?? throw new InvalidOperationException();
        var converted = properties[nameof(DateHost.Converted)] ?? throw new InvalidOperationException();
        var builtin = ValueSerializer.GetSerializerFor(typeof(DateTime));
        await Assert.That(builtin?.GetType() == typeof(DateTimeValueSerializer)).IsTrue().Because("Discovery returns the canonical public named type.");
        await Assert.That(ReferenceEquals(builtin, ValueSerializer.GetSerializerFor(plain))).IsTrue().Because("Type and plain-property discovery share the stateless builtin.");
        await Assert.That(ValueSerializer.GetSerializerFor(attributed) is SelectedSerializer).IsTrue().Because("Property serializer metadata wins.");
        await Assert.That(ValueSerializer.GetSerializerFor(converted)?.ConvertToString(DateTime.MinValue, null) == "property-converter").IsTrue()
            .Because("The property converter still precedes the builtin.");
        var selected = new SelectedSerializer();
        var context = new DateContext(selected);
        await Assert.That(ReferenceEquals(selected, ValueSerializer.GetSerializerFor(typeof(DateTime), context))).IsTrue().Because("Type context selection wins.");
        await Assert.That(ReferenceEquals(selected, ValueSerializer.GetSerializerFor(plain, context))).IsTrue().Because("Property context selection wins.");
        var constructor = typeof(ValueSerializerAttribute).GetConstructor([typeof(Type)]) ?? throw new InvalidOperationException();
        var none = (ValueSerializerAttribute)constructor.Invoke([null]);
        await Assert.That(
            ValueSerializer.GetSerializerFor(TypeDescriptor.CreateProperty(typeof(DateHost), nameof(DateHost.Plain), typeof(DateTime), none)) is null).IsTrue()
                .Because("Explicit null metadata suppresses the builtin.");
        var provider = TypeDescriptor.AddAttributes(typeof(DateTime), new ValueSerializerAttribute(typeof(SelectedSerializer)));
        try
        {
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(DateTime)) is SelectedSerializer).IsTrue().Because("New provider metadata is immediately observable.");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(DateTime));
        }

        await Assert.That(ReferenceEquals(builtin, ValueSerializer.GetSerializerFor(typeof(DateTime)))).IsTrue().Because("Removing provider metadata restores the same builtin.");
    }

    /// <summary>Two physical threads use one stateless builtin with different cultures and unused contexts.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ConcurrentCulturesDoNotInvokeContexts()
    {
        var observations = new CallbackObservations();
        var serializer = ValueSerializer.GetSerializerFor(typeof(DateTime)) ?? throw new InvalidOperationException();
        using var start = new Barrier(WorkerCount);
        var threadIds = new int[WorkerCount];
        Exception? firstFailure = null;
        var cultures = new[] { "fr-FR", "ar-SA" };
        var threads = new Thread[WorkerCount];
        for (var worker = 0; worker < WorkerCount; worker++)
        {
            var index = worker;
            var culture = cultures[index];
            threads[index] = new(() =>
            {
                var original = CultureInfo.CurrentCulture;
                try
                {
                    CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                    threadIds[index] = Environment.CurrentManagedThreadId;
                    observations.Record(start.SignalAndWait(TimeSpan.FromSeconds(WorkerTimeoutSeconds)), "Both physical threads must reach the shared serializer together.");
                    var context = new DateContext();
                    observations.Record(serializer.CanConvertFromString(InvalidText, context) && serializer.CanConvertToString(UtcValue, context), "Capabilities do not query context services.");
                    observations.Record(serializer.ConvertToString(UtcValue, context) == CanonicalText, "The writer is invariant under both physical-thread cultures.");
                    var parsed = Parse(serializer, CanonicalText, context);
                    observations.Record(parsed.Ticks == UtcValue.Ticks && parsed.Kind == DateTimeKind.Utc && context.Calls == 0, "Parsing does not invoke contexts or lose precision/kind.");
                }
                catch (Exception error)
                {
                    _ = Interlocked.CompareExchange(ref firstFailure, error, null);
                }
                finally
                {
                    CultureInfo.CurrentCulture = original;
                }
            }) { IsBackground = true };
        }

        foreach (var thread in threads)
        {
            thread.Start();
        }

        foreach (var thread in threads)
        {
            observations.Record(thread.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)), "Each physical worker must finish within the timeout.");
        }

        if (firstFailure is not null)
        {
            throw firstFailure;
        }

        observations.Record(threadIds[0] != 0 && threadIds[1] != 0 && threadIds[0] != threadIds[1], "The culture contract ran on two distinct physical threads.");
        await observations.VerifyAsync();
    }

    /// <summary>Context failures and nested discovery retain their application-owned authority.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ContextFailureAndReentryRemainObservable()
    {
        var failure = new InvalidOperationException("Original context failure.");
        var context = new DateContext { Selection = () => throw failure };
        await Assert.That(ReferenceEquals(Capture(() => ValueSerializer.GetSerializerFor(typeof(DateTime), context)), failure)).IsTrue().Because("The builtin cannot mask a context's original error.");
        context.Selection = static () => ValueSerializer.GetSerializerFor(typeof(DateTime)) ?? throw new InvalidOperationException();
        var selected = ValueSerializer.GetSerializerFor(typeof(DateTime), context);
        await Assert.That(ReferenceEquals(selected, ValueSerializer.GetSerializerFor(typeof(DateTime)))).IsTrue().Because("A context can perform ordinary nested discovery without a cache or lock.");
        await Assert.That(context.Calls == ExpectedContextCalls).IsTrue().Because("Each public request invokes the context once.");
    }
}
