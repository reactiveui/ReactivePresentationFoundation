// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Exercises production consumers of global and owner-specific metadata.</summary>
[NotInParallel]
public sealed class DependencyPropertyConsumerMetadataTests
{
    /// <summary>Real nonvisual descendants inherit changes and recover inheritance after clearing a local value.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task ContentDataContextFollowsActualOwnerAndLocalClear()
    {
        const int expectedChangeCount = 5;
        var run = new Run("context");
        var span = new Span(run);
        var first = new object();
        var next = new object();
        var local = new object();
        var changes = new List<DependencyPropertyChangedEventArgs>();
        run.DataContextChanged += (_, args) => changes.Add(args);
        var owner = new ContentControl { DataContext = first, Content = span };
        var attached = ReferenceEquals(run.DataContext, first) && ReferenceEquals(span.DataContext, first);
        owner.DataContext = next;
        var updated = ReferenceEquals(run.DataContext, next);
        run.DataContext = local;
        owner.DataContext = first;
        var retained = ReferenceEquals(run.DataContext, local);
        run.ClearValue(FrameworkContentElement.DataContextProperty);
        var cleared = ReferenceEquals(run.DataContext, first);
        owner.Content = null;
        var detached = run.DataContext is null && span.DataContext is null;
        await Assert.That(attached && updated && retained && cleared && detached).IsTrue();
        await Assert.That(changes.Count).IsEqualTo(expectedChangeCount);
        await Assert.That(changes[0].NewValue).IsSameReferenceAs(first);
        await Assert.That(changes[1].NewValue).IsSameReferenceAs(next);
        await Assert.That(changes[2].NewValue).IsSameReferenceAs(local);
        await Assert.That(changes[3].NewValue).IsSameReferenceAs(first);
        await Assert.That(changes[4].NewValue).IsNull();
    }

    /// <summary>Shared formatting traverses an unrelated panel and reaches both real visual owner families.</summary>
    /// <param name="propertyName">The actual TextElement formatting identity.</param>
    /// <returns>The captured assertions.</returns>
    [Test]
    [Arguments(nameof(TextElement.FontFamily))]
    [Arguments(nameof(TextElement.FontSize))]
    [Arguments(nameof(TextElement.FontWeight))]
    [Arguments(nameof(TextElement.FontStyle))]
    [Arguments(nameof(TextElement.FontStretch))]
    [Arguments(nameof(TextElement.Foreground))]
    public async Task FormattingFlowsThroughPanelToControlAndTextBlock(string propertyName)
    {
        const double inheritedFontSize = 23.0;
        var property = (DependencyProperty)typeof(TextElement)
            .GetField($"{propertyName}Property")!
            .GetValue(null)!;
        var block = new TextBlock();
        var control = new Control();
        var panel = new StackPanel();
        _ = panel.Children.Add(block);
        _ = panel.Children.Add(control);
        var owner = new ContentControl { Content = panel };
        var originalControlValue = control.GetValue(property);
        var originalBlockValue = block.GetValue(property);
        object value = propertyName switch
        {
            nameof(TextElement.FontFamily) => new FontFamily("Arial"),
            nameof(TextElement.FontSize) => inheritedFontSize,
            nameof(TextElement.FontWeight) => FontWeights.Bold,
            nameof(TextElement.FontStyle) => FontStyles.Italic,
            nameof(TextElement.FontStretch) => FontStretches.Condensed,
            _ => Brushes.Red,
        };
        owner.SetValue(property, value);
        var inherited = Equals(panel.GetValue(property), value) &&
            Equals(control.GetValue(property), value) &&
            Equals(block.GetValue(property), value);
        var metadata = property.GetMetadata(typeof(StackPanel)) as FrameworkPropertyMetadata;
        owner.ClearValue(property);
        var restoredControlValue = control.GetValue(property);
        var restoredBlockValue = block.GetValue(property);
        await Assert.That(inherited).IsTrue();
        await Assert.That(restoredControlValue).IsEqualTo(originalControlValue);
        await Assert.That(restoredBlockValue).IsEqualTo(originalBlockValue);
        await Assert.That(metadata is { Inherits: true, AffectsRender: true }).IsTrue();
        await Assert.That(metadata!.AffectsMeasure).IsEqualTo(propertyName != nameof(TextElement.Foreground));
    }

    /// <summary>Foreground changes repaint actual visual owners without invalidating measured geometry.</summary>
    /// <param name="textBlock">Whether to exercise the separate TextBlock owner.</param>
    /// <returns>The captured assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForegroundChangePreservesMeasureAndInvalidatesPresentation(bool textBlock)
    {
        const double layoutExtent = 100;
        var previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new LayoutTextMeasurer();
        try
        {
            FrameworkElement target = textBlock ? new TextBlock() : new Control();
            target.Measure(new(layoutExtent, layoutExtent));
            target.Arrange(new(0, 0, layoutExtent, layoutExtent));
            await Assert.That(target.IsMeasureValid && target.IsArrangeValid).IsTrue();
            var invalidations = new List<object?>();
            target.Invalidated += (sender, _) => invalidations.Add(sender);
            target.SetValue(TextElement.ForegroundProperty, Brushes.Red);
            await Assert.That(target.IsMeasureValid).IsTrue();
            await Assert.That(target.IsArrangeValid).IsFalse();
            await Assert.That(invalidations.Count > 0).IsTrue();
            target.Arrange(new(0, 0, layoutExtent, layoutExtent));
            await Assert.That(target.IsMeasureValid && target.IsArrangeValid).IsTrue();
        }
        finally
        {
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Actual ToolTip bindings select the owner default while respecting an explicit one-way mode.</summary>
    /// <param name="explicitOneWay">Whether the caller overrides metadata mode selection.</param>
    /// <returns>The captured assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ToolTipDefaultBindingWritesActualSource(bool explicitOneWay)
    {
        var source = new BooleanSource();
        var target = new ToolTip();
        var expression = target.SetBinding(ToolTip.IsOpenProperty, new Binding(nameof(BooleanSource.Value))
        {
            Source = source,
            Mode = explicitOneWay ? BindingMode.OneWay : BindingMode.Default,
        });
        source.Writes = 0;
        expression.UpdateSource();
        var writes = source.Writes;
        expression.Dispose();
        await Assert.That(writes).IsEqualTo(explicitOneWay ? 0 : 1);
        await Assert.That(target.IsOpen).IsFalse();
    }

    /// <summary>Font size rejects invalid public writes without replacing the local value or disturbing inheritance.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task FontSizeValidationPreservesAcceptedValueAfterRejectedWrites()
    {
        const double inheritedFontSize = 19.0;
        const double localFontSize = 23.0;
        const int wrongTypeFontSize = 23;
        const double fractionalFontSize = 0.5;
        const double positiveFontSize = 24.0;
        const double minimumFontSize = 1.0 / 300.0;
        const double maximumFontSize = 160000.0;
        var property = TextElement.FontSizeProperty;
        var run = new Run("validation");
        var span = new Span(run) { FontSize = inheritedFontSize };
        run.SetValue(property, localFontSize);
        foreach (var invalidValue in (object?[])
            [null, "23", wrongTypeFontSize, double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0.0, -1.0, double.Epsilon, double.MaxValue])
        {
            // Invoke the registered public callback as type checking can reject a write before it runs.
            await Assert.That(property.ValidateValueCallback(invalidValue!)).IsFalse();
            await Assert.That(() => run.SetValue(property, invalidValue!)).Throws<ArgumentException>();
            await Assert.That(run.FontSize).IsEqualTo(localFontSize);
            await Assert.That(run.ReadLocalValue(property)).IsEqualTo((object)localFontSize);
            await Assert.That(span.FontSize).IsEqualTo(inheritedFontSize);
        }

        foreach (var validValue in (double[])[minimumFontSize, fractionalFontSize, positiveFontSize, maximumFontSize])
        {
            await Assert.That(property.ValidateValueCallback(validValue)).IsTrue();
            run.SetValue(property, validValue);
            await Assert.That(run.FontSize).IsEqualTo(validValue);
            await Assert.That(run.ReadLocalValue(property)).IsEqualTo((object)validValue);
        }

        run.ClearValue(property);
        await Assert.That(run.FontSize).IsEqualTo(inheritedFontSize);
    }

    /// <summary>Counts actual reflected writes without requiring a native popup window.</summary>
    public sealed class BooleanSource
    {
        /// <summary>Gets or sets the number of actual source writes.</summary>
        public int Writes { get; set; }

        /// <summary>Gets or sets the closed-state value observed by the actual binding engine.</summary>
        public bool Value
        {
            get;
            set
            {
                field = value;
                Writes++;
            }
        }
    }

    /// <summary>Supplies deterministic text dimensions while retaining the real layout and invalidation paths.</summary>
    private sealed class LayoutTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
