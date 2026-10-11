// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Security;
using System.Windows.Markup;
using System.Xaml;
using System.Xml;
using XamlParseException = System.Windows.Markup.XamlParseException;

namespace RPF.Presentation.Tests;

/// <summary>Verifies presentation XAML exception classification and wrapping.</summary>
public sealed class PresentationXamlErrorTests
{
    /// <summary>The message used for the original parse exception.</summary>
    private const string OriginalExceptionMessage = "original";

    /// <summary>The number of a supplied line used to test fallback coordinates.</summary>
    private const int FallbackLineNumber = 8;

    /// <summary>The position of a supplied line used to test fallback coordinates.</summary>
    private const int FallbackLinePosition = 13;

    /// <summary>The line number retained from an exception with partial coordinates.</summary>
    private const int NoLineNumber = 0;

    /// <summary>The line position reported when no coordinate is available.</summary>
    private const int NoLinePosition = 0;

    /// <summary>The line position retained from an exception with partial coordinates.</summary>
    private const int PartialLinePosition = 7;

    /// <summary>The line number reported by the XML exception.</summary>
    private const int XmlLineNumber = 4;

    /// <summary>The line position reported by the XML exception.</summary>
    private const int XmlLinePosition = 11;

    /// <summary>The line number reported by the XAML exception.</summary>
    private const int XamlLineNumber = 5;

    /// <summary>The line position reported by the XAML exception.</summary>
    private const int XamlLinePosition = 9;

    /// <summary>The line number reported by a line-info object without its has-line-info gate.</summary>
    private const int AvailableLineNumber = 3;

    /// <summary>The line position reported by a line-info object without its has-line-info gate.</summary>
    private const int AvailableLinePosition = 6;

    /// <summary>The reflected presentation error helper type.</summary>
    private static readonly Type ErrorHelper = typeof(XamlParseException).Assembly.GetType("System.Windows.Markup.PresentationXamlErrors", true)!;

    /// <summary>Reuses an inner presentation exception and fills only missing URI and coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapReusesInnerExceptionAndFillsMissingContext()
    {
        Uri baseUri = new("file:///presentation.xaml");
        XamlParseException original = new(OriginalExceptionMessage);
        InvalidOperationException outer = new("outer", original);
        XamlParseException result = Wrap(outer, new TestLineInfo(FallbackLineNumber, FallbackLinePosition, false), baseUri);

        await Assert.That(result).IsSameReferenceAs(original);
        await Assert.That(result.BaseUri).IsEqualTo(baseUri);
        await Assert.That(result.LineNumber).IsEqualTo(FallbackLineNumber);
        await Assert.That(result.LinePosition).IsEqualTo(FallbackLinePosition);
    }

    /// <summary>Preserves an existing URI and partial coordinates on a reused parse exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapPreservesExistingUriAndPartialCoordinates()
    {
        Uri originalUri = new("file:///original.xaml");
        XamlParseException original = Wrap(new XamlParseException(OriginalExceptionMessage, NoLineNumber, PartialLinePosition), null, originalUri);
        XamlParseException result = Wrap(original, new TestLineInfo(FallbackLineNumber, FallbackLinePosition, true), new("file:///new.xaml"));

        await Assert.That(result).IsSameReferenceAs(original);
        await Assert.That(result.BaseUri).IsEqualTo(originalUri);
        await Assert.That(result.LineNumber).IsEqualTo(NoLineNumber);
        await Assert.That(result.LinePosition).IsEqualTo(PartialLinePosition);
    }

    /// <summary>Uses XML exception coordinates and retains the XML exception as the cause.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapUsesXmlCoordinatesAndCause()
    {
        Uri baseUri = new("file:///xml.xaml");
        XmlException original = new("bad xml", null, XmlLineNumber, XmlLinePosition);
        XamlParseException result = Wrap(original, new TestLineInfo(FallbackLineNumber, FallbackLinePosition, true), baseUri);

        await Assert.That(result.Message).IsEqualTo(original.Message);
        await Assert.That(result.LineNumber).IsEqualTo(XmlLineNumber);
        await Assert.That(result.LinePosition).IsEqualTo(XmlLinePosition);
        await Assert.That(result.InnerException).IsSameReferenceAs(original);
        await Assert.That(result.BaseUri).IsEqualTo(baseUri);
    }

    /// <summary>Uses XAML exception coordinates and preserves its underlying cause.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapUsesXamlCoordinatesAndCause()
    {
        Uri baseUri = new("file:///markup.xaml");
        InvalidOperationException cause = new("cause");
        XamlException original = new("bad markup", cause, XamlLineNumber, XamlLinePosition);
        XamlParseException result = Wrap(original, new TestLineInfo(FallbackLineNumber, FallbackLinePosition, true), baseUri);

        await Assert.That(result.Message).IsEqualTo(original.Message);
        await Assert.That(result.LineNumber).IsEqualTo(XamlLineNumber);
        await Assert.That(result.LinePosition).IsEqualTo(XamlLinePosition);
        await Assert.That(result.InnerException).IsSameReferenceAs(cause);
        await Assert.That(result.BaseUri).IsEqualTo(baseUri);
    }

    /// <summary>Uses line information whenever available and omits the URI when no line info exists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapUsesLineInfoWithoutHasLineInfoGateAndOmitsUriWithoutLineInfo()
    {
        Uri baseUri = new("file:///fallback.xaml");
        InvalidOperationException original = new("failure");
        XamlParseException withLines = Wrap(original, new TestLineInfo(AvailableLineNumber, AvailableLinePosition, false), baseUri);
        XamlParseException withoutLines = Wrap(original, null, baseUri);

        await Assert.That(withLines.LineNumber).IsEqualTo(AvailableLineNumber);
        await Assert.That(withLines.LinePosition).IsEqualTo(AvailableLinePosition);
        await Assert.That(withLines.BaseUri).IsEqualTo(baseUri);
        await Assert.That(withoutLines.LineNumber).IsEqualTo(NoLineNumber);
        await Assert.That(withoutLines.LinePosition).IsEqualTo(NoLinePosition);
        await Assert.That(withoutLines.BaseUri).IsNull();
        await Assert.That(withoutLines.InnerException).IsSameReferenceAs(original);
    }

    /// <summary>Rewraps only presentation exceptions that still lack an available URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShouldRewrapOnlyFillsMissingBaseUri()
    {
        Uri baseUri = new("file:///base.xaml");
        XamlParseException withoutUri = new("no uri");
        XamlParseException withUri = Wrap(new XamlParseException("has uri"), null, baseUri);

        await Assert.That(ShouldRewrap(withoutUri, baseUri)).IsTrue();
        await Assert.That(ShouldRewrap(withoutUri, null)).IsFalse();
        await Assert.That(ShouldRewrap(withUri, baseUri)).IsFalse();
        await Assert.That(ShouldRewrap(new InvalidOperationException(), null)).IsTrue();
    }

    /// <summary>Unwraps target invocation exceptions before checking critical exception types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Usage", "CA2201", Justification = "The WPF classification test deliberately constructs runtime-reserved exceptions without throwing them.")]
    public async Task IsCriticalUnwrapsInvocationExceptionsAndRecognizesCriticalTypes()
    {
        await Assert.That(IsCritical(new TargetInvocationException(new TargetInvocationException(new SecurityException())))).IsTrue();
        await Assert.That(IsCritical(new OutOfMemoryException())).IsTrue();
        await Assert.That(IsCritical(new StackOverflowException())).IsTrue();
        await Assert.That(IsCritical(new InvalidOperationException())).IsFalse();
        await Assert.That(IsCritical(new TargetInvocationException(new InvalidOperationException()))).IsFalse();
    }

    /// <summary>Invokes the presentation wrapper through reflection.</summary>
    /// <param name="exception">The exception to wrap.</param>
    /// <param name="lineInfo">The available XAML line information.</param>
    /// <param name="baseUri">The source URI.</param>
    /// <returns>The wrapped presentation XAML parse exception.</returns>
    private static XamlParseException Wrap(Exception exception, IXamlLineInfo? lineInfo, Uri? baseUri)
    {
        MethodInfo method = ErrorHelper.GetMethod(nameof(Wrap), BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The presentation XAML wrapper was not found.");
        return (XamlParseException)(method.Invoke(null, [exception, lineInfo, baseUri])
            ?? throw new InvalidOperationException("The presentation XAML wrapper returned null."));
    }

    /// <summary>Invokes the presentation rewrap check through reflection.</summary>
    /// <param name="exception">The exception to inspect.</param>
    /// <param name="baseUri">The available source URI.</param>
    /// <returns><see langword="true"/> when the exception should be rewrapped.</returns>
    private static bool ShouldRewrap(Exception exception, Uri? baseUri)
    {
        MethodInfo method = ErrorHelper.GetMethod(nameof(ShouldRewrap), BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The presentation XAML rewrap check was not found.");
        return (bool)(method.Invoke(null, [exception, baseUri])
            ?? throw new InvalidOperationException("The presentation XAML rewrap check returned null."));
    }

    /// <summary>Invokes the presentation critical exception check through reflection.</summary>
    /// <param name="exception">The exception to inspect.</param>
    /// <returns><see langword="true"/> when the exception is critical.</returns>
    private static bool IsCritical(Exception exception)
    {
        MethodInfo method = ErrorHelper.GetMethod(nameof(IsCritical), BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The presentation XAML critical exception check was not found.");
        return (bool)(method.Invoke(null, [exception])
            ?? throw new InvalidOperationException("The presentation XAML critical exception check returned null."));
    }

    /// <summary>Provides XAML line coordinates for the wrapper tests.</summary>
    /// <param name="lineNumber">The line number to report.</param>
    /// <param name="linePosition">The line position to report.</param>
    /// <param name="hasLineInfo">Whether the line info reports itself as available.</param>
    private sealed class TestLineInfo(int lineNumber, int linePosition, bool hasLineInfo) : IXamlLineInfo
    {
        /// <summary>Gets the configured line number.</summary>
        public int LineNumber { get; } = lineNumber;

        /// <summary>Gets the configured line position.</summary>
        public int LinePosition { get; } = linePosition;

        /// <summary>Gets whether the line info reports itself as available.</summary>
        public bool HasLineInfo => hasLineInfo;
    }
}
