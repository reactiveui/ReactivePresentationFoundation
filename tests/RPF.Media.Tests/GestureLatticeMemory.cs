// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Ink.GestureRecognition;

namespace RPF.Media.Tests;

/// <summary>Lays out a lattice of the Tablet PC recognizer in unmanaged memory, as the library does, and frees it.</summary>
internal sealed class GestureLatticeMemory : IDisposable
{
    /// <summary>The identifier of the property that holds the confidence level of an element.</summary>
    internal static readonly Guid ConfidenceLevelId = new("7DFE11A7-FB5D-4958-8765-154ADF0D833F");

    /// <summary>The blocks of memory to free.</summary>
    private readonly List<nint> _blocks = [];

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var block in _blocks)
        {
            Marshal.FreeHGlobal(block);
        }

        _blocks.Clear();
    }

    /// <summary>Stores a structure in memory.</summary>
    /// <typeparam name="T">The type of the structure.</typeparam>
    /// <param name="value">The structure.</param>
    /// <returns>The address.</returns>
    internal nint Allocate<T>(T value)
        where T : struct
    {
        var address = Marshal.AllocHGlobal(Marshal.SizeOf<T>());
        _blocks.Add(address);
        Marshal.StructureToPtr(value, address, false);
        return address;
    }

    /// <summary>Stores an array of structures in memory.</summary>
    /// <typeparam name="T">The type of the structures.</typeparam>
    /// <param name="values">The structures.</param>
    /// <returns>The address of the first.</returns>
    internal nint AllocateArray<T>(T[] values)
        where T : struct
    {
        var size = Marshal.SizeOf<T>();
        var address = Marshal.AllocHGlobal(size * values.Length);
        _blocks.Add(address);
        for (var index = 0; index < values.Length; index++)
        {
            Marshal.StructureToPtr(values[index], address + (index * size), false);
        }

        return address;
    }

    /// <summary>Stores 64-bit integers in memory.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The address of the first.</returns>
    internal nint AllocateLongs(long[] values)
    {
        var address = Marshal.AllocHGlobal(sizeof(long) * values.Length);
        _blocks.Add(address);
        Marshal.Copy(values, 0, address, values.Length);
        return address;
    }

    /// <summary>Stores pointers in memory.</summary>
    /// <param name="values">The pointers.</param>
    /// <returns>The address of the first.</returns>
    internal nint AllocatePointers(nint[] values)
    {
        var address = Marshal.AllocHGlobal(nint.Size * values.Length);
        _blocks.Add(address);
        Marshal.Copy(values, 0, address, values.Length);
        return address;
    }

    /// <summary>Makes an element that holds a character with a confidence level.</summary>
    /// <param name="character">The character.</param>
    /// <param name="level">The confidence level, or null for an element that has no confidence property.</param>
    /// <param name="type">The type of the element.</param>
    /// <returns>The element.</returns>
    internal GestureLatticeElement Element(char character, uint? level, ushort type = 1)
    {
        var element = new GestureLatticeElement { Type = type, Data = character };
        if (level is not { } value)
        {
            return element;
        }

        var property = Allocate(new GestureLatticeProperty { Id = ConfidenceLevelId, ValueSize = sizeof(uint), Value = Allocate(value) });
        element.Properties = new() { Count = 1, Items = AllocatePointers([property]) };
        return element;
    }

    /// <summary>Makes a lattice with columns of elements, of which some are the best result.</summary>
    /// <param name="columns">The elements of each column.</param>
    /// <param name="best">The indexes of the columns of the best result.</param>
    /// <returns>The address of the lattice.</returns>
    internal nint Lattice(GestureLatticeElement[][] columns, long[] best)
    {
        var native = new GestureLatticeColumn[columns.Length];
        for (var index = 0; index < columns.Length; index++)
        {
            native[index] = new() { ElementCount = (uint)columns[index].Length, Elements = AllocateArray(columns[index]) };
        }

        return Allocate(new GestureLattice
        {
            ColumnCount = (uint)native.Length,
            Columns = AllocateArray(native),
            BestResultColumnCount = (uint)best.Length,
            BestResultColumns = AllocateLongs(best),
        });
    }
}
