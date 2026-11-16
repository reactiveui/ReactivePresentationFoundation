// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks genuine automatic initialization and committed retained ownership.</summary>
[NotInParallel]
public sealed class FrameworkAutomaticInitializationTests
{
    /// <summary>The bounded dedicated-owner deadline.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The number of independent siblings in ordering scenarios.</summary>
    private const int PairCount = 2;

    /// <summary>The configured layout extent.</summary>
    private const double LayoutExtent = 19;

    /// <summary>The first actual callback label.</summary>
    private const string FirstLabel = "first";

    /// <summary>The second actual callback label.</summary>
    private const string SecondLabel = "second";

    /// <summary>The actual measurement callback label.</summary>
    private const string MeasureLabel = "measure";

    /// <summary>Observes logical initialization before visual collection attachment, as in native WPF.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task InsertCallbacksObserveLogicalThenVisualPhases()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var panel = new StackPanel();
            var child = new ParentProbe();
            var attached = false;
            var initialized = false;
            child.ParentChanged = current => attached = panel.Children.Contains(current) && ReferenceEquals(current.VisualParent, panel);
            child.Initialized += (_, _) => initialized = panel.Children.Count == 0 && ReferenceEquals(child.Parent, panel) && child.VisualParent is null && child.IsInitialized;
            _ = panel.Children.Add(child);
            return (Attached: attached, Initialized: initialized, ParentInitialized: panel.IsInitialized, Calls: child.ParentChangeCalls);
        });
        await Assert.That(result.Attached && result.Initialized).IsTrue();
        await Assert.That(result.ParentInitialized).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Retains the occupied visual slot after replacement clears the previous logical owner.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task ReplacementRejectsOccupiedSlotBeforeEitherCallback()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var panel = new StackPanel();
            var previous = new ParentProbe();
            _ = panel.Children.Add(previous);
            var next = new ParentProbe();
            var detachedCalls = 0;
            var initializedCalls = 0;
            previous.ParentChanged = _ =>
            {
                detachedCalls++;
                throw new InvalidOperationException("detached first");
            };
            next.Initialized += (_, _) =>
            {
                initializedCalls++;
                throw new InvalidOperationException("initialized second");
            };
            var actual = CaptureFailure(() => panel.Children[0] = next);
            return (Occupied: actual is ArgumentException, DetachedCalls: detachedCalls, InitializedCalls: initializedCalls,
                Phases: panel.Children.Count == 1 && ReferenceEquals(panel.Children[0], previous) &&
                ReferenceEquals(previous.VisualParent, panel) && previous.Parent is null && next.Parent is null &&
                next.VisualParent is null && !next.IsInitialized);
        });
        await Assert.That(result.Occupied && result.Phases).IsTrue();
        await Assert.That(result.DetachedCalls).IsEqualTo(0);
        await Assert.That(result.InitializedCalls).IsEqualTo(0);
    }

    /// <summary>Stops removal at a throwing visual callback before compacting the slot or clearing logical ownership.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task RemovalFailureRetainsSlotAndLogicalOwnership()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var panel = new StackPanel();
            var child = new ParentProbe();
            _ = panel.Children.Add(child);
            var expected = new InvalidOperationException("remove notification");
            var observed = false;
            child.ParentChanged = current =>
            {
                observed = current.VisualParent is null && !panel.Children.Contains(current) && panel.Children.Count == 1 &&
                    VisualTreeHelper.GetChildrenCount(panel) == 1 && ReferenceEquals(current.Parent, panel);
                throw expected;
            };
            var actual = CaptureFailure(() => panel.Children.RemoveAt(0));
            return (Original: ReferenceEquals(actual, expected), Observed: observed, Partial: panel.Children.Count == 1 && VisualTreeHelper.GetChildrenCount(panel) == 1 && panel.Children[0] is null &&
                child.VisualParent is null && ReferenceEquals(child.Parent, panel));
        });
        await Assert.That(result.Original && result.Observed && result.Partial).IsTrue();
    }

    /// <summary>Preserves the unfinished clear phases and rejects reattaching a still-owned sibling.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task ClearFailureRetainsUnvisitedSiblingAndRejectsReentry()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var panel = new StackPanel();
            var first = new ParentProbe();
            var second = new ParentProbe();
            _ = panel.Children.Add(first);
            _ = panel.Children.Add(second);
            var expected = new InvalidOperationException("clear first");
            var partialBeforeCallback = false;
            Exception? nestedFailure = null;
            first.ParentChanged = unusedCollectionNotification =>
            {
                partialBeforeCallback = panel.Children.Count == PairCount && VisualTreeHelper.GetChildrenCount(panel) == PairCount &&
                    first.VisualParent is null && ReferenceEquals(second.VisualParent, panel) && ReferenceEquals(second.Parent, panel);
                nestedFailure = CaptureFailure(() => panel.Children.Add(second));
                throw expected;
            };
            var actual = CaptureFailure(panel.Children.Clear);
            return (Original: ReferenceEquals(actual, expected), Partial: partialBeforeCallback, NestedRejected: nestedFailure is ArgumentException, Calls: second.ParentChangeCalls,
                Retained: panel.Children.Count == PairCount && VisualTreeHelper.GetChildrenCount(panel) == PairCount && panel.Children[0] is null &&
                ReferenceEquals(panel.Children[1], second) && ReferenceEquals(second.VisualParent, panel) &&
                ReferenceEquals(first.Parent, panel) && ReferenceEquals(second.Parent, panel));
        });
        await Assert.That(result.Original && result.Partial && result.NestedRejected && result.Retained).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Retains Initialized reparenting while the outer visual attachment rejects the newly owned child.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task InitializedReparentingRetainsNewOwnerAndRejectsOuterAttachment()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var first = new StackPanel();
            var second = new StackPanel();
            var child = new FrameworkElement();
            var calls = 0;
            child.Initialized += (_, _) =>
            {
                calls++;
                first.Children.Remove(child);
                _ = second.Children.Add(child);
            };
            var actual = CaptureFailure(() => first.Children.Add(child));
            return (Rejected: actual is ArgumentException, Calls: calls, Initialized: child.IsInitialized, Coherent: first.Children.Count == 0 && first.VisualChildren.Count == 0 &&
                second.Children.Count == 1 && second.VisualChildren.Count == 1 && ReferenceEquals(child.VisualParent, second));
        });
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.Rejected && result.Initialized && result.Coherent).IsTrue();
    }

    /// <summary>Records each validation phase, including logical changes before visual index validation.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task InvalidAttachmentPreservesNativePartialOwnership()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var first = new StackPanel();
            var second = new StackPanel();
            var firstChild = new FrameworkElement();
            var secondChild = new FrameworkElement();
            _ = first.Children.Add(firstChild);
            _ = second.Children.Add(secondChild);
            var insert = CaptureFailure(() => first.Children.Add(secondChild));
            var replace = CaptureFailure(() => first.Children[0] = secondChild);
            var cycle = CaptureFailure(() => first.Children.Add(first));
            var fresh = new FrameworkElement();
            var invalidIndex = CaptureFailure(() => first.Children.Insert(PairCount, fresh));
            return (Rejected: insert is InvalidOperationException && replace is ArgumentException && cycle is InvalidOperationException &&
                invalidIndex is ArgumentOutOfRangeException, Coherent: first.Children.Count == 1 && second.Children.Count == 1 &&
                ReferenceEquals(first.Children[0], firstChild) && firstChild.Parent is null && ReferenceEquals(firstChild.VisualParent, first) &&
                ReferenceEquals(secondChild.VisualParent, second) && ReferenceEquals(secondChild.Parent, second) && first.Parent is null &&
                ReferenceEquals(fresh.Parent, first) && fresh.IsInitialized && fresh.VisualParent is null);
        });
        await Assert.That(result.Rejected && result.Coherent).IsTrue();
    }

    /// <summary>Rejects foreign collection mutation before a no-op replacement, clear or removal can change ownership.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task ForeignCollectionOperationsCannotChangeOwnerState()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var panel = new StackPanel();
            var child = new FrameworkElement();
            _ = panel.Children.Add(child);
            var children = panel.Children;
            var rejected = new List<bool>();
            var foreign = new Thread(() =>
            {
                foreach (var action in new Action[] { () => children[0] = child, children.Clear, () => children.RemoveAt(0), () => _ = panel.Children })
                {
                    rejected.Add(CaptureFailure(action) is InvalidOperationException);
                }
            });
            foreign.Start();
            if (!foreign.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
            {
                throw new TimeoutException("Foreign collection operations did not complete.");
            }

            return (Rejected: AllRejected(rejected), Coherent: panel.Children.Count == 1 && panel.VisualChildren.Count == 1 &&
                ReferenceEquals(panel.Children[0], child) && ReferenceEquals(child.VisualParent, panel));
        });
        await Assert.That(result.Rejected && result.Coherent).IsTrue();
    }

    /// <summary>Initializes raw retained descendants before their root and before actual layout callbacks.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task LayoutCompletesExistingChildrenBeforeTheirRoot()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var order = new List<string>();
            var root = new RetainedRoot(order);
            var first = new FrameworkElement();
            var second = new FrameworkElement();
            first.Initialized += (_, _) => order.Add(FirstLabel);
            second.Initialized += (_, _) => order.Add(SecondLabel);
            root.AttachRaw(first);
            root.AttachRaw(second);
            root.Initialized += (_, _) => order.Add(first.IsInitialized && second.IsInitialized ? "root" : "root early");
            root.BeginInit();
            root.EndInit();
            root.Measure(new(LayoutExtent, LayoutExtent));
            root.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            root.Measure(new(LayoutExtent, LayoutExtent));
            return order.ToArray();
        });
        await Assert.That(result).IsEquivalentTo([FirstLabel, SecondLabel, "root", MeasureLabel, "arrange"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Preserves initialization for collapsed roots whose base layout skips MeasureCore and ArrangeCore.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task CollapsedLayoutStillInitializesOnce()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var element = new FrameworkElement { Visibility = Visibility.Collapsed };
            var calls = 0;
            element.Initialized += (_, _) => calls++;
            element.BeginInit();
            element.EndInit();
            element.Measure(new(LayoutExtent, LayoutExtent));
            element.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
            return (Initialized: element.IsInitialized, Calls: calls, Empty: element.DesiredSize.Equals(default(Size)));
        });
        await Assert.That(result.Initialized && result.Empty).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Attempts independent snapshot nodes after callback failures and leaves all attempted states committed.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task ChildFirstCompletionPreservesFirstErrorWithoutReplayingEvents()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var order = new List<string>();
            var root = new RetainedRoot(order);
            var first = new FrameworkElement();
            var second = new FrameworkElement();
            var expected = new InvalidOperationException("first child initialized");
            var secondExpected = new InvalidOperationException("second child initialized");
            first.Initialized += (_, _) =>
            {
                order.Add(FirstLabel);
                throw expected;
            };
            second.Initialized += (_, _) =>
            {
                order.Add(SecondLabel);
                throw secondExpected;
            };
            root.Initialized += (_, _) => order.Add("root");
            var actual = CaptureFailure(() => root.AttachRaw(first));
            var secondActual = CaptureFailure(() => root.AttachRaw(second));
            root.BeginInit();
            root.EndInit();
            var committed = first.IsInitialized && second.IsInitialized && root.IsInitialized;
            root.Measure(new(LayoutExtent, LayoutExtent));
            root.Measure(new(LayoutExtent, LayoutExtent));
            return (Original: ReferenceEquals(actual, expected) && ReferenceEquals(secondActual, secondExpected), Committed: committed, Order: order.ToArray());
        });
        await Assert.That(result.Original && result.Committed).IsTrue();
        await Assert.That(result.Order).IsEquivalentTo([FirstLabel, SecondLabel, "root", MeasureLabel], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Honors an explicit open batch through ordinary attachment and measurement.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task OpenBatchDefersItsOwnAutomaticCompletion()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var panel = new StackPanel();
            var child = new FrameworkElement();
            var calls = 0;
            child.Initialized += (_, _) => calls++;
            child.BeginInit();
            _ = panel.Children.Add(child);
            panel.Measure(new(LayoutExtent, LayoutExtent));
            var deferred = !child.IsInitialized && calls == 0;
            child.EndInit();
            return (Deferred: deferred, Initialized: child.IsInitialized, Calls: calls);
        });
        await Assert.That(result.Deferred && result.Initialized).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Publishes Border's replacement field and visual ownership before a callback can replace it again.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task BorderInitializationCanReplaceItsCommittedChild()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var border = new Border();
            var first = new FrameworkElement();
            var second = new FrameworkElement();
            var sawCommit = false;
            first.Initialized += (_, _) =>
            {
                sawCommit = ReferenceEquals(border.Child, first) && ReferenceEquals(first.VisualParent, border);
                border.Child = second;
            };
            border.Child = first;
            return (Observed: sawCommit, Coherent: ReferenceEquals(border.Child, second) && ReferenceEquals(second.VisualParent, border) &&
                first.VisualParent is null && border.VisualChildren.Count == 1, Initialized: first.IsInitialized && second.IsInitialized);
        });
        await Assert.That(result.Observed && result.Coherent && result.Initialized).IsTrue();
    }

    /// <summary>Retains reentrant Content assignment rather than overwriting its owner fields after Initialized.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task ContentInitializationCanReplaceItsCommittedVisual()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var control = new ContentControl { OverridesDefaultStyle = true };
            var first = new FrameworkElement();
            var second = new FrameworkElement();
            var sawCommit = false;
            first.Initialized += (_, _) =>
            {
                sawCommit = ReferenceEquals(control.Content, first) && ReferenceEquals(first.Parent, control);
                control.Content = second;
            };
            control.Content = first;
            control.Measure(new(LayoutExtent, LayoutExtent));
            return (Observed: sawCommit, Coherent: ReferenceEquals(control.Content, second) && ReferenceEquals(second.VisualParent, control) &&
                first.VisualParent is null && control.VisualChildren.Count == 1 && ReferenceEquals(second.Parent, control) &&
                first.Parent is null, Initialized: first.IsInitialized && second.IsInitialized);
        });
        await Assert.That(result.Observed && result.Coherent && result.Initialized).IsTrue();
    }

    /// <summary>Stops at logical initialization failure before the later visual parent callback can run.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task InitializationErrorPreventsLaterParentNotification()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var panel = new StackPanel();
            var child = new ParentProbe();
            var expected = new InvalidOperationException("parent change first");
            child.ParentChanged = _ => throw expected;
            var initializationFailure = new InvalidOperationException("initialized first");
            child.Initialized += (_, _) => throw initializationFailure;
            var actual = CaptureFailure(() => panel.Children.Add(child));
            return (Original: ReferenceEquals(actual, initializationFailure), Initialized: child.IsInitialized,
                Coherent: panel.Children.Count == 0 && panel.VisualChildren.Count == 0 && child.VisualParent is null &&
                ReferenceEquals(child.Parent, panel), ParentCalls: child.ParentChangeCalls);
        });
        await Assert.That(result.Original && result.Initialized && result.Coherent).IsTrue();
        await Assert.That(result.ParentCalls).IsEqualTo(0);
    }

    /// <summary>Completes logical initialization before removal and initializes a later visual-only descendant once.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task ParentCallbackRemovalRetainsEarlierInitializationAndInitializesLaterVisual()
    {
        var result = await OnOwnerAsync(static () =>
        {
            var panel = new StackPanel();
            var lateDescendant = new FrameworkElement();
            var initialized = 0;
            var initializedAfterRemoval = 0;
            var initializedBeforeVisualAttachment = false;
            var child = new ParentProbe
            {
                ParentChanged = current =>
                {
                    if (current.VisualParent is null)
                    {
                        return;
                    }

                    panel.Children.Remove(current);
                    initializedAfterRemoval = initialized;

                    // A later raw visual attachment has its own initialization boundary.
                    current.AttachRaw(lateDescendant);
                },
            };
            child.Initialized += (_, _) =>
            {
                initialized++;
                initializedBeforeVisualAttachment = ReferenceEquals(child.Parent, panel) && child.VisualParent is null && panel.Children.Count == 0;
            };
            _ = panel.Children.Add(child);
            return (NoStaleInitialization: initializedBeforeVisualAttachment && initializedAfterRemoval == 1 && initialized == initializedAfterRemoval &&
                lateDescendant.IsInitialized && ReferenceEquals(lateDescendant.VisualParent, child),
                Empty: panel.Children.Count == 0 && panel.VisualChildren.Count == 0 && child.Parent is null && child.VisualParent is null);
        });
        await Assert.That(result.NoStaleInitialization && result.Empty).IsTrue();
    }

    /// <summary>Uses genuine Show and lifetime dispatch while recording the real host seam's ownership.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task ShowInitializesBeforeHostAndLoadedAndPreservesDeferredUnload()
    {
        var result = await WithHostAsync(static factory =>
        {
            var window = new Window();
            var child = new FrameworkElement();
            var order = new List<string>();
            child.Initialized += (_, _) => order.Add("child initialized");
            window.Initialized += (_, _) => order.Add(factory.Created == 0 ? "window initialized" : "window late");
            window.Loaded += (_, _) => order.Add("window loaded");
            child.Loaded += (_, _) => order.Add("child loaded");
            window.Content = child;
            try
            {
                window.Show();
            }
            finally
            {
                window.Close();
            }

            var deferred = window.IsLoaded && child.IsLoaded;
            window.Dispatcher.Pump();
            return (Order: order.ToArray(), Deferred: deferred, Unloaded: !window.IsLoaded && !child.IsLoaded, factory.Host.Disposals);
        });
        await Assert.That(result.Order).IsEquivalentTo(
            ["window initialized", "child initialized", "window loaded", "child loaded"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(result.Deferred && result.Unloaded).IsTrue();
        await Assert.That(result.Disposals).IsEqualTo(1);
    }

    /// <summary>Completes Show normally and releases the acquired host when Initialized closes the Window, matching WPF.</summary>
    /// <returns>The owner-captured assertions.</returns>
    [Test]
    public async Task ReentrantCloseDuringShowInitializationReleasesHost()
    {
        var result = await WithHostAsync(static factory =>
        {
            var window = new Window();
            window.Initialized += (_, _) => window.Close();
            var actual = CaptureFailure(window.Show);
            return (Completed: actual is null, Initialized: window.IsInitialized, factory.Created,
                factory.Host.Disposals, Hidden: !window.IsVisible);
        });
        await Assert.That(result.Completed && result.Initialized && result.Hidden).IsTrue();
        await Assert.That(result.Created).IsEqualTo(1);
        await Assert.That(result.Disposals).IsEqualTo(1);
    }

    /// <summary>Retains a replacement chosen by a genuine template initialization callback before its outer factory returns.</summary>
    /// <param name="throwAfterReplacement">Whether the actual factory subsequently fails with its original exception.</param>
    /// <returns>The owner-captured public tree and exception assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TemplateFactoryReentryRetainsReplacementAndOriginalError(bool throwAfterReplacement)
    {
        var result = await OnOwnerAsync(() =>
        {
            var control = new ContentControl { OverridesDefaultStyle = true };
            var first = new FrameworkElement();
            var second = new FrameworkElement();
            var expected = new InvalidOperationException("original template factory failure after replacement");
            first.Initialized += (_, _) =>
            {
                control.ContentTemplate = null;
                control.Content = second;
            };
            control.ContentTemplate = new DataTemplate
            {
                Factory = _ =>
                {
                    first.BeginInit();
                    first.EndInit();
                    if (throwAfterReplacement)
                    {
                        throw expected;
                    }

                    return first;
                },
            };
            control.Content = "template item";
            var actual = CaptureFailure(() => control.Measure(new(LayoutExtent, LayoutExtent)));
            var coherent = ReferenceEquals(control.Content, second) && ReferenceEquals(second.VisualParent, control) &&
                first.VisualParent is null && control.VisualChildren.Count == 1;
            var failure = throwAfterReplacement ? ReferenceEquals(actual, expected) : actual is null;
            return (Coherent: coherent, Failure: failure, Initialized: first.IsInitialized && second.IsInitialized);
        });
        await Assert.That(result.Coherent && result.Failure && result.Initialized).IsTrue();
    }

    /// <summary>Checks each independently recorded rejection with the original first-false semantics.</summary>
    /// <param name="rejected">The immutable-after-join foreign observations.</param>
    /// <returns>Whether every actual operation rejected ownership.</returns>
    private static bool AllRejected(List<bool> rejected)
    {
        foreach (var value in rejected)
        {
            if (!value)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Captures the original operation failure rather than an assertion replacement.</summary>
    /// <param name="action">The actual operation.</param>
    /// <returns>The exact failure or null.</returns>
    private static Exception? CaptureFailure(Action action)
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

    /// <summary>Runs genuine owner-thread operations and preserves their first failure through dispatcher retirement.</summary>
    /// <typeparam name="T">The immutable observation type.</typeparam>
    /// <param name="observe">The actual owner-thread operations.</param>
    /// <returns>The immutable observation.</returns>
    private static async Task<T> OnOwnerAsync<T>(Func<T> observe)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            ExceptionDispatchInfo? failure = null;
            T? result = default;
            try
            {
                result = observe();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                try
                {
                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                }
                catch (Exception exception)
                {
                    failure ??= ExceptionDispatchInfo.Capture(exception);
                }

                if (failure is null)
                {
                    completion.SetResult(result!);
                }
                else
                {
                    completion.SetException(failure.SourceException);
                }
            }
        }) { IsBackground = true };
        thread.Start();
        return await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
    }

    /// <summary>Isolates real Window ownership through its existing host seam without claiming a native execution.</summary>
    /// <typeparam name="T">The immutable observation type.</typeparam>
    /// <param name="observe">The genuine Window scenario.</param>
    /// <returns>The immutable observation.</returns>
    private static async Task<T> WithHostAsync<T>(Func<RetainedHostFactory, T> observe)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previousApplication = current.GetValue(null);
        using var host = new RetainedHost();
        var factory = new RetainedHostFactory(host);
        current.SetValue(null, null);
        PresentationRuntime.HostFactory = factory;
        try
        {
            return await OnOwnerAsync(() => observe(factory));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            current.SetValue(null, previousApplication);
        }
    }

    /// <summary>Observes actual protected parent notifications without manufacturing events.</summary>
    private sealed class ParentProbe : FrameworkElement
    {
        /// <summary>Gets or sets the actual callback observation.</summary>
        internal Action<ParentProbe>? ParentChanged { get; set; }

        /// <summary>Gets the actual parent-change hook count.</summary>
        internal int ParentChangeCalls { get; private set; }

        /// <summary>Retains a descendant without an automatic initialization boundary.</summary>
        /// <param name="child">The fresh retained descendant.</param>
        internal void AttachRaw(Visual child) => AddVisualChild(child);

        /// <inheritdoc/>
        protected override void OnVisualParentChanged()
        {
            base.OnVisualParentChanged();
            ParentChangeCalls++;
            ParentChanged?.Invoke(this);
        }
    }

    /// <summary>Uses the existing low-level Visual attachment to exercise layout's automatic fallback.</summary>
    /// <param name="order">The actual callback order.</param>
    private sealed class RetainedRoot(List<string> order) : FrameworkElement
    {
        /// <summary>Attaches a genuine retained child through the existing protected Visual operation.</summary>
        /// <param name="child">The actual child.</param>
        internal void AttachRaw(Visual child) => AttachVisual(child);

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            order.Add(MeasureLabel);
            return new(LayoutExtent, LayoutExtent);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            order.Add("arrange");
            return finalSize;
        }
    }

    /// <summary>Creates the real Window-owned host through its supported managed seam.</summary>
    /// <param name="host">The fixture caller-owned host borrowed by this factory.</param>
    private sealed class RetainedHostFactory(RetainedHost host) : IPresentationHostFactory
    {
        /// <summary>Gets the actual created host.</summary>
        internal RetainedHost Host { get; } = host;

        /// <summary>Gets the actual creation count.</summary>
        internal int Created { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            Created++;
            return Host;
        }
    }

    /// <summary>Records actual ownership and disposal, without representing an operating-system positive control.</summary>
    private sealed class RetainedHost : IWindowHost
    {
        /// <summary>Tracks actual one-time retirement shared by Window and fixture caller cleanup.</summary>
        private bool _disposed;

        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <summary>Gets the actual disposal count.</summary>
        internal int Disposals { get; private set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Disposals++;
            IsOpen = false;
        }
    }
}
