// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Fills the function table of an interface one method after another, behind the three methods of <c>IUnknown</c>.</summary>
internal sealed unsafe class UiaVtableBuilder
{
    /// <summary>The number of methods the table holds after <c>IUnknown</c>.</summary>
    private readonly int _methods;

    /// <summary>The index of the next free slot.</summary>
    private int _next = ComCallable.UnknownSlots;

    /// <summary>Initializes a new instance of the <see cref="UiaVtableBuilder"/> class.</summary>
    /// <param name="methods">The number of methods of the interface, not counting <c>IUnknown</c>.</param>
    internal UiaVtableBuilder(int methods)
    {
        _methods = methods;
        Table = UiaComObject.NewVtable(ComCallable.UnknownSlots + methods);
    }

    /// <summary>Gets the function table, which is never freed.</summary>
    internal nint* Table { get; }

    /// <summary>Adds the next method.</summary>
    /// <param name="function">The address of the function.</param>
    internal void Add(nint function)
    {
        if (_next >= ComCallable.UnknownSlots + _methods)
        {
            throw new InvalidOperationException("The function table is full.");
        }

        Table[_next] = function;
        _next++;
    }
}
