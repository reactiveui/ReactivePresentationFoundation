// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowDocumentPageViewerStyleTests;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the page properties that apply to a document in the scrolling viewer: the page padding and the page width; the column properties do not apply.</summary>
[NotInParallel]
public sealed class FlowDocumentScrollViewerPageGeometryTests
{
    /// <summary>The page width the tests set.</summary>
    private const double SetPageWidth = 200;

    /// <summary>The maximum page width the tests set.</summary>
    private const double LimitedWidth = 250;

    /// <summary>The page padding on the left and right the tests set.</summary>
    private const double SidePadding = 20;

    /// <summary>The page padding on the top and bottom the tests set.</summary>
    private const double VerticalPadding = 10;

    /// <summary>The distance below which two sizes are the same.</summary>
    private const double SizeTolerance = 1;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The page padding of the document is the padding of the text in the viewer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePagePaddingIsThePaddingOfTheText()
    {
        var document = Document(TextParagraph("ab"));
        document.PagePadding = new(SidePadding, VerticalPadding, SidePadding, VerticalPadding);
        var viewer = Host(new FlowDocumentScrollViewer { Document = document });

        await Assert.That(HostOf(viewer).Padding).IsEqualTo(new(SidePadding, VerticalPadding, SidePadding, VerticalPadding));
    }

    /// <summary>An automatic page padding is one line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnAutomaticPagePaddingIsOneLine()
    {
        var viewer = Host(new FlowDocumentScrollViewer { Document = Document(TextParagraph("ab")) });

        await Assert.That(HostOf(viewer).Padding).IsEqualTo(new(LineHeight));
    }

    /// <summary>The page width of the document is the width of the text column, whatever room the viewer has.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePageWidthIsTheWidthOfTheColumn()
    {
        var document = Document(TextParagraph("ab"));
        document.PageWidth = SetPageWidth;
        var viewer = Host(new FlowDocumentScrollViewer { Document = document });

        await Assert.That(Math.Abs(HostOf(viewer).ActualWidth - SetPageWidth)).IsLessThan(SizeTolerance);
    }

    /// <summary>Without a page width the maximum page width limits the column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheMaximumPageWidthLimitsTheColumn()
    {
        var document = Document(TextParagraph("ab"));
        document.MaxPageWidth = LimitedWidth;
        var viewer = Host(new FlowDocumentScrollViewer { Document = document });

        await Assert.That(HostOf(viewer).ActualWidth).IsLessThanOrEqualTo(LimitedWidth + SizeTolerance);
    }

    /// <summary>Gets the editor that shows the text of the viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox HostOf(FlowDocumentScrollViewer viewer) => Find<RichTextBox>(viewer)!;
}
#endif
