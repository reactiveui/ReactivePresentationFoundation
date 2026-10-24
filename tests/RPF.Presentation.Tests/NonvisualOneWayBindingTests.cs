// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises actual nonvisual live paths and owned raw expressions.</summary>
[NotInParallel]
public sealed partial class NonvisualOneWayBindingTests
{
    /// <summary>Live source notifications preserve actual local identity, current-value and clear semantics.</summary>
    /// <param name="content">Selects the content test case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SourceNotificationsRefreshActualRawOwner(bool content)
    {
        var target = Target(content);
        var source = new NotificationSource();
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        var initial = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        var registered = source.Subscribers;
        source.Number = ChangedValue;
        var changed = target.GetValue(ValueProperty);
        target.SetCurrentValue(ValueProperty, NewOwnerValue);
        var preserved = ReferenceEquals(target.GetLocalExpression(ValueProperty), expression);
        source.Number = LaterValue;
        var replacedCurrent = target.GetValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        source.Number = InitialValue;
        var cleared = target.GetValue(ValueProperty);
        await Assert.That(initial).IsEqualTo(InitialValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(registered).IsEqualTo(1);
        await Assert.That(changed).IsEqualTo(ChangedValue);
        await Assert.That(preserved).IsTrue();
        await Assert.That(replacedCurrent).IsEqualTo(LaterValue);
        await Assert.That(cleared).IsEqualTo(0);
        await Assert.That(source.Adds).IsEqualTo(1);
        await Assert.That(source.Removes).IsEqualTo(1);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Path owner replacement removes old suffix listeners and ignores an already captured event snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedPathReplacesSuffixAndRejectsStaleCapturedHandler()
    {
        var target = new DependencyObject();
        var first = new NotificationSource();
        var second = new NotificationSource { Number = ChangedValue };
        var root = new NotificationSource { Child = first };
        _ = BindingOperations.SetBinding(target, ValueProperty, Define(root, "Child.Number"));
        var snapshot = first.CaptureHandlers();
        root.Child = second;
        var replacement = target.GetValue(ValueProperty);
        var reads = first.Reads;
        snapshot?.Invoke(first, new(nameof(NotificationSource.Number)));
        first.Number = NewOwnerValue;
        var retained = target.GetValue(ValueProperty);
        root.Child = null;
        var missing = target.GetValue(ValueProperty);
        root.Child = first;
        var returned = target.GetValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(replacement).IsEqualTo(ChangedValue);
        await Assert.That(retained).IsEqualTo(ChangedValue);
        await Assert.That(first.Reads).IsEqualTo(reads + 1);
        await Assert.That(missing).IsEqualTo(0);
        await Assert.That(returned).IsEqualTo(NewOwnerValue);
        await Assert.That(first.Adds).IsEqualTo(TwoTransfers);
        await Assert.That(first.Removes).IsEqualTo(TwoTransfers);
        await Assert.That(second.Removes).IsEqualTo(1);
        await Assert.That(root.Removes).IsEqualTo(1);
    }

    /// <summary>Unrelated names are ignored while null and empty names request real refreshes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyNameFilteringUsesActualReadCounts()
    {
        var target = new DependencyObject();
        var source = new NotificationSource();
        _ = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        var reads = source.Reads;
        source.Raise("DifferentProperty");
        var ignored = source.Reads;
        source.Raise(null);
        source.Raise(string.Empty);
        var refreshed = source.Reads;
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(ignored).IsEqualTo(reads);
        await Assert.That(refreshed).IsEqualTo(reads + TwoTransfers);
    }

    /// <summary>Dependency-property producers use their real change stream and retire with the local owner.</summary>
    /// <param name="content">Selects the content test case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DependencyPropertySourceAutomaticallyTransfers(bool content)
    {
        var target = Target(content);
        var source = new NumberSource();
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        source.Number = ChangedValue;
        var changed = target.GetValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        source.Number = NewOwnerValue;
        var cleared = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        await Assert.That(changed).IsEqualTo(ChangedValue);
        await Assert.That(cleared).IsEqualTo(0);
        await Assert.That(raw).IsSameReferenceAs(DependencyProperty.UnsetValue);
        GC.KeepAlive(expression);
    }

    /// <summary>Immutable sources are readable without acquiring a mutation-guarded dependency token.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlreadyFrozenSourceCanBeReadByNonvisualOneWay()
    {
        var source = new FrozenSource { Number = ChangedValue };
        source.Freeze();
        var target = new DependencyObject();
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        var initial = target.GetValue(ValueProperty);
        expression.UpdateTarget();
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(initial).IsEqualTo(ChangedValue);
        await Assert.That(source.IsFrozen).IsTrue();
    }

    /// <summary>Freezing an already observed source must not make clear, scalar replacement or rebind mutate it.</summary>
    /// <param name="retirement">Selects the retirement test case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task ActiveDependencyTokenRetiresAfterSourceFreeze(int retirement)
    {
        var source = new FrozenSource();
        var target = new DependencyObject();
        _ = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        source.Number = ChangedValue;
        var changed = target.GetValue(ValueProperty);
        source.Freeze();
        var next = new NotificationSource { Number = NewOwnerValue };
        var error = Capture(() =>
        {
            if (retirement == 0)
            {
                BindingOperations.ClearBinding(target, ValueProperty);
            }
            else if (retirement == 1)
            {
                target.SetValue(ValueProperty, NewOwnerValue);
            }
            else
            {
                _ = BindingOperations.SetBinding(target, ValueProperty, Define(next));
            }
        });
        var value = target.GetValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(changed).IsEqualTo(ChangedValue);
        await Assert.That(source.IsFrozen).IsTrue();
        await Assert.That(error).IsNull();
        await Assert.That(value).IsEqualTo(retirement == 0 ? 0 : NewOwnerValue);
    }

    /// <summary>Real content properties follow the explicit source across detached and reparented logical ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunTextRemainsExplicitAcrossReparenting()
    {
        var source = new NotificationSource();
        var run = new System.Windows.Documents.Run();
        _ = BindingOperations.SetBinding(run, System.Windows.Documents.Run.TextProperty, Define(source, nameof(NotificationSource.Text)));
        var first = new System.Windows.Documents.Span();
        var second = new System.Windows.Documents.Span();
        first.Inlines.Add(run);
        source.Text = "first";
        var parented = run.Text;
        _ = first.Inlines.Remove(run);
        second.Inlines.Add(run);
        source.Text = "second";
        var moved = run.Text;
        BindingOperations.ClearBinding(run, System.Windows.Documents.Run.TextProperty);
        await Assert.That(parented).IsEqualTo("first");
        await Assert.That(moved).IsEqualTo("second");
        await Assert.That(source.Removes).IsEqualTo(1);
    }

    /// <summary>Rejected modes/targets still cannot retire an installed live owner or read the rejected source.</summary>
    /// <param name="mode">Selects the mode test case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BindingMode.TwoWay)]
    [Arguments(BindingMode.OneWayToSource)]
    public async Task UnsupportedModesDoNotRetireLiveOwner(BindingMode mode)
    {
        var source = new NotificationSource();
        var rejected = new NotificationSource();
        var target = new DependencyObject();
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        var definition = Define(rejected);
        definition.Mode = mode;
        var error = Capture(() => BindingOperations.SetBinding(target, ValueProperty, definition));
        source.Number = ChangedValue;
        var value = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(error).IsTypeOf<NotSupportedException>();
        await Assert.That(value).IsEqualTo(ChangedValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(rejected.Reads).IsEqualTo(0);
        await Assert.That(rejected.Adds).IsEqualTo(0);
    }

    /// <summary>Default mode resolves to a live OneWay binding for nonvisual targets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultModeUsesOneWayForNonvisualTargets()
    {
        var source = new NotificationSource();
        var target = new DependencyObject();
        var definition = Define(source);
        definition.Mode = BindingMode.Default;
        var expression = BindingOperations.SetBinding(target, ValueProperty, definition);
        var initial = target.GetValue(ValueProperty);
        source.Number = ChangedValue;
        var changed = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(initial).IsEqualTo(InitialValue);
        await Assert.That(changed).IsEqualTo(ChangedValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(source.Adds).IsEqualTo(1);
        await Assert.That(source.Removes).IsEqualTo(1);
    }
}
