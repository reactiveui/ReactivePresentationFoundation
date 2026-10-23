// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.CompiledBindings;

/// <summary>Coordinates typed source transfer, reentrancy, dirty state, and one-time roots.</summary>
/// <typeparam name="T">The source leaf type.</typeparam>
public sealed class CompiledBindingController<T> : IDisposable
{
    /// <summary>Bounds getters that continuously invalidate their own source route.</summary>
    private const int TransferPassLimit = 32;

    /// <summary>The independently owned source route.</summary>
    private readonly ICompiledBindingSource<T> _source;

    /// <summary>The resolved transfer direction.</summary>
    private readonly CompiledBindingDirection _direction;

    /// <summary>The resolved source update policy.</summary>
    private readonly CompiledBindingUpdateTrigger _trigger;

    /// <summary>The target publication callback.</summary>
    private readonly Action<CompiledBindingValue<T>> _publish;

    /// <summary>The typed reverse conversion callback.</summary>
    private readonly Func<CompiledBindingValue<T>> _readTarget;

    /// <summary>The owner dispatcher callback.</summary>
    private readonly Action<Action> _dispatch;

    /// <summary>The retained source root identity.</summary>
    private object? _root;

    /// <summary>Whether a root has been assigned.</summary>
    private bool _hasRoot;

    /// <summary>Whether this root has completed its one-time transfer.</summary>
    private bool _oneTimeTransferred;

    /// <summary>Prevents nested target transfer loops.</summary>
    private bool _transferring;

    /// <summary>Prevents nested source writes.</summary>
    private bool _writing;

    /// <summary>Records a notification received during a transfer.</summary>
    private bool _pending;

    /// <summary>Whether source observation is suspended.</summary>
    private bool _suspended;

    /// <summary>Whether this owned lifetime has ended.</summary>
    private bool _disposed;

    /// <summary>Invalidates obsolete reentrant source work.</summary>
    private ulong _revision;

    /// <summary>Initializes a new instance of the <see cref="CompiledBindingController{T}"/> class.</summary>
    /// <param name="source">The independently owned source.</param>
    /// <param name="direction">The resolved transfer direction.</param>
    /// <param name="trigger">The resolved update trigger.</param>
    /// <param name="publish">Publishes an available or unavailable target value.</param>
    /// <param name="readTarget">Converts the current target value back to the source type.</param>
    /// <param name="dispatch">Runs source notifications on the owner's dispatcher.</param>
    public CompiledBindingController(
        ICompiledBindingSource<T> source,
        CompiledBindingDirection direction,
        CompiledBindingUpdateTrigger trigger,
        Action<CompiledBindingValue<T>> publish,
        Func<CompiledBindingValue<T>> readTarget,
        Action<Action> dispatch)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(publish);
        ArgumentNullException.ThrowIfNull(readTarget);
        ArgumentNullException.ThrowIfNull(dispatch);
        _source = source;
        _direction = direction;
        _trigger = trigger;
        _publish = publish;
        _readTarget = readTarget;
        _dispatch = dispatch;
        _source.Changed += SourceChanged;
    }

    /// <summary>Gets whether the target has an uncommitted edit.</summary>
    public bool IsDirty { get; private set; }

    /// <summary>Gets whether target writes are supported.</summary>
    public bool WritesSource => _direction is CompiledBindingDirection.TwoWay or CompiledBindingDirection.OneWayToSource;

    /// <summary>Gets whether application source work may run.</summary>
    private bool IsActive => !_disposed && !_suspended;

    /// <summary>Refreshes the source context and performs the mode's initial transfer.</summary>
    /// <param name="root">The current source root.</param>
    public void SetSource(object? root)
    {
        if (_disposed || _suspended)
        {
            return;
        }

        if (!_hasRoot || !ReferenceEquals(root, _root))
        {
            _revision++;
            _root = root;
            _hasRoot = true;
            _oneTimeTransferred = false;
            _source.SetSource(root);
        }

        if (_direction == CompiledBindingDirection.OneWayToSource)
        {
            UpdateSource();
        }
        else
        {
            Transfer(false);
        }
    }

    /// <summary>Marks an accepted target edit and applies its update policy.</summary>
    public void TargetChanged()
    {
        if (_disposed || _suspended || _transferring || _writing || !WritesSource)
        {
            return;
        }

        _revision++;
        IsDirty = true;
        if (_trigger != CompiledBindingUpdateTrigger.PropertyChanged)
        {
            return;
        }

        UpdateSource();
    }

    /// <summary>Commits a pending edit for the lost-focus policy.</summary>
    public void LostFocus()
    {
        if (_trigger != CompiledBindingUpdateTrigger.LostFocus || !IsDirty)
        {
            return;
        }

        UpdateSource();
    }

    /// <summary>Explicitly refreshes the target, including a one-time binding.</summary>
    public void UpdateTarget() => Transfer(true);

    /// <summary>Explicitly converts and writes the current target value.</summary>
    public void UpdateSource()
    {
        if (_disposed || _suspended || _writing || !WritesSource)
        {
            return;
        }

        var written = false;
        _writing = true;
        try
        {
            written = WriteProposedValue();
        }
        finally
        {
            _writing = false;
        }

        if (!written || _direction != CompiledBindingDirection.TwoWay)
        {
            return;
        }

        Transfer(true);
    }

    /// <summary>Detaches source notifications while the target is unloaded.</summary>
    public void Suspend()
    {
        if (_disposed || _suspended)
        {
            return;
        }

        _revision++;
        _suspended = true;
        _source.SetSource(null);
    }

    /// <summary>Restores source observation after loading.</summary>
    /// <param name="root">The target's current source context.</param>
    public void Resume(object? root)
    {
        if (_disposed)
        {
            return;
        }

        _suspended = false;
        _source.SetSource(root);
        SetSource(root);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _revision++;
        _source.Changed -= SourceChanged;
        _source.Dispose();
        _root = null;
    }

    /// <summary>Queues notifications before accessing source properties on the owning thread.</summary>
    /// <param name="sender">The changed source.</param>
    /// <param name="args">The change notification.</param>
    private void SourceChanged(object? sender, EventArgs args)
    {
        if (_direction == CompiledBindingDirection.OneWayToSource)
        {
            return;
        }

        _dispatch(() => Transfer(false));
    }

    /// <summary>Converts and commits one proposal while retaining reentrant root authority.</summary>
    /// <returns>Whether this invocation wrote the current source.</returns>
    private bool WriteProposedValue()
    {
        var revision = _revision;
        var proposed = _readTarget();
        if (!IsActive || revision != _revision || !proposed.HasValue)
        {
            return false;
        }

        if (!_source.TrySetValue(proposed.Value) || !IsActive || revision != _revision)
        {
            return false;
        }

        IsDirty = false;
        return true;
    }

    /// <summary>Transfers available values with a bounded reentrant retry loop.</summary>
    /// <param name="force">Whether an explicit refresh bypasses one-time retention.</param>
    private void Transfer(bool force)
    {
        if (!IsActive || _direction == CompiledBindingDirection.OneWayToSource || RetainsOneTimeValue(force))
        {
            return;
        }

        if (_transferring || _writing)
        {
            _pending = true;
            return;
        }

        _transferring = true;
        try
        {
            for (var pass = 0; pass < TransferPassLimit; pass++)
            {
                if (TransferPass())
                {
                    return;
                }
            }

            throw new InvalidOperationException("The compiled source continuously changed during target transfer.");
        }
        finally
        {
            _transferring = false;
        }
    }

    /// <summary>Checks retention without increasing transfer-loop branching.</summary>
    /// <param name="force">Whether this is an explicit refresh.</param>
    /// <returns>Whether a one-time result remains current.</returns>
    private bool RetainsOneTimeValue(bool force) => _direction == CompiledBindingDirection.OneTime && _oneTimeTransferred && !force;

    /// <summary>Runs one read and publication under the source-root revision.</summary>
    /// <returns>Whether transfer completed or its lifetime ended.</returns>
    private bool TransferPass()
    {
        _pending = false;
        var revision = _revision;
        var available = _source.TryGetValue(out var value);
        if (!IsActive)
        {
            return true;
        }

        if (revision != _revision || _pending)
        {
            return false;
        }

        _publish(available ? new(value) : default);
        if (revision == _revision && !_disposed)
        {
            _oneTimeTransferred = true;
            IsDirty = false;
        }

        return !_pending || !IsActive;
    }
}
