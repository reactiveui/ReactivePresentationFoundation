// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace RPF.Presentation.Tests;

/// <summary>Checks Windows folder validation against an actual sharing violation.</summary>
public sealed partial class OpenFolderDialogWindowsNativeTests
{
    /// <summary>Read, write and delete sharing flags for the verification open.</summary>
    private const uint ShareAll = 7;

    /// <summary>Windows error code for a conflicting share mode.</summary>
    private const int SharingViolation = 32;

    /// <summary>Missing and malformed names are rejected before FolderOk for either setting.</summary>
    /// <param name="validate">The ValidateNames value.</param>
    /// <param name="malformed">Whether to submit an invalid Windows folder name.</param>
    /// <returns>The asynchronous test.</returns>
    /// <remarks>Submit the prefilled name, verify the native warning, dismiss it, then cancel the chooser.</remarks>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task NativeInvalidFolderIsRejectedRegardlessOfValidateNames(bool validate, bool malformed)
    {
        if (!Enabled())
        {
            Skip.Test(SkipReason);
            return;
        }

        var root = CreateFolders();
        try
        {
            var name = malformed ? "invalid|folder" : Path.Combine(root.FullName, "missing-folder");
            var observation = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(root.FullName, $"invalid folder {validate} {malformed}");
                dialog.ValidateNames = validate;
                dialog.FolderName = name;
                var calls = 0;
                dialog.FolderOk += (_, _) => calls++;
                return (Result: dialog.ShowDialog(), Calls: calls, Name: dialog.FolderName);
            });

            await Assert.That(observation.Result).IsFalse();
            await Assert.That(observation.Calls).IsEqualTo(0);
            await Assert.That(observation.Name).IsEqualTo(name);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A locked folder follows native WPF: the Shell raises no alert and FolderOk runs once, with either validation setting.</summary>
    /// <param name="validate">The ValidateNames value.</param>
    /// <returns>The asynchronous test.</returns>
    /// <remarks>In the titled chooser, submit the prefilled name, accept the prefilled name; no alert appears.</remarks>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeSharingViolationPreventsFolderAcceptance(bool validate)
    {
        if (!Enabled())
        {
            Skip.Test(SkipReason);
            return;
        }

        var root = CreateFolders();
        try
        {
            var path = Path.Combine(root.FullName, FirstName);
            using var locked = FolderSharingNative.OpenDirectory(path, 0);
            await Assert.That(locked.IsInvalid).IsFalse();
            using var check = FolderSharingNative.OpenDirectory(path, ShareAll);
            var error = Marshal.GetLastPInvokeError();
            await Assert.That(check.IsInvalid).IsTrue();
            await Assert.That(error).IsEqualTo(SharingViolation);

            var observation = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(root.FullName, $"sharing validation {validate}");
                dialog.ValidateNames = validate;
                dialog.FolderName = path;
                var calls = 0;
                dialog.FolderOk += (_, _) => calls++;
                return (Result: dialog.ShowDialog(), Calls: calls, Name: dialog.FolderName);
            });

            // Native WPF on Windows 11 build 26300 shows no sharing-violation alert and accepts the folder.
            await Assert.That(observation.Result).IsTrue();
            await Assert.That(observation.Calls).IsEqualTo(1);
            await Assert.That(observation.Name).IsEqualTo(path);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Opens owned test directories with a controlled Windows share mode.</summary>
    private static partial class FolderSharingNative
    {
        /// <summary>Open an existing object.</summary>
        private const uint OpenExisting = 3;

        /// <summary>Opens a directory for reading.</summary>
        /// <param name="path">The directory path.</param>
        /// <param name="share">The Windows share flags.</param>
        /// <returns>The owned handle, which may be invalid.</returns>
        internal static SafeFileHandle OpenDirectory(string path, uint share) =>
            CreateFile(path, 0x80000000, share, 0, OpenExisting, 0x02000000, 0);

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
        private static partial SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);
    }
}
