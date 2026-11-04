// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks lazy validation and owner-thread error delivery for startup hints.</summary>
public sealed partial class GtkFolderInitialDirectoryProbeTests
{
    /// <summary>A missing working directory is ignored unless a visited hint is relative.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkingDirectoryFailureIsDeferredUntilNeeded()
    {
        var failure = new DirectoryNotFoundException("working directory missing");
        var captured = ExceptionDispatchInfo.Capture(failure);
        var absolute = Path.GetTempPath();
        using var valid = new GtkFolderInitialDirectoryProbe(
            absolute,
            "relative",
            null,
            string.Empty,
            static path => path,
            null,
            captured);
        using var missing = new GtkFolderInitialDirectoryProbe(
            "relative",
            string.Empty,
            null,
            string.Empty,
            static path => path,
            null,
            captured);
        using var malformed = new GtkFolderInitialDirectoryProbe(
            "\ud800",
            string.Empty,
            null,
            string.Empty,
            static path => path,
            null,
            captured);
        await Assert.That(await TakeAsync(valid)).IsEqualTo(absolute);
        await Assert.That(await TakeFailureAsync(missing)).IsSameReferenceAs(failure);
        await Assert.That(await TakeFailureAsync(malformed)).IsTypeOf<IOException>();
    }

    /// <summary>Only visited malformed hints fail, before any filesystem resolution.</summary>
    /// <param name="position">The visited precedence position containing invalid UTF-16.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task VisitedMalformedHintDeliversIoFailureWithoutFilesystemAccess(int position)
    {
        const int DefaultHintPosition = 2;
        var reads = 0;
        using var probe = new GtkFolderInitialDirectoryProbe(
            position == 0 ? "\ud800" : string.Empty,
            position == DefaultHintPosition ? "\ud800" : string.Empty,
            position == 1 ? Guid.NewGuid() : null,
            Path.GetTempPath(),
            candidate =>
            {
                _ = Interlocked.Increment(ref reads);
                return candidate;
            },
            static _ => "\ud800");

        await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<IOException>();
        await Assert.That(reads).IsEqualTo(0);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Filesystem failures retain their identity and never trigger lower priority hints.</summary>
    /// <param name="ioFailure">Whether the unexpected failure is an I/O exception.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ResolverFailureIsDeliveredOnceWithoutFallback(bool ioFailure)
    {
        Exception failure = ioFailure ? new IOException("strict path failure") : new InvalidOperationException("unexpected");
        var rememberedReads = 0;
        var filesystemReads = 0;
        using var probe = new GtkFolderInitialDirectoryProbe(
            "initial",
            "fallback",
            Guid.NewGuid(),
            Path.GetTempPath(),
            candidate =>
            {
                _ = Interlocked.Increment(ref filesystemReads);
                throw failure;
            },
            key =>
            {
                _ = Interlocked.Increment(ref rememberedReads);
                return "remembered";
            });

        await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(failure);
        await Assert.That(filesystemReads).IsEqualTo(1);
        await Assert.That(rememberedReads).IsEqualTo(0);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Remembered-state failures are delivered before considering a malformed default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RememberedStateFailureIsDeliveredWithoutVisitingDefault()
    {
        var failure = new InvalidOperationException("remembered state failure");
        using var probe = new GtkFolderInitialDirectoryProbe(
            string.Empty,
            "\ud800",
            Guid.NewGuid(),
            Path.GetTempPath(),
            static _ => throw new InvalidOperationException("No visited filesystem hint is available."),
            _ => throw failure);

        await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(failure);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Ordinary unusable-path exceptions permit a lower-priority usable hint.</summary>
    /// <param name="kind">The ordinary path failure category.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task InvalidPathFailuresPermitFallback(int kind)
    {
        var directory = Path.GetTempPath();
        var initial = Path.Combine(directory, "initial");
        var fallback = Path.Combine(directory, "fallback");
        Exception failure = kind switch
        {
            0 => new ArgumentException("invalid path"),
            1 => new NotSupportedException("unsupported path"),
            _ => new PathTooLongException("path is too long"),
        };
        using var probe = new GtkFolderInitialDirectoryProbe(
            initial,
            fallback,
            null,
            directory,
            candidate => candidate == initial ? throw failure : candidate);

        await Assert.That(await TakeAsync(probe)).IsEqualTo(fallback);
    }

    /// <summary>Waits for delivery of the original worker failure.</summary>
    /// <param name="probe">The probe whose failure is expected.</param>
    /// <returns>The exception delivered to the owner.</returns>
    private static async Task<Exception?> TakeFailureAsync(GtkFolderInitialDirectoryProbe probe)
    {
        Exception? failure = null;
        await Assert.That(SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return probe.TryTake(out _);
                }
                catch (Exception exception)
                {
                    failure = exception;
                    return true;
                }
            },
            Timeout)).IsTrue();
        return failure;
    }
}
