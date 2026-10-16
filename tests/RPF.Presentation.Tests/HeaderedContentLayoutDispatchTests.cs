// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies inherited headered-content callbacks and retained current presentation.</summary>
[NotInParallel]
public sealed partial class HeaderedContentLayoutDispatchTests
{
    /// <summary>No-base callbacks replace all default work and control returned-size alignment.</summary>
    /// <param name="hasHeader">Whether a retained header is present.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NoBaseOverridesReplaceDefaultPresentation(bool hasHeader)
    {
        var header = new Leaf(HeaderSize);
        var content = new Leaf(ContentSize);
        var owner = new Probe { Forward = false, Header = hasHeader ? header : null, Content = content };
        Layout(owner);
        Layout(owner);
        await Assert.That((owner.Measures, owner.Arranges, header.Measures, header.Arranges, content.Measures, content.Arranges)).IsEqualTo((1, 1, 0, 0, 0, 0));
        await Assert.That(owner.DesiredSize == CustomSize && owner.RenderSize == CustomSize && IsSettled(owner)).IsTrue();
        await Assert.That(owner.Bounds).IsEqualTo(new(CenteredOffset, CenteredOffset, CustomSize.Width, CustomSize.Height));
        await Assert.That(content.VisualParent).IsSameReferenceAs(owner.ContentHost);
        await Assert.That(content.Parent).IsSameReferenceAs(owner);
    }

    /// <summary>Base forwarding measures both current presenters once and preserves real cache/ownership.</summary>
    /// <param name="hasHeader">Whether the composed header is present.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BaseForwardingPreservesComposedGeometryAndCache(bool hasHeader)
    {
        var header = new Leaf(HeaderSize);
        var content = new Leaf(ContentSize);
        var owner = new Probe { Header = hasHeader ? header : null, Content = content };
        Layout(owner);
        var first = (owner.Measures, owner.Arranges, header.Measures, header.Arranges, content.Measures, content.Arranges);
        Layout(owner);
        await Assert.That(first).IsEqualTo((1, 1, hasHeader ? 1 : 0, hasHeader ? 1 : 0, 1, 1));
        await Assert.That((owner.Measures, owner.Arranges, header.Measures, header.Arranges, content.Measures, content.Arranges)).IsEqualTo(first);
        await Assert.That(owner.HeaderMeasuresAtEntry).IsEqualTo(0);
        await Assert.That(owner.ContentHost.Bounds.Y).IsEqualTo(hasHeader ? HeaderSize.Height : 0);
        await Assert.That(owner.ContentHost.Content).IsSameReferenceAs(content);
        await Assert.That(content.Parent).IsSameReferenceAs(owner);
        await Assert.That(owner.DesiredSize == (hasHeader ? CombinedSize : ContentSize) && IsSettled(owner)).IsTrue();
    }

    /// <summary>Existing template work remains conditional on application base forwarding.</summary>
    /// <param name="forward">Whether canonical callbacks request default template work.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitTemplateKeepsCanonicalChoiceAndCache(bool forward)
    {
        var header = new Leaf(HeaderSize);
        var content = new Leaf(ContentSize);
        var root = new Leaf(CustomSize);
        var factories = 0;
        var owner = new Probe { Forward = forward, Header = header, Content = content };
        owner.Template = new()
        {
            Factory = _ =>
            {
                factories++;
                return root;
            },
        };
        Layout(owner);
        var first = (owner.Measures, owner.Arranges, factories, root.Measures, root.Arranges);
        Layout(owner);
        await Assert.That(first).IsEqualTo((forward ? TemplateMeasurePasses : 1, 1, forward ? 1 : 0, forward ? 1 : 0, forward ? 1 : 0));
        await Assert.That((owner.Measures, owner.Arranges, factories, root.Measures, root.Arranges)).IsEqualTo(first);
        await Assert.That((header.Measures, content.Measures)).IsEqualTo((0, 0));
        await Assert.That(ReferenceEquals(root.VisualParent, owner)).IsEqualTo(forward);
        await Assert.That(owner.DesiredSize == CustomSize && IsSettled(owner)).IsTrue();
    }

    /// <summary>Canonical entry can replace both properties before any obsolete child is measured.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalEntryUsesCurrentHeaderAndContent()
    {
        var originalHeader = new Leaf(HeaderSize);
        var originalContent = new Leaf(ContentSize);
        var currentHeader = new Leaf(ContentSize);
        var currentContent = new Leaf(HeaderSize);
        var owner = new Probe { Header = originalHeader, Content = originalContent };
        owner.MeasureEntry = () =>
        {
            owner.Header = currentHeader;
            owner.Content = currentContent;
        };
        Layout(owner);
        Layout(owner);
        await Assert.That((originalHeader.Measures, originalContent.Measures, currentHeader.Measures, currentContent.Measures)).IsEqualTo((0, 0, 1, 1));
        await Assert.That(originalHeader.VisualParent is null && originalContent.VisualParent is null && originalContent.Parent is null).IsTrue();
        await Assert.That(owner.HeaderHost.Content).IsSameReferenceAs(currentHeader);
        await Assert.That(owner.ContentHost.Content).IsSameReferenceAs(currentContent);
        await Assert.That(currentContent.Parent).IsSameReferenceAs(owner);
        await Assert.That(owner.DesiredSize == CombinedSize && IsSettled(owner)).IsTrue();
    }

    /// <summary>Clearing Template inside the callback chooses current composed defaults, avoiding direct-content reattachment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalEntryCanClearTemplateBeforeBase()
    {
        var header = new Leaf(HeaderSize);
        var content = new Leaf(ContentSize);
        var factories = 0;
        var owner = new Probe { Header = header, Content = content };
        owner.Template = new()
        {
            Factory = _ =>
            {
                factories++;
                return new Leaf(CustomSize);
            },
        };
        owner.MeasureEntry = () => owner.Template = null;
        Layout(owner);
        Layout(owner);
        await Assert.That(factories).IsEqualTo(0);
        await Assert.That(owner.Template).IsNull();
        await Assert.That((header.Measures, content.Measures)).IsEqualTo((1, 1));
        await Assert.That(content.VisualParent).IsSameReferenceAs(owner.ContentHost);
        await Assert.That(owner.HeaderHost.VisualParent).IsSameReferenceAs(owner);
        await Assert.That(owner.ContentHost.VisualParent).IsSameReferenceAs(owner);
        await Assert.That(owner.DesiredSize == CombinedSize && IsSettled(owner)).IsTrue();
    }

    /// <summary>Inherited content authority preserves current representation and the first factory error.</summary>
    /// <param name="throws">Whether the obsolete factory throws after replacement.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1508", Justification = "Real measurement invokes the reentrant content factory; its counter must remain asserted.")]
    public async Task ContentFactoryReplacementPreservesCurrentOwnershipAndFirstError(bool throws)
    {
        var current = new Leaf(ContentSize);
        var obsolete = new Leaf(CustomSize);
        var failure = new InvalidOperationException("original content factory failure");
        var owner = new Probe { Header = new Leaf(HeaderSize), Content = new() };
        var factories = 0;
        owner.ContentTemplate = new()
        {
            Factory = _ =>
            {
                factories++;
                owner.ContentTemplate = null;
                owner.Content = current;
                if (throws)
                {
                    throw failure;
                }

                return obsolete;
            },
        };
        Exception? caught = null;
        try
        {
            owner.Measure(Available);
        }
        catch (Exception error)
        {
            caught = error;
        }

        var invalid = !owner.IsMeasureValid;
        Layout(owner);
        Layout(owner);
        await Assert.That(throws ? ReferenceEquals(caught, failure) : caught is null).IsTrue();
        await Assert.That(invalid && factories == 1 && IsSettled(owner)).IsTrue();
        await Assert.That(owner.Content).IsSameReferenceAs(current);
        await Assert.That(current.Parent).IsSameReferenceAs(owner);
        await Assert.That(current.VisualParent).IsSameReferenceAs(owner.ContentHost);
        await Assert.That(obsolete.VisualParent).IsNull();
        await Assert.That(owner.DesiredSize).IsEqualTo(CombinedSize);
    }

    /// <summary>A header child can install Template and a separate requested pass converges normally.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderMeasurementTemplateReentryConvergesOnSeparatePass()
    {
        var header = new Leaf(HeaderSize);
        var content = new Leaf(ContentSize);
        var root = new Leaf(CustomSize);
        var owner = new Probe { Header = header, Content = content };
        header.MeasureEntry = () => owner.Template = new() { Factory = _ => root };
        owner.Measure(Available);
        var invalid = !owner.IsMeasureValid && !owner.IsArrangeValid;
        owner.Arrange(Final);
        Layout(owner);
        await Assert.That(invalid && IsSettled(owner)).IsTrue();
        await Assert.That(root.VisualParent).IsSameReferenceAs(owner);
        await Assert.That((root.Measures, root.Arranges)).IsEqualTo((1, 1));
        await Assert.That(owner.DesiredSize).IsEqualTo(CustomSize);
    }

    /// <summary>Legacy forwarding still traverses both inherited canonical callbacks once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LegacyCoreForwardingRemainsOperational()
    {
        var owner = new LegacyProbe { Header = new Leaf(HeaderSize), Content = new Leaf(ContentSize) };
        Layout(owner);
        await Assert.That((owner.CoreMeasures, owner.CoreArranges, owner.Measures, owner.Arranges)).IsEqualTo((1, 1, 1, 1));
        await Assert.That(owner.DesiredSize == CombinedSize && IsSettled(owner)).IsTrue();
    }

    /// <summary>The outer framework adds margin exactly once around the returned content size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementKeepsSingleOuterMarginAndReturnedSizeAlignment()
    {
        const int margin = 5;
        var owner = new Probe { Forward = false, Margin = new(margin), Header = new Leaf(HeaderSize), Content = new Leaf(ContentSize) };
        Layout(owner);
        await Assert.That(owner.DesiredSize).IsEqualTo(new(CustomSize.Width + (margin * MarginSides), CustomSize.Height + (margin * MarginSides)));
        await Assert.That(owner.RenderSize).IsEqualTo(CustomSize);
        await Assert.That(owner.Bounds).IsEqualTo(new(CenteredOffset, CenteredOffset, CustomSize.Width, CustomSize.Height));
        await Assert.That((owner.Measures, owner.Arranges)).IsEqualTo((1, 1));
    }

    /// <summary>Collapsed owners skip callbacks/children and retain both presenters for recovery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsedOwnerDefersCanonicalAndChildWork()
    {
        var header = new Leaf(HeaderSize);
        var content = new Leaf(ContentSize);
        var owner = new Probe { Header = header, Content = content, Visibility = Visibility.Collapsed };
        Layout(owner);
        var skipped = (owner.Measures, owner.Arranges, header.Measures, content.Measures) == (0, 0, 0, 0);
        owner.Visibility = Visibility.Visible;
        Layout(owner);
        await Assert.That(skipped && owner.DesiredSize == CombinedSize && IsSettled(owner)).IsTrue();
        await Assert.That((owner.Measures, owner.Arranges, header.Measures, content.Measures)).IsEqualTo((1, 1, 1, 1));
    }

    /// <summary>Foreign calls reject before callbacks or child layout and owner recovery remains operational.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignThreadCannotEnterCanonicalHeaderedContentCallbacks()
    {
        var header = new Leaf(HeaderSize);
        var owner = new Probe { Header = header };
        var measure = false;
        var arrange = false;
        Exception? unexpected = null;
        var thread = new Thread(() =>
        {
            try
            {
                owner.Measure(Available);
            }
            catch (InvalidOperationException)
            {
                measure = true;
            }
            catch (Exception error)
            {
                unexpected = error;
            }

            try
            {
                owner.Arrange(Final);
            }
            catch (InvalidOperationException)
            {
                arrange = true;
            }
            catch (Exception error)
            {
                unexpected ??= error;
            }
        }) { IsBackground = true };
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        var untouched = (owner.Measures, owner.Arranges, header.Measures) == (0, 0, 0);
        Layout(owner);
        await Assert.That(joined && measure && arrange && unexpected is null && untouched && IsSettled(owner)).IsTrue();
    }
}
