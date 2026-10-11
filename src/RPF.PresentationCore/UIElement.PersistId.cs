// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>Provides the legacy persistence identifier for a presentation element.</summary>
public partial class UIElement
{
    /// <summary>Stores the identifier assigned by the parser or journaling system.</summary>
    private int _persistId;

    /// <summary>Gets the identifier used to identify this element during parsing and journaling.</summary>
    /// <remarks>The value is not defined and is not serialized.</remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [SuppressMessage("Compatibility", "SST2310", Justification = "WPF retains this obsolete public property as part of its API contract.")]
    [Obsolete("PersistId is an obsolete property and may be removed in a future release.  The value of this property is not defined.")]
    public int PersistId
    {
        get => _persistId;
    }

    /// <summary>Assigns the identifier used to identify this element during parsing and journaling.</summary>
    /// <param name="value">The identifier to store.</param>
    /// <remarks>The value is not validated and is not exposed as a serializable property setter.</remarks>
    internal void SetPersistId(int value) => _persistId = value;
}
