// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace DependencyObjectHookFixture;

/// <summary>Uses the canonical protected hook's argument name from an ordinary subclass.</summary>
public sealed class Caller : DependencyObject
{
    /// <summary>Reports a supplied real property-change argument through the base implementation.</summary>
    /// <param name="change">The property-change argument.</param>
    public void Report(DependencyPropertyChangedEventArgs change) => OnPropertyChanged(e: change);
}
