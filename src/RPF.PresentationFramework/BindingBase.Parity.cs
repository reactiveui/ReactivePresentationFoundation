// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Parity members for binding definitions.</summary>
public abstract partial class BindingBase
{
    /// <summary>Gets or sets the milliseconds to wait after a property change before updating the source.</summary>
    [DefaultValue(0)]
    public int Delay
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            CheckSealed();
            field = value;
        }
    }
}
