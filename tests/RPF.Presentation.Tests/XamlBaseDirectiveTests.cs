// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies root and nested handling of the XAML base directive.</summary>
public sealed class XamlBaseDirectiveTests
{
    /// <summary>An absolute URI accepted as the root base.</summary>
    private const string AbsoluteUri = "https://example.test/views/page.xaml";

    /// <summary>A second absolute URI used to attempt reassignment.</summary>
    private const string OtherAbsoluteUri = "https://example.test/other.xaml";

    /// <summary>A relative URI rejected as a root base.</summary>
    private const string RelativeUri = "views/page.xaml";

    /// <summary>The width member value that triggers ordinary object construction.</summary>
    private const double WidthValue = 12;

    /// <summary>XAML with a base directive below the permitted root level.</summary>
    private const string NestedBaseMarkup = """
        <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
          <Grid><Grid xml:base="https://example.test/views/page.xaml" /></Grid>
        </Grid>
        """;

    /// <summary>The root base directive is assigned to an already-created URI context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootBaseDirectiveSetsAnExistingUriContext()
    {
        using var writer = CreateWriter();
        StartMediaRoot(writer);
        WriteWidth(writer);
        WriteBase(writer, AbsoluteUri);
        writer.WriteEndObject();
        var result = writer.Result as MediaElement ?? throw new InvalidOperationException("The XAML root was not a MediaElement.");
        await Assert.That(((IUriContext)result).BaseUri.OriginalString).IsEqualTo(AbsoluteUri);
    }

    /// <summary>A second root base directive is rejected even when duplicate member checks are disabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootBaseDirectiveRejectsAnExistingWriterBaseUriEvenWhenDuplicateChecksAreSkipped()
    {
        using var writer = CreateWriter(new XamlObjectWriterSettings { SkipDuplicatePropertyCheck = true });
        StartMediaRoot(writer);
        WriteBase(writer, AbsoluteUri);
        await Assert.That(() => WriteBase(writer, OtherAbsoluteUri)).Throws<XamlObjectWriterException>();
        writer.Clear();
    }

    /// <summary>Clear retains the writer context base URI and its single-assignment restriction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearRetainsTheWriterBaseUri()
    {
        using var writer = CreateWriter();
        StartMediaRoot(writer);
        WriteBase(writer, AbsoluteUri);
        writer.WriteEndObject();
        writer.Clear();
        StartMediaRoot(writer);
        await Assert.That(() => WriteBase(writer, OtherAbsoluteUri)).Throws<XamlObjectWriterException>();
        writer.Clear();
    }

    /// <summary>A root base directive must contain an absolute URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootBaseDirectiveRejectsRelativeUri()
    {
        using var writer = CreateWriter();
        StartMediaRoot(writer);
        await Assert.That(() => WriteBase(writer, RelativeUri)).Throws<UriFormatException>();
        writer.Clear();
    }

    /// <summary>A nested base directive is rejected even when the root has no base directive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedBaseDirectiveIsRejectedWithoutRootBase()
    {
        using var reader = new XamlXmlReader(new StringReader(NestedBaseMarkup));
        using var writer = new XamlObjectWriter(reader.SchemaContext);
        await Assert.That(() => XamlServices.Transform(reader, writer, closeWriter: false)).Throws<XamlObjectWriterException>();
        writer.Clear();
    }

    /// <summary>A base URI supplied before ordinary properties reaches the instance before AfterBeginInit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootBaseDirectiveIsAvailableWhenBeginInitRuns()
    {
        List<Uri> observedUris = [];
        var settings = new XamlObjectWriterSettings
        {
            AfterBeginInitHandler = (_, args) => observedUris.Add(((IUriContext)args.Instance).BaseUri),
        };
        using var writer = CreateWriter(settings);
        StartMediaRoot(writer);
        WriteBase(writer, AbsoluteUri);
        WriteWidth(writer);
        writer.WriteEndObject();
        await Assert.That(observedUris.Count).IsEqualTo(1);
        await Assert.That(observedUris[0].OriginalString).IsEqualTo(AbsoluteUri);
    }

    /// <summary>URI context application failures use the canonical writer exception wrapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UriContextApplicationFailureIsWrapped()
    {
        var failure = new FormatException("Rejected base URI");
        var instance = new FailingUriContext(failure);
        using var writer = CreateWriter(new XamlObjectWriterSettings { RootObjectInstance = instance });
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(instance.GetType()));
        var exception = await Assert.That(() => WriteBase(writer, AbsoluteUri)).Throws<XamlObjectWriterException>();
        await Assert.That(exception!.InnerException).IsSameReferenceAs(failure);
        writer.Clear();
    }

    /// <summary>The source-defined critical callback exception categories propagate without wrapping.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CriticalUriContextFailurePropagates()
    {
        var failure = new System.Security.SecurityException();
        var instance = new FailingUriContext(failure);
        using var writer = CreateWriter(new XamlObjectWriterSettings { RootObjectInstance = instance });
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(instance.GetType()));
        var exception = await Assert.That(() => WriteBase(writer, AbsoluteUri)).Throws<System.Security.SecurityException>();
        await Assert.That(exception).IsSameReferenceAs(failure);
        writer.Clear();
    }

    /// <summary>Creates an ordinary object writer with the supplied settings.</summary>
    /// <param name="settings">The optional writer settings.</param>
    /// <returns>The new writer.</returns>
    private static XamlObjectWriter CreateWriter(XamlObjectWriterSettings? settings = null) => new(new(), settings);

    /// <summary>Starts an ordinary URI-aware presentation root.</summary>
    /// <param name="writer">The object writer.</param>
    private static void StartMediaRoot(XamlObjectWriter writer) => writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(MediaElement)));

    /// <summary>Writes one base directive member.</summary>
    /// <param name="writer">The object writer.</param>
    /// <param name="value">The URI text.</param>
    private static void WriteBase(XamlObjectWriter writer, string value)
    {
        writer.WriteStartMember(XamlLanguage.Base);
        writer.WriteValue(value);
        writer.WriteEndMember();
    }

    /// <summary>Writes an ordinary member that requires object construction.</summary>
    /// <param name="writer">The object writer.</param>
    private static void WriteWidth(XamlObjectWriter writer)
    {
        writer.WriteStartMember(writer.SchemaContext.GetXamlType(typeof(MediaElement)).GetMember(nameof(FrameworkElement.Width)));
        writer.WriteValue(WidthValue);
        writer.WriteEndMember();
    }

    /// <summary>Provides a caller-owned URI context whose setter reports a configured failure.</summary>
    private sealed class FailingUriContext : IUriContext
    {
        /// <summary>The configured failure.</summary>
        private readonly Exception _error;

        /// <summary>Initializes a new instance of the <see cref="FailingUriContext"/> class.</summary>
        /// <param name="error">The failure raised by the URI setter.</param>
        internal FailingUriContext(Exception error) => _error = error;

        /// <summary>Gets or sets the URI, reporting the configured failure on assignment.</summary>
        public Uri? BaseUri
        {
            get => null;
            set => throw _error;
        }
    }
}
