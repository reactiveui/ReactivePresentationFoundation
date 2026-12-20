// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises actual default header/item layout and retained visual ownership.</summary>
[NotInParallel]
public sealed class HeaderedItemsControlTests
{
    /// <summary>The available layout extent.</summary>
    private const double Extent = 100;

    /// <summary>The header height.</summary>
    private const double HeaderHeight = 12;

    /// <summary>The item width.</summary>
    private const double ItemWidth = 30;

    /// <summary>The item height.</summary>
    private const double ItemHeight = 20;

    /// <summary>The two default presentation hosts.</summary>
    private const int HostCount = 2;

    /// <summary>The default layout reserves header space, retains item ownership, and inherits typography without local overrides.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderAndActualItemsMeasureAndArrangeSeparately()
    {
        const double FirstFontSize = 18;
        const double SecondFontSize = 24;
        const double LocalFontSize = 30;
        const double FinalFontSize = 36;
        var header = new Border { Width = HeaderHeight, Height = HeaderHeight };
        var item = new Border { Width = ItemWidth, Height = ItemHeight };
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = header, FontSize = FirstFontSize, Foreground = Brushes.Red };
        var presenter = (ContentPresenter)control.VisualChildren[1];
        var inheritedBeforeMeasure = (double)presenter.GetValue(Control.FontSizeProperty)!;
        _ = control.Items.Add(item);
        control.Measure(new(Extent, Extent));
        control.Arrange(new(0, 0, control.DesiredSize.Width, control.DesiredSize.Height));
        await Assert.That(control.DesiredSize).IsEqualTo(new(ItemWidth, HeaderHeight + ItemHeight));
        await Assert.That(control.VisualChildren[0].Bounds).IsEqualTo(new(0, HeaderHeight, ItemWidth, ItemHeight));
        await Assert.That(control.VisualChildren[1].Bounds).IsEqualTo(new(0, 0, ItemWidth, HeaderHeight));
        await Assert.That(control.VisualChildren[0].VisualChildren[0]).IsSameReferenceAs(item);
        await Assert.That(control.VisualChildren[1].VisualChildren[0]).IsSameReferenceAs(header);
        await Assert.That(inheritedBeforeMeasure).IsEqualTo(FirstFontSize);
        await Assert.That((double)presenter.GetValue(Control.FontSizeProperty)!).IsEqualTo(FirstFontSize);
        await Assert.That(presenter.GetValue(Control.ForegroundProperty)).IsSameReferenceAs(Brushes.Red);
        await Assert.That(presenter.ReadLocalValue(Control.FontSizeProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(presenter.ReadLocalValue(Control.ForegroundProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        control.FontSize = SecondFontSize;
        control.Foreground = Brushes.Blue;
        var typographyInvalidatedLayout = !control.IsMeasureValid;
        var updatedBeforeMeasure = (double)presenter.GetValue(Control.FontSizeProperty)!;
        var brushBeforeMeasure = presenter.GetValue(Control.ForegroundProperty);
        control.Measure(new(Extent, Extent));
        await Assert.That(typographyInvalidatedLayout).IsTrue();
        await Assert.That(updatedBeforeMeasure).IsEqualTo(SecondFontSize);
        await Assert.That(brushBeforeMeasure).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(presenter.GetValue(Control.ForegroundProperty)).IsSameReferenceAs(Brushes.Blue);
        header.SetValue(Control.FontSizeProperty, LocalFontSize);
        control.FontSize = FinalFontSize;
        control.Measure(new(Extent, Extent));
        await Assert.That((double)presenter.GetValue(Control.FontSizeProperty)!).IsEqualTo(FinalFontSize);
        await Assert.That((double)header.GetValue(Control.FontSizeProperty)!).IsEqualTo(LocalFontSize);
        await Assert.That(presenter.ReadLocalValue(Control.FontSizeProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Header replacement detaches actual visuals and derives read-only state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderReplacementDetachesAndHasHeaderRejectsExternalWrites()
    {
        var first = new Border();
        var second = new Border();
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = first };
        var initiallyPresent = control.HasHeader;
        control.Header = second;
        var replacementParent = second.VisualParent;
        control.Header = null;
        await Assert.That(initiallyPresent).IsTrue();
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(replacementParent).IsNotNull();
        await Assert.That(second.VisualParent).IsNull();
        await Assert.That(control.HasHeader).IsFalse();
        await Assert.That(() => control.SetValue(HeaderedItemsControl.HasHeaderProperty, true)).Throws<InvalidOperationException>();
        await Assert.That(() => control.ClearValue(HeaderedItemsControl.HasHeaderProperty)).Throws<InvalidOperationException>();
    }

    /// <summary>Selection receives this owner and explicit templates supersede it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderTemplatesReceiveDataAndExplicitTemplateWins()
    {
        var data = new object();
        var selected = new Border { Width = HeaderHeight, Height = HeaderHeight };
        var explicitHeader = new Border { Width = ItemWidth, Height = ItemHeight };
        var selector = new HeaderSelector(selected);
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = data, HeaderTemplateSelector = selector };
        control.Measure(new(Extent, Extent));
        var selectedContext = selected.DataContext;
        control.HeaderTemplate = new DataTemplate { Factory = _ => explicitHeader };
        control.Measure(new(Extent, Extent));
        await Assert.That(selector.Container).IsSameReferenceAs(control);
        await Assert.That(selector.Item).IsSameReferenceAs(data);
        await Assert.That(selectedContext).IsSameReferenceAs(data);
        await Assert.That(explicitHeader.DataContext).IsSameReferenceAs(data);
        await Assert.That(selected.VisualParent).IsNull();
        await Assert.That(control.VisualChildren[1].VisualChildren[0]).IsSameReferenceAs(explicitHeader);
    }

    /// <summary>Formatting plain data updates the genuine content presenter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderFormatUpdatesAndNullRemovesFormattedPresentation()
    {
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = "value", HeaderStringFormat = "Header: {0}" };
        var presenter = (ContentPresenter)control.VisualChildren[1];
        var first = presenter.Content;
        control.HeaderStringFormat = "Updated: {0}";
        var second = presenter.Content;
        control.Header = null;
        await Assert.That(first).IsEqualTo("Header: value");
        await Assert.That(second).IsEqualTo("Updated: value");
        await Assert.That(presenter.Content).IsNull();
    }

    /// <summary>Templates replace the default tree and removal restores retained item identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ControlTemplateReplacesHostsAndRestoresActualItemsAndCurrentHeader()
    {
        var firstHeader = new Border { Height = HeaderHeight };
        var nextHeader = new Border { Height = HeaderHeight };
        var item = new Border { Width = ItemWidth, Height = ItemHeight };
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = firstHeader };
        _ = control.Items.Add(item);
        control.Measure(new(Extent, Extent));
        var retainedHost = item.VisualParent;
        var templateRoot = new Border { Width = ItemWidth, Height = ItemHeight };
        control.Template = new ControlTemplate { Factory = _ => templateRoot };
        control.Header = nextHeader;
        control.Measure(new(Extent, Extent));
        var templateChildCount = control.VisualChildren.Count;
        var templateDesired = control.DesiredSize;
        var firstHeaderDetached = firstHeader.VisualParent is null;
        var nextHeaderDetached = nextHeader.VisualParent is null;
        var hostDetached = retainedHost?.VisualParent is null;
        control.Template = null;
        control.Measure(new(Extent, Extent));
        await Assert.That(templateChildCount).IsEqualTo(1);
        await Assert.That(templateDesired).IsEqualTo(new(ItemWidth, ItemHeight));
        await Assert.That(firstHeaderDetached).IsTrue();
        await Assert.That(nextHeaderDetached).IsTrue();
        await Assert.That(hostDetached).IsTrue();
        await Assert.That(templateRoot.VisualParent).IsNull();
        await Assert.That(control.VisualChildren.Count).IsEqualTo(HostCount);
        await Assert.That(item.VisualParent).IsSameReferenceAs(retainedHost);
        await Assert.That(control.VisualChildren[0].VisualChildren[0]).IsSameReferenceAs(item);
        await Assert.That(control.VisualChildren[1].VisualChildren[0]).IsSameReferenceAs(nextHeader);
    }

    /// <summary>Observable item removal still retires actual containers before subsequent layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionRemovalRetainsHeaderAndRemainingItemIdentity()
    {
        var first = new Border { Height = ItemHeight };
        var second = new Border { Height = ItemHeight };
        var header = new Border { Height = HeaderHeight };
        var items = new ObservableCollection<object> { first, second };
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = header, ItemsSource = items };
        control.Measure(new(Extent, Extent));
        var retainedParent = second.VisualParent;
        _ = items.Remove(first);
        var firstDetachedBeforeLayout = first.VisualParent is null;
        control.Measure(new(Extent, Extent));
        await Assert.That(firstDetachedBeforeLayout).IsTrue();
        await Assert.That(second.VisualParent).IsSameReferenceAs(retainedParent);
        await Assert.That(control.VisualChildren[0].VisualChildren.Count).IsEqualTo(1);
        await Assert.That(control.VisualChildren[1].VisualChildren[0]).IsSameReferenceAs(header);
    }

    /// <summary>Selects a supplied real visual and records the selection inputs.</summary>
    /// <param name="visual">The real visual returned by the selected data template.</param>
    private sealed class HeaderSelector(Border visual) : DataTemplateSelector
    {
        /// <summary>Gets the last owner passed to the selector.</summary>
        public DependencyObject? Container { get; private set; }

        /// <summary>Gets the last header passed to the selector.</summary>
        public object? Item { get; private set; }

        /// <summary>Creates the template that presents the supplied visual.</summary>
        /// <param name="item">The actual header data.</param>
        /// <param name="container">The actual owner.</param>
        /// <returns>The selected data template.</returns>
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
        {
            Item = item;
            Container = container;
            return new() { Factory = _ => visual };
        }
    }
}
