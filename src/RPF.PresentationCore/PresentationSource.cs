// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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

    /// <summary>Finds the presentation source that presents the root of a visual.</summary>
    /// <param name="visual">The visual to locate.</param>
    /// <returns>The presentation source, or null when the visual is not presented.</returns>
    public static PresentationSource? FromVisual(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        var root = visual;
        while (root.VisualParent is { } parent)
        {
            root = parent;
        }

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

    /// <summary>Notifies the content-rendered subscribers after the first frame.</summary>
    internal void RaiseContentRendered() => _contentRendered?.Invoke(this, EventArgs.Empty);

    /// <summary>Gets the position of the origin of the root visual on the screen, in logical units, as far as the host reports it.</summary>
    /// <returns>The screen position, or the origin when the host does not report one.</returns>
    internal virtual Point GetScreenOrigin() => default;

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
    }

    /// <summary>Releases the content-rendered subscribers.</summary>
    protected void ClearContentRenderedListeners() => _contentRendered = null;

    /// <summary>Notifies the source that its root visual changed.</summary>
    /// <param name="oldRoot">The previous root visual.</param>
    /// <param name="newRoot">The new root visual.</param>
    protected void RootChanged(Visual? oldRoot, Visual? newRoot)
    {
        _ = oldRoot;
        _ = newRoot;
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
}
