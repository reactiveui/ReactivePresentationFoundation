// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Validation;

/// <summary>Checks the GTK production probe for drive-relative path handling.</summary>
public sealed class ColonPlaceObservation
{
    /// <summary>Bounds the asynchronous probe wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Rejects drive-relative syntax whether a colliding Unix directory exists or not.</summary>
    /// <param name="exists">Whether the colliding Unix directory exists.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DriveRelativeNameDoesNotUseCapturedDirectory(bool exists)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("A colon is not a Windows directory-name character.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-colon-observation-");
        var target = Path.Combine(root.FullName, "C:first");
        var next = Directory.CreateDirectory(Path.Combine(root.FullName, "next")).FullName;
        if (exists)
        {
            _ = Directory.CreateDirectory(target);
        }

        try
        {
            var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderCustomPlacesProbe", throwOnError: true)!;
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var optionsType = type.GetNestedType("FileDialogOptions", BindingFlags.NonPublic)!;
            foreach (var fileDialog in new[] { false, true })
            {
                var options = fileDialog ? optionsType.GetConstructor(instance, null, [typeof(ExceptionDispatchInfo)], null)!.Invoke([null]) : null;
                IList<FileDialogCustomPlace> places = [new("C:first"), new(next)];
                using var probe = (IDisposable)Activator.CreateInstance(type, instance, null, [places, null, null, true, root.FullName, null, options], null)!;
                var take = type.GetMethod("TryTake", instance)!;
                object?[] arguments = [null];
                Exception? failure = null;
                await Assert.That(SpinWait.SpinUntil(
                    () =>
                    {
                        try
                        {
                            return (bool)take.Invoke(probe, arguments)!;
                        }
                        catch (TargetInvocationException exception)
                        {
                            failure = exception.InnerException;
                            return true;
                        }
                    },
                    Timeout)).IsTrue();
                await Assert.That(failure).IsTypeOf<ArgumentException>();
            }
        }
        finally
        {
            if (exists)
            {
                Directory.Delete(target);
            }

            Directory.Delete(next);
            root.Delete();
        }
    }
}
