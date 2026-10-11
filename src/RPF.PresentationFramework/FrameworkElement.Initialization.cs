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

    /// <summary>Retains theme activation independently of explicit element initialization.</summary>
    private bool _themeStyleInitialized;

    /// <summary>Stores initialized callbacks.</summary>
    private EventHandler? _initializedHandlers;

    /// <summary>Occurs once when the first initialization boundary is committed.</summary>
#nullable disable annotations
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public event EventHandler Initialized
#nullable restore annotations
    {
        add => AddFrameworkEventHandler(ref _initializedHandlers, value);
        remove => RemoveFrameworkEventHandler(ref _initializedHandlers, value);
    }

    /// <summary>Gets whether the first initialization boundary was committed.</summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public bool IsInitialized => _isInitialized;

    /// <summary>Gets whether an automatic initialization boundary can run now.</summary>
    internal bool CanCompleteInitialization => !_initializationPending && !_isInitialized;

    /// <summary>Gets whether the theme style may supply its template and deferred values: the element crossed its initialization boundary or asked for the theme style.</summary>
    private bool IsThemeStyleActive => _themeStyleInitialized || _isInitialized;

    /// <summary>Begins an explicit batch of element configuration.</summary>
    public virtual void BeginInit()
    {
        if (_initializationPending)
        {
            throw new InvalidOperationException("An initialization batch is already open.");
        }

        _initializationPending = true;
    }

    /// <summary>Commits the current batch and publishes the first initialization boundary.</summary>
    public virtual void EndInit()
    {
        if (!_initializationPending)
        {
            throw new InvalidOperationException("BeginInit must precede EndInit.");
        }

        _initializationPending = false;
        CompleteInitialization();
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

        List<(FrameworkElement Element, Visual? Parent, ulong Version)>? route = null;
        ComposedStatics.CollectInitializationRoute(visual, ref route);
        if (route is null)
        {
            return;
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (var entry in route)
        {
            if (entry.Element.ParentChangeVersion == entry.Version && ReferenceEquals(entry.Element.ParentVisual, entry.Parent))
            {
                ComposedStatics.CompleteInitializationPreservingFailure(entry.Element, ref failure);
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

    /// <summary>Commits one element before its ordinary virtual hook and multicast callback.</summary>
    internal void CompleteInitialization()
    {
        if (!CanCompleteInitialization)
        {
            return;
        }

        _isInitialized = true;
        if (!_themeStyleInitialized && Controls.DefaultControlStyle.HasTemplate(this))
        {
            UpdateDefaultStyle();
        }

        OnInitialized(EventArgs.Empty);
    }

    /// <summary>Retries retained initialization only after this element has crossed an initialization boundary.</summary>
    internal override void OnLayoutStarting()
    {
        if (!_isInitialized || IsMeasureValid)
        {
            return;
        }

        InitializeSubtree(this);
    }

    /// <summary>Raises the ordinary initialized event after initialization state is committed.</summary>
    /// <param name="e">The initialization event data.</param>
#nullable disable annotations
    protected virtual void OnInitialized(EventArgs e)
#nullable restore annotations
    {
        VerifyAccess();
        _initializedHandlers?.Invoke(this, e);
    }

    /// <summary>Reports whether an ambient property can participate in a resource lookup.</summary>
    /// <param name="propertyName">The ambient property name.</param>
    /// <returns>Whether the property is available; Resources requires a populated local or merged scope.</returns>
    bool Markup.IQueryAmbient.IsAmbientPropertyAvailable(string propertyName) =>
        !string.Equals(propertyName, nameof(Resources), StringComparison.Ordinal) ||
        (_resources is { } resources && (resources.Count != 0 || resources.MergedDictionaries.Count != 0));
}
