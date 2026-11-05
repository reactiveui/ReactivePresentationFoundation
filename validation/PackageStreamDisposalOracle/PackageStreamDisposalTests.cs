// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Markup;
using System.Xml;

namespace PackageStreamDisposalOracle;

/// <summary>Records WPF package stream disposal behavior during source loading failures.</summary>
public sealed class PackageStreamDisposalTests
{
    /// <summary>Records the failure and stream state for a source loading scenario.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SourceFailureRecordsPackageStreamDisposal()
    {
        const int initializedConverterCount = 9;
        string scenario = Environment.GetEnvironmentVariable("RPF_PROBE_SCENARIO")!;
        bool initialized = scenario != "unsupported-cold";
        bool throwOnDispose = Environment.GetEnvironmentVariable("RPF_PROBE_THROW_DISPOSE") == "1";
        string mime = GetMime(scenario);
        var factory = typeof(ResourceDictionary).Assembly.GetType("MS.Internal.AppModel.MimeObjectFactory")!;
        var field = factory.GetField("_objectConvertersCore", BindingFlags.NonPublic | BindingFlags.Static)!;
        var converters = (IDictionary)field.GetValue(null)!;
        await Assert.That(converters.Count).IsEqualTo(0);
        if (initialized)
        {
            RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        }

        await Assert.That(converters.Count).IsEqualTo(initialized ? initializedConverterCount : 0);
        var partUri = PackUriHelper.CreatePartUri(new("/source.data", UriKind.Relative));
        using var package = new ProbePackage(partUri, mime, throwOnDispose);
        var packageUri = new Uri("file:///rpf-disposal-package.xps");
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

            await AssertFailure(scenario, source, failure);
            await Assert.That(package.Stream.DisposeCount).IsEqualTo(0);
            await Assert.That(package.OpenCount).IsEqualTo(1);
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
            package.Stream.DisableThrowOnDispose();
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Checks the failure for the selected scenario.</summary>
    /// <param name="scenario">The scenario name.</param>
    /// <param name="source">The source URI.</param>
    /// <param name="failure">The observed exception.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFailure(string scenario, Uri source, Exception? failure)
    {
        if (scenario == "xaml-warm")
        {
            const string message = "Unexpected end of file has occurred. The following elements are not closed: Broken, ResourceDictionary. Line 1, position 95.";
            await Assert.That(failure).IsTypeOf<XamlParseException>();
            await Assert.That(failure!.Message).IsEqualTo(message);
            await Assert.That(failure.InnerException).IsTypeOf<XmlException>();
            await Assert.That(failure.InnerException!.Message).IsEqualTo(message);
            return;
        }

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        string expected = scenario == "baml-warm"
            ? "Navigation to BAML outside of the application is not supported."
            : $"ResourceDictionary LoadFrom operation failed with URI '{source}'.";
        await Assert.That(failure!.Message).IsEqualTo(expected);
        await Assert.That(failure.InnerException).IsNull();
    }

    /// <summary>Gets the content type for a probe scenario.</summary>
    /// <param name="scenario">The scenario name.</param>
    /// <returns>The content type.</returns>
    private static string GetMime(string scenario) => scenario switch
    {
        "unsupported-cold" or "unsupported-warm" => "application/octet-stream",
        "baml-warm" => "application/baml+xml",
        "xaml-warm" => "application/xaml+xml",
        _ => throw new InvalidOperationException("Unrecognized scenario"),
    };

    /// <summary>Provides a package containing an instrumented stream.</summary>
    /// <param name="uri">The package part URI.</param>
    /// <param name="mime">The part content type.</param>
    /// <param name="throwOnDispose">Whether stream disposal throws.</param>
    private sealed class ProbePackage(Uri uri, string mime, bool throwOnDispose) : Package(FileAccess.Read)
    {
        /// <summary>Gets the instrumented stream.</summary>
        public ProbeStream Stream { get; } = new(throwOnDispose);

        /// <summary>Gets the number of stream opens.</summary>
        public int OpenCount { get; private set; }

        /// <summary>Gets the requested stream open mode.</summary>
        public FileMode OpenMode { get; private set; }

        /// <summary>Gets the requested stream access.</summary>
        public FileAccess OpenAccess { get; private set; }

        protected override PackagePart CreatePartCore(Uri partUri, string contentType, CompressionOption compressionOption) => throw new NotSupportedException();

        protected override void DeletePartCore(Uri partUri) => throw new NotSupportedException();

        protected override void FlushCore() { }

        protected override PackagePart? GetPartCore(Uri partUri) => partUri == uri ? new ProbePart(this, uri, mime) : null;

        protected override PackagePart[] GetPartsCore() => [new ProbePart(this, uri, mime)];

        /// <summary>Provides the instrumented package stream.</summary>
        /// <param name="package">The owning package.</param>
        /// <param name="uri">The part URI.</param>
        /// <param name="mime">The part content type.</param>
        private sealed class ProbePart(ProbePackage package, Uri uri, string mime) : PackagePart(package, uri, mime)
        {
            protected override Stream GetStreamCore(FileMode mode, FileAccess access)
            {
                package.OpenCount++;
                package.OpenMode = mode;
                package.OpenAccess = access;
                return package.Stream;
            }
        }
    }

    /// <summary>Counts disposal calls and optionally throws during disposal.</summary>
    /// <param name="throwOnDispose">Whether disposal throws.</param>
    private sealed class ProbeStream(bool throwOnDispose) : MemoryStream("<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Broken>"u8.ToArray())
    {
        /// <summary>Tracks whether disposal throws.</summary>
        private bool _throwOnDispose = throwOnDispose;

        /// <summary>Gets the number of disposal calls.</summary>
        public int DisposeCount { get; private set; }

        /// <summary>Disables the disposal sentinel for package cleanup.</summary>
        public void DisableThrowOnDispose() => _throwOnDispose = false;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeCount++;
                if (_throwOnDispose)
                {
                    throw new IOException("dispose sentinel");
                }
            }

            base.Dispose(disposing);
        }
    }
}
