// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows.Tests;

/// <summary>A text range whose selection calls fail as a disabled or removed element does.</summary>
/// <param name="name">The name that the log entries carry.</param>
/// <param name="log">The log that the calls are written to.</param>
internal sealed class FakeUiaFailingText(string name, List<string> log) : FakeUiaText(name, log), ITextRangeProvider
{
    /// <summary>Fails as a disabled element does.</summary>
    /// <exception cref="ElementNotEnabledException">Always.</exception>
    public new void Select() => throw new ElementNotEnabledException();

    /// <summary>Fails as a removed element does.</summary>
    /// <exception cref="ElementNotAvailableException">Always.</exception>
    public new void AddToSelection() => throw new ElementNotAvailableException();
}
