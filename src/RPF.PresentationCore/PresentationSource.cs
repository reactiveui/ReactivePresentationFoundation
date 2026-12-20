// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Collections;
using System.Windows.Media;

namespace System.Windows;

/// <summary>Connects a visual tree root to the host that presents it.</summary>
public abstract class PresentationSource : Threading.DispatcherObject
{
    /// <summary>Identifies the routed event raised when an element's presentation source changes.</summary>
    internal static readonly RoutedEvent SourceChangedEvent = EventManager.RegisterRoutedEvent(
        "SourceChanged",
        RoutingStrategy.Direct,
        typeof(SourceChangedEventHandler),
        typeof(PresentationSource));

    /// <summary>Stores every registered presentation source weakly, so an unreferenced source is not kept alive.</summary>
    private static readonly List<WeakReference<PresentationSource>> Sources = [];

    /// <summary>Protects the process-wide source registry across dispatcher threads.</summary>
    private static readonly Lock SourcesLock = new();

    /// <summary>Tells whether any element has ever registered a handler of the source changed event, so that trees are only walked for it when needed.</summary>
    private static volatile bool _sourceChangedHandlersExist;

    /// <summary>Stores the root visual presented by this source.</summary>
    private Visual? _rootVisual;

    /// <summary>Stores the subscribers notified after the first frame renders.</summary>
    private EventHandler? _contentRendered;

    /// <summary>Initializes a new instance of the <see cref="PresentationSource"/> class.</summary>
    protected PresentationSource()
    {
    }

    /// <summary>Occurs after the first frame of content renders.</summary>
    public event EventHandler ContentRendered
    {
        add => _contentRendered += value;
        remove => _contentRendered -= value;
    }

    /// <summary>Gets all live presentation sources.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1017", Justification = "Live sources are read from weak references, so a snapshot array is the only stable view.")]
    public static IEnumerable CurrentSources => LiveSources();

    /// <summary>Gets the composition target that renders this source.</summary>
    public CompositionTarget? CompositionTarget => GetCompositionTargetCore();

    /// <summary>Gets whether this source has been removed.</summary>
    public virtual bool IsDisposed { get; private set; }

    /// <summary>Gets or sets the root visual presented by this source.</summary>
    public virtual Visual? RootVisual
    {
        get => _rootVisual;
        set
        {
            VerifyAccess();
            var oldRoot = _rootVisual;
            if (ReferenceEquals(oldRoot, value))
            {
                return;
            }

            _rootVisual = value;
            RootChanged(oldRoot, value);
        }
    }

    /// <summary>Gets the source-scoped capture provider, when this host implements one.</summary>
    /// <remarks>A null provider retains the existing portable-host capture behavior.</remarks>
    internal virtual System.Windows.Input.IMouseCaptureProvider? MouseCaptureProvider => null;

    /// <summary>Finds the presentation source that presents the root of a visual.</summary>
    /// <param name="visual">The visual to locate.</param>
    /// <returns>The presentation source, or null when the visual is not presented.</returns>
    public static PresentationSource? FromVisual(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        var root = visual.TopInputVisual;
        lock (SourcesLock)
        {
            foreach (var entry in Sources)
            {
                if (entry.TryGetTarget(out var source) && ReferenceEquals(source._rootVisual, root))
                {
                    return source;
                }
            }
        }

        return null;
    }

    /// <summary>Finds the presentation source for a dependency object when it is a visual.</summary>
    /// <param name="dependencyObject">The dependency object to locate.</param>
    /// <returns>The presentation source, or null when none presents the object.</returns>
    public static PresentationSource? FromDependencyObject(DependencyObject dependencyObject)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        return dependencyObject is Visual visual ? FromVisual(visual) : null;
    }

    /// <summary>Subscribes to presentation source changes on an input element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddSourceChangedHandler(IInputElement element, SourceChangedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        element.AddHandler(SourceChangedEvent, handler);
    }

    /// <summary>Unsubscribes from presentation source changes on an input element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveSourceChangedHandler(IInputElement element, SourceChangedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        element.RemoveHandler(SourceChangedEvent, handler);
    }

    /// <summary>Notes that an element registered a handler of the source changed event.</summary>
    internal static void NoteSourceChangedHandler() => _sourceChangedHandlersExist = true;

    /// <summary>
    /// Raises the source changed event for the elements under a visual that was attached to or detached from a parent, when that moves
    /// them to another presentation source.
    /// </summary>
    /// <param name="child">The visual that was attached or detached, which is the root of the subtree that changed.</param>
    /// <param name="newParent">The new parent, or null when the visual was detached.</param>
    /// <param name="owner">The visual that holds the child: the new parent, or the old parent after a detach.</param>
    internal static void NotifyParentChanged(Visual child, Visual? newParent, Visual owner)
    {
        System.Windows.Input.Mouse.ScheduleProviderCaptureReevaluation();
        if (!_sourceChangedHandlersExist)
        {
            return;
        }

        var oldParent = newParent is null ? owner : null;
        var oldSource = oldParent is null ? null : FromVisual(oldParent);
        NotifySourceChanged(child, oldSource, FromVisual(child), child, oldParent);
    }

    /// <summary>
    /// Raises the source changed event for every element of a subtree that has a handler for it: each element is told once, with the root
    /// of the subtree that changed as the element of the event.
    /// </summary>
    /// <param name="subtreeRoot">The root of the subtree that changed.</param>
    /// <param name="oldSource">The presentation source the subtree was under, or null.</param>
    /// <param name="newSource">The presentation source the subtree is under now, or null.</param>
    /// <param name="element">The element of the event.</param>
    /// <param name="oldParent">The previous parent of the element.</param>
    internal static void NotifySourceChanged(Visual subtreeRoot, PresentationSource? oldSource, PresentationSource? newSource, Visual element, Visual? oldParent)
    {
        if (!_sourceChangedHandlersExist || ReferenceEquals(oldSource, newSource))
        {
            return;
        }

        var targets = new List<UIElement>();
        CollectSourceChangedTargets(subtreeRoot, targets);
        foreach (var target in targets)
        {
            target.RaiseEvent(new SourceChangedEventArgs(oldSource!, newSource!, element as IInputElement, oldParent as IInputElement)
            {
                RoutedEvent = SourceChangedEvent,
                Source = target,
            });
        }
    }

    /// <summary>Copies the sources that are still alive into a pooled array, so that a caller that runs every frame allocates nothing.</summary>
    /// <param name="count">The number of sources copied to the start of the array.</param>
    /// <returns>The pooled array, which the caller gives back with <see cref="ReturnLiveSources"/>.</returns>
    internal static PresentationSource[] RentLiveSources(out int count)
    {
        lock (SourcesLock)
        {
            var sources = ArrayPool<PresentationSource>.Shared.Rent(Math.Max(1, Sources.Count));
            count = 0;
            for (var i = 0; i < Sources.Count; i++)
            {
                if (Sources[i].TryGetTarget(out var source))
                {
                    sources[count] = source;
                    count++;
                }
            }

            return sources;
        }
    }

    /// <summary>Gives back an array from <see cref="RentLiveSources"/>, cleared so that the pool keeps no source alive.</summary>
    /// <param name="sources">The pooled array.</param>
    internal static void ReturnLiveSources(PresentationSource[] sources) => ArrayPool<PresentationSource>.Shared.Return(sources, clearArray: true);

    /// <summary>Notifies the content-rendered subscribers after the first frame.</summary>
    internal void RaiseContentRendered() => _contentRendered?.Invoke(this, EventArgs.Empty);

    /// <summary>Gets the position of the origin of the root visual on the screen, in logical units, as far as the host reports it.</summary>
    /// <returns>The screen position, or the origin when the host does not report one.</returns>
    internal virtual Point GetScreenOrigin() => default;

    /// <summary>Shows a cursor over the surface that presents this source.</summary>
    /// <param name="cursor">The cursor to show.</param>
    /// <returns>Whether the surface applied the cursor.</returns>
    internal virtual bool SetCursor(System.Windows.Input.Cursor cursor) => false;

    /// <summary>Gets the composition target that renders this source.</summary>
    /// <returns>The composition target.</returns>
    protected abstract CompositionTarget GetCompositionTargetCore();

    /// <summary>Registers this source so that visuals can locate it.</summary>
    protected void AddSource()
    {
        VerifyAccess();
        lock (SourcesLock)
        {
            if (IsRegistered())
            {
                return;
            }

            Sources.Add(new(this));
        }
    }

    /// <summary>Unregisters this source and marks it disposed.</summary>
    protected void RemoveSource()
    {
        VerifyAccess();
        lock (SourcesLock)
        {
            _ = Sources.RemoveAll(entry => !entry.TryGetTarget(out var source) || ReferenceEquals(source, this));
            IsDisposed = true;
        }

        System.Windows.Input.Mouse.ScheduleProviderCaptureReevaluation();
        NotifyRoot(_rootVisual, false);
        UIElement.DropRootLayoutRequests(_rootVisual);
    }

    /// <summary>Releases the content-rendered subscribers.</summary>
    protected void ClearContentRenderedListeners() => _contentRendered = null;

    /// <summary>Notifies the source that its root visual changed.</summary>
    /// <param name="oldRoot">The previous root visual.</param>
    /// <param name="newRoot">The new root visual.</param>
    protected void RootChanged(Visual? oldRoot, Visual? newRoot)
    {
        System.Windows.Input.Mouse.ScheduleProviderCaptureReevaluation();
        NotifyRoot(oldRoot, false);
        NotifyRoot(newRoot, true);

        // A tree nobody presents has no layout to do: its pending requests must not be measured by the next window of the thread.
        UIElement.DropRootLayoutRequests(oldRoot);
    }

    /// <summary>Collects the elements of a subtree that have a handler for the source changed event, before any handler can change the tree.</summary>
    /// <param name="visual">The root of the subtree.</param>
    /// <param name="targets">The elements found, in tree order.</param>
    private static void CollectSourceChangedTargets(Visual visual, List<UIElement> targets)
    {
        if (visual is UIElement element && element.HasHandlersFor(SourceChangedEvent))
        {
            targets.Add(element);
        }

        foreach (var child in visual.VisualChildren)
        {
            CollectSourceChangedTargets(child, targets);
        }

        if (visual is Media.Media3D.Viewport3DVisual viewport && viewport.GetHostedVisuals() is { } hosted)
        {
            foreach (var root in hosted)
            {
                CollectSourceChangedTargets(root, targets);
            }
        }
    }

    /// <summary>Gets the sources that are still alive.</summary>
    /// <returns>The live presentation sources.</returns>
    private static PresentationSource[] LiveSources()
    {
        lock (SourcesLock)
        {
            var live = new List<PresentationSource>(Sources.Count);
            foreach (var entry in Sources)
            {
                if (entry.TryGetTarget(out var source))
                {
                    live.Add(source);
                }
            }

            return live.ToArray();
        }
    }

    /// <summary>Reports whether this source is already in the registration list.</summary>
    /// <returns>Whether this source is registered.</returns>
    private bool IsRegistered()
    {
        foreach (var entry in Sources)
        {
            if (entry.TryGetTarget(out var source) && ReferenceEquals(source, this))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Raises the source changed event for the tree of a root visual that this source took or lost.</summary>
    /// <param name="root">The root visual, or null when there is none.</param>
    /// <param name="taken">Whether this source took the root, or lost it.</param>
    private void NotifyRoot(Visual? root, bool taken)
    {
        if (root is null)
        {
            return;
        }

        NotifySourceChanged(root, taken ? null : this, taken ? this : FromVisual(root), root, null);
    }
}
