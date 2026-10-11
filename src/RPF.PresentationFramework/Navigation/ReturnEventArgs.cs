// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source, reference and full license accompany this proposal under validation/Guidance.
namespace System.Windows.Navigation;

#nullable disable annotations

/// <summary>Provides a typed return value for structured navigation.</summary>
/// <typeparam name="T">The type of the returned value.</typeparam>
public class ReturnEventArgs<T> : EventArgs
{
    /// <summary>Stores the typed return value.</summary>
    private T _result;

    /// <summary>Initializes a new instance of the <see cref="ReturnEventArgs{T}"/> class.</summary>
    public ReturnEventArgs()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ReturnEventArgs{T}"/> class with the supplied result.</summary>
    /// <param name="result">The value assigned to <see cref="Result"/>.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "The explicit constructor preserves canonical metadata without synthesized attributes.")]
    public ReturnEventArgs(T result)
    {
        _result = result;
    }

    /// <summary>Gets or sets the returned value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without synthesized attributes.")]
    public T Result
    {
        get => _result;
        set => _result = value;
    }
}

#nullable restore annotations
