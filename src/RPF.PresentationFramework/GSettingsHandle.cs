// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace System.Windows;

/// <summary>Owns a reference to a GLib settings object.</summary>
internal sealed class GSettingsHandle : SafeHandle
{
    /// <summary>Initializes a new instance of the <see cref="GSettingsHandle"/> class.</summary>
    /// <param name="settings">The settings object, whose reference the handle takes over.</param>
    internal GSettingsHandle(nint settings)
        : base(0, true) => SetHandle(settings);

    /// <inheritdoc/>
    public override bool IsInvalid => handle == 0;

    /// <summary>Reads a boolean setting.</summary>
    /// <param name="key">The key of the setting.</param>
    /// <returns>True when the setting is on; false also when the handle is not usable.</returns>
    internal bool ReadBoolean(string key)
    {
        var added = false;
        try
        {
            DangerousAddRef(ref added);
            return !IsInvalid && NativeMethods.GetBooleanSetting(handle, key) != 0;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
        finally
        {
            if (added)
            {
                DangerousRelease();
            }
        }
    }

    /// <inheritdoc/>
    protected override bool ReleaseHandle()
    {
        NativeMethods.ReleaseSettings(handle);
        return true;
    }
}
