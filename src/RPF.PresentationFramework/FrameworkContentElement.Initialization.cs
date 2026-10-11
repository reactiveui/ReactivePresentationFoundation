// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides initialization for nonvisual framework content.</summary>
public partial class FrameworkContentElement : ISupportInitialize, IFrameworkInputElement, Markup.IQueryAmbient
{
    /// <summary>Composes initialization state independently of content ownership.</summary>
    private InitializationState _initialization;

    /// <summary>Occurs when the first initialization boundary is committed.</summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
#nullable disable annotations
    public event EventHandler Initialized
#nullable restore annotations
    {
        add
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(value, "handler");
            _initialization.Handlers += value;
        }

        remove
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(value, "handler");
            _initialization.Handlers -= value;
        }
    }

    /// <summary>Gets whether the first initialization boundary was committed.</summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public bool IsInitialized
    {
        get
        {
            VerifyAccess();
            return _initialization.IsInitialized;
        }
    }

    /// <summary>Begins an explicit batch of content configuration.</summary>
    public virtual void BeginInit()
    {
        VerifyAccess();
        if (_initialization.IsPending)
        {
            throw new InvalidOperationException("Cannot have nested BeginInit calls on the same instance.");
        }

        _initialization.IsPending = true;
    }

    /// <summary>Commits the current configuration batch.</summary>
    public virtual void EndInit()
    {
        VerifyAccess();
        if (!_initialization.IsPending)
        {
            throw new InvalidOperationException("Must call BeginInit before EndInit.");
        }

        _initialization.IsPending = false;
        CompleteInitialization();
    }

    /// <summary>Commits the first initialization boundary before invoking caller code.</summary>
    internal void CompleteInitialization()
    {
        VerifyAccess();
        if (_initialization.IsPending || _initialization.IsInitialized)
        {
            return;
        }

        _initialization.IsInitialized = true;

        // As in WPF, an element takes its theme style when it is initialized.
        RefreshContentStyle();
        OnInitialized(EventArgs.Empty);
    }

    /// <summary>Raises the ordinary initialized event without changing initialization state.</summary>
    /// <param name="e">The initialization event data.</param>
#nullable disable annotations
    protected virtual void OnInitialized(EventArgs e)
#nullable restore annotations
    {
        VerifyAccess();
        _initialization.Handlers?.Invoke(this, e);
    }

    /// <summary>Reports whether an ambient property can participate in a resource lookup.</summary>
    /// <param name="propertyName">The ambient property name.</param>
    /// <returns>Whether the property is available; Resources requires a populated local or merged scope.</returns>
    bool Markup.IQueryAmbient.IsAmbientPropertyAvailable(string propertyName) =>
        !string.Equals(propertyName, nameof(Resources), StringComparison.Ordinal) ||
        (_resources is { } resources && (resources.Count != 0 || resources.MergedDictionaries.Count != 0));

    /// <summary>Keeps initialization bookkeeping separate from the content model.</summary>
    private struct InitializationState
    {
        /// <summary>Gets or sets whether an explicit batch is open.</summary>
        internal bool IsPending { get; set; }

        /// <summary>Gets or sets whether the first boundary was committed.</summary>
        internal bool IsInitialized { get; set; }

        /// <summary>Gets or sets the ordinary multicast initialized callbacks.</summary>
        internal EventHandler? Handlers { get; set; }
    }
}
