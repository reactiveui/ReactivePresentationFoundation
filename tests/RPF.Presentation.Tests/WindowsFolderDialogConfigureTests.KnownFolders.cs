// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the Windows folder dialog's configuration without displaying UI.</summary>
public sealed partial class WindowsFolderDialogConfigureTests
{
    /// <summary>Known-folder places follow WPF's filesystem-path resolution.</summary>
    /// <param name="identifier">The known-folder identifier.</param>
    /// <param name="expected">The expected configuration calls.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("0ac0837c-bbf8-452a-850d-79d08e667ca7", "title,name,options")]
    [Arguments("ffffffff-ffff-ffff-ffff-ffffffffffff", "title,name,options")]
    [Arguments("5e6c858f-0e22-4760-9afe-ea3317b67173", "title,name,options,place")]
    public async Task ConfigureKnownFolderPlaces(string identifier, string expected)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Resolving Shell items requires Windows.");
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        try
        {
            InvokeConfigure(new OpenFolderDialog { CustomPlaces = [new FileDialogCustomPlace(new Guid(identifier))] });
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(string.Join(",", Calls)).IsEqualTo(expected);
    }
}
