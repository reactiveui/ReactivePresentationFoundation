// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>Checks asynchronous custom-place discovery without GTK objects.</summary>
[NotInParallel]
public sealed partial class GtkFolderCustomPlacesProbeTests
{
    /// <summary>The first descriptor path.</summary>
    private const string FirstPath = "first";

    /// <summary>The second descriptor path.</summary>
    private const string SecondPath = "second";

    /// <summary>The deadline for worker synchronization.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>The first expected descriptor.</summary>
    private static readonly string?[] FirstExpected = [FirstPath];

    /// <summary>The first two expected descriptors.</summary>
    private static readonly string?[] TwoExpected = [FirstPath, SecondPath];

    /// <summary>Custom-place lookup uses the native-string prefix and ignores the suffix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlaceUsesPrefixBeforeNull()
    {
        using var probe = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace($"{FirstPath}\0\uD800")], directoryExists: static _ => true);
        await Assert.That(await TakeAsync(probe)).IsEquivalentTo(FirstExpected);
        using var empty = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace("\0\uD800")]);
        await Assert.That(await TakeAsync(empty)).IsEmpty();
    }

    /// <summary>Empty lists finish without resolving a descriptor or checking the filesystem.</summary>
    /// <param name="nullList">Whether to supply a null collection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyPlacesDoNotReadFilesystem(bool nullList)
    {
        using var probe = new GtkFolderCustomPlacesProbe(
            nullList ? null : [],
            static (_, _) => throw new InvalidOperationException("There is no descriptor."),
            static _ => throw new InvalidOperationException("There is no path."));

        await Assert.That(await TakeAsync(probe)).IsEmpty();
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Existing directories preserve descriptor order and repeated shortcuts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExistingDirectoriesRetainOrderAndDuplicates()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-gtk-places-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(directory.FullName, FirstPath)).FullName;
            var second = Directory.CreateDirectory(Path.Combine(directory.FullName, SecondPath)).FullName;
            var file = Path.Combine(directory.FullName, "file");
            await File.WriteAllTextAsync(file, string.Empty);
            using var probe = new GtkFolderCustomPlacesProbe([
                new FileDialogCustomPlace(second),
                new FileDialogCustomPlace(Path.Combine(directory.FullName, "missing")),
                new FileDialogCustomPlace(file),
                new FileDialogCustomPlace(first),
                new FileDialogCustomPlace(second),
            ]);

            await Assert.That(await TakeAsync(probe)).IsEquivalentTo([second, first, second], CollectionOrdering.Matching);
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Known descriptors use configured paths while unsupported descriptors remain absent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KnownAndUnsupportedDescriptorsUsePlatformMapping()
    {
        var expected = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify);
        var reads = new List<string>();
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace(Guid.NewGuid()), FileDialogCustomPlaces.Documents, new FileDialogCustomPlace(Guid.Empty), new FileDialogCustomPlace(string.Empty)],
            directoryExists: candidate =>
            {
                reads.Add(candidate);
                return !string.IsNullOrEmpty(candidate);
            });

        var expectedPaths = string.IsNullOrEmpty(expected) ? Array.Empty<string>() : [expected];
        await Assert.That(await TakeAsync(probe)).IsEquivalentTo(expectedPaths, CollectionOrdering.Matching);
        var expectedReads = new[] { expected, string.Empty };
        await Assert.That(reads).IsEquivalentTo(expectedReads, CollectionOrdering.Matching);
    }

    /// <summary>UTF-8 text including supplementary characters reaches existence checks unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnicodePathsRetainTheirSpelling()
    {
        const string PathText = "/custom/日本語/é/\U0001F4C1";
        string? observed = null;
        using var probe = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(PathText)], directoryExists: candidate =>
        {
            observed = candidate;
            return true;
        });

        await Assert.That(await TakeAsync(probe)).IsEquivalentTo([PathText], CollectionOrdering.Matching);
        await Assert.That(observed).IsEqualTo(PathText);
    }

    /// <summary>Unrepresentable optional places are skipped without losing later valid places.</summary>
    /// <param name="resolved">Whether malformed UTF-16 comes from descriptor resolution.</param>
    /// <param name="fileDialog">Whether file-dialog semantics are selected.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MalformedPlacesAreSkippedBeforeFilesystemRead(bool resolved, bool fileDialog)
    {
        var reads = 0;
        using var probe = new GtkFolderCustomPlacesProbe(
            [resolved ? FileDialogCustomPlaces.Documents : new FileDialogCustomPlace("\ud800"), new FileDialogCustomPlace(SecondPath)],
            resolved ? static (_, path) => path ?? "\udfff" : null,
            candidate =>
            {
                _ = Interlocked.Increment(ref reads);
                return true;
            },
            fileDialog: fileDialog ? new() : null);

        await Assert.That(await TakeAsync(probe)).IsEquivalentTo([SecondPath], CollectionOrdering.Matching);
        await Assert.That(reads).IsEqualTo(1);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Only path encoding is treated as an unusable optional place.</summary>
    /// <param name="fileDialog">Whether file-dialog semantics are selected.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MalformedPlaceDoesNotHideLaterFilesystemFailure(bool fileDialog)
    {
        var expected = new IOException("filesystem failed", new System.Text.EncoderFallbackException());
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace("\ud800"), new FileDialogCustomPlace(SecondPath)],
            directoryExists: _ => throw expected,
            fileDialog: fileDialog ? new() : null);

        await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(expected);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Both descriptor and filesystem failures retain identity and stop later shortcuts.</summary>
    /// <param name="resolveFailure">Whether resolution fails before existence checking.</param>
    /// <param name="ioFailure">Whether the injected failure is an I/O error.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FailureIsDeliveredOnceWithoutVisitingLaterPlaces(bool resolveFailure, bool ioFailure)
    {
        Exception expected = ioFailure ? new IOException("place unavailable") : new InvalidOperationException("place failure");
        var resolved = new List<string?>();
        var reads = 0;
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace(FirstPath), new FileDialogCustomPlace("later")],
            (_, path) =>
            {
                resolved.Add(path);
                return resolveFailure ? throw expected : path;
            },
            candidate =>
            {
                _ = Interlocked.Increment(ref reads);
                throw expected;
            });

        await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(expected);
        await Assert.That(resolved).IsEquivalentTo(FirstExpected, CollectionOrdering.Matching);
        await Assert.That(reads).IsEqualTo(resolveFailure ? 0 : 1);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>A null entry faults in collection order after any preceding descriptor work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullEntryFailsInDescriptorOrder()
    {
        var reads = new List<string>();
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace(FirstPath), null!, new FileDialogCustomPlace("later")],
            directoryExists: candidate =>
            {
                reads.Add(candidate);
                return true;
            });

        await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<NullReferenceException>();
        await Assert.That(reads).IsEquivalentTo([FirstPath], CollectionOrdering.Matching);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Consumes a completed probe while preserving worker exceptions.</summary>
    /// <param name="probe">The probe to consume.</param>
    /// <returns>The resolved shortcuts.</returns>
    private static async Task<string[]> TakeAsync(GtkFolderCustomPlacesProbe probe)
    {
        string[] result = [];
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out result), Timeout)).IsTrue();
        return result;
    }

    /// <summary>Waits for delivery of the original worker failure.</summary>
    /// <param name="probe">The probe whose failure is expected.</param>
    /// <returns>The exception delivered to the owner.</returns>
    private static async Task<Exception?> TakeFailureAsync(GtkFolderCustomPlacesProbe probe)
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
