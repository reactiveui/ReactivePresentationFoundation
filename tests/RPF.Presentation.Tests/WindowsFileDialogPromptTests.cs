// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;

namespace RPF.Presentation.Tests;

/// <summary>Checks the focus transaction used by Windows file-dialog warnings.</summary>
public sealed class WindowsFileDialogPromptTests
{
    /// <summary>A representative focused window handle.</summary>
    private const int FocusHandle = 42;

    /// <summary>Only Yes accepts a confirmation, and focus is restored afterwards.</summary>
    /// <param name="result">The result returned by the warning.</param>
    /// <param name="expected">Whether the confirmation should succeed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(MessageBoxResult.Yes, true)]
    [Arguments(MessageBoxResult.No, false)]
    [Arguments(MessageBoxResult.OK, false)]
    public async Task ResultAndFocusArePreserved(MessageBoxResult result, bool expected)
    {
        var calls = new List<string>();
        nint restored = 0;
        var accepted = Show(
            () =>
            {
                calls.Add("get");
                return FocusHandle;
            },
            value =>
            {
                calls.Add("restore");
                restored = value;
                return 0;
            },
            () =>
            {
                calls.Add("show");
                return result;
            });

        await Assert.That(accepted).IsEqualTo(expected);
        await Assert.That(restored).IsEqualTo((nint)FocusHandle);
        await Assert.That(string.Join(",", calls)).IsEqualTo("get,show,restore");
    }

    /// <summary>Focus is restored even if displaying the warning throws.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExceptionStillRestoresFocus()
    {
        nint restored = 0;
        var error = new InvalidOperationException("warning failed");
        var thrown = await Assert.That(() => Show(
            static () => FocusHandle,
            value =>
            {
                restored = value;
                return 0;
            },
            () => throw error)).Throws<InvalidOperationException>();

        await Assert.That(thrown).IsSameReferenceAs(error);
        await Assert.That(restored).IsEqualTo((nint)FocusHandle);
    }

    /// <summary>Invokes the internal focus transaction with test callbacks.</summary>
    /// <param name="getFocus">Reads the focused window.</param>
    /// <param name="setFocus">Restores the focused window.</param>
    /// <param name="show">Shows the warning.</param>
    /// <returns>Whether the confirmation succeeded.</returns>
    private static bool Show(Func<nint> getFocus, Func<nint, nint> setFocus, Func<MessageBoxResult> show)
    {
        var type = typeof(Microsoft.Win32.FileDialog).Assembly.GetType("Microsoft.Win32.WindowsFileDialogPrompts", throwOnError: true)!;
        var method = type.GetMethod("ShowWithFocusRestore", BindingFlags.NonPublic | BindingFlags.Static)!;
        try
        {
            return (bool)method.Invoke(null, [getFocus, setFocus, show])!;
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }
}
