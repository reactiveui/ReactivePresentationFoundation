// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;

namespace RPF.OpenFolderAclOracle;

/// <summary>Observes genuine WPF folder acceptance with a denied directory ACL.</summary>
[NotInParallel]
public sealed class OpenFolderAclTests
{
    /// <summary>An enumeration-denied folder is accepted when submitted to the Windows Shell.</summary>
    /// <param name="validate">Whether name validation is requested.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EnumerationDeniedFolderIsAccepted(bool validate)
    {
        if (Environment.GetEnvironmentVariable("RPF_WPF_ACL_ORACLE") != "1")
        {
            Skip.Test("Requires an interactive Windows desktop and RPF_WPF_ACL_ORACLE=1.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-wpf-acl-");
        var child = Directory.CreateDirectory(Path.Combine(root.FullName, "denied"));
        var original = child.GetAccessControl().GetSecurityDescriptorBinaryForm();
        try
        {
            var acl = child.GetAccessControl();
            var identity = WindowsIdentity.GetCurrent().User!;
            acl.AddAccessRule(new(identity, FileSystemRights.ListDirectory | FileSystemRights.Traverse, AccessControlType.Deny));
            child.SetAccessControl(acl);
            await Assert.That(() => Directory.GetFileSystemEntries(child.FullName)).Throws<UnauthorizedAccessException>();

            var observation = await ShowDialogAsync(root.FullName, child.FullName, validate);
            await Assert.That(observation.Result).IsTrue();
            await Assert.That(observation.Calls).IsEqualTo(1);
            await Assert.That(observation.Name).IsEqualTo(child.FullName);
            await Assert.That(observation.Observed).IsEqualTo(child.FullName);
        }
        finally
        {
            var restored = new DirectorySecurity();
            restored.SetSecurityDescriptorBinaryForm(original, AccessControlSections.Access);
            child.SetAccessControl(restored);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Shows the genuine WPF chooser on an STA thread.</summary>
    /// <param name="root">The initial folder.</param>
    /// <param name="child">The denied folder.</param>
    /// <param name="validate">The validation option.</param>
    /// <returns>The result and callback observations.</returns>
    private static Task<(bool? Result, int Calls, string Name, string? Observed)> ShowDialogAsync(string root, string child, bool validate)
    {
        var completion = new TaskCompletionSource<(bool? Result, int Calls, string Name, string? Observed)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var dialog = new OpenFolderDialog
                {
                    Title = $"RPF ACL oracle - ValidateNames={validate}",
                    InitialDirectory = root,
                    FolderName = child,
                    AddToRecent = false,
                    ValidateNames = validate,
                };
                var calls = 0;
                string? observed = null;
                dialog.FolderOk += (_, _) =>
                {
                    calls++;
                    observed = dialog.FolderName;
                };
                var result = dialog.ShowDialog();
                completion.SetResult((result, calls, dialog.FolderName, observed));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
