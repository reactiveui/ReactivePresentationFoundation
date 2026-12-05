// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>PriorityBinding on targets that are not framework elements (BindingOperations.SetBinding, PriorityBindingExpression.ChooseActiveBindingExpression).</summary>
[NotInParallel]
public sealed class NonElementPriorityBindingTests
{
    /// <summary>The value of the first producer.</summary>
    private const string FirstValue = "first";

    /// <summary>The value of the second producer.</summary>
    private const string SecondValue = "second";

    /// <summary>The value of the parent fallback.</summary>
    private const string ParentFallback = "parent fallback";

    /// <summary>The value written to the target.</summary>
    private const string EditedValue = "edited";

    /// <summary>The target property that receives the bound value.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "PriorityValue",
        typeof(object),
        typeof(NonElementPriorityBindingTests),
        new FrameworkPropertyMetadata(null));

    /// <summary>The target property of a binding that writes its source by default.</summary>
    private static readonly DependencyProperty TwoWayProperty = DependencyProperty.RegisterAttached(
        "PriorityTwoWay",
        typeof(object),
        typeof(NonElementPriorityBindingTests),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>A brush takes a priority binding, selects the first available child and switches as the sources change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrushSelectsTheFirstAvailableChild()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var brush = new SolidColorBrush();
        var definition = Priority(Child(first), Child(second));
        var expression = (PriorityBindingExpression)BindingOperations.SetBinding(brush, ValueProperty, definition);
        var lower = expression.ActiveBindingExpression;
        var initial = brush.GetValue(ValueProperty);
        first.Value = FirstValue;
        var higher = expression.ActiveBindingExpression;
        var recovered = brush.GetValue(ValueProperty);
        first.Value = DependencyProperty.UnsetValue;
        var fallenBack = brush.GetValue(ValueProperty);

        await Assert.That(initial).IsEqualTo(SecondValue);
        await Assert.That(recovered).IsEqualTo(FirstValue);
        await Assert.That(fallenBack).IsEqualTo(SecondValue);
        await Assert.That(higher).IsSameReferenceAs(expression.BindingExpressions[0]);
        await Assert.That(lower).IsSameReferenceAs(expression.BindingExpressions[1]);
        await Assert.That(BindingOperations.GetPriorityBindingExpression(brush, ValueProperty)).IsSameReferenceAs(expression);
        await Assert.That(BindingOperations.GetPriorityBinding(brush, ValueProperty)).IsSameReferenceAs(definition);
        await Assert.That(BindingOperations.GetBindingExpression(brush, ValueProperty)).IsSameReferenceAs(expression.ActiveBindingExpression);
    }

    /// <summary>The parent fallback applies when every child is unavailable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentFallbackAppliesWhenEveryChildIsUnavailable()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(DependencyProperty.UnsetValue);
        var brush = new SolidColorBrush();
        var definition = Priority(Child(first), Child(second));
        definition.FallbackValue = ParentFallback;
        _ = BindingOperations.SetBinding(brush, ValueProperty, definition);
        var unavailable = brush.GetValue(ValueProperty);
        second.Value = SecondValue;

        await Assert.That(unavailable).IsEqualTo(ParentFallback);
        await Assert.That(brush.GetValue(ValueProperty)).IsEqualTo(SecondValue);
    }

    /// <summary>Children without a source resolve their data context through the mentor of the brush and follow its changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildrenResolveThroughTheMentor()
    {
        var host = new Border { DataContext = new Pair(DependencyProperty.UnsetValue, SecondValue) };
        var brush = new SolidColorBrush();
        host.Tag = brush;
        var definition = new PriorityBinding();
        definition.Bindings.Add(new Binding(nameof(Pair.Primary)));
        definition.Bindings.Add(new Binding(nameof(Pair.Secondary)));
        _ = BindingOperations.SetBinding(brush, ValueProperty, definition);
        var lower = brush.GetValue(ValueProperty);
        host.DataContext = new Pair(FirstValue, SecondValue);
        var higher = brush.GetValue(ValueProperty);

        await Assert.That(lower).IsEqualTo(SecondValue);
        await Assert.That(higher).IsEqualTo(FirstValue);
    }

    /// <summary>A child that needs a mentor is skipped until the brush has one, so a child with an explicit source supplies the value meanwhile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildWithoutMentorIsSkippedUntilTheBrushIsAttached()
    {
        var explicitSource = new Producer(SecondValue);
        var brush = new SolidColorBrush();
        var definition = new PriorityBinding();
        definition.Bindings.Add(new Binding(nameof(Pair.Primary)));
        definition.Bindings.Add(Child(explicitSource));
        _ = BindingOperations.SetBinding(brush, ValueProperty, definition);
        var before = brush.GetValue(ValueProperty);
        var host = new Border { DataContext = new Pair(FirstValue, string.Empty) };
        host.Tag = brush;
        var attached = brush.GetValue(ValueProperty);

        await Assert.That(before).IsEqualTo(SecondValue);
        await Assert.That(attached).IsEqualTo(FirstValue);
    }

    /// <summary>A content element takes a priority binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentElementSelectsTheFirstAvailableChild()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var run = new Run();
        _ = BindingOperations.SetBinding(run, ValueProperty, Priority(Child(first), Child(second)));
        var initial = run.GetValue(ValueProperty);
        first.Value = FirstValue;

        await Assert.That(initial).IsEqualTo(SecondValue);
        await Assert.That(run.GetValue(ValueProperty)).IsEqualTo(FirstValue);
    }

    /// <summary>A two-way priority binding on a plain dependency object writes the source of the active child only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoWayWritesTheSourceOfTheActiveChild()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var target = new DependencyObject();
        _ = BindingOperations.SetBinding(target, TwoWayProperty, Priority(Child(first), Child(second)));
        target.SetValue(TwoWayProperty, EditedValue);

        await Assert.That(second.Value).IsEqualTo(EditedValue);
        await Assert.That(first.Value).IsEqualTo(DependencyProperty.UnsetValue);
    }

    /// <summary>The model of a Visual3D takes a priority binding whose children resolve the data context of the viewport.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModelOfAVisual3DResolvesTheViewportContext()
    {
        var viewport = new Viewport3D { DataContext = new Pair(DependencyProperty.UnsetValue, SecondValue) };
        var model = new GeometryModel3D();
        viewport.Children.Add(new ModelVisual3D { Content = model });
        var definition = new PriorityBinding();
        definition.Bindings.Add(new Binding(nameof(Pair.Primary)));
        definition.Bindings.Add(new Binding(nameof(Pair.Secondary)));
        _ = BindingOperations.SetBinding(model, ValueProperty, definition);
        var lower = model.GetValue(ValueProperty);
        viewport.DataContext = new Pair(FirstValue, SecondValue);

        await Assert.That(lower).IsEqualTo(SecondValue);
        await Assert.That(model.GetValue(ValueProperty)).IsEqualTo(FirstValue);
    }

    /// <summary>Clearing the binding releases the subscriptions of every child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingTheBindingReleasesTheChildren()
    {
        var first = new Producer(DependencyProperty.UnsetValue);
        var second = new Producer(SecondValue);
        var brush = new SolidColorBrush();
        _ = BindingOperations.SetBinding(brush, ValueProperty, Priority(Child(first), Child(second)));
        var listening = first.ListenerCount + second.ListenerCount;
        BindingOperations.ClearBinding(brush, ValueProperty);
        first.Value = FirstValue;

        await Assert.That(listening).IsGreaterThan(0);
        await Assert.That(first.ListenerCount + second.ListenerCount).IsEqualTo(0);
        await Assert.That(BindingOperations.GetPriorityBindingExpression(brush, ValueProperty)).IsNull();
        await Assert.That(brush.GetValue(ValueProperty)).IsNull();
    }

    /// <summary>Creates a priority definition from children.</summary>
    /// <param name="children">The ordered child definitions.</param>
    /// <returns>The definition.</returns>
    private static PriorityBinding Priority(params Binding[] children)
    {
        var definition = new PriorityBinding();
        foreach (var child in children)
        {
            definition.Bindings.Add(child);
        }

        return definition;
    }

    /// <summary>Creates a child binding to the value of a producer.</summary>
    /// <param name="producer">The source.</param>
    /// <returns>The definition.</returns>
    private static Binding Child(Producer producer) => new(nameof(Producer.Value)) { Source = producer, Mode = BindingMode.TwoWay };

    /// <summary>A source whose value can be unavailable.</summary>
    /// <param name="value">The first value.</param>
    private sealed class Producer(object? value) : INotifyPropertyChanged
    {
        /// <summary>The handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _handlers += value;
                ListenerCount++;
            }

            remove
            {
                _handlers -= value;
                ListenerCount--;
            }
        }

        /// <summary>Gets the number of registered listeners.</summary>
        public int ListenerCount { get; private set; }

        /// <summary>Gets or sets the value.</summary>
        public object? Value
        {
            get;
            set
            {
                field = value;
                _handlers?.Invoke(this, new(nameof(Value)));
            }
        } = value;
    }

    /// <summary>A data context with two values.</summary>
    /// <param name="Primary">The preferred value.</param>
    /// <param name="Secondary">The other value.</param>
    private sealed record Pair(object? Primary, object? Secondary);
}
