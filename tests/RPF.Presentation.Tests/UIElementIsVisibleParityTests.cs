// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the WPF IsVisible API and effective visual-tree visibility.</summary>
[NotInParallel]
public sealed class UIElementIsVisibleParityTests
{
    /// <summary>The public dependency property, getter and event expose the WPF contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicApiHasReadOnlyBooleanDependencyProperty()
    {
        var property = UIElement.IsVisibleProperty;
        var getter = typeof(UIElement).GetProperty(nameof(UIElement.IsVisible))!;
        var changed = typeof(UIElement).GetEvent(nameof(UIElement.IsVisibleChanged))!;
        await Assert.That(property.Name).IsEqualTo("IsVisible");
        await Assert.That(property.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(UIElement));
        await Assert.That(property.ReadOnly).IsTrue();
        await Assert.That((bool)property.GetMetadata(typeof(UIElement)).DefaultValue!).IsFalse();
        await Assert.That(getter.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(getter.GetMethod!.IsPublic).IsTrue();
        await Assert.That(getter.SetMethod).IsNull();
        await Assert.That(changed.EventHandlerType).IsEqualTo(typeof(DependencyPropertyChangedEventHandler));
        await Assert.That(new NullabilityInfoContext().Create(changed).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Callers cannot write or clear the read-only property through a public dependency-property API.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicDependencyPropertyMutationsAreRejected()
    {
        var element = new UIElement();
        await Assert.That(() => element.SetValue(UIElement.IsVisibleProperty, true)).Throws<InvalidOperationException>();
        await Assert.That(() => element.SetCurrentValue(UIElement.IsVisibleProperty, true)).Throws<InvalidOperationException>();
        await Assert.That(() => element.ClearValue(UIElement.IsVisibleProperty)).Throws<InvalidOperationException>();
        await Assert.That(element.IsVisible).IsFalse();
        await Assert.That((bool)element.GetValue(UIElement.IsVisibleProperty)!).IsFalse();
    }

    /// <summary>A disconnected visual tree is not visible even when its local visibility is Visible.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachedTreeRemainsInvisibleAcrossVisibilityAndParentChanges()
    {
        var parent = new StackPanel();
        var child = new Border();
        var parentChanges = 0;
        var childChanges = 0;
        parent.IsVisibleChanged += (_, _) => parentChanges++;
        child.IsVisibleChanged += (_, _) => childChanges++;

        _ = parent.Children.Add(child);
        parent.Visibility = Visibility.Hidden;
        child.Visibility = Visibility.Collapsed;
        parent.Visibility = Visibility.Visible;
        child.Visibility = Visibility.Visible;
        parent.Children.Remove(child);

        await Assert.That(parent.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(child.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(parent.IsVisible).IsFalse();
        await Assert.That(child.IsVisible).IsFalse();
        await Assert.That((bool)parent.GetValue(UIElement.IsVisibleProperty)!).IsFalse();
        await Assert.That((bool)child.GetValue(UIElement.IsVisibleProperty)!).IsFalse();
        await Assert.That(parentChanges).IsEqualTo(0);
        await Assert.That(childChanges).IsEqualTo(0);
    }

    /// <summary>Connection and disconnection notify each parent before its children.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PresentationConnectionPublishesParentBeforeChild()
    {
        var child = new Border();
        var parent = new StackPanel();
        _ = parent.Children.Add(child);
        var changes = new List<string>();
        var payloadsMatch = true;
        parent.IsVisibleChanged += (sender, args) =>
        {
            payloadsMatch &= ReferenceEquals(sender, parent) && ReferenceEquals(args.Property, UIElement.IsVisibleProperty)
                && Equals(args.OldValue, !parent.IsVisible) && Equals(args.NewValue, parent.IsVisible);
            changes.Add($"parent:{parent.IsVisible}:{child.IsVisible}");
        };
        child.IsVisibleChanged += (sender, args) =>
        {
            payloadsMatch &= ReferenceEquals(sender, child) && ReferenceEquals(args.Property, UIElement.IsVisibleProperty)
                && Equals(args.OldValue, !child.IsVisible) && Equals(args.NewValue, child.IsVisible);
            changes.Add($"child:{child.IsVisible}");
        };

        SetConnected(parent, true);
        var connected = parent.IsVisible && child.IsVisible;
        SetConnected(parent, false);
        var disconnected = !parent.IsVisible && !child.IsVisible;

        await Assert.That(connected).IsTrue();
        await Assert.That(disconnected).IsTrue();
        await Assert.That(payloadsMatch).IsTrue();
        await Assert.That(string.Join(",", changes)).IsEqualTo("parent:True:False,child:True,parent:False:True,child:False");
    }

    /// <summary>Changing local visibility propagates to descendants without changing their local setting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HiddenAncestorMasksAndRestoresVisibleChild()
    {
        var child = new Border();
        var parent = new StackPanel();
        _ = parent.Children.Add(child);
        SetConnected(parent, true);
        var changes = new List<string>();
        parent.IsVisibleChanged += (_, _) => changes.Add($"parent:{parent.IsVisible}");
        child.IsVisibleChanged += (_, _) => changes.Add($"child:{child.IsVisible}");
        parent.Visibility = Visibility.Hidden;
        var hidden = !parent.IsVisible && !child.IsVisible && child.Visibility == Visibility.Visible;
        parent.Visibility = Visibility.Visible;
        var restored = parent.IsVisible && child.IsVisible;
        var sequence = string.Join(",", changes);
        SetConnected(parent, false);

        await Assert.That(hidden).IsTrue();
        await Assert.That(restored).IsTrue();
        await Assert.That(sequence).IsEqualTo("parent:False,child:False,parent:True,child:True");
    }

    /// <summary>A reentrant disconnect supersedes the original connection before children become visible.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantDisconnectDoesNotPublishStaleChildVisibility()
    {
        var child = new Border();
        var parent = new StackPanel();
        _ = parent.Children.Add(child);
        var changes = new List<string>();
        parent.IsVisibleChanged += (_, _) =>
        {
            changes.Add($"parent:{parent.IsVisible}");
            if (!parent.IsVisible)
            {
                return;
            }

            SetConnected(parent, false);
        };
        child.IsVisibleChanged += (_, _) => changes.Add($"child:{child.IsVisible}");

        SetConnected(parent, true);
        var invisible = !parent.IsVisible && !child.IsVisible;

        await Assert.That(invisible).IsTrue();
        await Assert.That(string.Join(",", changes)).IsEqualTo("parent:True,parent:False");
    }

    /// <summary>A nested local visibility change supersedes the outer visible publication.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantHiddenValueKeepsClrAndDependencyPropertyInSync()
    {
        var parent = new StackPanel();
        var child = new Border();
        _ = parent.Children.Add(child);
        var changes = new List<string>();
        parent.IsVisibleChanged += (_, _) =>
        {
            changes.Add($"parent:{parent.IsVisible}");
            if (!parent.IsVisible)
            {
                return;
            }

            parent.Visibility = Visibility.Hidden;
        };
        child.IsVisibleChanged += (_, _) => changes.Add($"child:{child.IsVisible}");
        SetConnected(parent, true);
        var synchronized = !parent.IsVisible && Equals(parent.GetValue(UIElement.IsVisibleProperty), false) && !child.IsVisible;
        SetConnected(parent, false);

        await Assert.That(synchronized).IsTrue();
        await Assert.That(string.Join(",", changes)).IsEqualTo("parent:True,parent:False");
    }

    /// <summary>A derived hidden Visibility default masks a connected presentation root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HiddenDerivedDefaultRemainsInvisibleWhenConnected()
    {
        var element = new HiddenRoot();
        var detached = !element.IsVisible && element.Visibility == Visibility.Hidden;
        var changes = 0;
        element.IsVisibleChanged += (_, _) => changes++;
        SetConnected(element, true);
        var connected = !element.IsVisible && Equals(element.GetValue(UIElement.IsVisibleProperty), false);
        SetConnected(element, false);

        await Assert.That(detached).IsTrue();
        await Assert.That(connected).IsTrue();
        await Assert.That(changes).IsEqualTo(0);
    }

    /// <summary>Raw visual intermediates propagate visibility on attach and detach.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RawVisualSubtreeTracksConnectedAncestor()
    {
        var root = new RawRoot();
        var raw = new RawVisual();
        var child = new Border();
        raw.Add(child);
        SetConnected(root, true);
        var values = new List<bool>();
        child.IsVisibleChanged += (_, _) => values.Add(child.IsVisible);

        root.Add(raw);
        var attached = child.IsVisible;
        root.Remove(raw);
        var detached = !child.IsVisible;
        root.Add(raw);
        var reattached = child.IsVisible;
        SetConnected(root, false);

        await Assert.That(attached).IsTrue();
        await Assert.That(detached).IsTrue();
        await Assert.That(reattached).IsTrue();
        await Assert.That(string.Join(",", values)).IsEqualTo("True,False,True,False");
    }

    /// <summary>A removed later sibling makes the captured-count walk reach the custom getter's invalid index.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantRawSiblingMovePropagatesGetterFailure()
    {
        var root = new RawRoot();
        var bridge = new RawVisual();
        var detached = new RawVisual();
        var first = new Border();
        var second = new Border();
        bridge.Add(first);
        bridge.Add(second);
        SetConnected(root, true);
        var secondChanges = 0;
        first.IsVisibleChanged += (_, _) =>
        {
            if (!first.IsVisible || !ReferenceEquals(second.VisualParent, bridge))
            {
                return;
            }

            bridge.Remove(second);
            detached.Add(second);
        };
        second.IsVisibleChanged += (_, _) => secondChanges++;
        var failure = CaptureFailure(() => root.Add(bridge));
        var firstVisible = first.IsVisible;
        var secondVisible = second.IsVisible;
        var moved = ReferenceEquals(second.VisualParent, detached);
        SetConnected(root, false);

        await Assert.That(failure).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(firstVisible).IsTrue();
        await Assert.That(secondVisible).IsFalse();
        await Assert.That(moved).IsTrue();
        await Assert.That(secondChanges).IsEqualTo(0);
    }

    /// <summary>A new window uses the collapsed WPF Visibility metadata default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NewWindowDefaultsToCollapsedVisibility()
    {
        var window = new Window();
        var defaultValue = UIElement.VisibilityProperty.GetMetadata(typeof(Window)).DefaultValue;
        await Assert.That((Visibility)defaultValue!).IsEqualTo(Visibility.Collapsed);
        await Assert.That(window.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(window.IsVisible).IsFalse();
    }

    /// <summary>A fake host exercises visibility during normal window show and close without a display.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowHostShowAndClosePublishVisibility()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var currentField = GetApplicationField();
        var previousApplication = currentField.GetValue(null);
        var factory = new VisibilityHostFactory();
        var changes = new List<bool>();
        bool shown;
        bool visibilityRestored;
        bool closed;
        try
        {
            currentField.SetValue(null, null);
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            window.IsVisibleChanged += (_, _) => changes.Add(window.IsVisible);
            window.Show();
            shown = window.IsVisible;
            visibilityRestored = window.Visibility == Visibility.Visible;
            window.Close();
            closed = !window.IsVisible;
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            currentField.SetValue(null, previousApplication);
        }

        await Assert.That(shown).IsTrue();
        await Assert.That(visibilityRestored).IsTrue();
        await Assert.That(closed).IsTrue();
        await Assert.That(factory.Host!.ShowCount).IsEqualTo(1);
        await Assert.That(factory.Host.DisposeCount).IsEqualTo(1);
        await Assert.That(string.Join(",", changes)).IsEqualTo("True,False");
    }

    /// <summary>Closing from the first visibility callback retires the host before it can be shown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowClosedByVisibilityHandlerDoesNotShowDisposedHost()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var currentField = GetApplicationField();
        var previousApplication = currentField.GetValue(null);
        var factory = new VisibilityHostFactory();
        var changes = new List<bool>();
        bool closed;
        try
        {
            currentField.SetValue(null, null);
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            window.IsVisibleChanged += (_, _) =>
            {
                changes.Add(window.IsVisible);
                if (!window.IsVisible)
                {
                    return;
                }

                window.Close();
            };
            window.Show();
            closed = !window.IsVisible && window.NativeHost is null;
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            currentField.SetValue(null, previousApplication);
        }

        await Assert.That(closed).IsTrue();
        await Assert.That(factory.Host!.ShowCount).IsEqualTo(0);
        await Assert.That(factory.Host.DisposeCount).IsEqualTo(1);
        await Assert.That(string.Join(",", changes)).IsEqualTo("True,False");
    }

    /// <summary>Show restores visibility before and after initial host creation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowingHiddenWindowRestoresVisibilityAndReusesHost()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var currentField = GetApplicationField();
        var previousApplication = currentField.GetValue(null);
        var factory = new VisibilityHostFactory();
        bool initialShowVisible;
        bool hidden;
        bool secondShowVisible;
        bool reusedHost;
        try
        {
            currentField.SetValue(null, null);
            PresentationRuntime.HostFactory = factory;
            var window = new Window { Visibility = Visibility.Hidden };
            window.Show();
            initialShowVisible = window.Visibility == Visibility.Visible && window.IsVisible;
            var host = factory.Host;
            window.Visibility = Visibility.Hidden;
            hidden = !window.IsVisible;
            window.Show();
            secondShowVisible = window.Visibility == Visibility.Visible && window.IsVisible;
            reusedHost = ReferenceEquals(host, factory.Host);
            window.Close();
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            currentField.SetValue(null, previousApplication);
        }

        await Assert.That(initialShowVisible).IsTrue();
        await Assert.That(hidden).IsTrue();
        await Assert.That(secondShowVisible).IsTrue();
        await Assert.That(reusedHost).IsTrue();
        await Assert.That(factory.CreateCount).IsEqualTo(1);
    }

    /// <summary>Reconnection cancels an outstanding unload before the dispatcher delivers it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReconnectionCancelsPendingUnload()
    {
        var root = new StackPanel();
        var unloads = 0;
        root.Unloaded += (_, _) => unloads++;
        SetConnected(root, true);
        SetConnected(root, false);
        SetConnected(root, true);
        root.Dispatcher.Pump();
        var stillLoaded = root.IsLoaded;
        var stillVisible = root.IsVisible;
        var unexpectedUnloads = unloads;
        SetConnected(root, false);
        root.Dispatcher.Pump();

        await Assert.That(stillLoaded).IsTrue();
        await Assert.That(stillVisible).IsTrue();
        await Assert.That(unexpectedUnloads).IsEqualTo(0);
    }

    /// <summary>Resolves the existing application publication seam.</summary>
    /// <returns>The static application field.</returns>
    private static FieldInfo GetApplicationField() =>
        typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("The application publication seam is missing.");

    /// <summary>Captures an exception raised by a synchronous tree operation.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The original failure, or null.</returns>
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

    /// <summary>Changes the existing internal presentation-root connection on Linux.</summary>
    /// <param name="element">The root element.</param>
    /// <param name="connected">The presentation connection state.</param>
    private static void SetConnected(FrameworkElement element, bool connected)
    {
        var method = typeof(FrameworkElement).GetMethod("SetPresentationConnected", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The presentation connection seam is missing.");
        _ = method.Invoke(element, [connected]);
    }

    /// <summary>Exposes protected visual attachment for a presentation root.</summary>
    private sealed class RawRoot : FrameworkElement
    {
        /// <summary>The visual slots declared through WPF's virtual child hooks.</summary>
        private readonly List<Visual> _children = [];

        /// <inheritdoc/>
        protected override int VisualChildrenCount => _children.Count;

        /// <summary>Attaches a visual child.</summary>
        /// <param name="visual">The child.</param>
        internal void Add(Visual visual)
        {
            _children.Add(visual);
            AddVisualChild(visual);
        }

        /// <summary>Detaches a visual child.</summary>
        /// <param name="visual">The child.</param>
        internal void Remove(Visual visual)
        {
            RemoveVisualChild(visual);
            _ = _children.Remove(visual);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => _children[index];
    }

    /// <summary>Exposes protected visual attachment through a non-UIElement intermediary.</summary>
    private sealed class RawVisual : Visual
    {
        /// <summary>The visual slots declared through WPF's virtual child hooks.</summary>
        private readonly List<Visual> _children = [];

        /// <inheritdoc/>
        protected override int VisualChildrenCount => _children.Count;

        /// <summary>Attaches a visual child.</summary>
        /// <param name="visual">The child.</param>
        internal void Add(Visual visual)
        {
            _children.Add(visual);
            AddVisualChild(visual);
        }

        /// <summary>Detaches a visual child.</summary>
        /// <param name="visual">The child.</param>
        internal void Remove(Visual visual)
        {
            RemoveVisualChild(visual);
            _ = _children.Remove(visual);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => _children[index];
    }

    /// <summary>Uses a derived Visibility default to verify effective visibility initialization.</summary>
    private sealed class HiddenRoot : FrameworkElement
    {
        /// <summary>Registers the derived default.</summary>
        static HiddenRoot() => VisibilityProperty.OverrideMetadata(typeof(HiddenRoot), new(Visibility.Hidden));
    }

    /// <summary>Creates an in-memory presentation host for a window.</summary>
    private sealed class VisibilityHostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the created host.</summary>
        internal VisibilityHost? Host { get; private set; }

        /// <summary>Gets the number of created hosts.</summary>
        internal int CreateCount { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            CreateCount++;
            return Host = new();
        }
    }

    /// <summary>Records host lifetime without contacting a display server.</summary>
    private sealed class VisibilityHost : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <summary>Gets the number of host show calls.</summary>
        internal int ShowCount { get; private set; }

        /// <summary>Gets the number of host disposal calls.</summary>
        internal int DisposeCount { get; private set; }

        /// <inheritdoc/>
        public void Show()
        {
            ShowCount++;
            IsOpen = true;
        }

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
            DisposeCount++;
            IsOpen = false;
        }
    }
}
