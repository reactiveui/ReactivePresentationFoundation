// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Runtime.InteropServices;
using System.Security.RightsManagement;
using TUnit.Assertions.Enums;

namespace RPF.WindowsBase.Tests;

/// <summary>
/// Checks the argument order and the file-system failures of the envelope entry points, and that an envelope which was only read is not
/// written back, against a fake rights management client.
/// </summary>
[NotInParallel]
public sealed class EncryptedPackageEnvelopeFileTests
{
    /// <summary>The comparison that keeps the order of the bytes.</summary>
    private const CollectionOrdering Ordered = CollectionOrdering.Matching;

    /// <summary>The parameter name WPF reports for an empty path.</summary>
    private const string PathParameter = "Path";

    /// <summary>The structured-storage code for a missing path.</summary>
    private const int PathNotFound = unchecked((int)0x80030003);

    /// <summary>The structured-storage code for a sharing violation.</summary>
    private const int ShareViolation = unchecked((int)0x80030020);

    /// <summary>The parameter name of the publish license.</summary>
    private const string PublishLicenseParameter = "publishLicense";

    /// <summary>The bytes of a file that is not an envelope.</summary>
    private static readonly byte[] NotAnEnvelope = [1, 2, 3];

    /// <summary>The part name of the test content.</summary>
    private static readonly Uri PartUri = new("/content.txt", UriKind.Relative);

    /// <summary>The license arguments are checked before the path or the stream, as WPF's constructors do.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LicensesAreCheckedBeforePathAndStreamState()
    {
        await using var package = new MemoryStream();
        await using var nonSeekable = new LimitedStream(canRead: true, canWrite: true, canSeek: false);

        var emptyPath = await Assert.That(static () => EncryptedPackageEnvelope.Create(string.Empty, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(emptyPath!.ParamName).IsEqualTo(PublishLicenseParameter);
        var emptyFromPackage = await Assert.That(() => EncryptedPackageEnvelope.CreateFromPackage(string.Empty, package, null!, null!))
            .ThrowsExactly<ArgumentNullException>();
        await Assert.That(emptyFromPackage!.ParamName).IsEqualTo(PublishLicenseParameter);
        var missingPackage = await Assert.That(static () => EncryptedPackageEnvelope.CreateFromPackage(string.Empty, null!, null!, null!))
            .ThrowsExactly<ArgumentNullException>();
        await Assert.That(missingPackage!.ParamName).IsEqualTo("packageStream");
        var stream = await Assert.That(() => EncryptedPackageEnvelope.Create(nonSeekable, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(stream!.ParamName).IsEqualTo(PublishLicenseParameter);
        var streamFromPackage = await Assert.That(() => EncryptedPackageEnvelope.CreateFromPackage(nonSeekable, package, null!, null!))
            .ThrowsExactly<ArgumentNullException>();
        await Assert.That(streamFromPackage!.ParamName).IsEqualTo(PublishLicenseParameter);
    }

    /// <summary>With valid licenses an empty path is rejected with WPF's message and parameter name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyPathIsRejectedAfterTheLicenses()
    {
        ArgumentException? created = null;
        ArgumentException? fromPackage = null;
        await using var package = new MemoryStream();
        WithClient(() =>
        {
            var (provider, license) = CreateLicenses();
            using (provider)
            {
                created = RightsManagementParityHelpers.CaptureException<ArgumentException>(() => EncryptedPackageEnvelope.Create(string.Empty, license, provider));
                fromPackage = RightsManagementParityHelpers.CaptureException<ArgumentException>(
                    () => EncryptedPackageEnvelope.CreateFromPackage(string.Empty, package, license, provider));
            }
        });

        await Assert.That(created!.ParamName).IsEqualTo(PathParameter);
        await Assert.That(created.Message).StartsWith("Parameter cannot be a zero-length string.");
        await Assert.That(fromPackage!.ParamName).IsEqualTo(PathParameter);
    }

    /// <summary>A stream that cannot be read or written is rejected before its seekability is looked at, as WPF does.</summary>
    /// <param name="canRead">Whether the stream can be read.</param>
    /// <param name="canWrite">Whether the stream can be written.</param>
    /// <param name="canSeek">Whether the stream can seek.</param>
    /// <param name="expectArgument">Whether an <see cref="ArgumentException"/> is expected, and a <see cref="NotSupportedException"/> otherwise.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, true, false, true)]
    [Arguments(false, true, true, true)]
    [Arguments(true, false, false, true)]
    [Arguments(true, false, true, true)]
    [Arguments(true, true, false, false)]
    public async Task StreamCapabilitiesAreCheckedInWpfOrder(bool canRead, bool canWrite, bool canSeek, bool expectArgument)
    {
        Exception? failure = null;
        WithClient(() =>
        {
            var (provider, license) = CreateLicenses();
            using (provider)
            using (var stream = new LimitedStream(canRead, canWrite, canSeek))
            {
                failure = RightsManagementParityHelpers.CaptureException<Exception>(() => EncryptedPackageEnvelope.Create(stream, license, provider));
            }
        });

        await Assert.That(failure is ArgumentException).IsEqualTo(expectArgument);
        await Assert.That(failure is NotSupportedException).IsEqualTo(!expectArgument);
        if (!expectArgument)
        {
            await Assert.That(failure!.Message).IsEqualTo("Streams for exposure as ILockBytes must be seekable.");
        }
    }

    /// <summary>Creating an envelope file in a missing directory reports the structured-storage failure of WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateInMissingDirectoryReportsPathNotFound()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName(), "missing", "envelope.xps");
        IOException? created = null;
        IOException? fromPackage = null;
        await using var package = new MemoryStream();
        WithClient(() =>
        {
            var (provider, license) = CreateLicenses();
            using (provider)
            {
                created = RightsManagementParityHelpers.CaptureException<IOException>(() => EncryptedPackageEnvelope.Create(path, license, provider));
                fromPackage = RightsManagementParityHelpers.CaptureException<IOException>(
                    () => EncryptedPackageEnvelope.CreateFromPackage(path, package, license, provider));
            }
        });

        await AssertStorageFailure(created, PathNotFound);
        await AssertStorageFailure(fromPackage, PathNotFound);
    }

    /// <summary>Creating an envelope over a file that another opener holds exclusively reports a sharing violation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateOverHeldFileReportsShareViolation()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.xps");
        IOException? created = null;
        try
        {
            await File.WriteAllBytesAsync(path, NotAnEnvelope);
            await using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                WithClient(() =>
                {
                    var (provider, license) = CreateLicenses();
                    using (provider)
                    {
                        created = RightsManagementParityHelpers.CaptureException<IOException>(() => EncryptedPackageEnvelope.Create(path, license, provider));
                    }
                });
            }

            await AssertStorageFailure(created, ShareViolation);
            await Assert.That(await File.ReadAllBytesAsync(path)).IsEquivalentTo(NotAnEnvelope, Ordered);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Probing a file reports a missing file, a missing directory, an empty name and a held file as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FileProbeReportsStorageFailures()
    {
        var directory = Directory.CreateTempSubdirectory();
        var path = Path.Combine(directory.FullName, "envelope.xps");
        try
        {
            var missing = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(path)).ThrowsExactly<FileNotFoundException>();
            await Assert.That(missing!.Message).IsEqualTo(CompoundFileMessages.ContainerNotFound);

            var empty = await Assert.That(static () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(string.Empty)).ThrowsExactly<ArgumentException>();
            await Assert.That(empty!.ParamName).IsEqualTo(PathParameter);
            await Assert.That(empty.Message).StartsWith("Parameter cannot be a zero-length string.");

            var noDirectory = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(Path.Combine(directory.FullName, "none", "x.xps")))
                .ThrowsExactly<IOException>();
            await AssertStorageFailure(noDirectory, PathNotFound);

            await File.WriteAllBytesAsync(path, NotAnEnvelope);
            await using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                var held = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(path)).ThrowsExactly<IOException>();
                await AssertStorageFailure(held, ShareViolation);
            }

            await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(path)).IsFalse();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>An envelope that is opened for writing but only read is not written back.</summary>
    /// <param name="action">What the test does with the open envelope.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("close")]
    [Arguments("flush")]
    [Arguments("package")]
    [Arguments("properties")]
    [Arguments("rights")]
    [Arguments("storage")]
    public async Task ReadOnlyUseDoesNotRewriteTheEnvelope(string action)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.xps");
        var stamp = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        try
        {
            string? text = null;
            byte[] before = [];
            WithClient(() =>
            {
                var (provider, license) = CreateLicenses();
                using (provider)
                using (var created = EncryptedPackageEnvelope.Create(path, license, provider))
                {
                    WritePart(created.GetPackage(), "unchanged");
                }

                File.SetLastWriteTimeUtc(path, stamp);
                before = File.ReadAllBytes(path);
                using var reopenProvider = CreateLicenses().Provider;
                using var envelope = EncryptedPackageEnvelope.Open(path);
                text = Use(envelope, action, reopenProvider);
            });

            await Assert.That(File.GetLastWriteTimeUtc(path)).IsEqualTo(stamp);
            await Assert.That(await File.ReadAllBytesAsync(path)).IsEquivalentTo(before, Ordered);
            if (action == "package")
            {
                await Assert.That(text).IsEqualTo("unchanged");
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>An envelope opened exclusively stays exclusive across a flush that replaces its file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExclusiveEnvelopeStaysExclusiveAcrossFlush()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.xps");
        try
        {
            WithClient(() =>
            {
                var (provider, license) = CreateLicenses();
                using (provider)
                {
                    EncryptedPackageEnvelope.Create(path, license, provider).Dispose();
                }
            });

            using var envelope = EncryptedPackageEnvelope.Open(path);
            _ = envelope.StorageInfo.CreateStream("Added");
            envelope.Flush();
            await Assert.That(() => EncryptedPackageEnvelope.Open(path, FileAccess.Read)).ThrowsExactly<IOException>();
            await Assert.That(() => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)).ThrowsExactly<IOException>();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Asserts the outer message and the structured-storage code of a file failure.</summary>
    /// <param name="failure">The captured exception.</param>
    /// <param name="code">The expected structured-storage code.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertStorageFailure(IOException? failure, int code)
    {
        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.Message).IsEqualTo(CompoundFileMessages.ContainerCanNotOpen);
        var native = await Assert.That(failure.InnerException).IsTypeOf<COMException>();
        await Assert.That(native!.HResult).IsEqualTo(code);
    }

    /// <summary>Uses an open envelope without changing it.</summary>
    /// <param name="envelope">The envelope.</param>
    /// <param name="action">The use.</param>
    /// <param name="provider">The crypto provider that decrypts the package.</param>
    /// <returns>The text of the package part when it was read, and <see langword="null"/> otherwise.</returns>
    private static string? Use(EncryptedPackageEnvelope envelope, string action, CryptoProvider provider)
    {
        if (action == "package")
        {
            envelope.RightsManagementInformation.CryptoProvider = provider;
            return ReadPart(envelope.GetPackage());
        }

        if (action == "flush")
        {
            envelope.Flush();
        }
        else if (action == "properties")
        {
            _ = envelope.PackageProperties.Title;
        }
        else if (action == "rights")
        {
            _ = envelope.RightsManagementInformation.LoadPublishLicense();
        }
        else if (action == "storage")
        {
            _ = envelope.StorageInfo.GetStreams();
        }

        return null;
    }

    /// <summary>Installs a fake client and runs the action.</summary>
    /// <param name="action">The action.</param>
    private static void WithClient(Action action)
    {
        RightsManagementPlatform.ClientOverride = new RightsManagementFakeClient();
        try
        {
            action();
        }
        finally
        {
            RightsManagementPlatform.ClientOverride = null;
        }
    }

    /// <summary>Creates the provider and publish license that the envelope tests use.</summary>
    /// <returns>The provider and the license.</returns>
    private static (CryptoProvider Provider, PublishLicense License) CreateLicenses()
    {
        using var environment = SecureEnvironment.Create(RightsManagementParityHelpers.ApplicationManifest, RightsManagementParityHelpers.WindowsUser());
        return (new UseLicense(RightsManagementParityHelpers.UseLicenseXml).Bind(environment), new PublishLicense(RightsManagementParityHelpers.PublishLicenseXml));
    }

    /// <summary>Writes a part into a package.</summary>
    /// <param name="package">The package.</param>
    /// <param name="text">The text of the part.</param>
    private static void WritePart(Package package, string text)
    {
        var part = package.CreatePart(PartUri, "text/plain");
        using var writer = new StreamWriter(part.GetStream(FileMode.Create, FileAccess.Write));
        writer.Write(text);
    }

    /// <summary>Reads the part that <see cref="WritePart"/> wrote.</summary>
    /// <param name="package">The package.</param>
    /// <returns>The text of the part.</returns>
    private static string ReadPart(Package package)
    {
        using var reader = new StreamReader(package.GetPart(PartUri).GetStream(FileMode.Open, FileAccess.Read));
        return reader.ReadToEnd();
    }

    /// <summary>A memory stream whose capabilities the test chooses.</summary>
    /// <param name="canRead">Whether the stream can be read.</param>
    /// <param name="canWrite">Whether the stream can be written.</param>
    /// <param name="canSeek">Whether the stream can seek.</param>
    private sealed class LimitedStream(bool canRead, bool canWrite, bool canSeek) : Stream
    {
        /// <summary>The bytes behind the stream.</summary>
        private readonly MemoryStream _inner = new();

        /// <inheritdoc />
        public override bool CanRead => canRead;

        /// <inheritdoc />
        public override bool CanSeek => canSeek;

        /// <inheritdoc />
        public override bool CanWrite => canWrite;

        /// <inheritdoc />
        public override long Length => _inner.Length;

        /// <inheritdoc />
        public override long Position
        {
            get => _inner.Position;
            set => _inner.Position = value;
        }

        /// <inheritdoc />
        public override void Flush() => _inner.Flush();

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);

        /// <inheritdoc />
        public override void SetLength(long value) => _inner.SetLength(value);

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count) => _inner.Write(buffer, offset, count);

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
