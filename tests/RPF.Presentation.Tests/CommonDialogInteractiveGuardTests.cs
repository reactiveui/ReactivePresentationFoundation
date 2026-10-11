// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the common-dialog interactive guard and null-owner dispatch.</summary>
public sealed class CommonDialogInteractiveGuardTests
{
    /// <summary>The number of overloads checked by the permission-failure probe.</summary>
    private const int CheckedOverloads = 3;

    /// <summary>The guard rejects noninteractive presentation with the WPF message.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task GuardRejectsNoninteractivePresentation()
    {
        var method = typeof(CommonDialog).GetMethod("EnsureInteractive", BindingFlags.NonPublic | BindingFlags.Static)!;
        var guard = method.CreateDelegate<Action<bool>>();
        guard(true);
        InvalidOperationException? failure = null;
        try
        {
            guard(false);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.Message).IsEqualTo("Cannot show a file dialog unless the application is running in UserInteractive mode.");
    }

    /// <summary>A null owner invokes the virtual parameterless overload after the permission hook.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NullOwnerDelegatesToVirtualShowDialog()
    {
        var dialog = new OverrideDialog();
        var result = dialog.ShowDialog(null!);
        await Assert.That(result).IsTrue();
        await Assert.That(dialog.Trace).IsEqualTo("permission,override");
    }

    /// <summary>Permission failures occur before owner resolution or native presentation.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PermissionFailurePrecedesPresentation()
    {
        var dialog = new PermissionFailureDialog();
        var owner = new Window();
        await Assert.That(() => dialog.ShowDialog()).Throws<InvalidOperationException>();
        await Assert.That(() => dialog.ShowDialog(null!)).Throws<InvalidOperationException>();
        await Assert.That(() => dialog.ShowDialog(owner)).Throws<InvalidOperationException>();
        await Assert.That(dialog.Checks).IsEqualTo(CheckedOverloads);
        await Assert.That(dialog.Runs).IsEqualTo(0);
    }

    /// <summary>A probe that refuses permission before native presentation.</summary>
    private sealed class PermissionFailureDialog : CommonDialog
    {
        /// <summary>Gets the number of permission checks.</summary>
        public int Checks { get; private set; }

        /// <summary>Gets the number of native presentations.</summary>
        public int Runs { get; private set; }

        /// <inheritdoc />
        public override void Reset()
        {
        }

        /// <inheritdoc />
        protected override void CheckPermissionsToShowDialog()
        {
            Checks++;
            throw new InvalidOperationException("permission failure");
        }

        /// <inheritdoc />
        protected override bool RunDialog(IntPtr hwndOwner)
        {
            Runs++;
            return true;
        }
    }

    /// <summary>A probe that replaces the virtual parameterless operation.</summary>
    private sealed class OverrideDialog : CommonDialog
    {
        /// <summary>Gets the recorded call order.</summary>
        public string Trace { get; private set; } = string.Empty;

        /// <inheritdoc />
        public override void Reset()
        {
        }

        /// <inheritdoc />
        public override bool? ShowDialog()
        {
            Trace += ",override";
            return true;
        }

        /// <inheritdoc />
        protected override void CheckPermissionsToShowDialog() => Trace = "permission";

        /// <inheritdoc />
        protected override bool RunDialog(IntPtr hwndOwner) => throw new InvalidOperationException("Unexpected native invocation.");
    }
}
