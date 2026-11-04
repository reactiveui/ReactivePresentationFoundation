using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using RPF.Presentation.Tests;

[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class BoundaryTests
{
    private static readonly DependencyProperty NonNullDefaultProperty = DependencyProperty.RegisterAttached(
        "NonNullDefault", typeof(string), typeof(BoundaryTests),
        new FrameworkPropertyMetadata("non-null-default", FrameworkPropertyMetadataOptions.Inherits, OnNonNullDefaultChanged));
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DependencyObject, List<(object? OldValue, object? NewValue)>> NonNullChanges = new();

    private static void OnNonNullDefaultChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (NonNullChanges.TryGetValue(owner,out var changes)) changes.Add((args.OldValue,args.NewValue));
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearNonNullDefaultRetainedPropertyThenReopen(bool contentChild)
    {
        var owner = new StackPanel();
        var boundary = new CallbackBoundary();
        boundary.SetValue(NonNullDefaultProperty,"non-null-parent");
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        owner.Children.Add(boundary);
        await Assert.That(child.GetValue(NonNullDefaultProperty)).IsEqualTo("non-null-parent");
        var changes = NonNullChanges.GetOrCreateValue(child);
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        child.ClearValue(NonNullDefaultProperty);
        await Check();
        boundary.Behavior = InheritanceBehavior.Default;
        await Check();
        boundary.EndInit();
        async Task Check()
        {
            var value = child.GetValue(NonNullDefaultProperty);
            var source = DependencyPropertyHelper.GetValueSource(child,NonNullDefaultProperty);
            await Assert.That(value).IsEqualTo("non-null-default");
            await Assert.That(source.BaseValueSource).IsEqualTo(BaseValueSource.Default);
            await Assert.That(source.IsExpression).IsFalse();
            await Assert.That(source.IsCurrent).IsFalse();
            await Assert.That(changes.Count).IsEqualTo(1);
            await Assert.That(changes[0]).IsEqualTo(((object?)"non-null-parent", (object?)"non-null-default"));
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DirectClearOfRetainedInheritedValue(bool contentChild)
    {
        var owner = new StackPanel();
        var boundary = new CallbackBoundary { DataContext = "direct-clear-before" };
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        owner.Children.Add(boundary);
        await Assert.That(child.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo("direct-clear-before");
        var changes = new List<(object? OldValue, object? NewValue)>();
        if (child is FrameworkContentElement content) content.DataContextChanged += (_, e) => changes.Add((e.OldValue,e.NewValue));
        else ((FrameworkElement)child).DataContextChanged += (_, e) => changes.Add((e.OldValue,e.NewValue));
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await Check("direct-clear-before", BaseValueSource.Inherited, 0);
        child.ClearValue(FrameworkElement.DataContextProperty);
        await Check(null, BaseValueSource.Default, 1);
        await Assert.That(changes[0]).IsEqualTo(((object?)"direct-clear-before", (object?)null));
        boundary.DataContext = "direct-clear-after";
        await Check(null, BaseValueSource.Default, 1);
        boundary.EndInit();
        async Task Check(string? expected, BaseValueSource expectedSource, int count)
        {
            var value = child.GetValue(FrameworkElement.DataContextProperty);
            var source = DependencyPropertyHelper.GetValueSource(child,FrameworkElement.DataContextProperty);
            await Assert.That(value).IsEqualTo(expected);
            await Assert.That(source.BaseValueSource).IsEqualTo(expectedSource);
            await Assert.That(source.IsExpression).IsFalse();
            await Assert.That(source.IsCurrent).IsFalse();
            await Assert.That(changes.Count).IsEqualTo(count);
        }
    }

    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task RetainedValueLocalExpressionAndCurrentValue(bool contentChild, bool currentValue)
    {
        var owner = new StackPanel { DataContext = "expression-owner" };
        var boundary = new CallbackBoundary();
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        owner.Children.Add(boundary);
        var changes = new List<(object? OldValue, object? NewValue)>();
        if (child is FrameworkContentElement content) content.DataContextChanged += (_, e) => changes.Add((e.OldValue,e.NewValue));
        else ((FrameworkElement)child).DataContextChanged += (_, e) => changes.Add((e.OldValue,e.NewValue));
        await Assert.That(child.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo("expression-owner");
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await Check("expression-owner", BaseValueSource.Inherited, false, false, 0);
        if (currentValue) child.SetCurrentValue(FrameworkElement.DataContextProperty, "expression-current");
        else if (child is FrameworkContentElement fce) fce.SetResourceReference(FrameworkElement.DataContextProperty, "missing-retention-oracle-key");
        else ((FrameworkElement)child).SetResourceReference(FrameworkElement.DataContextProperty, "missing-retention-oracle-key");
        await Check(currentValue ? "expression-current" : null, currentValue ? BaseValueSource.Inherited : BaseValueSource.Local, !currentValue, currentValue, 1);
        await Assert.That(changes[0]).IsEqualTo(((object?)"expression-owner", currentValue ? (object?)"expression-current" : null));
        child.ClearValue(FrameworkElement.DataContextProperty);
        await Check(null, BaseValueSource.Default, false, false, currentValue ? 2 : 1);
        if (currentValue) await Assert.That(changes[1]).IsEqualTo(((object?)"expression-current", (object?)null));
        boundary.EndInit();

        async Task Check(string? expected, BaseValueSource expectedSource, bool expression, bool current, int count)
        {
            var value = child.GetValue(FrameworkElement.DataContextProperty);
            var source = DependencyPropertyHelper.GetValueSource(child,FrameworkElement.DataContextProperty);
            await Assert.That(value).IsEqualTo(expected);
            await Assert.That(source.BaseValueSource).IsEqualTo(expectedSource);
            await Assert.That(source.IsExpression).IsEqualTo(expression);
            await Assert.That(source.IsCurrent).IsEqualTo(current);
            await Assert.That(changes.Count).IsEqualTo(count);
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrameworkContentChildRetention(bool attached)
    {
        var owner = new StackPanel { DataContext = "fce-owner" };
        var boundary = new CallbackBoundary();
        boundary.BeginInit();
        if (!attached) boundary.DataContext = "fce-local-before";
        boundary.SetValue(CrossProperty, "fce-cross-before");
        var child = new FlowDocument();
        boundary.Add(child);
        if (attached) owner.Children.Add(boundary);
        await Assert.That(child.DataContext).IsEqualTo(attached ? "fce-owner" : "fce-local-before");
        var changes = new List<(object? OldValue, object? NewValue)>();
        child.DataContextChanged += (_, e) => changes.Add((e.OldValue,e.NewValue));
        var beforeAssignment = boundary.Enumerations;
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await Assert.That(boundary.Enumerations - beforeAssignment).IsEqualTo(attached ? 1 : 0);
        await Assert.That(changes.Count).IsEqualTo(0);
        var initial = attached ? "fce-owner" : "fce-local-before";
        await Assert.That(child.DataContext).IsEqualTo(initial);
        await Assert.That(changes.Count).IsEqualTo(0);
        owner.DataContext = "fce-owner-new";
        var retained = attached ? "fce-owner-new" : "fce-local-before";
        await Assert.That(child.DataContext).IsEqualTo(retained);
        await Assert.That(changes.Count).IsEqualTo(attached ? 1 : 0);
        if (attached) await Assert.That(changes[0]).IsEqualTo(((object?)"fce-owner", (object?)"fce-owner-new"));
        boundary.DataContext = "fce-local-after";
        boundary.SetValue(CrossProperty,"fce-cross-after");
        await Assert.That(child.DataContext).IsEqualTo(retained);
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo("fce-cross-after");
        await Assert.That(changes.Count).IsEqualTo(attached ? 1 : 0);
        child.DataContext = "fce-child-local";
        child.ClearValue(FrameworkContentElement.DataContextProperty);
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(changes.Count).IsEqualTo(attached ? 3 : 2);
        await Assert.That(changes[^2]).IsEqualTo(((object?)retained, (object?)"fce-child-local"));
        await Assert.That(changes[^1]).IsEqualTo(((object?)"fce-child-local", (object?)null));
        boundary.EndInit();
        if (attached) owner.Children.Remove(boundary);
        var second = new StackPanel { DataContext = "fce-second" };
        second.Children.Add(boundary);
        boundary.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(boundary.DataContext).IsEqualTo("fce-second");
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo("fce-cross-after");
        await Assert.That(changes.Count).IsEqualTo(attached ? 3 : 2);
    }

    [Test]
    public async Task NestedSetterIntroducesSkipNowWithExistingChild()
    {
        var owner = new StackPanel { DataContext = "nested-old" };
        var boundary = new CallbackBoundary();
        boundary.BeginInit();
        var child = new Border();
        boundary.Add(child);
        owner.Children.Add(boundary);
        await Assert.That(child.DataContext).IsEqualTo("nested-old");
        var changes = new List<(object? OldValue, object? NewValue)>();
        child.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        var before = boundary.Enumerations;
        var callbacks = 0;
        boundary.OnEnumerating = () =>
        {
            callbacks++;
            boundary.OnEnumerating = null;
            boundary.Behavior = InheritanceBehavior.SkipAllNow;
        };
        boundary.Behavior = InheritanceBehavior.SkipToAppNext;
        await Assert.That(boundary.Enumerations - before).IsEqualTo(1);
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(boundary.Behavior).IsEqualTo(InheritanceBehavior.SkipAllNow);
        await Assert.That(boundary.DataContext).IsEqualTo("nested-old");
        await Assert.That(child.DataContext).IsEqualTo("nested-old");
        await Assert.That(changes.Count).IsEqualTo(0);
        owner.DataContext = "nested-new";
        await Assert.That(boundary.DataContext).IsEqualTo("nested-new");
        await Assert.That(child.DataContext).IsEqualTo("nested-new");
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(((object?)"nested-old", (object?)"nested-new"));
        boundary.EndInit();
        owner.Children.Remove(boundary);
        await Assert.That(boundary.DataContext).IsNull();
        await Assert.That(child.DataContext).IsEqualTo("nested-new");
        await Assert.That(changes.Count).IsEqualTo(1);
        var second = new StackPanel { DataContext = "nested-second" };
        second.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo("nested-second");
        await Assert.That(child.DataContext).IsEqualTo("nested-new");
        await Assert.That(changes.Count).IsEqualTo(1);
    }

    public sealed class CallbackBoundary : FrameworkElement
    {
        private DependencyObject? _child;
        public Action? OnEnumerating { get; set; }
        public int Enumerations { get; private set; }
        public InheritanceBehavior Behavior { get => InheritanceBehavior; set => InheritanceBehavior = value; }
        public void Add(DependencyObject child) { _child = child; AddLogicalChild(child); }
        protected override System.Collections.IEnumerator LogicalChildren
        {
            get
            {
                Enumerations++;
                OnEnumerating?.Invoke();
                return (_child is null ? Array.Empty<DependencyObject>() : new[] { _child }).GetEnumerator();
            }
        }
    }

    [Test]
    [Arguments(false, InheritanceBehavior.SkipToAppNext)]
    [Arguments(true, InheritanceBehavior.SkipToAppNext)]
    [Arguments(false, InheritanceBehavior.SkipAllNow)]
    [Arguments(true, InheritanceBehavior.SkipAllNow)]
    public async Task BehaviorSetterLogicalChildrenReentrancy(bool initialize, InheritanceBehavior outerBehavior)
    {
        var owner = new StackPanel { DataContext = "enumeration-owner" };
        var boundary = new CallbackBoundary();
        boundary.BeginInit();
        boundary.Add(new Border());
        owner.Children.Add(boundary);
        var before = boundary.Enumerations;
        var callbacks = 0;
        boundary.OnEnumerating = () =>
        {
            callbacks++;
            boundary.OnEnumerating = null;
            if (initialize) boundary.EndInit();
            else boundary.Behavior = InheritanceBehavior.SkipAllNext;
        };
        boundary.Behavior = outerBehavior;
        await Assert.That(boundary.Enumerations - before).IsEqualTo(1);
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(boundary.Behavior).IsEqualTo(initialize ? outerBehavior : InheritanceBehavior.SkipAllNext);
        await Assert.That(boundary.IsInitialized).IsEqualTo(initialize);
        await Assert.That(boundary.DataContext).IsEqualTo("enumeration-owner");
        if (!boundary.IsInitialized) boundary.EndInit();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExistingDirectChildLocalOverrideClearsRetainedInheritance(bool attached)
    {
        var boundary = new ExposedBoundary { DataContext = "before-flip-local" };
        boundary.SetValue(CrossProperty, "before-cross");
        boundary.BeginInit();
        if (attached)
        {
            new StackPanel().Children.Add(boundary);
        }
        var child = new Border();
        boundary.Child = child;
        await Assert.That(child.DataContext).IsEqualTo("before-flip-local");
        var changes = new List<(object? OldValue, object? NewValue)>();
        child.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await Assert.That(child.DataContext).IsEqualTo("before-flip-local");
        await Assert.That(changes.Count).IsEqualTo(0);
        boundary.DataContext = "after-flip-local";
        boundary.SetValue(CrossProperty, "after-cross");
        var retained = attached ? "before-flip-local" : "after-flip-local";
        await Assert.That(child.DataContext).IsEqualTo(retained);
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo("after-cross");
        await Assert.That(changes.Count).IsEqualTo(0);
        child.DataContext = "child-local";
        await Assert.That(child.DataContext).IsEqualTo("child-local");
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(((object?)retained, (object?)"child-local"));
        child.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(changes.Count).IsEqualTo(2);
        await Assert.That(changes[1]).IsEqualTo(((object?)"child-local", (object?)null));
        boundary.DataContext = "last-parent-local";
        boundary.SetValue(CrossProperty, "last-cross");
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo("last-cross");
        await Assert.That(changes.Count).IsEqualTo(2);
        boundary.EndInit();
    }

    [Test]
    public async Task SkipAllNowExistingAndNewDescendantEdges()
    {
        var owner = new StackPanel { DataContext = "edge-owner" };
        owner.SetValue(CrossProperty, "edge-cross-owner");
        var boundary = new ExposedBoundary();
        boundary.BeginInit();
        var branch = new StackPanel();
        var existing = new Border();
        branch.Children.Add(existing);
        boundary.Child = branch;
        owner.Children.Add(boundary);
        await Assert.That(existing.DataContext).IsEqualTo("edge-owner");
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        var added = new Border();
        branch.Children.Add(added);
        await Check("edge-owner", "edge-owner", "edge-cross-owner");
        boundary.DataContext = "edge-boundary-local";
        boundary.SetValue(CrossProperty, "edge-cross-local");
        await Check("edge-boundary-local", "edge-owner", "edge-cross-local");
        existing.DataContext = "edge-child-local";
        await Assert.That(existing.DataContext).IsEqualTo("edge-child-local");
        existing.ClearValue(FrameworkElement.DataContextProperty);
        await Check("edge-boundary-local", "edge-owner", "edge-cross-local");
        boundary.EndInit();
        owner.Children.Remove(boundary);
        var second = new StackPanel { DataContext = "edge-second-owner" };
        second.SetValue(CrossProperty, "edge-cross-second");
        second.Children.Add(boundary);
        await Check("edge-boundary-local", "edge-owner", "edge-cross-local");
        boundary.ClearValue(FrameworkElement.DataContextProperty);
        boundary.ClearValue(CrossProperty);
        await Check("edge-second-owner", "edge-owner", "edge-cross-second");
        branch.Children.Remove(added);
        branch.Children.Add(added);
        await Check("edge-second-owner", "edge-owner", "edge-cross-second");

        async Task Check(string boundaryValue, string descendantValue, string crossValue)
        {
            await Assert.That(boundary.DataContext).IsEqualTo(boundaryValue);
            foreach (var descendant in new FrameworkElement[] { branch, existing, added })
            {
                await Assert.That(descendant.DataContext).IsEqualTo(descendantValue);
                await Assert.That(descendant.GetValue(CrossProperty)).IsEqualTo(crossValue);
            }
            await Assert.That(boundary.GetValue(CrossProperty)).IsEqualTo(crossValue);
        }
    }

    [Test]
    public async Task SkipAllNowNewDirectChildDoesNotBorrowRetainedBoundaryValue()
    {
        var owner = new StackPanel { DataContext = "direct-owner" };
        var boundary = new ExposedBoundary();
        boundary.BeginInit();
        owner.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo("direct-owner");
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        boundary.DataContext = "direct-boundary";
        boundary.SetValue(CrossProperty, "direct-cross");
        var child = new Border();
        boundary.Child = child;
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo("direct-cross");
        child.DataContext = "direct-child";
        await Assert.That(child.DataContext).IsEqualTo("direct-child");
        child.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(child.DataContext).IsNull();
        boundary.DataContext = "direct-boundary-changed";
        await Assert.That(child.DataContext).IsNull();
        boundary.EndInit();
        owner.Children.Remove(boundary);
        var second = new StackPanel { DataContext = "direct-second" };
        second.Children.Add(boundary);
        boundary.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(boundary.DataContext).IsEqualTo("direct-second");
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo("direct-cross");
    }

    [Test]
    public async Task AttachedSkipAllNowRetainsBoundaryAndDescendantValues()
    {
        var owner = new StackPanel { DataContext = "all-old" };
        owner.SetValue(CrossProperty, "cross-old");
        var boundary = new ExposedBoundary();
        boundary.BeginInit();
        var child = new Border();
        boundary.Child = child;
        owner.Children.Add(boundary);
        await Assert.That(boundary.IsInitialized).IsFalse();
        await Assert.That(boundary.DataContext).IsEqualTo("all-old");
        await Assert.That(child.DataContext).IsEqualTo("all-old");
        var boundaryChanges = new List<(object? OldValue, object? NewValue)>();
        var childChanges = new List<(object? OldValue, object? NewValue)>();
        boundary.DataContextChanged += (_, e) => boundaryChanges.Add((e.OldValue, e.NewValue));
        child.DataContextChanged += (_, e) => childChanges.Add((e.OldValue, e.NewValue));
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await Check("all-old", "all-old", "cross-old", 0, 0);
        owner.DataContext = "all-new";
        owner.SetValue(CrossProperty, "cross-new");
        await Check("all-new", "all-new", "cross-new", 1, 1);
        await Assert.That(boundaryChanges[0]).IsEqualTo(((object?)"all-old", (object?)"all-new"));
        await Assert.That(childChanges[0]).IsEqualTo(((object?)"all-old", (object?)"all-new"));
        boundary.EndInit();
        await Check("all-new", "all-new", "cross-new", 1, 1);
        owner.Children.Remove(boundary);
        await Check(null, "all-new", "default", 2, 1);
        await Assert.That(boundaryChanges[1]).IsEqualTo(((object?)"all-new", (object?)null));
        var second = new StackPanel { DataContext = "all-second" };
        second.SetValue(CrossProperty, "cross-second");
        second.Children.Add(boundary);
        await Check("all-second", "all-new", "cross-second", 3, 1);
        await Assert.That(boundaryChanges[2]).IsEqualTo(((object?)null, (object?)"all-second"));

        async Task Check(string? boundaryValue, string? childValue, string crossValue, int boundaryCount, int childCount)
        {
            await Assert.That(boundary.DataContext).IsEqualTo(boundaryValue);
            await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(boundaryValue);
            await Assert.That(child.DataContext).IsEqualTo(childValue);
            await Assert.That(child.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(childValue);
            await Assert.That(boundary.GetValue(CrossProperty)).IsEqualTo(crossValue);
            await Assert.That(child.GetValue(CrossProperty)).IsEqualTo(crossValue);
            await Assert.That(boundaryChanges.Count).IsEqualTo(boundaryCount);
            await Assert.That(childChanges.Count).IsEqualTo(childCount);
        }
    }

    [Test]
    public async Task RetainedInheritanceWithoutClearAcrossReparenting()
    {
        var owner = new StackPanel { DataContext = "retained-owner" };
        var boundary = new ExposedBoundary();
        boundary.BeginInit();
        owner.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo("retained-owner");
        var changes = new List<(object? OldValue, object? NewValue)>();
        boundary.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        boundary.Behavior = InheritanceBehavior.SkipToAppNext;
        await Assert.That(boundary.DataContext).IsEqualTo("retained-owner");
        await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo("retained-owner");
        await Assert.That(changes.Count).IsEqualTo(0);
        owner.DataContext = "changed-owner";
        await Assert.That(boundary.DataContext).IsEqualTo("retained-owner");
        await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo("retained-owner");
        await Assert.That(changes.Count).IsEqualTo(0);
        boundary.EndInit();
        await Assert.That(boundary.DataContext).IsEqualTo("retained-owner");
        await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo("retained-owner");
        await Assert.That(changes.Count).IsEqualTo(0);
        owner.Children.Remove(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo("retained-owner");
        await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo("retained-owner");
        await Assert.That(changes.Count).IsEqualTo(0);
        var second = new StackPanel { DataContext = "second-owner" };
        second.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo("retained-owner");
        await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo("retained-owner");
        await Assert.That(changes.Count).IsEqualTo(0);
    }

    public sealed class ReentrantOwner : StackPanel
    {
        static ReentrantOwner()
        {
            FrameworkElement.DataContextProperty.OverrideMetadata(typeof(ReentrantOwner),
                new FrameworkPropertyMetadata(null, null, static (owner, value) =>
                {
                    ((ReentrantOwner)owner).DuringCoercion?.Invoke();
                    return value;
                }));
        }

        public Action? DuringCoercion { get; set; }
    }

    [Test]
    public async Task ParentCoercionCanChangeAttachedInitializationBoundary()
    {
        var owner = new ReentrantOwner { DataContext = "reentrant-old" };
        var boundary = new ExposedBoundary();
        boundary.BeginInit();
        owner.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo("reentrant-old");
        var changes = new List<(object? OldValue, object? NewValue)>();
        boundary.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        owner.DuringCoercion = () => boundary.Behavior = InheritanceBehavior.SkipToAppNext;
        owner.DataContext = "reentrant-new";
        await Assert.That(owner.DataContext).IsEqualTo("reentrant-new");
        await Assert.That(boundary.DataContext).IsEqualTo("reentrant-old");
        await Assert.That(boundary.Behavior).IsEqualTo(InheritanceBehavior.SkipToAppNext);
        await Assert.That(changes.Count).IsEqualTo(0);
        owner.DuringCoercion = () => boundary.Behavior = InheritanceBehavior.Default;
        owner.DataContext = "reentrant-last";
        await Assert.That(owner.DataContext).IsEqualTo("reentrant-last");
        await Assert.That(boundary.DataContext).IsEqualTo("reentrant-last");
        await Assert.That(boundary.Behavior).IsEqualTo(InheritanceBehavior.Default);
        await Assert.That(changes.Count).IsEqualTo(2);
        await Assert.That(changes[0].OldValue).IsEqualTo("reentrant-old");
        await Assert.That(changes[0].NewValue).IsEqualTo("reentrant-new");
        await Assert.That(changes[1].OldValue).IsEqualTo("reentrant-new");
        await Assert.That(changes[1].NewValue).IsEqualTo("reentrant-last");
        owner.DuringCoercion = null;
        boundary.EndInit();
    }

    [Test]
    public async Task AttachedInitializationCachedValueAfterParentChangeAndClear()
    {
        var owner = new StackPanel { DataContext = "cached-owner" };
        var boundary = new ExposedBoundary();
        boundary.BeginInit();
        owner.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo("cached-owner");
        var changes = new List<(object? OldValue, object? NewValue)>();
        boundary.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        boundary.Behavior = InheritanceBehavior.SkipToAppNext;
        owner.DataContext = "changed-owner";
        await Assert.That(boundary.DataContext).IsEqualTo("cached-owner");
        await Assert.That(changes.Count).IsEqualTo(0);
        boundary.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(boundary.DataContext).IsNull();
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].OldValue).IsEqualTo("cached-owner");
        await Assert.That(changes[0].NewValue).IsNull();
        boundary.EndInit();
        await Assert.That(boundary.DataContext).IsNull();
        await Assert.That(changes.Count).IsEqualTo(1);
        owner.Children.Remove(boundary);
        await Assert.That(boundary.DataContext).IsNull();
        await Assert.That(changes.Count).IsEqualTo(1);
        var second = new StackPanel { DataContext = "second-owner" };
        second.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsNull();
        await Assert.That(changes.Count).IsEqualTo(1);
    }

    [Test]
    public async Task BehaviorChangesDuringAttachedInitializationRetainCachedValue()
    {
        var owner = new StackPanel { DataContext = "initialization-owner" };
        var boundary = new ExposedBoundary();
        boundary.BeginInit();
        owner.Children.Add(boundary);
        await Assert.That(boundary.IsInitialized).IsFalse();
        await Assert.That(boundary.DataContext).IsEqualTo("initialization-owner");
        var changes = new List<(object? OldValue, object? NewValue)>();
        boundary.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        boundary.Behavior = InheritanceBehavior.SkipToAppNext;
        await Assert.That(boundary.DataContext).IsEqualTo("initialization-owner");
        await Assert.That(changes.Count).IsEqualTo(0);
        boundary.Behavior = InheritanceBehavior.Default;
        await Assert.That(boundary.DataContext).IsEqualTo("initialization-owner");
        await Assert.That(changes.Count).IsEqualTo(0);
        boundary.EndInit();
        await Assert.That(boundary.IsInitialized).IsTrue();
        await Assert.That(boundary.DataContext).IsEqualTo("initialization-owner");
        await Assert.That(changes.Count).IsEqualTo(0);
    }

    [Test]
    public async Task BehaviorChangesDuringAttachedInitializationStartingNext()
    {
        var owner = new StackPanel { DataContext = "initialization-owner" };
        var boundary = new ExposedBoundary { Behavior = InheritanceBehavior.SkipToAppNext };
        boundary.BeginInit();
        owner.Children.Add(boundary);
        await Assert.That(boundary.IsInitialized).IsFalse();
        await Assert.That(boundary.DataContext).IsNull();
        var changes = new List<(object? OldValue, object? NewValue)>();
        boundary.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        boundary.Behavior = InheritanceBehavior.Default;
        await Assert.That(boundary.DataContext).IsEqualTo("initialization-owner");
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].OldValue).IsNull();
        await Assert.That(changes[0].NewValue).IsEqualTo("initialization-owner");
        boundary.Behavior = InheritanceBehavior.SkipToAppNext;
        await Assert.That(boundary.DataContext).IsEqualTo("initialization-owner");
        await Assert.That(changes.Count).IsEqualTo(1);
        boundary.EndInit();
        await Assert.That(boundary.IsInitialized).IsTrue();
        await Assert.That(boundary.DataContext).IsEqualTo("initialization-owner");
        await Assert.That(changes.Count).IsEqualTo(1);
    }
    private static readonly DependencyProperty ParentOverrideProperty = CreateAsymmetricProperty("ParentOverride", true, false);
    private static readonly DependencyProperty ChildOverrideProperty = CreateAsymmetricProperty("ChildOverride", false, true);

    private static DependencyProperty CreateAsymmetricProperty(string name, bool parentOverride, bool childOverride)
    {
        var property = DependencyProperty.RegisterAttached(name, typeof(string), typeof(BoundaryTests),
            new FrameworkPropertyMetadata("default", FrameworkPropertyMetadataOptions.Inherits));
        property.OverrideMetadata(typeof(PageContent), new FrameworkPropertyMetadata("default",
            FrameworkPropertyMetadataOptions.Inherits | (parentOverride ? FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior : 0)));
        property.OverrideMetadata(typeof(FixedPage), new FrameworkPropertyMetadata("default",
            FrameworkPropertyMetadataOptions.Inherits | (childOverride ? FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior : 0)));
        property.OverrideMetadata(typeof(StackPanel), new FrameworkPropertyMetadata("default",
            FrameworkPropertyMetadataOptions.Inherits | (parentOverride ? FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior : 0)));
        property.OverrideMetadata(typeof(ExposedBoundary), new FrameworkPropertyMetadata("default",
            FrameworkPropertyMetadataOptions.Inherits | (childOverride ? FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior : 0)));
        return property;
    }

    [Test]
    public async Task AsymmetricSkipNowMetadataUsesParentOverride()
    {
        var content = new PageContent();
        content.SetValue(ParentOverrideProperty, "parent-override-local");
        content.SetValue(ChildOverrideProperty, "child-override-local");
        var page = new FixedPage();
        content.Child = page;
        await Assert.That(((FrameworkPropertyMetadata)ParentOverrideProperty.GetMetadata(typeof(PageContent))).OverridesInheritanceBehavior).IsTrue();
        await Assert.That(((FrameworkPropertyMetadata)ParentOverrideProperty.GetMetadata(typeof(FixedPage))).OverridesInheritanceBehavior).IsFalse();
        await Assert.That(((FrameworkPropertyMetadata)ChildOverrideProperty.GetMetadata(typeof(PageContent))).OverridesInheritanceBehavior).IsFalse();
        await Assert.That(((FrameworkPropertyMetadata)ChildOverrideProperty.GetMetadata(typeof(FixedPage))).OverridesInheritanceBehavior).IsTrue();
        await Assert.That(page.GetValue(ParentOverrideProperty)).IsEqualTo("parent-override-local");
        await Assert.That(page.GetValue(ChildOverrideProperty)).IsEqualTo("default");
        content.SetValue(ParentOverrideProperty, "parent-override-changed");
        content.SetValue(ChildOverrideProperty, "child-override-changed");
        await Assert.That(page.GetValue(ParentOverrideProperty)).IsEqualTo("parent-override-changed");
        await Assert.That(page.GetValue(ChildOverrideProperty)).IsEqualTo("default");
    }

    [Test]
    public async Task AsymmetricSkipNextMetadataUsesChildOverride()
    {
        var owner = new StackPanel();
        owner.SetValue(ParentOverrideProperty, "parent-only-local");
        owner.SetValue(ChildOverrideProperty, "child-only-local");
        var boundary = new ExposedBoundary { Behavior = InheritanceBehavior.SkipToAppNext };
        owner.Children.Add(boundary);
        await Assert.That(boundary.GetValue(ParentOverrideProperty)).IsEqualTo("default");
        await Assert.That(boundary.GetValue(ChildOverrideProperty)).IsEqualTo("child-only-local");
        owner.SetValue(ParentOverrideProperty, "parent-only-changed");
        owner.SetValue(ChildOverrideProperty, "child-only-changed");
        await Assert.That(boundary.GetValue(ParentOverrideProperty)).IsEqualTo("default");
        await Assert.That(boundary.GetValue(ChildOverrideProperty)).IsEqualTo("child-only-changed");
    }

    public sealed class ExposedBoundary : Decorator
    {
        public InheritanceBehavior Behavior
        {
            get => InheritanceBehavior;
            set => InheritanceBehavior = value;
        }
    }

    [Test]
    public async Task BehaviorDefaultValidationAndInitialization()
    {
        var boundary = new ExposedBoundary();
        await Assert.That(boundary.Behavior).IsEqualTo(InheritanceBehavior.Default);
        var negative = await Assert.That(() => boundary.Behavior = (InheritanceBehavior)(-1)).Throws<System.ComponentModel.InvalidEnumArgumentException>();
        await Assert.That(negative!.ParamName).IsEqualTo("value");
        await Assert.That(() => boundary.Behavior = (InheritanceBehavior)7).Throws<System.ComponentModel.InvalidEnumArgumentException>();
        boundary.Behavior = InheritanceBehavior.SkipAllNext;
        await Assert.That(boundary.Behavior).IsEqualTo(InheritanceBehavior.SkipAllNext);
        boundary.BeginInit();
        boundary.EndInit();
        await Assert.That(() => boundary.Behavior = InheritanceBehavior.Default).Throws<InvalidOperationException>();
        await Assert.That(() => boundary.Behavior = InheritanceBehavior.SkipAllNext).Throws<InvalidOperationException>();
        await Assert.That(() => boundary.Behavior = (InheritanceBehavior)7).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task SkipNextQueriesBoundaryAndStopsAboveIt()
    {
        var boundary = new ExposedBoundary { Behavior = InheritanceBehavior.SkipToAppNext };
        var child = new Border();
        boundary.Child = child;
        var owner = new StackPanel { DataContext = "skip-next-owner" };
        owner.Resources["skip-next-owner-resource"] = "owner";
        boundary.Resources["skip-next-boundary-resource"] = "boundary";
        owner.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsNull();
        await Assert.That(child.DataContext).IsNull();
        boundary.DataContext = "skip-next-local";
        await Assert.That(child.DataContext).IsEqualTo("skip-next-local");
        await Assert.That(child.TryFindResource("skip-next-boundary-resource")).IsEqualTo("boundary");
        await Assert.That(boundary.TryFindResource("skip-next-boundary-resource")).IsEqualTo("boundary");
        await Assert.That(child.TryFindResource("skip-next-owner-resource")).IsNull();
        await Assert.That(boundary.TryFindResource("skip-next-owner-resource")).IsNull();
        owner.SetValue(CrossProperty, "skip-next-override");
        await Assert.That(boundary.GetValue(CrossProperty)).IsEqualTo("skip-next-override");
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo("skip-next-override");
    }

    private static readonly DependencyProperty CrossProperty = DependencyProperty.RegisterAttached(
        "Cross", typeof(string), typeof(BoundaryTests),
        new FrameworkPropertyMetadata("default", FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior));

    [Test]
    public async Task PageDataContextAndOverrideBoundary()
    {
        var owner = new StackPanel { DataContext = "owner" };
        var content = new PageContent();
        var page = new FixedPage();
        content.Child = page;
        owner.Children.Add(content);
        await Assert.That(content.DataContext).IsEqualTo("owner");
        await Assert.That(page.DataContext).IsNull();
        content.DataContext = "boundary";
        await Assert.That(page.DataContext).IsNull();
        owner.SetValue(CrossProperty, "cross-owner");
        await Assert.That(content.GetValue(CrossProperty)).IsEqualTo("cross-owner");
        await Assert.That(page.GetValue(CrossProperty)).IsEqualTo("cross-owner");
        content.SetValue(CrossProperty, "cross-boundary");
        await Assert.That(page.GetValue(CrossProperty)).IsEqualTo("cross-boundary");
        owner.Children.Remove(content);
        await Assert.That(page.DataContext).IsNull();
        content.ClearValue(FrameworkElement.DataContextProperty);
        var second = new StackPanel { DataContext = "second" };
        second.Children.Add(content);
        await Assert.That(content.DataContext).IsEqualTo("second");
        await Assert.That(page.DataContext).IsNull();
        var child = new Border();
        page.Children.Add(child);
        page.DataContext = "page";
        await Assert.That(child.DataContext).IsEqualTo("page");
    }

    [Test]
    public async Task ResourcesStartingScopeAndChanges()
    {
        var owner = new StackPanel();
        var content = new PageContent();
        var page = new FixedPage();
        content.Child = page;
        owner.Resources["owner-only"] = "owner";
        content.Resources["boundary-only"] = "boundary";
        content.Resources["page-scope-key"] = "boundary";
        owner.Children.Add(content);
        await Assert.That(content.TryFindResource("boundary-only")).IsEqualTo("boundary");
        await Assert.That(content.TryFindResource("owner-only")).IsEqualTo("owner");
        await Assert.That(page.TryFindResource("boundary-only")).IsNull();
        await Assert.That(page.TryFindResource("owner-only")).IsNull();
        page.Resources["page-scope-key"] = "page";
        await Assert.That(page.TryFindResource("page-scope-key")).IsEqualTo("page");
        content.Resources["page-scope-key"] = "changed";
        page.Resources.Remove("page-scope-key");
        await Assert.That(page.TryFindResource("page-scope-key")).IsNull();
        owner.Children.Remove(content);
        var second = new StackPanel();
        second.Resources["owner-only"] = "second";
        second.Children.Add(content);
        await Assert.That(content.TryFindResource("owner-only")).IsEqualTo("second");
        await Assert.That(page.TryFindResource("owner-only")).IsNull();
    }

    [Test]
    public async Task DocumentReferenceStartingScopeAndSiblingDocument()
    {
        var owner = new StackPanel { DataContext = "owner" };
        var reference = new DocumentReference();
        owner.Children.Add(reference);
        owner.Resources["key"] = "owner";
        await Assert.That(reference.DataContext).IsEqualTo("owner");
        await Assert.That(reference.TryFindResource("key")).IsEqualTo("owner");
        var document = new FixedDocument();
        reference.SetDocument(document);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
        await Assert.That(document.Parent).IsSameReferenceAs(owner);
        await Assert.That(document.DataContext).IsEqualTo("owner");
    }

    [Test]
    public async Task ApplicationScopeAndDynamicResource()
    {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        try
        {
            application.Resources["application-only"] = "application";
            application.Resources["key"] = "application";
            var owner = new StackPanel();
            owner.Resources["key"] = "owner";
            var content = new PageContent();
            content.Resources["key"] = "boundary";
            var page = new FixedPage();
            content.Child = page;
            owner.Children.Add(content);
            await Assert.That(page.TryFindResource("key")).IsEqualTo("application");
            await Assert.That(content.TryFindResource("key")).IsEqualTo("boundary");
            page.SetResourceReference(FrameworkElement.TagProperty, "key");
            await Assert.That(page.Tag).IsEqualTo("application");
            content.Resources["key"] = "boundary-changed";
            owner.Resources["key"] = "owner-changed";
            await Assert.That(page.Tag).IsEqualTo("application");
            application.Resources["key"] = "application-changed";
            await application.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.ApplicationIdle);
            // This disconnected document tree is not registered with an Application window.
            // WPF retains the dynamic expression's cached application value until invalidated.
            await Assert.That(page.Tag).IsEqualTo("application");
            await Assert.That(page.TryFindResource("key")).IsEqualTo("application-changed");
            page.SetResourceReference(FrameworkElement.TagProperty, "key");
            await Assert.That(page.Tag).IsEqualTo("application-changed");
            await Assert.That(page.TryFindResource("application-only")).IsEqualTo("application");
        }
        finally
        {
            application.Shutdown();
        }
    }
}
