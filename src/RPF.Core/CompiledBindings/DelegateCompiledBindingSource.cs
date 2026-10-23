// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.CompiledBindings;

/// <summary>Composes generated source delegates with an independently owned notification lifetime.</summary>
/// <typeparam name="TSource">The statically known root type.</typeparam>
/// <typeparam name="TValue">The statically known leaf type.</typeparam>
public sealed class DelegateCompiledBindingSource<TSource, TValue> : ICompiledBindingSource<TValue>
    where TSource : class
{
    /// <summary>The statically generated getter.</summary>
    private readonly Func<TSource, CompiledBindingValue<TValue>> _read;

    /// <summary>The optional statically generated setter.</summary>
    private readonly Func<TSource, TValue, bool>? _write;

    /// <summary>The statically generated route observation callback.</summary>
    private readonly Action<TSource, CompiledBindingObserver>? _observe;

    /// <summary>The current route subscription lifetime.</summary>
    private CompiledBindingObserver? _observer;

    /// <summary>The independently owned source route.</summary>
    private TSource? _source;

    /// <summary>Invalidates obsolete reentrant source work.</summary>
    private ulong _revision;

    /// <summary>Whether this owned lifetime has ended.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="DelegateCompiledBindingSource{TSource, TValue}"/> class.</summary>
    /// <param name="read">The generated getter.</param>
    /// <param name="write">The optional generated setter.</param>
    /// <param name="observe">The optional generated route observer.</param>
    public DelegateCompiledBindingSource(
        Func<TSource, CompiledBindingValue<TValue>> read,
        Func<TSource, TValue, bool>? write,
        Action<TSource, CompiledBindingObserver>? observe)
    {
        ArgumentNullException.ThrowIfNull(read);
        _read = read;
        _write = write;
        _observe = observe;
    }

    /// <inheritdoc/>
    public event EventHandler? Changed;

    /// <inheritdoc/>
    public void SetSource(object? source)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var typed = source as TSource;
        if (ReferenceEquals(typed, _source))
        {
            return;
        }

        _revision++;
        _source = typed;
        DetachObserver();
    }

    /// <inheritdoc/>
    public bool TryGetValue(out TValue value)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        value = default!;
        var source = _source;
        var revision = ++_revision;
        DetachObserver();
        if (source is null)
        {
            return false;
        }

        var observerReference = new WeakReference<CompiledBindingObserver>(null!);
        var observer = new CompiledBindingObserver(CreateWeakNotification(observerReference));
        observerReference.SetTarget(observer);
        _observer = observer;
        try
        {
            _observe?.Invoke(source, observer);
            if (_disposed || revision != _revision)
            {
                observer.Dispose();
                return false;
            }

            var result = _read(source);
            if (_disposed || revision != _revision || !result.HasValue)
            {
                return false;
            }

            value = result.Value;
            return true;
        }
        catch
        {
            observer.Dispose();
            throw;
        }
    }

    /// <inheritdoc/>
    public bool TrySetValue(TValue value)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_source is not { } source || _write is null)
        {
            return false;
        }

        var written = _write(source, value);
        return written && !_disposed && ReferenceEquals(source, _source);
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
        _source = null;
        Changed = null;
        DetachObserver();
    }

    /// <summary>Detaches the previous chain before any new application getter executes.</summary>
    private void DetachObserver()
    {
        var observer = _observer;
        _observer = null;
        observer?.Dispose();
    }

    /// <summary>Prevents an observed model from retaining an abandoned binding target.</summary>
    /// <param name="observerReference">The weak subscription lifetime to retire after its source is collected.</param>
    /// <returns>A callback retaining only a weak source identity.</returns>
    private Action CreateWeakNotification(WeakReference<CompiledBindingObserver> observerReference)
    {
        var reference = new WeakReference<DelegateCompiledBindingSource<TSource, TValue>>(this);
        return () =>
        {
            if (!reference.TryGetTarget(out var source))
            {
                if (observerReference.TryGetTarget(out var observer))
                {
                    observer.Dispose();
                }

                return;
            }

            source.Changed?.Invoke(source, EventArgs.Empty);
        };
    }
}
