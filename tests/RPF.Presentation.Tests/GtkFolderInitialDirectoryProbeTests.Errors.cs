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
    /// <summary>Initial and fallback hints are resolved using their NUL-terminated prefix.</summary>
    /// <param name="initial">Whether the hint is initial instead of default.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task StartupHintIgnoresTextAfterNull(bool initial)
    {
        var expected = Path.GetTempPath();
        var hint = $"{expected}\0\uD800";
        using var probe = new GtkFolderInitialDirectoryProbe(
            initial ? hint : string.Empty,
            initial ? string.Empty : hint,
            null,
            expected,
            static path => path);
        await Assert.That(await TakeAsync(probe)).IsEqualTo(expected);
        const string invalid = "\uD800\0ignored";
        using var invalidProbe = new GtkFolderInitialDirectoryProbe(
            initial ? invalid : string.Empty,
            initial ? string.Empty : invalid,
            null,
            expected,
            static path => path);
        await Assert.That(await TakeFailureAsync(invalidProbe)).IsTypeOf<IOException>();
        using var remembered = new GtkFolderInitialDirectoryProbe(
            string.Empty,
            string.Empty,
            Guid.NewGuid(),
            expected,
            static path => path,
            _ => hint);
        await Assert.That(await TakeFailureAsync(remembered)).IsTypeOf<IOException>();
    }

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
            string.Empty,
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

    /// <summary>A default preparation failure retains its identity and stops later operations.</summary>
    /// <param name="ioFailure">Whether the unexpected failure is an I/O exception.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DefaultResolverFailureStopsInitialAndRemembered(bool ioFailure)
    {
        Exception failure = ioFailure ? new IOException("strict path failure") : new InvalidOperationException("unexpected");
        var rememberedReads = 0;
        var filesystemReads = 0;
        using var probe = new GtkFolderInitialDirectoryProbe(
            InitialDirectoryName,
            FallbackDirectoryName,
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
                return RememberedDirectoryName;
            });

        await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(failure);
        await Assert.That(filesystemReads).IsEqualTo(1);
        await Assert.That(rememberedReads).IsEqualTo(0);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>A malformed default fails before reading initial or remembered hints.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MalformedDefaultFailsBeforeRememberedState()
    {
        var failure = new InvalidOperationException("remembered state failure");
        using var probe = new GtkFolderInitialDirectoryProbe(
            InitialDirectoryName,
            "\ud800",
            Guid.NewGuid(),
            Path.GetTempPath(),
            static _ => throw new InvalidOperationException("No visited filesystem hint is available."),
            _ => throw failure);

        await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<IOException>();
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>An initial failure follows default preparation and precedes the remembered read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialFailureFollowsDefaultPreparation()
    {
        var fallback = Path.Combine(Path.GetTempPath(), FallbackDirectoryName);
        var calls = new List<string>();
        using var probe = new GtkFolderInitialDirectoryProbe(
            "\ud800",
            fallback,
            Guid.NewGuid(),
            Path.GetTempPath(),
            path =>
            {
                calls.Add(path);
                return path;
            },
            static _ => throw new InvalidOperationException("Remembered state must remain lazy."));

        await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<IOException>();
        await Assert.That(calls.SequenceEqual([fallback])).IsTrue();
    }

    /// <summary>A remembered-state failure is delivered after both hints are prepared.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RememberedStateFailureFollowsBothHints()
    {
        var directory = Path.GetTempPath();
        var fallback = Path.Combine(directory, FallbackDirectoryName);
        var initial = Path.Combine(directory, InitialDirectoryName);
        var failure = new InvalidOperationException("remembered state failure");
        var calls = new List<string>();
        using var probe = new GtkFolderInitialDirectoryProbe(
            initial,
            fallback,
            Guid.NewGuid(),
            directory,
            path =>
            {
                calls.Add(path);
                return path == fallback ? path : null;
            },
            _ => throw failure);

        await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(failure);
        await Assert.That(calls.SequenceEqual([fallback, initial])).IsTrue();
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
        var initial = Path.Combine(directory, InitialDirectoryName);
        var fallback = Path.Combine(directory, FallbackDirectoryName);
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
