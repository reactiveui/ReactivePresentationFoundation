// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.ExceptionServices;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks genuine explicit initialization, namescope and ambient-resource contracts.</summary>
[NotInParallel]
public sealed class FrameworkInitializationTests
{
    /// <summary>The bounded deadline for an independent owner-thread scenario.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The explicit parent's initialization callback label.</summary>
    private const string ParentLabel = "parent";

    /// <summary>The independently initialized child's callback label.</summary>
    private const string ChildLabel = "child";

    /// <summary>The explicitly configured element width.</summary>
    private const double ConfiguredWidth = 13;

    /// <summary>The shared resource key used by actual ambient and lookup assertions.</summary>
    private const string AccentKey = "Accent";

    /// <summary>The name shared by the actual input and namescope assertions.</summary>
    private const string NamedElement = "named";

    /// <summary>Checks state and configured values before custom layout executes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitCompletionPublishesConfiguredValuesBeforeLayout()
    {
        var order = new List<string>();
        var element = new LayoutProbe(order);
        var resource = new object();
        var observed = false;
        element.Initialized += (sender, args) =>
        {
            observed = ReferenceEquals(sender, element) && ReferenceEquals(args, EventArgs.Empty) && element.IsInitialized &&
                element.Name == "ready" && Math.Abs(element.Width - ConfiguredWidth) < double.Epsilon && ReferenceEquals(element.Resources[AccentKey], resource);
            order.Add("initialized");
        };
        var initialization = BeginInterfaceInitialization(element);
        element.Name = "ready";
        element.Width = ConfiguredWidth;
        element.Resources.Add(AccentKey, resource);
        var before = element.IsInitialized;
        initialization.EndInit();
        element.Measure(new(ConfiguredWidth, ConfiguredWidth));
        element.Arrange(new(0, 0, ConfiguredWidth, ConfiguredWidth));
        await Assert.That(before).IsFalse();
        await Assert.That(observed).IsTrue();
        await Assert.That(element.LayoutSawInitialized).IsTrue();
        await Assert.That(order).IsEquivalentTo(["initialized", "measure", "arrange"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Rejects unmatched completion without losing a later valid initialization batch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnmatchedEndPreservesStateAndAllowsLaterCompletion()
    {
        var element = new FrameworkElement();
        var callbacks = 0;
        element.Initialized += (_, _) => callbacks++;
        await Assert.That(element.EndInit).Throws<InvalidOperationException>();
        await Assert.That(element.IsInitialized).IsFalse();
        element.BeginInit();
        element.EndInit();
        await Assert.That(element.EndInit).Throws<InvalidOperationException>();
        await Assert.That(element.IsInitialized).IsTrue();
        await Assert.That(callbacks).IsEqualTo(1);
    }

    /// <summary>Rejects nested batches while preserving the actual outer batch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedBeginDoesNotConsumeTheOpenBatch()
    {
        var element = new FrameworkElement();
        element.BeginInit();
        await Assert.That(element.BeginInit).Throws<InvalidOperationException>();
        element.Width = ConfiguredWidth;
        element.EndInit();
        await Assert.That(element.IsInitialized).IsTrue();
        await Assert.That(element.Width).IsEqualTo(ConfiguredWidth);
    }

    /// <summary>Allows subsequent explicit edits without resetting initialized state or notifying twice.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LaterBatchRetainsInitializedStateWithoutRepeatingTheEvent()
    {
        var element = new FrameworkElement();
        var callbacks = 0;
        element.Initialized += (_, _) => callbacks++;
        element.BeginInit();
        element.EndInit();
        element.BeginInit();
        var during = element.IsInitialized;
        element.Width = ConfiguredWidth;
        element.EndInit();
        await Assert.That(during).IsTrue();
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(element.Width).IsEqualTo(ConfiguredWidth);
    }

    /// <summary>Completes only the receiver, including descendants behind a raw visual parent or a skipped base callback.</summary>
    /// <param name="rawBridge">Whether an ordinary visual separates the framework elements.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EndInitDoesNotInitializeRetainedDescendants(bool rawBridge)
    {
        var parent = new InitializationParent();
        var child = new ParentCallbackWithoutBase();
        var callbacks = new List<string>();
        parent.Initialized += (_, _) => callbacks.Add(ParentLabel);
        child.Initialized += (_, _) => callbacks.Add(ChildLabel);
        if (rawBridge)
        {
            var bridge = new RawInitializationParent();
            bridge.Attach(child);
            parent.Attach(bridge);
        }
        else
        {
            parent.Attach(child);
        }

        parent.BeginInit();
        parent.EndInit();
        await Assert.That(parent.IsInitialized).IsTrue();
        await Assert.That(child.IsInitialized).IsFalse();
        await Assert.That(child.ParentCallbacks).IsEqualTo(1);
        await Assert.That(callbacks).IsEquivalentTo([ParentLabel], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        child.BeginInit();
        child.EndInit();
        await Assert.That(child.IsInitialized).IsTrue();
        await Assert.That(callbacks).IsEquivalentTo([ParentLabel, ChildLabel], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A later batch cannot initialize a newly attached descendant or surface its independent callback failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedEndInitDoesNotInitializeANewDescendant()
    {
        var parent = new InitializationParent();
        var parentCallbacks = 0;
        parent.Initialized += (_, _) => parentCallbacks++;
        parent.BeginInit();
        parent.EndInit();
        var child = new ParentCallbackWithoutBase();
        var expected = new InvalidOperationException("independent child initialization");
        child.Initialized += (_, _) => throw expected;
        parent.Attach(child);
        parent.BeginInit();
        var parentFailure = CaptureFailure(parent.EndInit);
        await Assert.That(parentFailure).IsNull();
        await Assert.That(child.IsInitialized).IsFalse();
        await Assert.That(parentCallbacks).IsEqualTo(1);
        child.BeginInit();
        var childFailure = CaptureFailure(child.EndInit);
        await Assert.That(ReferenceEquals(childFailure, expected)).IsTrue();
        await Assert.That(child.IsInitialized).IsTrue();
    }

    /// <summary>Commits flags before a real callback failure and propagates the exact original exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallbackFailureRemainsOriginalAndDoesNotReopenInitialization()
    {
        var expected = new InvalidOperationException("original initialized failure");
        var element = new FrameworkElement();
        var callbacks = 0;
        element.Initialized += (_, _) =>
        {
            callbacks++;
            throw expected;
        };
        element.BeginInit();
        var actual = CaptureFailure(element.EndInit);
        var committed = element.IsInitialized;
        element.BeginInit();
        element.EndInit();
        await Assert.That(ReferenceEquals(actual, expected)).IsTrue();
        await Assert.That(committed).IsTrue();
        await Assert.That(callbacks).IsEqualTo(1);
    }

    /// <summary>Allows a callback to open and close another batch after state has been committed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantBatchDoesNotRaiseInitializedTwice()
    {
        var element = new FrameworkElement();
        var callbacks = 0;
        var state = false;
        element.Initialized += (_, _) =>
        {
            callbacks++;
            state = element.IsInitialized;
            element.BeginInit();
            element.Name = "reentrant";
            element.EndInit();
        };
        element.BeginInit();
        element.EndInit();
        await Assert.That(state).IsTrue();
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(element.Name).IsEqualTo("reentrant");
    }

    /// <summary>Calls the real virtual hook after state is set and retains the ordinary EventHandler contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VirtualHookObservesCommittedStateBeforeItsBaseEvent()
    {
        var element = new HookProbe();
        var observedHook = false;
        element.Initialized += (_, _) => observedHook = element.HookSawInitialized;
        element.BeginInit();
        element.EndInit();
        await Assert.That(observedHook).IsTrue();
        await Assert.That(element.HookCalls).IsEqualTo(1);
        await Assert.That(typeof(FrameworkElement).GetEvent(nameof(FrameworkElement.Initialized))?.EventHandlerType).IsEqualTo(typeof(EventHandler));
    }

    /// <summary>Uses actual namescope registration through the newly declared inherited input contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkInputNameUsesTheExistingRealNamescope()
    {
        var root = new FrameworkElement();
        var child = new Button();
        var input = AssignInterfaceName(child, NamedElement);
        NameScope.SetNameScope(root, new NameScope());
        root.RegisterName(input.Name, child);
        await Assert.That(ReferenceEquals(root.FindName(NamedElement), child)).IsTrue();
        await Assert.That(child.Name).IsEqualTo(NamedElement);
        await Assert.That(ReferenceEquals((IInputElement)input, child)).IsTrue();
    }

    /// <summary>Tracks actual dictionary content and treats non-Resources names as available.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AmbientResourcesTrackLocalAndMergedScopeChanges()
    {
        var element = new FrameworkElement();
        IQueryAmbient ambient = element;
        var empty = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
        element.Resources.Add("local", new());
        var local = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
        element.Resources.Clear();
        var merged = new ResourceDictionary();
        element.Resources.MergedDictionaries.Add(merged);
        var combined = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
        element.Resources.MergedDictionaries.Clear();
        var cleared = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
        var differentCase = ambient.IsAmbientPropertyAvailable("resources");
        var style = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Style));
        var unknown = ambient.IsAmbientPropertyAvailable("unknown");
        var missingName = ambient.IsAmbientPropertyAvailable(null!);
        await Assert.That(empty).IsFalse();
        await Assert.That(local && combined).IsTrue();
        await Assert.That(cleared).IsFalse();
        await Assert.That(differentCase).IsTrue();
        await Assert.That(style).IsTrue();
        await Assert.That(unknown).IsTrue();
        await Assert.That(missingName).IsTrue();
    }

    /// <summary>Ambient checks avoid creating a resource dictionary or initializing the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AmbientQueryDoesNotCreateResourcesOrInitializeElement()
    {
        var element = new FrameworkElement();
        var initializedCalls = 0;
        element.Initialized += (_, _) => initializedCalls++;
        var resourceField = typeof(FrameworkElement).GetField("_resources", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The local resources field is missing.");
        var before = resourceField.GetValue(element);
        var beforeInitialized = element.IsInitialized;
        IQueryAmbient ambient = element;
        var noResources = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
        var unknown = ambient.IsAmbientPropertyAvailable("other");
        var noName = ambient.IsAmbientPropertyAvailable(null!);
        var after = resourceField.GetValue(element);
        var afterInitialized = element.IsInitialized;
        element.Resources = new();
        var emptyAssigned = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
        element.Resources = null!;
        var nullAssigned = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
        var afterNull = resourceField.GetValue(element);

        await Assert.That(before).IsNull();
        await Assert.That(noResources).IsFalse();
        await Assert.That(unknown).IsTrue();
        await Assert.That(noName).IsTrue();
        await Assert.That(after).IsNull();
        await Assert.That(beforeInitialized).IsFalse();
        await Assert.That(afterInitialized).IsFalse();
        await Assert.That(initializedCalls).IsEqualTo(0);
        await Assert.That(emptyAssigned).IsFalse();
        await Assert.That(nullAssigned).IsFalse();
        await Assert.That(afterNull).IsNull();
    }

    /// <summary>Distinguishes this element's ambient scope from its existing ancestor resource lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AmbientAvailabilityDoesNotPretendAncestorResourcesAreLocal()
    {
        var parent = new StackPanel();
        var child = new Button();
        var resource = new object();
        parent.Resources.Add(AccentKey, resource);
        _ = parent.Children.Add(child);
        var parentAvailable = ((IQueryAmbient)parent).IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
        var childAvailable = ((IQueryAmbient)child).IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
        var inheritedResource = child.TryFindResource(AccentKey);
        await Assert.That(parentAvailable).IsTrue();
        await Assert.That(childAvailable).IsFalse();
        await Assert.That(inheritedResource).IsSameReferenceAs(resource);
    }

    /// <summary>Brackets a genuine child attachment so Initialized observes committed collection membership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitCompletionAfterAttachmentObservesACommittedCollection()
    {
        var parent = new StackPanel();
        var child = new Button();
        var member = false;
        child.Initialized += (_, _) => member = parent.Children.Contains(child) && ReferenceEquals(VisualTreeHelper.GetParent(child), parent);
        child.BeginInit();
        _ = parent.Children.Add(child);
        var before = child.IsInitialized;
        child.EndInit();
        await Assert.That(before).IsFalse();
        await Assert.That(member).IsTrue();
    }

    /// <summary>Uses the inherited contracts on an actual MediaElement without opening provider transport.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MediaElementInheritsUsableInitializationNameAndAmbientContracts()
    {
        var element = new MediaElement();
        var initialization = BeginInterfaceInitialization(element);
        var input = AssignInterfaceName(element, "media");
        IQueryAmbient ambient = element;
        element.Resources.Add(AccentKey, new());
        initialization.EndInit();
        var initialized = element.IsInitialized;
        var name = input.Name;
        var available = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
        var source = element.Source;
        await Assert.That(initialized).IsTrue();
        await Assert.That(name).IsEqualTo("media");
        await Assert.That(available).IsTrue();
        await Assert.That(source).IsNull();
    }

    /// <summary>Sequential foreign ambient reads follow the source contract without creating a dictionary.</summary>
    /// <returns>The asynchronous assertions over owner-captured values.</returns>
    [Test]
    public async Task ForeignThreadCanQueryAmbientStateWithoutCreatingResources()
    {
        var result = await OnOwnerAsync(() =>
        {
            var fresh = new FrameworkElement();
            var populated = new FrameworkElement();
            populated.Resources.Add(AccentKey, new());
            var resourceField = typeof(FrameworkElement).GetField("_resources", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("The local resources field is missing.");
            var freshResources = true;
            var populatedResources = false;
            var unknown = false;
            var noName = false;
            Exception? failure = null;
            var foreign = new Thread(() =>
            {
                failure = CaptureFailure(() =>
                {
                    freshResources = ((IQueryAmbient)fresh).IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
                    populatedResources = ((IQueryAmbient)populated).IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
                    unknown = ((IQueryAmbient)fresh).IsAmbientPropertyAvailable("other");
                    noName = ((IQueryAmbient)fresh).IsAmbientPropertyAvailable(null!);
                });
            }) { IsBackground = true };
            foreign.Start();
            if (!foreign.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
            {
                throw new TimeoutException("The foreign ambient queries did not finish.");
            }

            return (FreshResources: freshResources, PopulatedResources: populatedResources, Unknown: unknown,
                NoName: noName, Failure: failure, FreshField: resourceField.GetValue(fresh), Initialized: fresh.IsInitialized);
        });
        await Assert.That(result.Failure).IsNull();
        await Assert.That(result.FreshResources).IsFalse();
        await Assert.That(result.PopulatedResources).IsTrue();
        await Assert.That(result.Unknown).IsTrue();
        await Assert.That(result.NoName).IsTrue();
        await Assert.That(result.FreshField).IsNull();
        await Assert.That(result.Initialized).IsFalse();
    }

    /// <summary>Rejects foreign name operations while the owner's initialization batch remains open.</summary>
    /// <returns>The asynchronous assertions over owner-captured immutable values.</returns>
    [Test]
    public async Task ForeignThreadCannotAccessNamesDuringInitialization()
    {
        var result = await OnOwnerAsync(() =>
        {
            var element = new FrameworkElement { Name = "owner" };
            var callbacks = 0;
            element.Initialized += (_, _) => callbacks++;
            element.BeginInit();
            var rejected = new List<bool>();
            var foreign = new Thread(() =>
            {
                var expected = CaptureFailure(element.VerifyAccess)!;
                foreach (var action in new Action[]
                {
                    () => ((IFrameworkInputElement)element).Name = "foreign", () => _ = ((IFrameworkInputElement)element).Name,
                })
                {
                    var error = CaptureFailure(action);
                    rejected.Add(error is not null && error.GetType() == expected.GetType() && error.Message == expected.Message);
                }
            }) { IsBackground = true };
            foreign.Start();
            if (!foreign.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
            {
                throw new TimeoutException("The foreign initialization attempts did not finish.");
            }

            var before = element.IsInitialized;
            element.EndInit();
            return (Rejected: rejected.ToArray(), Before: before, After: element.IsInitialized, Callbacks: callbacks, element.Name);
        });
        await Assert.That(result.Rejected).DoesNotContain(false);
        await Assert.That(result.Before).IsFalse();
        await Assert.That(result.After).IsTrue();
        await Assert.That(result.Callbacks).IsEqualTo(1);
        await Assert.That(result.Name).IsEqualTo("owner");
    }

    /// <summary>Completes explicit state before the existing real loaded/unloaded presentation transitions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitInitializationPrecedesRealLoadedAndKeepsDeferredUnload()
    {
        var factory = RPF.Presentation.PresentationRuntime.HostFactory;
        var current = typeof(Application).GetField("_current", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var previous = current.GetValue(null);
        current.SetValue(null, null);
        var host = new RetainedHost();
        RPF.Presentation.PresentationRuntime.HostFactory = new RetainedHostFactory(host);
        try
        {
            var result = await OnOwnerAsync(() =>
            {
                var window = new Window();
                var child = new Button();
                var log = new List<string>();
                window.Initialized += (_, _) => log.Add("window initialized");
                child.Initialized += (_, _) => log.Add("child initialized");
                window.Loaded += (_, _) => log.Add("window loaded");
                child.Loaded += (_, _) => log.Add("child loaded");
                window.BeginInit();
                child.BeginInit();
                window.Content = child;
                child.EndInit();
                window.EndInit();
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
                return (Events: log.ToArray(), Deferred: deferred, Unloaded: !window.IsLoaded && !child.IsLoaded);
            });
            await Assert.That(result.Events).IsEquivalentTo(
                ["child initialized", "window initialized", "window loaded", "child loaded"],
                TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(result.Deferred && result.Unloaded).IsTrue();
            await Assert.That(host.Disposals).IsEqualTo(1);
        }
        finally
        {
            RPF.Presentation.PresentationRuntime.HostFactory = factory;
            current.SetValue(null, previous);
        }
    }

    /// <summary>Begins a real batch through the BCL interface and returns that same contract for actual completion.</summary>
    /// <param name="initialization">The genuine element implementing the BCL contract.</param>
    /// <returns>The same interface whose EndInit completes this batch.</returns>
    private static ISupportInitialize BeginInterfaceInitialization(ISupportInitialize initialization)
    {
        initialization.BeginInit();
        return initialization;
    }

    /// <summary>Assigns the actual framework name through its genuine interface.</summary>
    /// <param name="input">The actual named framework element.</param>
    /// <param name="name">The independently asserted name.</param>
    /// <returns>The same interface used by the real getter and inherited input assertions.</returns>
    private static IFrameworkInputElement AssignInterfaceName(IFrameworkInputElement input, string name)
    {
        input.Name = name;
        return input;
    }

    /// <summary>Captures the exact original failure without substituting an assertion exception.</summary>
    /// <param name="action">The actual operation.</param>
    /// <returns>The original exception or null.</returns>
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

    /// <summary>Runs actual element operations on a distinct owner and retires only that dispatcher's state.</summary>
    /// <typeparam name="T">The immutable observation type.</typeparam>
    /// <param name="observe">The owner-thread observation.</param>
    /// <returns>The immutable result captured before owner retirement.</returns>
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

    /// <summary>Owns actual retained descendants without a logical-tree initialization boundary.</summary>
    private sealed class InitializationParent : FrameworkElement
    {
        /// <summary>Attaches a visual through the protected framework contract.</summary>
        /// <param name="child">The actual child.</param>
        internal void Attach(Visual child) => AddVisualChild(child);
    }

    /// <summary>Supplies an ordinary visual bridge with no framework initialization state.</summary>
    private sealed class RawInitializationParent : Visual
    {
        /// <summary>Attaches an actual framework descendant.</summary>
        /// <param name="child">The actual child.</param>
        internal void Attach(Visual child) => AddVisualChild(child);
    }

    /// <summary>Models a derived framework element that deliberately omits its base parent callback.</summary>
    private sealed class ParentCallbackWithoutBase : FrameworkElement
    {
        /// <summary>Gets the number of genuine parent callbacks.</summary>
        internal int ParentCallbacks { get; private set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject oldParent) => ParentCallbacks++;
    }

    /// <summary>Observes actual measurement and arrangement after explicit initialization.</summary>
    /// <param name="order">The actual callback order.</param>
    private sealed class LayoutProbe(List<string> order) : FrameworkElement
    {
        /// <summary>Gets whether all actual layout callbacks saw committed initialization.</summary>
        internal bool LayoutSawInitialized { get; private set; } = true;

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            LayoutSawInitialized &= IsInitialized;
            order.Add("measure");
            return new(ConfiguredWidth, ConfiguredWidth);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            LayoutSawInitialized &= IsInitialized;
            order.Add("arrange");
            return finalSize;
        }
    }

    /// <summary>Observes the genuine virtual initialization hook.</summary>
    private sealed class HookProbe : FrameworkElement
    {
        /// <summary>Gets whether its hook observed committed state.</summary>
        internal bool HookSawInitialized { get; private set; }

        /// <summary>Gets the actual hook count.</summary>
        internal int HookCalls { get; private set; }

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e)
        {
            HookCalls++;
            HookSawInitialized = IsInitialized;
            base.OnInitialized(e);
        }
    }

    /// <summary>Creates the actual test host through Window's existing presentation seam.</summary>
    /// <param name="host">The independently owned host.</param>
    private sealed class RetainedHostFactory(RetainedHost host) : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Records genuine Window-owned host transitions without native execution.</summary>
    private sealed class RetainedHost : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <summary>Gets the actual host disposal count.</summary>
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
            Disposals++;
            IsOpen = false;
        }
    }
}
