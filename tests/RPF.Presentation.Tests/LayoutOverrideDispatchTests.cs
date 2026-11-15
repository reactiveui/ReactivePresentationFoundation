// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies an element derived from a framework element is asked to measure and arrange through the WPF overrides.</summary>
[NotInParallel]
public sealed class LayoutOverrideDispatchTests
{
    /// <summary>The size available to a layout pass.</summary>
    private const double Available = 200;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies an element derived from TextBlock lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBlockDispatchesTheOverrides()
    {
        var element = new ProbeTextBlock();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from Image lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageDispatchesTheOverrides()
    {
        var element = new ProbeImage();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from CheckBox lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckBoxDispatchesTheOverrides()
    {
        var element = new ProbeCheckBox();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from RadioButton lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RadioButtonDispatchesTheOverrides()
    {
        var element = new ProbeRadioButton();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from ListBox lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListBoxDispatchesTheOverrides()
    {
        var element = new ProbeListBox();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from TextBox lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxDispatchesTheOverrides()
    {
        var element = new ProbeTextBox();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from Slider lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SliderDispatchesTheOverrides()
    {
        var element = new ProbeSlider();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from ProgressBar lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgressBarDispatchesTheOverrides()
    {
        var element = new ProbeProgressBar();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from ScrollViewer lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollViewerDispatchesTheOverrides()
    {
        var element = new ProbeScrollViewer();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from TabControl lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabControlDispatchesTheOverrides()
    {
        var element = new ProbeTabControl();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from TabItem lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabItemDispatchesTheOverrides()
    {
        var element = new ProbeTabItem();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from Expander lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExpanderDispatchesTheOverrides()
    {
        var element = new ProbeExpander();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from GroupBox lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupBoxDispatchesTheOverrides()
    {
        var element = new ProbeGroupBox();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from ComboBox lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComboBoxDispatchesTheOverrides()
    {
        var element = new ProbeComboBox();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from Separator lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SeparatorDispatchesTheOverrides()
    {
        var element = new ProbeSeparator();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from MenuItem lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuItemDispatchesTheOverrides()
    {
        var element = new ProbeMenuItem();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from ItemsControl lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsControlDispatchesTheOverrides()
    {
        var element = new ProbeItemsControl();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from HeaderedContentControl lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HeaderedContentControlDispatchesTheOverrides()
    {
        var element = new ProbeHeaderedContentControl();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from HeaderedItemsControl lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HeaderedItemsControlDispatchesTheOverrides()
    {
        var element = new ProbeHeaderedItemsControl();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from Button lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonDispatchesTheOverrides()
    {
        var element = new ProbeButton();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from ContentControl lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentControlDispatchesTheOverrides()
    {
        var element = new ProbeContentControl();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from TreeView lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TreeViewDispatchesTheOverrides()
    {
        var element = new ProbeTreeView();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Verifies an element derived from RichTextBox lays out through the overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxDispatchesTheOverrides()
    {
        var element = new ProbeRichTextBox();
        var result = Layout(element, element.Log);

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Lays an element out and reports whether both overrides ran.</summary>
    /// <param name="element">The element.</param>
    /// <param name="log">The record of its overrides.</param>
    /// <returns>Whether the measure override and the arrange override ran.</returns>
    private static (bool Measured, bool Arranged) Layout(UIElement element, OverrideLog log)
    {
        element.Measure(new(Available, Available));
        element.Arrange(new(0, 0, Available, Available));
        return (log.Measured, log.Arranged);
    }

    /// <summary>Records which overrides of a derived element ran.</summary>
    private sealed class OverrideLog
    {
        /// <summary>Gets or sets a value indicating whether the measure override ran.</summary>
        internal bool Measured { get; set; }

        /// <summary>Gets or sets a value indicating whether the arrange override ran.</summary>
        internal bool Arranged { get; set; }
    }

    /// <summary>An element derived from TextBlock.</summary>
    private sealed class ProbeTextBlock : TextBlock
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Log.Measured = true;
            return base.MeasureOverride(availableSize);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(finalSize);
        }
    }

    /// <summary>An element derived from Image.</summary>
    private sealed class ProbeImage : Image
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Log.Measured = true;
            return base.MeasureOverride(availableSize);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(finalSize);
        }
    }

    /// <summary>An element derived from CheckBox.</summary>
    private sealed class ProbeCheckBox : CheckBox
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from RadioButton.</summary>
    private sealed class ProbeRadioButton : RadioButton
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from ListBox.</summary>
    private sealed class ProbeListBox : ListBox
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from TextBox.</summary>
    private sealed class ProbeTextBox : TextBox
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from Slider.</summary>
    private sealed class ProbeSlider : Slider
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from ProgressBar.</summary>
    private sealed class ProbeProgressBar : ProgressBar
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from ScrollViewer.</summary>
    private sealed class ProbeScrollViewer : ScrollViewer
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from TabControl.</summary>
    private sealed class ProbeTabControl : TabControl
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from TabItem.</summary>
    private sealed class ProbeTabItem : TabItem
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from Expander.</summary>
    private sealed class ProbeExpander : Expander
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from GroupBox.</summary>
    private sealed class ProbeGroupBox : GroupBox
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from ComboBox.</summary>
    private sealed class ProbeComboBox : ComboBox
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from Separator.</summary>
    private sealed class ProbeSeparator : Separator
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from MenuItem.</summary>
    private sealed class ProbeMenuItem : MenuItem
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from ItemsControl.</summary>
    private sealed class ProbeItemsControl : ItemsControl
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from HeaderedContentControl.</summary>
    private sealed class ProbeHeaderedContentControl : HeaderedContentControl
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from HeaderedItemsControl.</summary>
    private sealed class ProbeHeaderedItemsControl : HeaderedItemsControl
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from Button.</summary>
    private sealed class ProbeButton : Button
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from ContentControl.</summary>
    private sealed class ProbeContentControl : ContentControl
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from TreeView.</summary>
    private sealed class ProbeTreeView : TreeView
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }

    /// <summary>An element derived from RichTextBox.</summary>
    private sealed class ProbeRichTextBox : RichTextBox
    {
        /// <summary>Gets the record of the overrides.</summary>
        internal OverrideLog Log { get; } = new();

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            Log.Measured = true;
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Log.Arranged = true;
            return base.ArrangeOverride(arrangeBounds);
        }
    }
}
