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
    public Task CapabilitiesAndUnsupportedValues()
    {
        var serializer = new DateTimeValueSerializer();
        var hostile = new HostileValue();
        Require(!serializer.CanConvertFromString(null, null), "Null text is unsupported.");
        foreach (var text in new[] { string.Empty, " ", InvalidText, "2026-02-30", CanonicalText })
        {
            Require(serializer.CanConvertFromString(text, null), "Non-null capability does not validate text contents.");
        }

        Require(serializer.CanConvertToString(DateTime.MinValue, null), "Boxed DateTime is supported.");
        Require(!serializer.CanConvertToString(null, null), "Null output is unsupported.");
        Require(!serializer.CanConvertToString(hostile, null), "Other objects are unsupported.");
        Require(!serializer.CanConvertToString(DateTimeOffset.MinValue, null), "DateTimeOffset is a different value type.");
        Require(Capture(() => serializer.ConvertFromString(null, null)) is NotSupportedException, "Null parsing uses its documented exception.");
        Require(Capture(() => serializer.ConvertToString(null, null)) is NotSupportedException, "Null formatting uses its documented exception.");
        Require(Capture(() => serializer.ConvertToString(hostile, null)) is NotSupportedException, "Wrong-type formatting uses its documented exception.");
        Require(hostile.Calls == 0, "No capability or error path invokes an application ToString.");
        return Task.CompletedTask;
    }

    /// <summary>Normal and boundary values retain full public tick and kind information.</summary>
    /// <param name="kind">The public date kind.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(DateTimeKind.Unspecified)]
    [Arguments(DateTimeKind.Utc)]
    [Arguments(DateTimeKind.Local)]
    public Task TickAndKindRoundTrips(DateTimeKind kind)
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
            Require(parsed.Ticks == value.Ticks && parsed.Kind == value.Kind, "DateTime equality alone is insufficient: ticks and Kind must both survive.");
        }

        using var references = serializer.TypeReferences(values[0], null).GetEnumerator();
        Require(!references.MoveNext(), "The canonical inherited type-reference behavior remains available.");
        return Task.CompletedTask;
    }

    /// <summary>Accepted partial dates, offsets, whitespace and extra precision follow the selected BCL policy.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task LexicalFormsPreserveSpecifiedMeaning()
    {
        var serializer = new DateTimeValueSerializer();
        Require(
            serializer.ConvertToString(new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Utc).AddTicks(TrailingFractionTicks), null) == "2026-10-16T12:34:56.12Z",
            "The writer trims trailing fraction zeroes.");
        Require(serializer.ConvertToString(new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Utc).AddTicks(1), null) == "2026-10-16T12:34:56.0000001Z", "The writer preserves a single 100-ns tick.");
        Require(Parse(serializer, "2026").Ticks == new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified).Ticks, "Year-only input begins that year.");
        Require(Parse(serializer, "2026-10").Ticks == new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Unspecified).Ticks, "Year-month input begins that month.");
        var dateOnly = Parse(serializer, "2026-10-16");
        Require(
            dateOnly.Kind == DateTimeKind.Unspecified && dateOnly.Ticks == new DateTime(2026, 10, 16, 0, 0, 0, DateTimeKind.Unspecified).Ticks,
            "A date-only value preserves its calendar date without acquiring a zone.");
        Require(Parse(serializer, " 2026-10-16T12:34:56.1234567Z ").Ticks == UtcValue.Ticks, "Surrounding whitespace is accepted.");
        Require(Parse(serializer, "2026-10-16T12:34:56.12345678Z").Ticks == UtcValue.Ticks + 1, "Additional fraction digits follow BCL rounding.");
        var offset = Parse(serializer, "2026-10-16T12:34:56.1234567+02:30");
        Require(
            offset.Kind == DateTimeKind.Local && offset.ToUniversalTime().Ticks == UtcValue.AddMinutes(-SampleOffsetMinutes).Ticks,
            "An explicit offset preserves the instant, not the original wall-clock ticks.");
        var wideOffset = Parse(serializer, "2026-10-16T12:34:56+14:01");
        Require(wideOffset.ToUniversalTime().Ticks == new DateTime(2026, 10, 15, 22, 33, 56, DateTimeKind.Utc).Ticks, "The selected BCL parser accepts this offset; it is not strict XML validation.");
        var todayBefore = DateOnly.FromDateTime(DateTime.Today);
        var timeOnly = Parse(serializer, "12:34:56Z");
        var todayAfter = DateOnly.FromDateTime(DateTime.Today);
        var timeOnlyDate = DateOnly.FromDateTime(timeOnly);
        Require(
            timeOnly.Kind == DateTimeKind.Utc && (timeOnlyDate == todayBefore || timeOnlyDate == todayAfter),
            "Time-only text depends on today's local calendar date, including a midnight boundary.");
        return Task.CompletedTask;
    }

    /// <summary>Malformed text fails at conversion even though string capability is general.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task MalformedTextUsesFormatException()
    {
        var serializer = new DateTimeValueSerializer();
        foreach (var text in new[] { string.Empty, " ", InvalidText, "2026-02-30T00:00:00Z", "2026-10-16T24:00:00Z", "2026-10-16T12:34:60Z", "16/10/2026", "2026-10-16t12:34:56z" })
        {
            Require(serializer.CanConvertFromString(text, null), "Capability does not pre-parse malformed text.");
            Require(Capture(() => serializer.ConvertFromString(text, null)) is FormatException, "The original BCL malformed-text exception escapes.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Nonexistent local wall times retain the selected BCL normalization rather than a false tick guarantee.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task LocalDstGapNormalizationIsExplicit()
    {
        var serializer = new DateTimeValueSerializer();
        var value = new DateTime(2026, 3, 8, 2, 30, 0, DateTimeKind.Local);
        var parsed = Parse(serializer, serializer.ConvertToString(value, null));
        Require(parsed.Kind == DateTimeKind.Local, "Local kind survives a local offset.");
        if (TimeZoneInfo.Local.Id is "America/New_York" or "Eastern Standard Time")
        {
            Require(TimeZoneInfo.Local.IsInvalidTime(value), "The dedicated New York gate exercises an actual DST gap.");
            Require(parsed.Ticks == value.AddHours(1).Ticks, "The nonexistent 02:30 normalizes to 03:30 under the accepted BCL policy.");
        }
        else if (!TimeZoneInfo.Local.IsInvalidTime(value))
        {
            Require(parsed.Ticks == value.Ticks, "An ordinary local wall time roundtrips unchanged.");
        }
        else
        {
            Require(parsed.ToUniversalTime().Ticks == value.ToUniversalTime().Ticks, "Other invalid local wall times follow their BCL instant interpretation.");
        }

        return Task.CompletedTask;
    }

    /// <summary>The builtin remains subordinate to context, descriptor and current provider metadata.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DiscoveryPreservesPrecedenceAndSingletonIdentity()
    {
        var properties = TypeDescriptor.GetProperties(new DateHost());
        var converter = new DatePropertyConverter();
        Require(converter.CanConvertFrom(typeof(string)) && converter.CanConvertTo(typeof(string)), "The declared converter supports both actual directions.");
        var plain = properties[nameof(DateHost.Plain)] ?? throw new InvalidOperationException();
        var attributed = properties[nameof(DateHost.Attributed)] ?? throw new InvalidOperationException();
        var converted = properties[nameof(DateHost.Converted)] ?? throw new InvalidOperationException();
        var builtin = ValueSerializer.GetSerializerFor(typeof(DateTime));
        Require(builtin?.GetType() == typeof(DateTimeValueSerializer), "Discovery returns the canonical public named type.");
        Require(ReferenceEquals(builtin, ValueSerializer.GetSerializerFor(plain)), "Type and plain-property discovery share the stateless builtin.");
        Require(ValueSerializer.GetSerializerFor(attributed) is SelectedSerializer, "Property serializer metadata wins.");
        Require(ValueSerializer.GetSerializerFor(converted)?.ConvertToString(DateTime.MinValue, null) == "property-converter", "The property converter still precedes the builtin.");
        var selected = new SelectedSerializer();
        var context = new DateContext(selected);
        Require(ReferenceEquals(selected, ValueSerializer.GetSerializerFor(typeof(DateTime), context)), "Type context selection wins.");
        Require(ReferenceEquals(selected, ValueSerializer.GetSerializerFor(plain, context)), "Property context selection wins.");
        var constructor = typeof(ValueSerializerAttribute).GetConstructor([typeof(Type)]) ?? throw new InvalidOperationException();
        var none = (ValueSerializerAttribute)constructor.Invoke([null]);
        Require(
            ValueSerializer.GetSerializerFor(TypeDescriptor.CreateProperty(typeof(DateHost), nameof(DateHost.Plain), typeof(DateTime), none)) is null,
            "Explicit null metadata suppresses the builtin.");
        var provider = TypeDescriptor.AddAttributes(typeof(DateTime), new ValueSerializerAttribute(typeof(SelectedSerializer)));
        try
        {
            Require(ValueSerializer.GetSerializerFor(typeof(DateTime)) is SelectedSerializer, "New provider metadata is immediately observable.");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(DateTime));
        }

        Require(ReferenceEquals(builtin, ValueSerializer.GetSerializerFor(typeof(DateTime))), "Removing provider metadata restores the same builtin.");
        return Task.CompletedTask;
    }

    /// <summary>Two physical threads use one stateless builtin with different cultures and unused contexts.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ConcurrentCulturesDoNotInvokeContexts()
    {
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
                    Require(start.SignalAndWait(TimeSpan.FromSeconds(WorkerTimeoutSeconds)), "Both physical threads must reach the shared serializer together.");
                    var context = new DateContext();
                    Require(serializer.CanConvertFromString(InvalidText, context) && serializer.CanConvertToString(UtcValue, context), "Capabilities do not query context services.");
                    Require(serializer.ConvertToString(UtcValue, context) == CanonicalText, "The writer is invariant under both physical-thread cultures.");
                    var parsed = Parse(serializer, CanonicalText, context);
                    Require(parsed.Ticks == UtcValue.Ticks && parsed.Kind == DateTimeKind.Utc && context.Calls == 0, "Parsing does not invoke contexts or lose precision/kind.");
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
            Require(thread.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)), "Each physical worker must finish within the timeout.");
        }

        if (firstFailure is not null)
        {
            throw firstFailure;
        }

        Require(threadIds[0] != 0 && threadIds[1] != 0 && threadIds[0] != threadIds[1], "The culture contract ran on two distinct physical threads.");
        return Task.CompletedTask;
    }

    /// <summary>Context failures and nested discovery retain their application-owned authority.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ContextFailureAndReentryRemainObservable()
    {
        var failure = new InvalidOperationException("Original context failure.");
        var context = new DateContext { Selection = () => throw failure };
        Require(ReferenceEquals(Capture(() => ValueSerializer.GetSerializerFor(typeof(DateTime), context)), failure), "The builtin cannot mask a context's original error.");
        context.Selection = static () => ValueSerializer.GetSerializerFor(typeof(DateTime)) ?? throw new InvalidOperationException();
        var selected = ValueSerializer.GetSerializerFor(typeof(DateTime), context);
        Require(ReferenceEquals(selected, ValueSerializer.GetSerializerFor(typeof(DateTime))), "A context can perform ordinary nested discovery without a cache or lock.");
        Require(context.Calls == ExpectedContextCalls, "Each public request invokes the context once.");
        return Task.CompletedTask;
    }
}
