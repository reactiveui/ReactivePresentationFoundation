// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Reads the "Increase contrast" accessibility setting of macOS.</summary>
internal sealed class MacHighContrastSource : IHighContrastSource
{
    /// <summary>The framework that has the workspace class.</summary>
    private const string AppKit = "/System/Library/Frameworks/AppKit.framework/AppKit";

    /// <summary>The shared workspace; zero when AppKit is not available.</summary>
    private readonly nint _workspace;

    /// <summary>The selector that asks the workspace for the setting.</summary>
    private readonly nint _shouldIncreaseContrast;

    /// <summary>Initializes a new instance of the <see cref="MacHighContrastSource"/> class.</summary>
    internal MacHighContrastSource()
    {
        if (!NativeLibrary.TryLoad(AppKit, out _) || NativeMethods.GetObjectiveCClass("NSWorkspace") is not (not 0 and var workspaceClass))
        {
            return;
        }

        _workspace = NativeMethods.SendObjectiveCMessage(workspaceClass, NativeMethods.RegisterObjectiveCSelector("sharedWorkspace"));
        _shouldIncreaseContrast = NativeMethods.RegisterObjectiveCSelector("accessibilityDisplayShouldIncreaseContrast");
    }

    /// <inheritdoc/>
    public bool IsHighContrast => _workspace != 0 && NativeMethods.SendObjectiveCBooleanMessage(_workspace, _shouldIncreaseContrast);
}
