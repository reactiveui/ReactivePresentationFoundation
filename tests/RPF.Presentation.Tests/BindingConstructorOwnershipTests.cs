// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises public binding construction against genuine throwing producer accessors.</summary>
[NotInParallel]
public sealed class BindingConstructorOwnershipTests
{
    /// <summary>The valid transferred opacity.</summary>
    private const double BoundOpacity = 0.5;

    /// <summary>A failing registration releases every attempted segment and permits target collection.</summary>
    /// <param name="style">Whether the binding is a style data condition.</param>
    /// <param name="nested">Whether an earlier source segment was already registered.</param>
    /// <param name="throwOnRemove">Whether real removal also throws after releasing the handler.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task FailedRegistrationReleasesSourcesAndTarget(bool style, bool nested, bool throwOnRemove)
    {
        var leaf = new Producer { ThrowOnAdd = true, ThrowOnRemove = throwOnRemove };
        var source = nested ? new Producer { Child = leaf, ThrowOnRemove = throwOnRemove } : leaf;
        var observation = ConstructFailure(source, style, nested);
        CollectTargets();
        var alive = observation.Target.IsAlive;
        var rootSubscriptions = source.Subscribers;
        var leafSubscriptions = leaf.Subscribers;
        var later = Capture(source.Raise);
        await Assert.That(observation.Failure).IsSameReferenceAs(leaf.SetupFailure);
        await Assert.That(observation.Installed).IsFalse();
        await Assert.That(rootSubscriptions).IsEqualTo(0);
        await Assert.That(leafSubscriptions).IsEqualTo(0);
        await Assert.That(alive).IsFalse();
        await Assert.That(later).IsNull();
        await Assert.That(leaf.Removes).IsEqualTo(1);
        GC.KeepAlive(source);
    }

    /// <summary>Normal retirement also attempts later segments and preserves the first removal error.</summary>
    /// <param name="throwOnLeafRemove">Whether the later producer also throws after removal.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingRemovalStillReleasesLaterSegments(bool throwOnLeafRemove)
    {
        var leaf = new Producer();
        var source = new Producer { Child = leaf };
        var target = new Control();
        _ = BindingOperations.SetBinding(target, UIElement.OpacityProperty, new Binding("Child.Number") { Source = source });
        var transferred = target.Opacity;
        source.ThrowOnRemove = true;
        leaf.ThrowOnRemove = throwOnLeafRemove;
        var failure = Capture(() => BindingOperations.ClearBinding(target, UIElement.OpacityProperty));
        var installed = BindingOperations.GetBindingExpression(target, UIElement.OpacityProperty);
        var later = Capture(source.Raise);
        await Assert.That(transferred).IsEqualTo(BoundOpacity);
        await Assert.That(failure).IsSameReferenceAs(source.CleanupFailure);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(leaf.Subscribers).IsEqualTo(0);
        await Assert.That(source.Removes).IsEqualTo(1);
        await Assert.That(leaf.Removes).IsEqualTo(1);
        await Assert.That(installed).IsNull();
        await Assert.That(later).IsNull();
    }

    /// <summary>Creates and publicly retires a failed target outside the collection caller's stack frame.</summary>
    /// <param name="source">The genuine notification producer.</param>
    /// <param name="style">Whether to construct a real style data trigger.</param>
    /// <param name="nested">Whether to observe a two-segment source path.</param>
    /// <returns>The weak target identity, original public error and public installed state.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (WeakReference Target, Exception? Failure, bool Installed) ConstructFailure(Producer source, bool style, bool nested)
    {
        var target = new Control();
        Exception? failure;
        if (style)
        {
            var definition = new Style(typeof(Control));
            var trigger = new DataTrigger { Binding = new Binding(nested ? "Child.Flag" : "Flag") { Source = source }, Value = true };
            trigger.Setters.Add(new Setter(UIElement.OpacityProperty, BoundOpacity));
            definition.Triggers.Add(trigger);
            failure = Capture(() => target.Style = definition);
            target.Style = null;
        }
        else
        {
            failure = Capture(() => BindingOperations.SetBinding(target, UIElement.OpacityProperty, new Binding(nested ? "Child.Number" : "Number") { Source = source }));
            BindingOperations.ClearBinding(target, UIElement.OpacityProperty);
        }

        var installed = BindingOperations.GetBindingExpression(target, UIElement.OpacityProperty) is not null;
        return (new(target), failure, installed);
    }

    /// <summary>Captures an exception from the real public operation.</summary>
    /// <param name="action">The actual operation.</param>
    /// <returns>The original exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Performs bounded full collection after the target creation stack has returned.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Bounded collection verifies failed subscription construction releases an otherwise unreachable target.")]
    private static void CollectTargets()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Implements real event registration/removal, including failures after changing the handler list.</summary>
    private sealed class Producer : INotifyPropertyChanged
    {
        /// <summary>Stores genuinely registered producer handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _handlers += value;
                if (!ThrowOnAdd)
                {
                    return;
                }

                throw SetupFailure;
            }

            remove
            {
                _handlers -= value;
                Removes++;
                if (!ThrowOnRemove)
                {
                    return;
                }

                throw CleanupFailure;
            }
        }

        /// <summary>Gets the exact original registration failure.</summary>
        public InvalidOperationException SetupFailure { get; } = new("original producer registration failure");

        /// <summary>Gets the exact original removal failure.</summary>
        public InvalidOperationException CleanupFailure { get; } = new("original producer removal failure");

        /// <summary>Gets the next genuine path owner.</summary>
        public Producer? Child { get; init; }

        /// <summary>Gets whether registration fails after storing its handler.</summary>
        public bool ThrowOnAdd { get; init; }

        /// <summary>Gets or sets whether removal fails after releasing its handler.</summary>
        public bool ThrowOnRemove { get; set; }

        /// <summary>Gets the actual number of retained event handlers.</summary>
        public int Subscribers => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Gets the number of real removal attempts.</summary>
        public int Removes { get; private set; }

        /// <summary>Gets the valid style data condition.</summary>
        public bool Flag => true;

        /// <summary>Gets the valid binding value.</summary>
        public double Number => BoundOpacity;

        /// <summary>Delivers a genuine producer notification to its current handler list.</summary>
        public void Raise() => _handlers?.Invoke(this, new(null));
    }
}
