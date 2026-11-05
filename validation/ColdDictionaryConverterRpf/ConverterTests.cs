// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias Packaging;

using System.IO.Packaging;
using System.Net;
using System.Windows;
using System.Windows.Media;
using CompressionOption = Packaging::System.IO.Packaging.CompressionOption;

namespace ColdDictionaryConverterRpf;

/// <summary>Exercises converter registration in a process dedicated to one scenario.</summary>
public sealed class ConverterTests
{
    /// <summary>Markup used to populate the source dictionary.</summary>
    private const string Markup = "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
        "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><SolidColorBrush x:Key='loaded' Color='Red'/></ResourceDictionary>";

    /// <summary>The package source location selector.</summary>
    private const string PackageLocation = "package";

    /// <summary>The preexisting local resource key.</summary>
    private const string LocalKey = "local";

    /// <summary>The preexisting merged resource key.</summary>
    private const string MergedKey = "merged";

    /// <summary>The key supplied by the test markup.</summary>
    private const string LoadedKey = "loaded";

    /// <summary>The preexisting local resource value.</summary>
    private const string LocalValue = "local value";

    /// <summary>The preexisting merged resource value.</summary>
    private const string MergedValue = "merged value";

    /// <summary>Checks source conversion and dictionary state for the selected scenario.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Probe()
    {
        string format = Environment.GetEnvironmentVariable("RPF_PROBE_FORMAT")!;
        string location = Environment.GetEnvironmentVariable("RPF_PROBE_LOCATION")!;
        string directory = Environment.GetEnvironmentVariable("RPF_PROBE_DIRECTORY")!;
        bool initialized = Environment.GetEnvironmentVariable("RPF_PROBE_INITIALIZED") == "1";
        bool missing = Environment.GetEnvironmentVariable("RPF_PROBE_MISSING") == "1";
        await ValidateScenarioAsync(format, location, directory);

        if (format == "stream")
        {
            await Assert.That(location).IsEqualTo(PackageLocation);
            await VerifyThrowingStreamAsync(initialized);
            return;
        }

        if (format.StartsWith("dispose", StringComparison.Ordinal))
        {
            await Assert.That(location).IsEqualTo(PackageLocation);
            await VerifyThrowingDisposeAsync(format, initialized);
            return;
        }

        await VerifyRegularSourceAsync(format, location, directory, initialized, missing);
    }

    /// <summary>Checks ordinary file and package sources.</summary>
    /// <param name="format">The source format.</param>
    /// <param name="location">The source location.</param>
    /// <param name="directory">The test-owned directory.</param>
    /// <param name="initialized">Whether the application type is initialized first.</param>
    /// <param name="missing">Whether the source is absent.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRegularSourceAsync(string format, string location, string directory, bool initialized, bool missing)
    {
        await using var storage = new MemoryStream();
        using Package? package = location == PackageLocation ? Package.Open(storage, FileMode.Create, FileAccess.ReadWrite) : null;
        var packageUri = new Uri($"file:///rpf-converter-{Guid.NewGuid():N}.xps");
        Uri source = await CreateSourceAsync(package, packageUri, directory, format, missing);

        try
        {
            InitializeApplicationIfRequested(initialized);

            var merged = new ResourceDictionary { [MergedKey] = MergedValue };
            var dictionary = new ResourceDictionary { [LocalKey] = LocalValue };
            dictionary.MergedDictionaries.Add(merged);
            Exception? failure = null;
            try
            {
                dictionary.Source = source;
            }
            catch (Exception error)
            {
                failure = error;
            }

            await Assert.That(dictionary.Source).IsEqualTo(source);
            await Assert.That(dictionary.Contains(LocalKey)).IsFalse();
            if (!missing && initialized && format == "xaml")
            {
                await Assert.That(failure).IsNull();
                await Assert.That(dictionary.Count).IsEqualTo(1);
                await Assert.That(dictionary[LoadedKey]).IsTypeOf<SolidColorBrush>();
                await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(0);
                return;
            }

            await VerifyFailureAsync(failure, missing, initialized, format, source);
            await Assert.That(dictionary.Count).IsEqualTo(0);
            await Assert.That(dictionary.Contains(LoadedKey)).IsFalse();
            await Assert.That(dictionary.Contains(MergedKey)).IsTrue();
            await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
            await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(merged);
        }
        finally
        {
            if (package is not null)
            {
                PackageStore.RemovePackage(packageUri);
            }
        }
    }

    /// <summary>Checks the selected test inputs.</summary>
    /// <param name="format">The source format.</param>
    /// <param name="location">The source location.</param>
    /// <param name="directory">The test-owned directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task ValidateScenarioAsync(string format, string location, string directory)
    {
        await Assert.That(format is "xaml" or "baml" or "stream" or "dispose" or "dispose-baml" or "dispose-xaml" or "dispose-valid").IsTrue();
        await Assert.That(location is "file" or PackageLocation).IsTrue();
        await Assert.That(Directory.Exists(directory)).IsTrue();
    }

    /// <summary>Checks that cleanup failures take precedence over failed package conversion.</summary>
    /// <param name="format">The package part's conversion scenario.</param>
    /// <param name="initialized">Whether the application type is initialized first.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyThrowingDisposeAsync(string format, bool initialized)
    {
        string contentType = format switch
        {
            "dispose-baml" => "application/baml+xml",
            "dispose-xaml" or "dispose-valid" => "application/xaml+xml",
            _ => "application/octet-stream",
        };
        var partUri = PackUriHelper.CreatePartUri(new("/source.data", UriKind.Relative));
        using var package = new DisposeFailurePackage(partUri, contentType, format == "dispose-valid");
        var packageUri = new Uri($"file:///rpf-dispose-failure-{Guid.NewGuid():N}.xps");
        PackageStore.AddPackage(packageUri, package);
        try
        {
            InitializeApplicationIfRequested(initialized);
            var merged = new ResourceDictionary { [MergedKey] = MergedValue };
            var dictionary = new ResourceDictionary { [LocalKey] = LocalValue };
            dictionary.MergedDictionaries.Add(merged);
            Uri source = PackUriHelper.Create(packageUri, partUri);
            Exception? failure = null;
            try
            {
                dictionary.Source = source;
            }
            catch (Exception error)
            {
                failure = error;
            }

            await Assert.That(failure).IsSameReferenceAs(package.DisposeFailure);
            await Assert.That(package.StreamOpenCount).IsEqualTo(1);
            await Assert.That(package.DisposeCount).IsEqualTo(1);
            await Assert.That(package.OpenMode).IsEqualTo(FileMode.Open);
            await Assert.That(package.OpenAccess).IsEqualTo(FileAccess.Read);
            await Assert.That(dictionary.Source).IsEqualTo(source);
            await Assert.That(dictionary.Contains(LocalKey)).IsFalse();
            await Assert.That(dictionary.Count).IsEqualTo(0);
            await Assert.That(dictionary.Contains(LoadedKey)).IsFalse();
            await Assert.That(dictionary.Contains(MergedKey)).IsTrue();
            await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
            await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(merged);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Checks that opening an unsupported package part precedes converter selection.</summary>
    /// <param name="initialized">Whether the application type is initialized first.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyThrowingStreamAsync(bool initialized)
    {
        var partUri = PackUriHelper.CreatePartUri(new("/source.data", UriKind.Relative));
        using var package = new ThrowingPackage(partUri);
        var packageUri = new Uri($"file:///rpf-throwing-package-{Guid.NewGuid():N}.xps");
        PackageStore.AddPackage(packageUri, package);
        try
        {
            InitializeApplicationIfRequested(initialized);
            var merged = new ResourceDictionary { [MergedKey] = MergedValue };
            var dictionary = new ResourceDictionary { [LocalKey] = LocalValue };
            dictionary.MergedDictionaries.Add(merged);
            Uri source = PackUriHelper.Create(packageUri, partUri);
            Exception? failure = null;
            try
            {
                dictionary.Source = source;
            }
            catch (Exception error)
            {
                failure = error;
            }

            await Assert.That(failure).IsTypeOf<IOException>();
            await Assert.That(failure!.Message).IsEqualTo("stream sentinel");
            await Assert.That(failure.InnerException).IsNull();
            await Assert.That(failure).IsSameReferenceAs(package.StreamFailure);
            await Assert.That(package.StreamOpenCount).IsEqualTo(1);
            await Assert.That(package.OpenMode).IsEqualTo(FileMode.Open);
            await Assert.That(package.OpenAccess).IsEqualTo(FileAccess.Read);
            await Assert.That(dictionary.Source).IsEqualTo(source);
            await Assert.That(dictionary.Contains(LocalKey)).IsFalse();
            await Assert.That(dictionary.Count).IsEqualTo(0);
            await Assert.That(dictionary.Contains(MergedKey)).IsTrue();
            await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
            await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(merged);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Creates a file or package part containing the test markup.</summary>
    /// <param name="package">The package to populate, or null for a file.</param>
    /// <param name="packageUri">The URI identifying the package.</param>
    /// <param name="directory">The directory for a file source.</param>
    /// <param name="format">The source format.</param>
    /// <param name="missing">Whether the file source is absent.</param>
    /// <returns>The source URI.</returns>
    private static async Task<Uri> CreateSourceAsync(Package? package, Uri packageUri, string directory, string format, bool missing)
    {
        if (package is not null)
        {
            string partName = format == "baml" ? "source.data" : "source.xaml";
            string mimeType = format == "baml" ? "application/baml+xml" : "application/xaml+xml";
            Uri partUri = PackUriHelper.CreatePartUri(new(partName, UriKind.Relative));
            PackagePart part = package.CreatePart(partUri, mimeType);
            await using (var writer = new StreamWriter(part.GetStream(FileMode.Create, FileAccess.Write)))
            {
                await writer.WriteAsync(Markup);
            }

            PackageStore.AddPackage(packageUri, package);
            return PackUriHelper.Create(packageUri, partUri);
        }

        string path = Path.Combine(directory, $"source.{format}");
        if (!missing)
        {
            await File.WriteAllTextAsync(path, Markup);
        }

        return new(path);
    }

    /// <summary>Initializes the application type when requested by the scenario.</summary>
    /// <param name="initialized">Whether to initialize the application type.</param>
    private static void InitializeApplicationIfRequested(bool initialized)
    {
        if (!initialized)
        {
            return;
        }

        try
        {
            _ = Application.Current;
        }
        catch (InvalidOperationException)
        {
            // RPF throws when there is no current application, after type initialization.
        }
    }

    /// <summary>Checks the expected failure for the selected scenario.</summary>
    /// <param name="failure">The exception from setting the source.</param>
    /// <param name="missing">Whether the source is absent.</param>
    /// <param name="initialized">Whether the application type was initialized.</param>
    /// <param name="format">The source format.</param>
    /// <param name="source">The source URI.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFailureAsync(Exception? failure, bool missing, bool initialized, string format, Uri source)
    {
        if (missing)
        {
            await Assert.That(failure).IsTypeOf<WebException>();
            await Assert.That(failure?.InnerException).IsTypeOf<WebException>();
            await Assert.That(failure?.InnerException?.InnerException).IsTypeOf<FileNotFoundException>();
            return;
        }

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure?.InnerException).IsNull();
        string message = initialized && format == "baml"
            ? "Navigation to BAML outside of the application is not supported."
            : $"ResourceDictionary LoadFrom operation failed with URI '{source}'.";
        await Assert.That(failure?.Message).IsEqualTo(message);
    }

    /// <summary>A package whose opened part stream throws during disposal.</summary>
    /// <param name="uri">The part URI.</param>
    /// <param name="packageContentType">The part's media type.</param>
    /// <param name="validMarkup">Whether to provide a valid resource dictionary.</param>
    private sealed class DisposeFailurePackage(Uri uri, string packageContentType, bool validMarkup) : Package(FileAccess.Read)
    {
        /// <summary>Gets the disposal failure instance.</summary>
        public IOException DisposeFailure { get; } = new("dispose sentinel");

        /// <summary>Gets the number of stream open attempts.</summary>
        public int StreamOpenCount { get; private set; }

        /// <summary>Gets the number of stream disposal attempts.</summary>
        public int DisposeCount { get; private set; }

        /// <summary>Gets the requested stream mode.</summary>
        public FileMode OpenMode { get; private set; }

        /// <summary>Gets the requested stream access.</summary>
        public FileAccess OpenAccess { get; private set; }

        protected override PackagePart CreatePartCore(Uri partUri, string contentType, CompressionOption compressionOption) => throw new NotSupportedException();

        protected override void DeletePartCore(Uri partUri) => throw new NotSupportedException();

        protected override void FlushCore() { }

        protected override PackagePart? GetPartCore(Uri partUri) => partUri == uri ? new DisposeFailurePart(this, uri, packageContentType, validMarkup) : null;

        protected override PackagePart[] GetPartsCore() => [new DisposeFailurePart(this, uri, packageContentType, validMarkup)];

        /// <summary>A part returning a stream that fails on disposal.</summary>
        /// <param name="package">The owning package.</param>
        /// <param name="uri">The part URI.</param>
        /// <param name="contentType">The part's media type.</param>
        /// <param name="validMarkup">Whether to provide a valid resource dictionary.</param>
        private sealed class DisposeFailurePart(DisposeFailurePackage package, Uri uri, string contentType, bool validMarkup) : PackagePart(package, uri, contentType)
        {
            protected override Stream GetStreamCore(FileMode mode, FileAccess access)
            {
                package.StreamOpenCount++;
                package.OpenMode = mode;
                package.OpenAccess = access;
                return new DisposeFailureStream(package, validMarkup);
            }
        }

        /// <summary>A markup stream that throws when disposed.</summary>
        /// <param name="package">The owning package.</param>
        /// <param name="validMarkup">Whether to provide a valid resource dictionary.</param>
        private sealed class DisposeFailureStream(DisposeFailurePackage package, bool validMarkup) : MemoryStream(System.Text.Encoding.UTF8.GetBytes(validMarkup ? Markup : "<invalid"))
        {
            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    package.DisposeCount++;
                    if (package.DisposeCount == 1)
                    {
                        base.Dispose(disposing);
                        throw package.DisposeFailure;
                    }
                }

                base.Dispose(disposing);
            }
        }
    }

    /// <summary>A package whose only part throws an identifiable stream exception.</summary>
    /// <param name="uri">The part URI.</param>
    private sealed class ThrowingPackage(Uri uri) : Package(FileAccess.Read)
    {
        /// <summary>Gets the stream failure instance.</summary>
        public IOException StreamFailure { get; } = new("stream sentinel");

        /// <summary>Gets the number of stream open attempts.</summary>
        public int StreamOpenCount { get; private set; }

        /// <summary>Gets the requested stream mode.</summary>
        public FileMode OpenMode { get; private set; }

        /// <summary>Gets the requested stream access.</summary>
        public FileAccess OpenAccess { get; private set; }

        protected override PackagePart CreatePartCore(Uri partUri, string contentType, CompressionOption compressionOption) => throw new NotSupportedException();

        protected override void DeletePartCore(Uri partUri) => throw new NotSupportedException();

        protected override void FlushCore() { }

        protected override PackagePart? GetPartCore(Uri partUri) => partUri == uri ? new ThrowingPart(this, uri) : null;

        protected override PackagePart[] GetPartsCore() => [new ThrowingPart(this, uri)];

        /// <summary>A part that fails while opening its stream.</summary>
        /// <param name="package">The owning package.</param>
        /// <param name="uri">The part URI.</param>
        private sealed class ThrowingPart(ThrowingPackage package, Uri uri) : PackagePart(package, uri, "application/octet-stream")
        {
            protected override Stream GetStreamCore(FileMode mode, FileAccess access)
            {
                package.StreamOpenCount++;
                package.OpenMode = mode;
                package.OpenAccess = access;
                throw package.StreamFailure;
            }
        }
    }
}
