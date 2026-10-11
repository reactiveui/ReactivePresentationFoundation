// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="ISynchronizedInputProvider"/> over a native <c>ISynchronizedInputProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeSynchronizedInput(UiaNativePattern pattern) : ISynchronizedInputProvider
{
    /// <summary>The slot of <c>ISynchronizedInputProvider::StartListening</c>.</summary>
    private const int StartSlot = 3;

    /// <summary>The slot of <c>ISynchronizedInputProvider::Cancel</c>.</summary>
    private const int CancelSlot = 4;

    /// <inheritdoc/>
    public void StartListening(SynchronizedInputType inputType) => pattern.CallInt(StartSlot, (int)inputType);

    /// <inheritdoc/>
    public void Cancel() => pattern.Call(CancelSlot);
}
