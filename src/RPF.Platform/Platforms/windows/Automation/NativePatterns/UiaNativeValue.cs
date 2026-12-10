// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IValueProvider"/> over a native <c>IValueProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeValue(UiaNativePattern pattern) : IValueProvider
{
    /// <summary>The slot of <c>IValueProvider::SetValue</c>.</summary>
    private const int SetSlot = 3;

    /// <summary>The slot of <c>IValueProvider::get_Value</c>.</summary>
    private const int ValueSlot = 4;

    /// <summary>The slot of <c>IValueProvider::get_IsReadOnly</c>.</summary>
    private const int ReadOnlySlot = 5;

    /// <inheritdoc/>
    public string Value => pattern.GetString(ValueSlot);

    /// <inheritdoc/>
    public bool IsReadOnly => pattern.GetBool(ReadOnlySlot);

    /// <inheritdoc/>
    public void SetValue(string value) => pattern.SetString(SetSlot, value);
}
