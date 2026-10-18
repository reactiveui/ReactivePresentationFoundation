// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls;

/// <summary>Describes a change to editable text content.</summary>
public class TextChange
{
    /// <summary>The position at which the text changed.</summary>
    private int _offset;

    /// <summary>The number of added characters.</summary>
    private int _addedLength;

    /// <summary>The number of removed characters.</summary>
    private int _removedLength;

    /// <summary>Initializes a new instance of the <see cref="TextChange"/> class.</summary>
    internal TextChange()
    {
    }

    /// <summary>Gets the zero-based character offset of the change.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical WPF accessor metadata.")]
    public int Offset
    {
        get => _offset;
        internal set => _offset = value;
    }

    /// <summary>Gets the number of characters added.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical WPF accessor metadata.")]
    public int AddedLength
    {
        get => _addedLength;
        internal set => _addedLength = value;
    }

    /// <summary>Gets the number of characters removed.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical WPF accessor metadata.")]
    public int RemovedLength
    {
        get => _removedLength;
        internal set => _removedLength = value;
    }
}
