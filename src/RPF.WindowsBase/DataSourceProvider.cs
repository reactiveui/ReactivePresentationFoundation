// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Data;

#nullable disable
/// <summary>Provides a query lifecycle and dispatcher publication for binding data sources.</summary>
[SuppressMessage("Style", "SST1496", Justification = "Preserves the canonical abstract provider base class contract.")]
public abstract class DataSourceProvider : INotifyPropertyChanged, ISupportInitialize
{
    /// <summary>Controls automatic initial loading.</summary>
    private bool _isInitialLoadEnabled = true;

    /// <summary>Records whether an initial or explicit query has started.</summary>
    private bool _initialLoadCalled;

    /// <summary>Counts outstanding refresh and initialization scopes.</summary>
    private int _deferLevel;

    /// <summary>Stores the latest published result.</summary>
    private object _data;

    /// <summary>Stores the latest published error.</summary>
    private Exception _error;

    /// <summary>Identifies the dispatcher that publishes results.</summary>
    private Dispatcher _dispatcher;

    /// <summary>Initializes a new instance of the <see cref="DataSourceProvider"/> class.</summary>
    protected DataSourceProvider() => _dispatcher = Dispatcher.CurrentDispatcher;

    /// <summary>Occurs when a query result has been published.</summary>
    [SuppressMessage("Style", "SST2304", Justification = "Preserves the canonical EventHandler event contract.")]
    public event EventHandler DataChanged
    {
        add => _dataChanged += value;
        remove => _dataChanged -= value;
    }

    /// <summary>Occurs when a provider property changes.</summary>
    [SuppressMessage("Style", "SST2304", Justification = "Preserves the canonical PropertyChangedEventHandler event contract.")]
    [SuppressMessage("Style", "RCS1159", Justification = "Preserves the canonical overridable protected event.")]
    [SuppressMessage("Design", "CA1070", Justification = "Preserves the canonical overridable protected event contract.")]
    protected virtual event PropertyChangedEventHandler PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => PropertyChanged += value;
        remove => PropertyChanged -= value;
    }

    /// <summary>Stores data change subscriptions with compiler-provided atomic accessors.</summary>
    private event EventHandler _dataChanged;

    /// <summary>Stores property change subscriptions with compiler-provided atomic accessors.</summary>
    [SuppressMessage("Style", "SST2304", Justification = "Preserves the canonical PropertyChangedEventHandler event contract.")]
    [SuppressMessage("Style", "RCS1159", Justification = "Preserves the canonical PropertyChangedEventHandler event contract.")]
    private event PropertyChangedEventHandler _propertyChanged;

    /// <summary>Gets or sets a value indicating whether the initial query is enabled.</summary>
    [DefaultValue(true)]
    [SuppressMessage("Style", "SST2200", Justification = "Preserves the explicit getter and its canonical compiler-generated metadata.")]
    public bool IsInitialLoadEnabled
    {
        get => _isInitialLoadEnabled;
        set
        {
            _isInitialLoadEnabled = value;
            OnPropertyChanged(new(nameof(IsInitialLoadEnabled)));
        }
    }

    /// <summary>Gets the most recently published query result.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object Data => _data;

    /// <summary>Gets the most recently published query error.</summary>
    public Exception Error => _error;

    /// <summary>Gets a value indicating whether automatic refresh should be deferred.</summary>
    protected bool IsRefreshDeferred => _deferLevel > 0 || (!IsInitialLoadEnabled && !_initialLoadCalled);

    /// <summary>Gets or sets the dispatcher used to publish query results.</summary>
    protected Dispatcher Dispatcher
    {
        get => _dispatcher;
        [SuppressMessage("Style", "SST1492", Justification = "Preserves the canonical dispatcher same-value assignment guard.")]
        set
        {
            if (_dispatcher == value)
            {
                return;
            }

            _dispatcher = value;
        }
    }

    /// <summary>Starts the initial query once, when enabled.</summary>
    public void InitialLoad()
    {
        if (!IsInitialLoadEnabled || _initialLoadCalled)
        {
            return;
        }

        _initialLoadCalled = true;
        BeginQuery();
    }

    /// <summary>Starts an explicit query, including during deferred initialization.</summary>
    public void Refresh()
    {
        _initialLoadCalled = true;
        BeginQuery();
    }

    /// <summary>Defers automatic refresh until the last scope ends.</summary>
    /// <returns>A disposable refresh deferral.</returns>
    public virtual IDisposable DeferRefresh()
    {
        ++_deferLevel;
        return new DeferHelper(this);
    }

    void ISupportInitialize.BeginInit() => BeginInit();

    void ISupportInitialize.EndInit() => EndInit();

    /// <summary>Begins a query in a derived provider.</summary>
    protected virtual void BeginQuery()
    {
    }

    /// <summary>Publishes a successful result using the completion extension point.</summary>
    /// <param name="newData">The query result.</param>
    protected void OnQueryFinished(object newData) => OnQueryFinished(newData, null, null, null);

    /// <summary>Publishes query state and completion work on the provider dispatcher.</summary>
    /// <param name="newData">The query result.</param>
    /// <param name="error">The query error, or null.</param>
    /// <param name="completionWork">Optional work performed before notifications.</param>
    /// <param name="callbackArguments">The argument passed to completion work.</param>
    [SuppressMessage("Naming", "CA1716", Justification = "Preserves the canonical virtual method parameter name.")]
    protected virtual void OnQueryFinished(object newData, Exception error, DispatcherOperationCallback completionWork, object callbackArguments)
    {
        if (Dispatcher.CheckAccess())
        {
            UpdateWithNewResult(error, newData, completionWork, callbackArguments);
        }
        else
        {
            _ = Dispatcher.BeginInvoke(() => UpdateWithNewResult(error, newData, completionWork, callbackArguments), DispatcherPriority.Normal);
        }
    }

    /// <summary>Raises property change notifications.</summary>
    /// <param name="e">The notification arguments.</param>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e) => _propertyChanged?.Invoke(this, e);

    /// <summary>Begins an initialization deferral.</summary>
    protected virtual void BeginInit() => ++_deferLevel;

    /// <summary>Ends an initialization deferral.</summary>
    protected virtual void EndInit() => EndDefer();

    /// <summary>Ends one scope and refreshes when its nesting level reaches zero.</summary>
    private void EndDefer()
    {
        --_deferLevel;
        if (_deferLevel != 0)
        {
            return;
        }

        Refresh();
    }

    /// <summary>Commits query state before completion work and ordered notifications.</summary>
    /// <param name="error">The completed query error.</param>
    /// <param name="newData">The completed query result.</param>
    /// <param name="completionWork">Optional completion work.</param>
    /// <param name="callbackArgs">The completion argument.</param>
    private void UpdateWithNewResult(Exception error, object newData, DispatcherOperationCallback completionWork, object callbackArgs)
    {
        var errorChanged = _error != error;
        _error = error;
        if (error is not null)
        {
            newData = null;
            _initialLoadCalled = false;
        }

        _data = newData;
        completionWork?.Invoke(callbackArgs);
        OnPropertyChanged(new(nameof(Data)));
        _dataChanged?.Invoke(this, EventArgs.Empty);
        if (!errorChanged)
        {
            return;
        }

        OnPropertyChanged(new(nameof(Error)));
    }

    /// <summary>Ends a refresh scope at most once.</summary>
    /// <param name="provider">The provider whose scope is active.</param>
    private sealed class DeferHelper(DataSourceProvider provider) : IDisposable
    {
        /// <summary>Stores the provider until its scope has ended successfully.</summary>
        private DataSourceProvider _provider = provider;

        /// <summary>Ends the scope and releases its provider.</summary>
        public void Dispose()
        {
            _provider?.EndDefer();
            _provider = null;
        }
    }
}
#nullable restore
