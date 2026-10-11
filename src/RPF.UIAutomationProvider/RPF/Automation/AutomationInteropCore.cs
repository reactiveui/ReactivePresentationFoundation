// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace RPF.UiaCore;

/// <summary>Holds the accessibility core that <see cref="System.Windows.Automation.Provider.AutomationInteropProvider"/> calls on a platform that has one.</summary>
/// <remarks>This additive RPF capability has no WPF counterpart.</remarks>
public static class AutomationInteropCore
{
    /// <summary>The identifier of the text edit text changed event of Windows UI Automation.</summary>
    internal const int TextEditTextChangedEventId = 20_032;

    /// <summary>Stores the installed core.</summary>
    private static IAutomationInteropCore? _current;

    /// <summary>Gets the installed core, or <see langword="null"/> when the platform has none.</summary>
    public static IAutomationInteropCore? Current => Volatile.Read(ref _current);

    /// <summary>Installs or removes the core.</summary>
    /// <param name="core">The core, or <see langword="null"/> to remove it.</param>
    public static void Install(IAutomationInteropCore? core) => Volatile.Write(ref _current, core);

    /// <summary>Raises the event that the text of a text edit control changed, when a client asked for it.</summary>
    /// <param name="provider">The provider of the text edit control.</param>
    /// <param name="changeType">The kind of change.</param>
    /// <param name="changedData">The text that changed, or <see langword="null"/> when it is not reported.</param>
    public static void RaiseTextEditTextChangedEvent(IRawElementProviderSimple provider, TextEditChangeType changeType, string[]? changedData)
    {
        ArgumentNullException.ThrowIfNull(provider);
        if (Current is { ClientsAreListening: true } core && core.IsEventAdvised(TextEditTextChangedEventId))
        {
            core.RaiseTextEditTextChangedEvent(provider, changeType, changedData);
        }
    }
}
