// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks lifecycle ordering observed with native .NET 10 WPF on Windows.</summary>
/// <remarks>Native reference: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/events/object-lifetime-events.</remarks>
[NotInParallel]
public sealed class FrameworkElementLifecycleTests
{
    /// <summary>The panel name.</summary>
    private const string PanelName = "panel";

    /// <summary>The window name.</summary>
    private const string WindowName = "window";

    /// <summary>The branch unload marker.</summary>
    private const string BranchUnloaded = "branch unloaded";

    /// <summary>The leaf unload marker.</summary>
    private const string LeafUnloaded = "leaf unloaded";

    /// <summary>The completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Shows the complete subtree before independent parent-first loaded callbacks.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ShowPublishesLoadedStateBeforeParentFirstDirectEvents()
    {
        var log = new List<string>();
        var leaf = new Button { Name = "leaf" };
        var panel = new StackPanel { Name = PanelName };
        _ = panel.Children.Add(leaf);
        var window = new Window { Name = WindowName, Content = panel };
        var states = new List<bool>();
        var sources = new List<bool>();
        foreach (var element in new FrameworkElement[] { window, panel, leaf })
        {
            element.Loaded += (_, args) =>
            {
                log.Add(element.Name);
                states.Add(window.IsLoaded && panel.IsLoaded && leaf.IsLoaded);
                sources.Add(ReferenceEquals(args.Source, element));
                args.Handled = true;
            };
        }

        var initiallyLoaded = window.IsLoaded || panel.IsLoaded || leaf.IsLoaded;
        WithHosts(() =>
        {
            window.Show();
            window.Show();
            window.Close();
            window.Dispatcher.Pump();
        });
        await Assert.That(initiallyLoaded).IsFalse();
        await Assert.That(log).IsEquivalentTo([WindowName, PanelName, "leaf"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(states).DoesNotContain(false);
        await Assert.That(sources).DoesNotContain(false);
        await Assert.That(FrameworkElement.LoadedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Direct);
        await Assert.That(typeof(FrameworkElement).GetEvent(nameof(FrameworkElement.Loaded))?.EventHandlerType).IsEqualTo(typeof(RoutedEventHandler));
        await Assert.That(typeof(FrameworkElement).GetEvent(nameof(FrameworkElement.Unloaded))?.EventHandlerType).IsEqualTo(typeof(RoutedEventHandler));
    }

    /// <summary>Defers unload until after Closed and updates the entire subtree before its callbacks.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CloseDefersParentFirstUnloadedUntilAfterClosed()
    {
        var leaf = new Button { Name = "leaf" };
        var panel = new StackPanel { Name = PanelName };
        _ = panel.Children.Add(leaf);
        var window = new Window { Name = WindowName, Content = panel };
        var log = new List<string>();
        var unloadedStates = new List<bool>();
        foreach (var element in new FrameworkElement[] { window, panel, leaf })
        {
            element.Unloaded += (_, args) =>
            {
                log.Add(element.Name);
                unloadedStates.Add(!window.IsLoaded && !panel.IsLoaded && !leaf.IsLoaded);
                args.Handled = true;
            };
        }

        var closedState = false;
        var afterCloseState = false;
        window.Closed += (_, _) =>
        {
            closedState = window.IsLoaded;
            log.Add("Closed");
        };
        WithHosts(() =>
        {
            window.Show();
            window.Close();
            afterCloseState = window.IsLoaded;
            window.Dispatcher.Pump();
            window.Close();
        });
        await Assert.That(closedState).IsTrue();
        await Assert.That(afterCloseState).IsTrue();
        await Assert.That(log).IsEquivalentTo(["Closed", WindowName, PanelName, "leaf"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(unloadedStates).DoesNotContain(false);
        await Assert.That(FrameworkElement.UnloadedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Direct);
    }

    /// <summary>Preserves the loaded snapshot when its root closes inside Loaded.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CloseInsideLoadedCompletesChildLoadedBeforeDeferredUnloaded()
    {
        var child = new Button();
        var window = new Window { Content = child };
        var log = new List<string>();
        window.Loaded += (_, _) =>
        {
            log.Add("window loaded");
            window.Close();
        };
        child.Loaded += (_, _) => log.Add("child loaded");
        window.Closed += (_, _) => log.Add("closed");
        window.Unloaded += (_, _) => log.Add("window unloaded");
        child.Unloaded += (_, _) => log.Add("child unloaded");
        WithHosts(() =>
        {
            window.Show();
            window.Dispatcher.Pump();
        });
        await Assert.That(log).IsEquivalentTo(["window loaded", "closed", "child loaded", "window unloaded", "child unloaded"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(window.IsLoaded).IsFalse();
        await Assert.That(child.IsLoaded).IsFalse();
    }

    /// <summary>Allows Loaded handlers to assign the shown window as an owner.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LoadedCanShowOwnedWindowAfterHostShow()
    {
        var owner = new Window();
        var auxiliary = new Window();
        var hostShown = false;
        var loadedObservedHost = false;
        WithHosts(
            () =>
        {
            owner.Loaded += (_, _) =>
            {
                loadedObservedHost = hostShown;
                auxiliary.Owner = owner;
                auxiliary.Show();
            };
            owner.Show();
            owner.Close();
            owner.Dispatcher.Pump();
        },
            () => hostShown = true);
        await Assert.That(loadedObservedHost).IsTrue();
        await Assert.That(auxiliary.IsVisible).IsFalse();
        await Assert.That(auxiliary.IsLoaded).IsFalse();
    }

    /// <summary>Rejects an unshown owner and preserves a canceled close's loaded state.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnshownOwnerAndCanceledClosePreserveLifecycle()
    {
        var window = new Window();
        var child = new Window();
        await Assert.That(() => child.Owner = window).Throws<InvalidOperationException>();
        var unloaded = false;
        var loadedAfterCancellation = false;
        window.Unloaded += (_, _) => unloaded = true;
        WithHosts(() =>
        {
            window.Show();
            window.Closing += CancelClose;
            window.Close();
            window.Dispatcher.Pump();
            loadedAfterCancellation = window.IsLoaded && window.IsVisible && !unloaded;
            window.Closing -= CancelClose;
            window.Close();
            window.Dispatcher.Pump();
        });
        await Assert.That(loadedAfterCancellation).IsTrue();
    }

    /// <summary>Unloads detached subtrees and reloads them after attachment to another loaded parent.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DynamicReparentPublishesDeferredUnloadThenLoad()
    {
        var branch = new StackPanel();
        var leaf = new Button();
        _ = branch.Children.Add(leaf);
        var left = new StackPanel();
        var right = new StackPanel();
        var root = new StackPanel();
        _ = root.Children.Add(left);
        _ = root.Children.Add(right);
        _ = left.Children.Add(branch);
        var window = new Window { Content = root };
        var log = new List<string>();
        branch.Loaded += (_, _) => log.Add("branch loaded");
        leaf.Loaded += (_, _) => log.Add("leaf loaded");
        branch.Unloaded += (_, _) => log.Add(BranchUnloaded);
        leaf.Unloaded += (_, _) => log.Add(LeafUnloaded);
        var beforePump = false;
        var detachedState = true;
        WithHosts(() =>
        {
            window.Show();
            log.Clear();
            left.Children.Remove(branch);
            _ = right.Children.Add(branch);
            beforePump = branch.IsLoaded && leaf.IsLoaded && log.Count == 0;
            window.Dispatcher.Pump();
            right.Children.Remove(branch);
            window.Dispatcher.Pump();
            detachedState = branch.IsLoaded || leaf.IsLoaded;
            window.Close();
            window.Dispatcher.Pump();
        });
        await Assert.That(beforePump).IsTrue();
        await Assert.That(detachedState).IsFalse();
        await Assert.That(log).IsEquivalentTo(
            [BranchUnloaded, LeafUnloaded, "branch loaded", "leaf loaded", BranchUnloaded, LeafUnloaded],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Reconciles loaded state when a transparent visual ancestor disconnects an existing framework child.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TransparentVisualAncestorRemovalUnloadsItsFrameworkDescendant()
    {
        const int expectedLoadCount = 2;
        var owner = new LifecycleVisualOwner();
        var bridge = new LifecycleVisualBridge();
        var child = new Button();
        bridge.Attach(child);
        owner.Attach(bridge);
        var window = new Window { Content = owner };
        var loads = 0;
        var unloads = 0;
        var attached = false;
        var detached = false;
        var reattached = false;
        child.Loaded += (_, _) => loads++;
        child.Unloaded += (_, _) => unloads++;
        WithHosts(() =>
        {
            window.Show();
            attached = child.IsLoaded;
            owner.Detach(bridge);
            window.Dispatcher.Pump();
            detached = !child.IsLoaded && ReferenceEquals(child.VisualParent, bridge) && bridge.VisualParent is null && unloads == 1;
            owner.Attach(bridge);
            window.Dispatcher.Pump();
            reattached = child.IsLoaded && loads == expectedLoadCount;
            window.Close();
            window.Dispatcher.Pump();
        });
        await Assert.That(attached && detached && reattached).IsTrue();
    }

    /// <summary>Cancels an unload when the subtree returns to the same parent before dispatch.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SameParentReattachmentCancelsPendingUnload()
    {
        var child = new Button();
        var root = new StackPanel();
        _ = root.Children.Add(child);
        var window = new Window { Content = root };
        var unloads = 0;
        var beforeCloseUnloads = 0;
        child.Unloaded += (_, _) => unloads++;
        WithHosts(() =>
        {
            window.Show();
            root.Children.Remove(child);
            _ = root.Children.Add(child);
            window.Dispatcher.Pump();
            beforeCloseUnloads = unloads;
            window.Close();
            window.Dispatcher.Pump();
        });
        await Assert.That(beforeCloseUnloads).IsEqualTo(0);
    }

    /// <summary>Coalesces sibling attachment loads through one connected-root layout pass.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QueuedSiblingAttachmentsShareConnectedRootLayout()
    {
        var root = new StackPanel();
        var window = new CountingWindow { Content = root };
        var first = new Button();
        var second = new Button();
        var layoutPasses = 0;
        var bothLoaded = false;
        WithHosts(() =>
        {
            window.Show();
            window.ResetLayoutPasses();
            _ = root.Children.Add(first);
            _ = root.Children.Add(second);
            window.Dispatcher.Pump();
            layoutPasses = window.LayoutPasses;
            bothLoaded = first.IsLoaded && second.IsLoaded;
            window.Close();
            window.Dispatcher.Pump();
        });
        await Assert.That(layoutPasses).IsEqualTo(1);
        await Assert.That(bothLoaded).IsTrue();
    }

    /// <summary>Does not load a new child when it detaches or its source closes before queued layout.</summary>
    /// <param name="detach">Whether the child detaches before closing the window.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PendingAttachmentDoesNotLoadAfterPresentationDisappears(bool detach)
    {
        var root = new StackPanel();
        var child = new Button();
        var window = new Window { Content = root };
        var loaded = false;
        child.Loaded += (_, _) => loaded = true;
        WithHosts(() =>
        {
            window.Show();
            _ = root.Children.Add(child);
            if (detach)
            {
                root.Children.Remove(child);
            }

            window.Close();
            window.Dispatcher.Pump();
        });
        await Assert.That(loaded).IsFalse();
        await Assert.That(child.IsLoaded).IsFalse();
    }

    /// <summary>Executes the final unload queue when last-window shutdown stops the application loop.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LastWindowClosePublishesUnloadedBeforeRunReturns()
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var currentField = typeof(Application).GetField("_current", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application field was not found.");
        var previous = currentField.GetValue(null);
        var previousFactory = RPF.Presentation.PresentationRuntime.HostFactory;
        var thread = new Thread(() =>
        {
            try
            {
                var window = new Window();
                var unloaded = false;
                window.Unloaded += (_, _) => unloaded = true;
                var application = new Application();
                RPF.Presentation.PresentationRuntime.HostFactory = new LifecycleHostFactory(null, window.Close);
                _ = application.Run(window);
                completion.SetResult(unloaded && !window.IsLoaded);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            await Assert.That(await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds))).IsTrue();
        }
        finally
        {
            RPF.Presentation.PresentationRuntime.HostFactory = previousFactory;
            currentField.SetValue(null, previous);
        }
    }

    /// <summary>Routes deferred lifetime failures while observing the framework-owned operation task.</summary>
    /// <param name="load">Whether the queued transition loads instead of unloading.</param>
    /// <param name="handled">Whether the dispatcher handles the failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DeferredLifetimeFailureIsRoutedWithoutAnUnobservedTask(bool load, bool handled)
    {
        var expected = new InvalidOperationException("deferred lifetime failure");
        var result = RunFailingDeferredLifetime(load, handled, expected);
        var observed = TaskFailureObservation.IsObserved(result.Task);
        var failure = result.Task.Exception?.InnerException;
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(observed).IsTrue();
        await Assert.That(result.Routed).IsEqualTo(1);
        await Assert.That(result.Propagated).IsSameReferenceAs(handled ? null : expected);
        await Assert.That(result.RouteCompleted).IsTrue();
    }

    /// <summary>Runs a failed queued transition without consuming its task.</summary>
    /// <param name="load">Whether the transition loads the branch.</param>
    /// <param name="handled">Whether the dispatcher handles the failure.</param>
    /// <param name="expected">The exception raised by the branch handler.</param>
    /// <returns>The task, routing count, propagation and committed route state.</returns>
    private static (Task Task, int Routed, Exception? Propagated, bool RouteCompleted) RunFailingDeferredLifetime(bool load, bool handled, Exception expected)
    {
        var leaf = new Button();
        var branch = new StackPanel();
        _ = branch.Children.Add(leaf);
        var root = new StackPanel();
        if (!load)
        {
            _ = root.Children.Add(branch);
        }

        var window = new Window { Content = root };
        var dispatcher = window.Dispatcher;
        var routed = 0;
        var routeCompleted = false;
        Exception? propagated = null;
        Task? task = null;
        DispatcherUnhandledExceptionEventHandler handler = (_, args) =>
        {
            if (!ReferenceEquals(args.Exception, expected))
            {
                return;
            }

            routed++;
            args.Handled = handled;
        };
        dispatcher.UnhandledException += handler;
        try
        {
            WithHosts(() =>
            {
                window.Show();
                if (load)
                {
                    branch.Loaded += (_, _) => routeCompleted = branch.IsLoaded && leaf.IsLoaded;
                    leaf.Loaded += (_, _) => throw expected;
                    _ = root.Children.Add(branch);
                }
                else
                {
                    branch.Unloaded += (_, _) => throw expected;
                    leaf.Unloaded += (_, _) => routeCompleted = !branch.IsLoaded && !leaf.IsLoaded;
                    root.Children.Remove(branch);
                }

                var field = typeof(FrameworkElement).GetField(load ? "_pendingLoad" : "_pendingUnload", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                var operation = (DispatcherOperation)field.GetValue(branch)!;
                task = operation.Task;
                propagated = PumpDeferredFailure(dispatcher);
                window.Close();
                dispatcher.Pump();
            });
        }
        finally
        {
            dispatcher.UnhandledException -= handler;
        }

        return (task!, routed, propagated, routeCompleted);
    }

    /// <summary>Captures the synchronous propagation of a deferred dispatcher failure.</summary>
    /// <param name="dispatcher">The dispatcher containing the deferred transition.</param>
    /// <returns>The propagated failure, or null when handled.</returns>
    private static InvalidOperationException? PumpDeferredFailure(Dispatcher dispatcher)
    {
        try
        {
            dispatcher.Pump();
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

    /// <summary>Cancels a test close request.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The close request.</param>
    private static void CancelClose(object? sender, CancelEventArgs args) => args.Cancel = true;

    /// <summary>Runs synchronous window operations with an isolated retained host factory.</summary>
    /// <param name="action">The window operations.</param>
    /// <param name="shown">The host show callback.</param>
    private static void WithHosts(Action action, Action? shown = null)
    {
        var previous = RPF.Presentation.PresentationRuntime.HostFactory;
        RPF.Presentation.PresentationRuntime.HostFactory = new LifecycleHostFactory(shown, null);
        try
        {
            action();
        }
        finally
        {
            RPF.Presentation.PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Owns a genuine custom framework visual slot.</summary>
    private sealed class LifecycleVisualOwner : FrameworkElement
    {
        /// <summary>Stores the actual custom slot before visual callbacks.</summary>
        private Visual? _child;

        /// <inheritdoc/>
        protected override int VisualChildrenCount => _child is null ? 0 : 1;

        /// <summary>Publishes the custom slot and real visual relationship.</summary>
        /// <param name="child">The actual visual child.</param>
        internal void Attach(Visual child)
        {
            _child = child;
            AddVisualChild(child);
        }

        /// <summary>Removes the custom slot before real visual detachment callbacks.</summary>
        /// <param name="child">The actual visual child.</param>
        internal void Detach(Visual child)
        {
            _child = null;
            RemoveVisualChild(child);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => index == 0 && _child is not null ? _child : throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>Counts public layout flushes at the connected presentation root.</summary>
    private sealed class CountingWindow : Window
    {
        /// <summary>Gets the number of root layout passes since the last reset.</summary>
        internal int LayoutPasses { get; private set; }

        /// <inheritdoc/>
        public override void UpdateLayout()
        {
            LayoutPasses++;
            base.UpdateLayout();
        }

        /// <summary>Resets the observed layout pass count.</summary>
        internal void ResetLayoutPasses() => LayoutPasses = 0;
    }

    /// <summary>Provides a real nonframework visual ancestor.</summary>
    private sealed class LifecycleVisualBridge : Visual
    {
        /// <summary>Attaches a framework child through the real protected visual helper.</summary>
        /// <param name="child">The actual framework child.</param>
        internal void Attach(Visual child) => AddVisualChild(child);
    }

    /// <summary>Creates a retained host without interacting with native desktop windows.</summary>
    /// <param name="shown">The show callback.</param>
    /// <param name="pump">The pump callback.</param>
    private sealed class LifecycleHostFactory(Action? shown, Action? pump) : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new LifecycleHost(shown, pump);
    }

    /// <summary>Provides deterministic presentation source transitions.</summary>
    /// <param name="shown">The show callback.</param>
    /// <param name="pump">The pump callback.</param>
    private sealed class LifecycleHost(Action? shown, Action? pump) : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; } = true;

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show() => shown?.Invoke();

        /// <inheritdoc/>
        public void Pump() => pump?.Invoke();

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }
}
