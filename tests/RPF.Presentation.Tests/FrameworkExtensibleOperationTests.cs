// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Exercises real operations on source-derived framework classes.</summary>
public sealed class FrameworkExtensibleOperationTests
{
    /// <summary>The ordinary style width.</summary>
    private const double OrdinaryWidth = 20;

    /// <summary>The matching trigger width.</summary>
    private const double ActiveWidth = 40;

    /// <summary>The property value activating the derived trigger.</summary>
    private const double ActiveHeight = 10;

    /// <summary>The ordinary, matching and restored value notifications.</summary>
    private const int ExpectedTransitions = 3;

    /// <summary>Derived property triggers participate in sealing, activation and retirement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedPropertyTriggerPublishesAndRestoresActualStyleValues()
    {
        var trigger = new CustomTrigger { Property = FrameworkElement.HeightProperty, Value = ActiveHeight };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        style.Triggers.Add(trigger);
        var element = new FrameworkElement { Style = style };
        var changes = new List<object?>();
        using var subscription = element.ObserveValue(FrameworkElement.WidthProperty).Subscribe(new Observer<object?>(changes.Add));
        element.Height = ActiveHeight;
        element.Height = 0;
        var sealedDefinition = style.IsSealed && trigger.Setters.IsSealed;
        var beforeRetirement = changes.ToArray();
        element.Style = null;
        var retiredCount = changes.Count;
        element.Height = ActiveHeight;
        var finalWidth = element.Width;
        await Assert.That(beforeRetirement.Length).IsEqualTo(ExpectedTransitions);
        await Assert.That(beforeRetirement[0]).IsEqualTo(OrdinaryWidth);
        await Assert.That(beforeRetirement[1]).IsEqualTo(ActiveWidth);
        await Assert.That(beforeRetirement[2]).IsEqualTo(OrdinaryWidth);
        await Assert.That(sealedDefinition).IsTrue();
        await Assert.That(changes.Count).IsEqualTo(retiredCount);
        await Assert.That(double.IsNaN(finalWidth)).IsTrue();
    }

    /// <summary>Derived data triggers observe actual context replacements and release their effects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedDataTriggerFollowsTheRealBindingCondition()
    {
        var trigger = new CustomDataTrigger { Binding = new Binding(nameof(TriggerContext.Active)), Value = true };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        style.Triggers.Add(trigger);
        var element = new FrameworkElement { DataContext = new TriggerContext(), Style = style };
        var changes = new List<object?>();
        using var subscription = element.ObserveValue(FrameworkElement.WidthProperty).Subscribe(new Observer<object?>(changes.Add));
        element.DataContext = new TriggerContext { Active = true };
        element.DataContext = new TriggerContext();
        var beforeRetirement = changes.ToArray();
        element.Style = null;
        var retiredCount = changes.Count;
        element.DataContext = new TriggerContext { Active = true };
        var finalWidth = element.Width;
        await Assert.That(beforeRetirement.Length).IsEqualTo(ExpectedTransitions);
        await Assert.That(beforeRetirement[0]).IsEqualTo(OrdinaryWidth);
        await Assert.That(beforeRetirement[1]).IsEqualTo(ActiveWidth);
        await Assert.That(beforeRetirement[2]).IsEqualTo(OrdinaryWidth);
        await Assert.That(trigger.Setters.IsSealed).IsTrue();
        await Assert.That(changes.Count).IsEqualTo(retiredCount);
        await Assert.That(double.IsNaN(finalWidth)).IsTrue();
    }

    /// <summary>The RPF drawing extension dispatches an override while preserving real retained commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedDrawingVisualReplaysRetainedContentThroughItsOverride()
    {
        var retainedBrush = new SolidColorBrush(Colors.Red);
        var addedBrush = new SolidColorBrush(Colors.Blue);
        var visual = new CustomDrawingVisual(addedBrush);
        using (var transaction = visual.RenderOpen())
        {
            transaction.DrawRectangle(retainedBrush, null, new(0, 0, OrdinaryWidth, ActiveHeight));
        }

        using var output = new DrawingRecorder();
        Visual baseVisual = visual;
        baseVisual.RenderDrawing(output);
        var commands = output.Commands;
        var first = commands.Count == 2 ? commands[0] as RectangleDrawCommand : null;
        var second = commands.Count == 2 ? commands[1] as RectangleDrawCommand : null;
        var retained = first is not null && ReferenceEquals(first.Brush, retainedBrush);
        var added = second is not null && ReferenceEquals(second.Brush, addedBrush);
        var retainedWidth = first?.Rect.Width ?? double.NaN;
        var addedWidth = second?.Rect.Width ?? double.NaN;
        await Assert.That(visual.RenderCalls).IsEqualTo(1);
        await Assert.That(retained).IsTrue();
        await Assert.That(added).IsTrue();
        await Assert.That(retainedWidth).IsEqualTo(OrdinaryWidth);
        await Assert.That(addedWidth).IsEqualTo(ActiveWidth);
    }

    /// <summary>A source-derived property condition used by the real style evaluator.</summary>
    private sealed class CustomTrigger : Trigger;

    /// <summary>A source-derived data condition used by the real binding observer.</summary>
    private sealed class CustomDataTrigger : DataTrigger;

    /// <summary>A plain context whose replacement is observed without notification helpers.</summary>
    private sealed class TriggerContext
    {
        /// <summary>Gets whether the condition matches.</summary>
        public bool Active { get; init; }
    }

    /// <summary>Uses RPF's operational rendering extension, not a canonical WPF drawing hook.</summary>
    /// <param name="brush">The brush contributed by the override.</param>
    private sealed class CustomDrawingVisual(Brush brush) : DrawingVisual
    {
        /// <summary>Gets the actual virtual dispatch count.</summary>
        public int RenderCalls { get; private set; }

        /// <inheritdoc/>
        public override void RenderDrawing(DrawingContext context)
        {
            RenderCalls++;
            base.RenderDrawing(context);
            context.DrawRectangle(brush, null, new(0, 0, ActiveWidth, ActiveHeight));
        }
    }
}
