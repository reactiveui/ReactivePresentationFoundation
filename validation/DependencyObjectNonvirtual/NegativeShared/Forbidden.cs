// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace DependencyObjectNonvirtualFixture;

/// <summary>Attempts four public overrides prohibited by the genuine WPF contract.</summary>
public class Forbidden : DependencyObject
{
    /// <summary>Gets the actual number of intercepted public calls.</summary>
    public int Calls { get; private set; }

    /// <inheritdoc/>
    public override object? GetValue(DependencyProperty dp)
    {
        Calls++;
        return base.GetValue(dp);
    }

    /// <inheritdoc/>
    public override void SetValue(DependencyProperty dp, object? value)
    {
        Calls++;
        base.SetValue(dp, value);
    }

    /// <inheritdoc/>
    public override void ClearValue(DependencyProperty dp)
    {
        Calls++;
        base.ClearValue(dp);
    }

    /// <inheritdoc/>
    public override void SetCurrentValue(DependencyProperty dp, object? value)
    {
        Calls++;
        base.SetCurrentValue(dp, value);
    }
}
