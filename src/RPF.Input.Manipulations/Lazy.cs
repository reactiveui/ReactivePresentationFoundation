// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0. See ../DOTNET-WPF-LICENSE.txt.

using System;

#nullable disable
namespace System.Windows.Input.Manipulations;

/// <summary>Stores an explicit value or evaluates and caches a value on its first successful read.</summary>
/// <typeparam name="T">The stored value type.</typeparam>
/// <remarks>This source-local helper is not thread-safe.</remarks>
internal sealed class Lazy<T>
{
    /// <summary>Stores the get value.</summary>
    private Func<T> _getValue;

    /// <summary>Stores the value.</summary>
    private T _value;

    /// <summary>Stores the got value.</summary>
    private bool _gotValue;

    /// <summary>Initializes a new instance of the <see cref="Lazy{T}"/> class.</summary>
    /// <param name="getValue">The get value.</param>
    public Lazy(Func<T> getValue)
    {
        _getValue = getValue;
        _gotValue = false;
    }

    /// <summary>Initializes a new instance of the <see cref="Lazy{T}"/> class.</summary>
    /// <param name="value">The value.</param>
    public Lazy(T value)
    {
        _value = value;
        _gotValue = true;
    }

    /// <summary>Gets the explicit value or caches the first successful evaluation.</summary>
    public T Value
    {
        get
        {
            if (!_gotValue)
            {
                _value = _getValue();
                _getValue = null;
                _gotValue = true;
            }

            return _value;
        }
    }
}
