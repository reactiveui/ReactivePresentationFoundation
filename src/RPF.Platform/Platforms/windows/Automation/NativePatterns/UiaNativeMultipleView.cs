// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IMultipleViewProvider"/> over a native <c>IMultipleViewProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeMultipleView(UiaNativePattern pattern) : IMultipleViewProvider
{
    /// <summary>The slot of <c>IMultipleViewProvider::GetViewName</c>.</summary>
    private const int NameSlot = 3;

    /// <summary>The slot of <c>IMultipleViewProvider::SetCurrentView</c>.</summary>
    private const int SetSlot = 4;

    /// <summary>The slot of <c>IMultipleViewProvider::get_CurrentView</c>.</summary>
    private const int CurrentSlot = 5;

    /// <summary>The slot of <c>IMultipleViewProvider::GetSupportedViews</c>.</summary>
    private const int SupportedSlot = 6;

    /// <inheritdoc/>
    public int CurrentView => pattern.GetInt(CurrentSlot);

    /// <inheritdoc/>
    public string GetViewName(int viewId) => pattern.GetStringWith(NameSlot, viewId);

    /// <inheritdoc/>
    public void SetCurrentView(int viewId) => pattern.CallInt(SetSlot, viewId);

    /// <inheritdoc/>
    public int[] GetSupportedViews() => pattern.GetInts(SupportedSlot)!;
}
