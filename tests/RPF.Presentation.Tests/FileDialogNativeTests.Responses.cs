// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>A GLib idle callback.</summary>
    /// <param name="data">The callback data.</param>
    /// <returns>Zero to remove the source.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ResponseIdleHandler(nint data);

    /// <summary>Sends two responses before the modal frame unwinds.</summary>
    /// <param name="first">The first native response.</param>
    /// <param name="second">The second native response.</param>
    /// <returns>The confirmation result.</returns>
    private static bool ObserveTwoResponses(int first, int second)
    {
        using var backend = CreateBackend(new OpenFolderDialog { AddToRecent = false });
        var sent = false;
        return Drive(() => (bool)InvokeBackend(backend, "Confirm", "Confirm selection?")!, (window, message, _) =>
        {
            if (!message || sent)
            {
                return;
            }

            sent = true;
            NativeMethods.Respond(window, first);
            NativeMethods.Respond(window, second);
        });
    }

    /// <summary>Queues another GLib event after a confirmation response.</summary>
    /// <returns>The response and whether the later event ran before the modal call returned.</returns>
    private static (bool Result, bool LaterQueued, bool LaterDispatched) ObserveQueuedResponse()
    {
        using var backend = CreateBackend(new OpenFolderDialog { AddToRecent = false });
        var laterDispatched = false;
        var laterQueued = false;
        uint firstSource = 0;
        uint laterSource = 0;
        ResponseIdleHandler later = _ =>
        {
            laterSource = 0;
            laterDispatched = true;
            return 0;
        };
        ResponseIdleHandler? first = null;
        try
        {
            var sent = false;
            var result = Drive(() => (bool)InvokeBackend(backend, "Confirm", "Confirm queued event?")!, (window, message, _) =>
            {
                if (!message || sent)
                {
                    return;
                }

                sent = true;
                first = _ =>
                {
                    firstSource = 0;
                    NativeMethods.Respond(window, Yes);
                    laterSource = NativeMethods.ResponseIdleAdd(Marshal.GetFunctionPointerForDelegate(later), 0);
                    laterQueued = laterSource != 0;
                    return 0;
                };
                firstSource = NativeMethods.ResponseIdleAdd(Marshal.GetFunctionPointerForDelegate(first), 0);
            });
            return (result, laterQueued, laterDispatched);
        }
        finally
        {
            if (firstSource != 0)
            {
                _ = NativeMethods.ResponseIdleRemove(firstSource);
            }

            if (laterSource != 0)
            {
                _ = NativeMethods.ResponseIdleRemove(laterSource);
            }

            GC.KeepAlive(first);
            GC.KeepAlive(later);
        }
    }

    /// <summary>Checks that the first response wins and the pump stops afterward.</summary>
    /// <param name="results">The results of affirmative-first, negative-first and zero-first signals.</param>
    /// <param name="queued">The response and later-event observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyResponseOrdering((bool AffirmativeFirst, bool NegativeFirst, bool ZeroFirst) results, (bool Result, bool LaterQueued, bool LaterDispatched) queued)
    {
        await Assert.That(results.AffirmativeFirst).IsTrue();
        await Assert.That(results.NegativeFirst).IsFalse();
        await Assert.That(results.ZeroFirst).IsFalse();
        await Assert.That(queued.Result).IsTrue();
        await Assert.That(queued.LaterQueued).IsTrue();
        await Assert.That(queued.LaterDispatched).IsFalse();
    }

    /// <summary>Native GLib idle operations used to observe event ordering.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Schedules a one-shot idle source.</summary>
        /// <param name="callback">The rooted callback.</param>
        /// <param name="data">The callback data.</param>
        /// <returns>The source identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_idle_add")]
        internal static partial uint ResponseIdleAdd(nint callback, nint data);

        /// <summary>Removes an undelivered source.</summary>
        /// <param name="source">The source identifier.</param>
        /// <returns>Nonzero when it was removed.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_source_remove")]
        internal static partial int ResponseIdleRemove(uint source);
    }
}
