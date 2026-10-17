// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
namespace System.Windows.Media.TextFormatting;

#nullable disable

/// <summary>Pairs a value with a character count.</summary>
/// <typeparam name="T">The type of the associated value.</typeparam>
public class TextSpan<T>
{
    /// <summary>Stores the number of characters.</summary>
    private readonly int _length;

    /// <summary>Stores the associated value.</summary>
    private readonly T _value;

    /// <summary>Initializes a value and character count pairing.</summary>
    /// <param name="length">The number of characters in the span.</param>
    /// <param name="value">The value associated with the span.</param>
    public TextSpan(int length, T value)
    {
        _length = length;
        _value = value;
    }

    /// <summary>Gets the number of characters in the span.</summary>
    public int Length => _length;

    /// <summary>Gets the value associated with the span.</summary>
    public T Value => _value;
}
