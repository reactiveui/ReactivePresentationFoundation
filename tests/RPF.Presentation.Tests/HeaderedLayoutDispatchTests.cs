// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies inherited headered callbacks with retained header, template and item ownership.</summary>
[NotInParallel]
public sealed partial class HeaderedLayoutDispatchTests
{
    /// <summary>No-base callbacks replace default header and item layout and control returned-size alignment.</summary>
    /// <param name="hasHeader">Whether a retained header is supplied.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NoBaseOverridesReplaceHeaderAndItemLayout(bool hasHeader)
    {
        var header = new Leaf(HeaderSize);
        var item = new Leaf(ItemSize);
        var owner = new Probe { Forward = false, Header = hasHeader ? header : null };
        _ = owner.Items.Add(item);
        Layout(owner);
        Layout(owner);
        await Assert.That((owner.Measures, owner.Arranges, header.Measures, header.Arranges, item.Measures, item.Arranges)).IsEqualTo((1, 1, 0, 0, 0, 0));
        await Assert.That(owner.Host.VisualChildren.Count).IsEqualTo(0);
        await Assert.That(owner.DesiredSize == CustomSize && owner.RenderSize == CustomSize && IsSettled(owner)).IsTrue();
        await Assert.That(owner.Bounds).IsEqualTo(new(CenteredOffset, CenteredOffset, CustomSize.Width, CustomSize.Height));
    }

    /// <summary>Default header/item geometry retains the observed initial invalidation and cached identity.</summary>
    /// <param name="hasHeader">Whether default measurement includes a real header.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BaseForwardingPreservesHeaderGeometryAndCache(bool hasHeader)
    {
        var header = new Leaf(HeaderSize);
        var item = new Leaf(ItemSize);
        var owner = new Probe { Header = hasHeader ? header : null };
        _ = owner.Items.Add(item);
        owner.Measure(Available);
        var firstInvalid = !owner.IsMeasureValid && owner.Measures == 1;
        owner.Arrange(Final);
        var before = (owner.Measures, owner.Arranges, header.Measures, header.Arranges, item.Measures, item.Arranges);
        Layout(owner);
        await Assert.That(before).IsEqualTo((PairCount, 1, hasHeader ? 1 : 0, hasHeader ? 1 : 0, 1, 1));
        await Assert.That((owner.Measures, owner.Arranges, header.Measures, header.Arranges, item.Measures, item.Arranges)).IsEqualTo(before);
        await Assert.That(owner.HeaderMeasuresAtEntry).IsEqualTo(0);
        await Assert.That(firstInvalid && IsSettled(owner) && owner.DesiredSize == (hasHeader ? CombinedSize : ItemSize)).IsTrue();
        await Assert.That(item.VisualParent).IsSameReferenceAs(owner.Host);
        await Assert.That(owner.Host.Bounds.Y).IsEqualTo(hasHeader ? HeaderSize.Height : 0);
    }

    /// <summary>Headered control templates remain operational only when canonical callbacks request default work.</summary>
    /// <param name="forward">Whether the override calls base.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CanonicalTemplateWorkHonorsBaseChoice(bool forward)
    {
        var root = new Leaf(ItemSize);
        var header = new Leaf(HeaderSize);
        var factories = 0;
        var owner = new Probe { Forward = forward, Header = header };
        owner.Template = new()
        {
            Factory = _ =>
            {
                factories++;
                return root;
            },
        };
        Layout(owner);
        Layout(owner);
        await Assert.That((owner.Measures, owner.Arranges, factories, root.Measures, root.Arranges)).IsEqualTo((forward ? PairCount : 1, 1, forward ? 1 : 0, forward ? 1 : 0, forward ? 1 : 0));
        await Assert.That(header.Measures).IsEqualTo(0);
        await Assert.That(ReferenceEquals(root.VisualParent, owner)).IsEqualTo(forward);
        await Assert.That(owner.DesiredSize == (forward ? ItemSize : CustomSize) && IsSettled(owner)).IsTrue();
    }

    /// <summary>Application entry can replace Header before the default pipeline ever measures its old visual.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalEntryUsesCurrentHeaderBeforeBase()
    {
        var original = new Leaf(HeaderSize);
        var replacement = new Leaf(ItemSize);
        var owner = new Probe { Header = original };
        owner.MeasureEntry = () => owner.Header = replacement;
        Layout(owner);
        Layout(owner);
        await Assert.That((original.Measures, original.Arranges, replacement.Measures, replacement.Arranges)).IsEqualTo((0, 0, 1, 1));
        await Assert.That(original.VisualParent).IsNull();
        await Assert.That(owner.Presenter.Content).IsSameReferenceAs(replacement);
        await Assert.That(replacement.VisualParent).IsSameReferenceAs(owner.Presenter);
        await Assert.That(owner.DesiredSize == ItemSize && IsSettled(owner)).IsTrue();
    }

    /// <summary>Changing Template at canonical entry selects current defaults without constructing an obsolete root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalEntryCanClearTemplateBeforeBase()
    {
        var header = new Leaf(HeaderSize);
        var factories = 0;
        var owner = new Probe { Header = header };
        owner.Template = new()
        {
            Factory = _ =>
            {
                factories++;
                return new Leaf(ItemSize);
            },
        };
        owner.MeasureEntry = () => owner.Template = null;
        Layout(owner);
        Layout(owner);
        await Assert.That(factories).IsEqualTo(0);
        await Assert.That(owner.Template).IsNull();
        await Assert.That(header.VisualParent).IsSameReferenceAs(owner.Presenter);
        await Assert.That(owner.Presenter.VisualParent).IsSameReferenceAs(owner);
        await Assert.That(owner.DesiredSize == HeaderSize && IsSettled(owner)).IsTrue();
    }

    /// <summary>A child installing Template preserves the measured invalid-pass convergence without implicit retries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1508", Justification = "Layout invokes the template factory; invalid-pass counter observations are required.")]
    public async Task HeaderMeasureTemplateReentryConvergesOnSeparateRequest()
    {
        var header = new Leaf(HeaderSize);
        var item = new Leaf(ItemSize);
        var root = new Leaf(CustomSize);
        var factories = 0;
        var owner = new Probe { Header = header };
        _ = owner.Items.Add(item);
        header.MeasureEntry = () => owner.Template = new()
        {
            Factory = _ =>
            {
                factories++;
                return root;
            },
        };
        owner.Measure(Available);
        var first = !owner.IsMeasureValid && !owner.IsArrangeValid && factories == 0;
        owner.Arrange(Final);
        var second = !owner.IsMeasureValid && !owner.IsArrangeValid && factories == 1;
        Layout(owner);
        await Assert.That(first && second && IsSettled(owner)).IsTrue();
        await Assert.That((header.Measures, item.Measures, root.Measures, root.Arranges, factories)).IsEqualTo((1, 1, 1, 1, 1));
        await Assert.That(owner.DesiredSize).IsEqualTo(CustomSize);
        await Assert.That(root.VisualParent).IsSameReferenceAs(owner);
    }

    /// <summary>Immediate template retirement retains newer header ownership and the original detach failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachReplacementKeepsCurrentHeaderAndFirstException()
    {
        var original = new Leaf(HeaderSize);
        var current = new Leaf(ItemSize);
        var owner = new Probe { DataContext = "owner", Header = original };
        Layout(owner);
        var presenter = owner.Presenter;
        var entered = false;
        var failure = new InvalidOperationException("original header detach failure");
        presenter.DataContextChanged += (_, _) =>
        {
            if (entered || presenter.VisualParent is not null)
            {
                return;
            }

            entered = true;
            owner.Template = null;
            owner.Header = current;
            throw failure;
        };
        var caught = await Assert.That(() => owner.Template = new() { Factory = static _ => new Border() }).Throws<InvalidOperationException>();
        Layout(owner);
        Layout(owner);
        await Assert.That(caught).IsSameReferenceAs(failure);
        await Assert.That(entered && owner.Template is null && IsSettled(owner)).IsTrue();
        await Assert.That(owner.Header).IsSameReferenceAs(current);
        await Assert.That(original.VisualParent).IsNull();
        await Assert.That(current.VisualParent).IsSameReferenceAs(presenter);
        await Assert.That(presenter.VisualParent).IsSameReferenceAs(owner);
    }

    /// <summary>Legacy forwarding reaches inherited canonical slots once with no duplicate header work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LegacyCoreForwardingRemainsOperational()
    {
        var header = new Leaf(HeaderSize);
        var item = new Leaf(ItemSize);
        var owner = new LegacyProbe { Header = header };
        _ = owner.Items.Add(item);
        Layout(owner);
        await Assert.That((owner.CoreMeasures, owner.CoreArranges, owner.Measures, owner.Arranges)).IsEqualTo((PairCount, 1, PairCount, 1));
        await Assert.That((header.Measures, header.Arranges, item.Measures, item.Arranges)).IsEqualTo((1, 1, 1, 1));
        await Assert.That(IsSettled(owner)).IsTrue();
    }

    /// <summary>Selector already inherits ItemsControl dispatch and retains selected-item identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectSelectorRemainsHealthy()
    {
        var item = new Leaf(ItemSize);
        var owner = new SelectorProbe();
        _ = owner.Items.Add(item);
        owner.SelectedIndex = 0;
        Layout(owner);
        await Assert.That((owner.Measures, owner.Arranges, item.Measures, item.Arranges)).IsEqualTo((PairCount, 1, 1, 1));
        await Assert.That(owner.SelectedItem).IsSameReferenceAs(item);
        await Assert.That(IsSettled(owner)).IsTrue();
    }

    /// <summary>The outer framework margin is added once around the application's returned content size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementKeepsSingleOuterMarginAndReturnedSizeAlignment()
    {
        const int margin = 5;
        var owner = new Probe { Forward = false, Margin = new(margin), Header = new Leaf(HeaderSize) };
        Layout(owner);
        await Assert.That(owner.DesiredSize).IsEqualTo(new(CustomSize.Width + (margin * PairCount), CustomSize.Height + (margin * PairCount)));
        await Assert.That(owner.RenderSize).IsEqualTo(CustomSize);
        await Assert.That(owner.Bounds).IsEqualTo(new(CenteredOffset, CenteredOffset, CustomSize.Width, CustomSize.Height));
        await Assert.That((owner.Measures, owner.Arranges)).IsEqualTo((1, 1));
    }

    /// <summary>Collapsed owners defer header and item layout until visible without losing retained ownership.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsedOwnerDefersCanonicalAndHeaderWork()
    {
        var header = new Leaf(HeaderSize);
        var item = new Leaf(ItemSize);
        var owner = new Probe { Header = header, Visibility = Visibility.Collapsed };
        _ = owner.Items.Add(item);
        Layout(owner);
        var skipped = (owner.Measures, owner.Arranges, header.Measures, item.Measures) == (0, 0, 0, 0);
        owner.Visibility = Visibility.Visible;
        Layout(owner);
        await Assert.That(skipped && owner.DesiredSize == CombinedSize && IsSettled(owner)).IsTrue();
        await Assert.That((owner.Measures, owner.Arranges, header.Measures, item.Measures)).IsEqualTo((PairCount, 1, 1, 1));
    }

    /// <summary>Foreign-thread calls reject before canonical callbacks and owner-thread recovery remains possible.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignThreadCannotEnterHeaderLayoutCallbacks()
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
