// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls;

namespace System.Windows.Navigation;

/// <summary>Provides the base class for <see cref="PageFunction{T}"/>.</summary>
[SuppressMessage("Design", "SST1496", Justification = "WPF 10.0 declares PageFunctionBase abstract without abstract members.")]
public abstract class PageFunctionBase : Page
{
    /// <summary>Gets or sets a value indicating whether the page is removed from the journal when it is left.</summary>
    public bool RemoveFromJournal { get; set; } = true;

    /// <summary>Invokes <see cref="Start"/>.</summary>
    internal void CallStart() => Start();

    /// <summary>Called when the page function is navigated to.</summary>
    protected virtual void Start()
    {
    }
}
