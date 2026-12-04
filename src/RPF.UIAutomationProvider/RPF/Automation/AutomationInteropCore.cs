// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.UiaCore;

/// <summary>Holds the accessibility core that <see cref="System.Windows.Automation.Provider.AutomationInteropProvider"/> calls on a platform that has one.</summary>
/// <remarks>This additive RPF capability has no WPF counterpart.</remarks>
public static class AutomationInteropCore
{
    /// <summary>Stores the installed core.</summary>
    private static IAutomationInteropCore? _current;

    /// <summary>Gets the installed core, or <see langword="null"/> when the platform has none.</summary>
    public static IAutomationInteropCore? Current => Volatile.Read(ref _current);

    /// <summary>Installs or removes the core.</summary>
    /// <param name="core">The core, or <see langword="null"/> to remove it.</param>
    public static void Install(IAutomationInteropCore? core) => Volatile.Write(ref _current, core);
}
