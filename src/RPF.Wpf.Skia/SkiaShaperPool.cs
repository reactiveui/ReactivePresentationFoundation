// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Retains a bounded number of exclusively leased shapers for process-lifetime faces.</summary>
/// <param name="capacity">The maximum number of idle shapers to retain.</param>
/// <param name="factory">An optional factory for native shapers.</param>
internal sealed class SkiaShaperPool(int capacity, Func<SKTypeface, SkiaFeatureShaper>? factory = null) : IDisposable
{
    /// <summary>Synchronizes the idle shaper collection.</summary>
    private readonly FontCacheLock _gate = new();

    /// <summary>Creates shapers when no idle instance is available.</summary>
    private readonly Func<SKTypeface, SkiaFeatureShaper> _factory = factory ?? CreateShaper;

    /// <summary>Stores idle shapers by the identity of their process-lifetime typeface.</summary>
    private readonly Dictionary<SKTypeface, Stack<SkiaFeatureShaper>> _idle = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Tracks retained shapers across all faces.</summary>
    private int _retainedCount;

    /// <summary>Prevents retention after disposal.</summary>
    private bool _disposed;

    /// <summary>Gets the count of idle retained shapers.</summary>
    internal int RetainedCount
    {
        get
        {
            lock (_gate)
            {
                return _retainedCount;
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            foreach (var available in _idle.Values)
            {
                foreach (var shaper in available)
                {
                    shaper.Dispose();
                }
            }

            _idle.Clear();
            _retainedCount = 0;
        }
    }

    /// <summary>Shapes with a shaper used by only this caller for the duration of the operation.</summary>
    /// <param name="buffer">The unshaped caller-owned buffer.</param>
    /// <param name="font">The caller-owned font.</param>
    /// <param name="canReuse">Whether the font face has process-lifetime ownership.</param>
    /// <param name="features">The optional OpenType features.</param>
    /// <returns>The shaped managed result.</returns>
    internal SkiaShapingResult Shape(HarfBuzzSharp.Buffer buffer, SKFont font, bool canReuse, HarfBuzzSharp.Feature[]? features = null)
    {
        var face = font.Typeface;
        SkiaFeatureShaper? shaper = null;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (canReuse && _idle.TryGetValue(face, out var available))
            {
                shaper = available.Pop();
                _retainedCount--;
                if (available.Count == 0)
                {
                    _ = _idle.Remove(face);
                }
            }
        }

        shaper ??= _factory(face);
        var completed = false;
        try
        {
            var result = shaper.Shape(buffer, font, features);
            completed = true;
            return result;
        }
        finally
        {
            Return(face, shaper, canReuse && completed);
        }
    }

    /// <summary>Creates a native shaper for the requested face.</summary>
    /// <param name="face">The requested face.</param>
    /// <returns>The newly owned shaper.</returns>
    private static SkiaFeatureShaper CreateShaper(SKTypeface face) => new(face);

    /// <summary>Retains an eligible idle shaper or disposes it when the pool is full or closed.</summary>
    /// <param name="face">The process-lifetime face used by the shaper.</param>
    /// <param name="shaper">The returned exclusive lease.</param>
    /// <param name="canReuse">Whether the face can safely be retained.</param>
    private void Return(SKTypeface face, SkiaFeatureShaper shaper, bool canReuse)
    {
        lock (_gate)
        {
            if (!_disposed && canReuse && _retainedCount < capacity)
            {
                ref var available = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_idle, face, out _);
                available ??= new();
                available.Push(shaper);
                _retainedCount++;
                return;
            }
        }

        shaper.Dispose();
    }
}
