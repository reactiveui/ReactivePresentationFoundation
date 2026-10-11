// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks WPF's OPC signature time patterns.</summary>
public sealed class SignatureTimeFormatTests
{
    /// <summary>The six OPC names map to the same format patterns as WPF.</summary>
    /// <param name="format">The OPC format name.</param>
    /// <param name="expected">The expected formatted value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("YYYY-MM-DDThh:mm:ss.sTZD", "2005-07-28T19:20:45.7+00:00")]
    [Arguments("YYYY-MM-DDThh:mm:ssTZD", "2005-07-28T19:20:45+00:00")]
    [Arguments("YYYY-MM-DDThh:mmTZD", "2005-07-28T19:20+00:00")]
    [Arguments("YYYY-MM-DD", "2005-07-28")]
    [Arguments("YYYY-MM", "2005-07")]
    [Arguments("YYYY", "2005")]
    public async Task FormatsSupportedPatterns(string format, string expected)
    {
        var time = new DateTime(2005, 7, 28, 19, 20, 45, 789, DateTimeKind.Utc);
        await Assert.That(SignatureTimeFormat.IsValid(format)).IsTrue();
        await Assert.That(SignatureTimeFormat.Format(time, format)).IsEqualTo(expected);
    }

    /// <summary>Missing date components default to the first day and month.</summary>
    /// <param name="format">The OPC format name.</param>
    /// <param name="value">The value to parse.</param>
    /// <param name="year">The expected year.</param>
    /// <param name="month">The expected month.</param>
    /// <param name="day">The expected day.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("YYYY-MM-DD", "2005-07-28", 2005, 7, 28)]
    [Arguments("YYYY-MM", "2005-07", 2005, 7, 1)]
    [Arguments("YYYY", "2005", 2005, 1, 1)]
    public async Task ParsesDatePatterns(string format, string value, int year, int month, int day)
    {
        DateTime expected = new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);
        await Assert.That(SignatureTimeFormat.Parse(value, format)).IsEqualTo(expected);
    }

    /// <summary>A Z suffix and surrounding whitespace follow WPF's parsing rules.</summary>
    /// <param name="format">The OPC format name.</param>
    /// <param name="value">The value to parse.</param>
    /// <param name="second">The expected seconds.</param>
    /// <param name="millisecond">The expected milliseconds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("YYYY-MM-DDThh:mm:ss.sTZD", " 2005-07-28T19:20:45.7Z ", 45, 700)]
    [Arguments("YYYY-MM-DDThh:mm:ssTZD", " 2005-07-28T19:20:45Z ", 45, 0)]
    [Arguments("YYYY-MM-DDThh:mmTZD", " 2005-07-28T19:20Z ", 0, 0)]
    public async Task ParsesUtcSuffix(string format, string value, int second, int millisecond)
    {
        var parsed = SignatureTimeFormat.Parse(value, format);
        var expected = new DateTime(2005, 7, 28, 19, 20, second, millisecond, DateTimeKind.Utc).ToLocalTime();
        await Assert.That(parsed).IsEqualTo(expected);
        await Assert.That(parsed.Kind).IsEqualTo(DateTimeKind.Local);
    }

    /// <summary>Numeric offsets are converted to local time when parsed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParsesNumericOffset()
    {
        const int OffsetHours = 2;
        var expected = new DateTimeOffset(2005, 7, 28, 19, 20, 45, TimeSpan.FromHours(OffsetHours)).LocalDateTime;
        var actual = SignatureTimeFormat.Parse("2005-07-28T19:20:45+02:00", "YYYY-MM-DDThh:mm:ssTZD");
        await Assert.That(actual).IsEqualTo(expected);
        await Assert.That(actual.Kind).IsEqualTo(DateTimeKind.Local);
    }

    /// <summary>Malformed names and values are rejected without culture-dependent fallback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RejectsInvalidFormatsAndValues()
    {
        await Assert.That(SignatureTimeFormat.Default).IsEqualTo("YYYY-MM-DDThh:mm:ss.sTZD");
        await Assert.That(SignatureTimeFormat.IsValid("yyyy-MM-dd")).IsFalse();
        await Assert.That(static () => SignatureTimeFormat.IsValid(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => SignatureTimeFormat.Format(DateTime.MinValue, "invalid")).Throws<FormatException>();
        await Assert.That(static () => SignatureTimeFormat.Parse("2005", "invalid")).Throws<FormatException>();
        await Assert.That(static () => SignatureTimeFormat.Parse("2005-07-28T19:20:45.75Z", SignatureTimeFormat.Default)).Throws<FormatException>();
        await Assert.That(static () => SignatureTimeFormat.Parse("2005-02-29", "YYYY-MM-DD")).Throws<FormatException>();
    }
}
