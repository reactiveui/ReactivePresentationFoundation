// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides framework initialization and scoped ambient-resource queries.</summary>
public partial class FrameworkElement : ISupportInitialize, IFrameworkInputElement, Markup.IQueryAmbient
{
    /// <summary>Stores whether an explicit initialization batch is open.</summary>
    private bool _initializationPending;

    /// <summary>Stores whether the first initialization boundary was committed.</summary>
    private bool _isInitialized;

    /// <summary>Stores owner-thread initialized callbacks.</summary>
    private EventHandler? _initializedHandlers;

    /// <summary>Occurs once when the first initialization boundary is committed.</summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public event EventHandler? Initialized
    {
        add
        {
            VerifyAccess();
            _initializedHandlers += value;
        }

        remove
        {
            VerifyAccess();
            _initializedHandlers -= value;
        }
    }

    /// <summary>Gets whether the first initialization boundary was committed.</summary>
    public bool IsInitialized
    {
        get
        {
            VerifyAccess();
            return _isInitialized;
        }
    }

    /// <summary>Begins an explicit batch of element configuration.</summary>
    public virtual void BeginInit()
    {
        VerifyAccess();
        if (_initializationPending)
        {
            throw new InvalidOperationException("An initialization batch is already open.");
        }

        _initializationPending = true;
    }

    /// <summary>Commits the current batch and publishes the first initialization boundary.</summary>
    public virtual void EndInit()
    {
        VerifyAccess();
        if (!_initializationPending)
        {
            throw new InvalidOperationException("BeginInit must precede EndInit.");
        }

        _initializationPending = false;
        InitializeSubtree(this);
    }

    /// <summary>Attempts independent initialization phases while retaining the original first failure.</summary>
    /// <param name="notification">The committed owner-thread transition.</param>
    /// <param name="failure">The first captured failure.</param>
    internal static void CaptureInitializationFailure(in VisualParentChange notification, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            notification.Invoke();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Completes actual retained descendants before their containing element.</summary>
    /// <param name="visual">The committed subtree root.</param>
    internal static void InitializeSubtree(Visual visual)
    {
        visual.VerifyAccess();
        if (visual is FrameworkElement { _isInitialized: true, IsMeasureValid: true })
        {
            return;
        }

        if (visual.VisualChildren.Count == 0)
        {
            (visual as FrameworkElement)?.CompleteInitialization();
            return;
        }

        var route = new List<(FrameworkElement Element, Visual? Parent, ulong Version)>();
        CollectInitializationRoute(visual, route);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (var entry in route)
        {
            if (entry.Element.ParentChangeVersion == entry.Version && ReferenceEquals(entry.Element.VisualParent, entry.Parent))
            {
                CompleteInitializationPreservingFailure(entry.Element, ref failure);
            }
        }

        failure?.Throw();
    }

    /// <summary>Completes a committed subtree without allocating a callback closure for error capture.</summary>
    /// <param name="visual">The actual eligible subtree.</param>
    /// <param name="failure">The first original failure.</param>
    internal static void InitializeSubtreePreservingFailure(Visual visual, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            InitializeSubtree(visual);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Completes retained initialization before the existing cached and collapsed layout paths.</summary>
    internal override void OnLayoutStarting()
    {
        if (_isInitialized && IsMeasureValid)
        {
            return;
        }

        InitializeSubtree(this);
    }

    /// <summary>Raises the ordinary initialized event after initialization state is committed.</summary>
    /// <param name="e">The initialization event data.</param>
    protected virtual void OnInitialized(EventArgs e)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(e);
        _initializedHandlers?.Invoke(this, e);
    }

    /// <summary>Reports this element's populated local or merged resource scope.</summary>
    /// <param name="propertyName">The exact ambient property name.</param>
    /// <returns>Whether Resources supplies a local or merged scope on this element.</returns>
    bool Markup.IQueryAmbient.IsAmbientPropertyAvailable(string propertyName)
    {
        VerifyAccess();
        return string.Equals(propertyName, nameof(Resources), StringComparison.Ordinal) &&
            (Resources.Count != 0 || Resources.MergedDictionaries.Count != 0);
    }

    /// <summary>Captures a child-first route before any initialization callback can mutate its tree.</summary>
    /// <param name="visual">The actual retained node.</param>
    /// <param name="route">The child-first element and ownership snapshot.</param>
    private static void CollectInitializationRoute(Visual visual, List<(FrameworkElement Element, Visual? Parent, ulong Version)> route)
    {
        foreach (var child in visual.VisualChildren)
        {
            CollectInitializationRoute(child, route);
        }

        if (visual is not FrameworkElement { _isInitialized: false } element)
        {
            return;
        }

        route.Add((element, element.VisualParent, element.ParentChangeVersion));
    }

    /// <summary>Attempts an independent snapshot node without allocating an Action for error capture.</summary>
    /// <param name="element">The actual eligible node.</param>
    /// <param name="failure">The first original failure.</param>
    private static void CompleteInitializationPreservingFailure(FrameworkElement element, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            element.CompleteInitialization();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Commits one element before its ordinary virtual hook and multicast callback.</summary>
    private void CompleteInitialization()
    {
        if (_initializationPending || _isInitialized)
        {
            return;
        }

        _isInitialized = true;
        OnInitialized(EventArgs.Empty);
    }
}
