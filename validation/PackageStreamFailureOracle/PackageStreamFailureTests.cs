// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;

namespace PackageStreamFailureOracle;

/// <summary>Probes failure precedence for registered package stream opening.</summary>
public sealed class PackageStreamFailureTests
{
    /// <summary>Checks a throwing package stream with an unsupported MIME type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceUnsupportedMimeAndThrowingStreamReportsStreamFailure()
    {
        const int InitializedConverterCount = 9;
        bool initialized = Environment.GetEnvironmentVariable("RPF_PROBE_INITIALIZED") == "1";
        var factory = typeof(ResourceDictionary).Assembly.GetType("MS.Internal.AppModel.MimeObjectFactory")!;
        var field = factory.GetField("_objectConvertersCore", BindingFlags.NonPublic | BindingFlags.Static)!;
        var converters = (IDictionary)field.GetValue(null)!;
        await Assert.That(converters.Count).IsEqualTo(0);
        if (initialized)
        {
            RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        }

        await Assert.That(converters.Count).IsEqualTo(initialized ? InitializedConverterCount : 0);
        var partUri = PackUriHelper.CreatePartUri(new("/source.data", UriKind.Relative));
        using var package = new ThrowingPackage(partUri);
        var packageUri = new Uri("file:///rpf-throwing-package-stream.xps");
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var merged = new ResourceDictionary { ["merged"] = "merged value" };
            var dictionary = new ResourceDictionary { ["local"] = "local value" };
            dictionary.MergedDictionaries.Add(merged);
            var source = PackUriHelper.Create(packageUri, partUri);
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
            await Assert.That(dictionary.Contains("local")).IsFalse();
            await Assert.That(dictionary.Count).IsEqualTo(0);
            await Assert.That(dictionary.Contains("merged")).IsTrue();
            await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
            await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(merged);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>A package whose part throws while opening its stream.</summary>
    /// <param name="uri">The part URI.</param>
    private sealed class ThrowingPackage(Uri uri) : Package(FileAccess.Read)
    {
        /// <summary>The only part URI.</summary>
        private readonly Uri _uri = uri;

        /// <summary>Gets the number of stream open attempts.</summary>
        public int StreamOpenCount { get; private set; }

        /// <summary>Gets the stream failure instance.</summary>
        public IOException StreamFailure { get; } = new("stream sentinel");

        /// <summary>Gets the requested stream mode.</summary>
        public FileMode OpenMode { get; private set; }

        /// <summary>Gets the requested stream access.</summary>
        public FileAccess OpenAccess { get; private set; }

        protected override PackagePart CreatePartCore(Uri partUri, string contentType, CompressionOption compressionOption) => throw new NotSupportedException();

        protected override void DeletePartCore(Uri partUri) => throw new NotSupportedException();

        protected override void FlushCore() { }

        protected override PackagePart? GetPartCore(Uri partUri) => partUri == _uri ? new ThrowingPart(this, _uri) : null;

        protected override PackagePart[] GetPartsCore() => [new ThrowingPart(this, _uri)];

        /// <summary>A part that throws an identifiable I/O exception on opening.</summary>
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
