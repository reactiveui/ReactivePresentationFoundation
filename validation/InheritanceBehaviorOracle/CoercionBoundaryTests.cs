using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media.Animation;
using RPF.Presentation.Tests;

[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class CoercionBoundaryTests
{
    private sealed class State
    {
        public double Limit = double.PositiveInfinity;
        public List<(object OldValue, object NewValue)> Changes { get; } = [];
        public List<double> CoercionInputs { get; } = [];
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DependencyObject, State> States = new();
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "CoercedBoundaryValue", typeof(double), typeof(CoercionBoundaryTests),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.Inherits,
            (owner, args) => States.GetValue(owner, static _ => new State()).Changes.Add((args.OldValue, args.NewValue)),
            (owner, value) =>
            {
                var state = States.GetValue(owner, static _ => new State());
                state.CoercionInputs.Add((double)value);
                return Math.Min((double)value, state.Limit);
            }));

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SetCurrentValueOnOrdinaryInheritedValueWithCoercion(bool contentChild) =>
        await CheckOrdinaryInheritedCoercion(contentChild, setCurrent: true);

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitlyCoerceOrdinaryInheritedValue(bool contentChild) =>
        await CheckOrdinaryInheritedCoercion(contentChild, setCurrent: false);

    private static async Task CheckOrdinaryInheritedCoercion(bool contentChild, bool setCurrent)
    {
        var (_, boundary, child, state) = CreateTree(contentChild);
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        await Assert.That(DependencyPropertyHelper.GetValueSource(child, ValueProperty).IsCurrent).IsFalse();
        state.CoercionInputs.Clear();
        state.Limit = 5d;
        if (setCurrent) child.SetCurrentValue(ValueProperty, 20d);
        else child.CoerceValue(ValueProperty);

        await Assert.That(state.CoercionInputs.Count).IsEqualTo(1);
        await Assert.That(state.CoercionInputs[0]).IsEqualTo(setCurrent ? 20d : 10d);
        await CheckValue(child, contentChild ? 5d : 10d, BaseValueSource.Inherited, coerced: contentChild);
        await Assert.That(DependencyPropertyHelper.GetValueSource(child, ValueProperty).IsCurrent).IsFalse();
        await Assert.That(state.Changes.Count).IsEqualTo(1);
        await Assert.That(state.Changes[0]).IsEqualTo(((object)10d, (object)5d));

        state.CoercionInputs.Clear();
        child.ClearValue(ValueProperty);
        await Assert.That(state.CoercionInputs.Count).IsEqualTo(1);
        await Assert.That(state.CoercionInputs[0]).IsEqualTo(10d);
        await CheckValue(child, contentChild ? 5d : 10d, BaseValueSource.Inherited, coerced: contentChild);
        await Assert.That(DependencyPropertyHelper.GetValueSource(child, ValueProperty).IsCurrent).IsFalse();
        await Assert.That(state.Changes.Count).IsEqualTo(contentChild ? 1 : 2);
        if (!contentChild) await Assert.That(state.Changes[1]).IsEqualTo(((object)10d, (object)5d));

        state.Limit = double.PositiveInfinity;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        await Assert.That(DependencyPropertyHelper.GetValueSource(child, ValueProperty).IsCurrent).IsFalse();
        await Assert.That(state.Changes.Count).IsEqualTo(2);
        if (contentChild) await Assert.That(state.Changes[1]).IsEqualTo(((object)5d, (object)10d));
        boundary.EndInit();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CoercingRetainedInheritedValue(bool contentChild)
    {
        var (owner, boundary, child, state) = CreateTree(contentChild);
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(0);
        state.Limit = 5d;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, 5d, BaseValueSource.Inherited, coerced: true);
        await Assert.That(state.Changes.Count).IsEqualTo(1);
        await Assert.That(state.Changes[0]).IsEqualTo(((object)10d, (object)5d));
        state.Limit = double.PositiveInfinity;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(2);
        await Assert.That(state.Changes[1]).IsEqualTo(((object)5d, (object)10d));
        child.ClearValue(ValueProperty);
        await CheckValue(child, 0d, BaseValueSource.Default);
        await Assert.That(state.Changes.Count).IsEqualTo(3);
        await Assert.That(state.Changes[2]).IsEqualTo(((object)10d, (object)0d));
        boundary.EndInit();
        owner.Children.Remove(boundary);
        var second = new StackPanel();
        second.Children.Add(boundary);
        await CheckValue(child, 0d, BaseValueSource.Default);
        await Assert.That(state.Changes.Count).IsEqualTo(3);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BeginningAnimationInvalidatesRetainedInheritanceBeforeFirstTick(bool contentChild)
    {
        var (owner, boundary, child, state) = CreateTree(contentChild);
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        var animation = new DoubleAnimation(20d, 20d, new Duration(TimeSpan.FromSeconds(1)));
        BeginAnimation(child, animation);
        // This disconnected tree has no animation tick: BeginAnimation invalidates the
        // inherited base immediately, but no animated effective value is exposed yet.
        await CheckValue(child, 0d, BaseValueSource.Default);
        await Assert.That(state.Changes.Count).IsEqualTo(1);
        await Assert.That(state.Changes[0]).IsEqualTo(((object)10d, (object)0d));
        BeginAnimation(child, null);
        child.ClearValue(ValueProperty);
        await CheckValue(child, 0d, BaseValueSource.Default);
        boundary.EndInit();
        owner.Children.Remove(boundary);
        var second = new StackPanel();
        second.Children.Add(boundary);
        await CheckValue(child, 0d, BaseValueSource.Default);
        await Assert.That(state.Changes.Count).IsEqualTo(1);
    }

    private static (StackPanel Owner, BoundaryTests.CallbackBoundary Boundary, DependencyObject Child, State State) CreateTree(bool contentChild)
    {
        var boundary = new BoundaryTests.CallbackBoundary();
        boundary.SetValue(ValueProperty, 10d);
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        var owner = new StackPanel();
        owner.Children.Add(boundary);
        _ = child.GetValue(ValueProperty);
        var state = States.GetValue(child, static _ => new State());
        state.Changes.Clear();
        return (owner, boundary, child, state);
    }

    private static void BeginAnimation(DependencyObject child, DoubleAnimation? animation)
    {
        if (child is FrameworkElement element) element.BeginAnimation(ValueProperty, animation);
        else ((FrameworkContentElement)child).BeginAnimation(ValueProperty, animation);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StandaloneBoundaryCoercedBeforeClosing(bool contentChild)
    {
        var boundary = new BoundaryTests.CallbackBoundary();
        boundary.SetValue(ValueProperty, 10d);
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        var state = States.GetValue(child, static _ => new State());
        state.Changes.Clear();

        state.Limit = 5d;
        child.CoerceValue(ValueProperty);
        // A standalone FrameworkElement reports the inherited value again when read,
        // although its coercion raised the change callback.
        await CheckValue(child, contentChild ? 5d : 10d, BaseValueSource.Inherited, coerced: contentChild);
        await Assert.That(state.Changes.Count).IsEqualTo(1);
        await Assert.That(state.Changes[0]).IsEqualTo(((object)10d, (object)5d));

        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await CheckValue(child, contentChild ? 5d : 10d, BaseValueSource.Inherited, coerced: contentChild);
        await Assert.That(state.Changes.Count).IsEqualTo(1);

        state.Limit = double.PositiveInfinity;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(contentChild ? 2 : 1);
        if (contentChild) await Assert.That(state.Changes[1]).IsEqualTo(((object)5d, (object)10d));
        boundary.EndInit();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StandaloneUninitializedBoundaryCoercionAndClear(bool contentChild)
    {
        var boundary = new BoundaryTests.CallbackBoundary();
        boundary.SetValue(ValueProperty, 10d);
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        var state = States.GetValue(child, static _ => new State());
        state.Changes.Clear();
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        state.Limit = 5d;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, contentChild ? 5d : 10d, BaseValueSource.Inherited, coerced: contentChild);
        await Assert.That(state.Changes.Count).IsEqualTo(1);
        await Assert.That(state.Changes[0]).IsEqualTo(((object)10d, (object)5d));
        state.Limit = double.PositiveInfinity;
        child.CoerceValue(ValueProperty);
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(contentChild ? 2 : 1);
        if (contentChild) await Assert.That(state.Changes[1]).IsEqualTo(((object)5d, (object)10d));
        child.ClearValue(ValueProperty);
        await CheckValue(child, contentChild ? 0d : 10d, contentChild ? BaseValueSource.Default : BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(contentChild ? 3 : 2);
        await Assert.That(state.Changes[^1]).IsEqualTo(((object)10d, (object)0d));
        boundary.EndInit();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StandaloneUninitializedBoundaryAnimationBeforeFirstTick(bool contentChild)
    {
        var boundary = new BoundaryTests.CallbackBoundary();
        boundary.SetValue(ValueProperty, 10d);
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        await CheckValue(child, 10d, BaseValueSource.Inherited);
        var state = States.GetValue(child, static _ => new State());
        state.Changes.Clear();
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        BeginAnimation(child, new DoubleAnimation(20d, 20d, new Duration(TimeSpan.FromSeconds(1))));
        await CheckValue(child, contentChild ? 0d : 10d, contentChild ? BaseValueSource.Default : BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(1);
        await Assert.That(state.Changes[0]).IsEqualTo(((object)10d, (object)0d));
        BeginAnimation(child, null);
        await CheckValue(child, contentChild ? 0d : 10d, contentChild ? BaseValueSource.Default : BaseValueSource.Inherited);
        await Assert.That(state.Changes.Count).IsEqualTo(contentChild ? 1 : 2);
        await Assert.That(state.Changes[^1]).IsEqualTo(((object)10d, (object)0d));
        boundary.EndInit();
    }

    private static async Task CheckValue(DependencyObject child, double expected, BaseValueSource expectedSource, bool coerced = false)
    {
        await Assert.That(child.GetValue(ValueProperty)).IsEqualTo(expected);
        var source = DependencyPropertyHelper.GetValueSource(child, ValueProperty);
        await Assert.That(source.BaseValueSource).IsEqualTo(expectedSource);
        await Assert.That(source.IsCoerced).IsEqualTo(coerced);
        await Assert.That(source.IsAnimated).IsFalse();
        await Assert.That(source.IsExpression).IsFalse();
        await Assert.That(child.ReadLocalValue(ValueProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }
}
