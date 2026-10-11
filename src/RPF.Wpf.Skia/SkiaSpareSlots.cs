// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Keeps a bounded number of idle objects of one renderer for reuse.</summary>
/// <typeparam name="T">The kind of object kept.</typeparam>
/// <remarks>The slots are exchanged atomically, so renders of one renderer on several threads never take the same object.</remarks>
internal sealed class SkiaSpareSlots<T>
    where T : class
{
    /// <summary>The idle objects, or null for an empty slot.</summary>
    private readonly T?[] _slots;

    /// <summary>Initializes a new instance of the <see cref="SkiaSpareSlots{T}"/> class.</summary>
    /// <param name="capacity">The most objects kept.</param>
    internal SkiaSpareSlots(int capacity) => _slots = new T?[capacity];

    /// <summary>Takes an idle object.</summary>
    /// <returns>The object, or null when none is idle.</returns>
    internal T? Take()
    {
        var slots = _slots;
        for (var index = 0; index < slots.Length; index++)
        {
            if (Volatile.Read(ref slots[index]) is not null && Interlocked.Exchange(ref slots[index], null) is { } item)
            {
                return item;
            }
        }

        return null;
    }

    /// <summary>Takes an idle object that the caller can use, and leaves the others where they are.</summary>
    /// <param name="usable">Tells whether the caller can use an object.</param>
    /// <returns>The object, or null when no usable object is idle.</returns>
    internal T? Take(Func<T, bool> usable)
    {
        var slots = _slots;
        for (var index = 0; index < slots.Length; index++)
        {
            if (Volatile.Read(ref slots[index]) is { } candidate && usable(candidate) &&
                ReferenceEquals(Interlocked.CompareExchange(ref slots[index], null, candidate), candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Keeps an idle object in the first empty slot.</summary>
    /// <param name="item">The object, which the caller no longer uses.</param>
    /// <returns>False when every slot is taken and the object was not kept.</returns>
    internal bool Keep(T item)
    {
        var slots = _slots;
        for (var index = 0; index < slots.Length; index++)
        {
            if (Interlocked.CompareExchange(ref slots[index], item, null) is null)
            {
                return true;
            }
        }

        return false;
    }
}
