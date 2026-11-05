// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !WPF_REFERENCE
extern alias PackageImplementation;
#endif

using System.IO;
using System.IO.Packaging;
using System.Text;
using System.Windows.Documents;
using TUnit.Core.Executors;
#if !WPF_REFERENCE
using CompressionOption = PackageImplementation::System.IO.Packaging.CompressionOption;
#endif

namespace PageContentPackageBoundary;

/// <summary>Exercises the public loader's exception boundaries using instrumented package parts.</summary>
[TestExecutor<RPF.Presentation.Tests.DispatcherTestExecutor>]
public sealed class PageContentTests
{
    /// <summary>The print-ticket relationship target failure scenario.</summary>
    private const string Relationship = "relationship";

    /// <summary>The required-resource target failure scenario.</summary>
    private const string RequiredResource = "required-resource";

    /// <summary>The prefix selecting DocumentReference.</summary>
    private const string DocumentPrefix = "document-";

    /// <summary>The cached WPF navigation compatibility switch.</summary>
    private const string OptOutSwitch = "Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock";

    /// <summary>Checks the one scenario selected for this fresh process.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredPackageFailurePreservesLoaderBoundary()
    {
        string scenario = Environment.GetEnvironmentVariable("RPF_PACKAGE_BOUNDARY_SCENARIO") ?? Relationship;
        bool optOut = Environment.GetEnvironmentVariable("RPF_PACKAGE_BOUNDARY_OPTOUT") == "1";
        AppContext.SetSwitch(OptOutSwitch, optOut);
        await VerifyScenario(scenario, optOut);
        if (Environment.GetEnvironmentVariable("RPF_PACKAGE_BOUNDARY_FLIP_SWITCH") != "1")
        {
            return;
        }

        AppContext.SetSwitch(OptOutSwitch, !optOut);
        await VerifyScenario(scenario, optOut);
    }

    /// <summary>Checks one load against the compatibility switch's first observed value.</summary>
    /// <param name="scenario">The selected failing operation and public caller.</param>
    /// <param name="optOut">The expected cached switch value.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyScenario(string scenario, bool optOut)
    {
        bool document = scenario.StartsWith(DocumentPrefix, StringComparison.Ordinal);
        string stage = document ? scenario[DocumentPrefix.Length..] : scenario;
        using var package = new ProbePackage(stage, document);
        var packageUri = new Uri($"file:///rpf-page-boundary-{Guid.NewGuid():N}.xps");
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = PackUriHelper.Create(packageUri, package.SourceUri);
            object? result = null;
            Exception? failure = null;
            try
            {
                result = document
                    ? new DocumentReference { Source = source }.GetDocument(false)
                    : new PageContent { Source = source }.GetPageRoot(false);
            }
            catch (Exception exception)
            {
                failure = exception;
            }

            TestContext.Current!.Output.WriteLine(
                $"Boundary scenario={scenario}; optOut={optOut}; failure={failure}; result={result?.GetType()}; " +
                $"opens={package.SourceOpenCount}; target={package.TargetLookupCount}; disposals={package.Stream.DisposeCount}");
            TestContext.Current.Output.WriteLine(string.Join(",", package.RequestedUris));
            await AssertOutcome(package, stage, document, optOut, failure, result);
        }
        finally
        {
            package.Stream.ThrowOnDispose = false;
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Asserts the caller-specific failure and the operation that produced it.</summary>
    /// <param name="package">The instrumented package.</param>
    /// <param name="stage">The selected operation.</param>
    /// <param name="document">Whether the public caller is DocumentReference.</param>
    /// <param name="optOut">The expected cached compatibility setting.</param>
    /// <param name="failure">The observed exception.</param>
    /// <param name="result">The loaded root.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertOutcome(ProbePackage package, string stage, bool document, bool optOut, Exception? failure, object? result)
    {
#if WPF_REFERENCE
        if (stage is Relationship or RequiredResource)
        {
            // WPF does not validate relationships from this synthetic Package implementation.
            // These oracle cases pin that limitation; the RPF cases test the selected guard contract.
            await Assert.That(failure).IsNull();
            await Assert.That(result).IsNotNull();
            await Assert.That(package.TargetLookupCount).IsEqualTo(0);
            return;
        }
#else
        if (stage is Relationship or RequiredResource)
        {
            await Assert.That(package.TargetLookupCount).IsEqualTo(1);
        }
#endif

        await Assert.That(package.SourceOpenCount).IsEqualTo(1);
        await Assert.That(package.Stream.DisposeCount).IsGreaterThanOrEqualTo(stage == "getstream" ? 0 : 1);
        bool guarded = !document && stage is Relationship or RequiredResource;
#if WPF_REFERENCE
        guarded |= !document && stage == "dispose";
#endif
        if (guarded && !optOut)
        {
            await Assert.That(failure).IsNull();
            await Assert.That(result).IsNull();
        }
        else
        {
            await Assert.That(failure).IsTypeOf<NullReferenceException>();
        }
    }

    /// <summary>Supplies a missing runtime dependency to exercise actual null dereference failures.</summary>
    /// <returns>A missing stream, used only by intentionally failing package operations.</returns>
    private static Stream MissingStream() => null!;

    /// <summary>Supplies a valid fixed payload and throws only at the selected package operation.</summary>
    private sealed class ProbePackage : Package
    {
        /// <summary>The selected failing operation.</summary>
        private readonly string _stage;

        /// <summary>The main part's MIME type.</summary>
        private readonly string _contentType;

        /// <summary>Initializes a new instance of the <see cref="ProbePackage"/> class.</summary>
        /// <param name="stage">The operation that throws.</param>
        /// <param name="document">Whether to supply a fixed document instead of a fixed page.</param>
        public ProbePackage(string stage, bool document)
            : base(FileAccess.ReadWrite)
        {
            _stage = stage;
            SourceUri = PackUriHelper.CreatePartUri(new(document ? "/source.fdoc" : "/source.fpage", UriKind.Relative));
            _contentType = document ? "application/vnd.ms-package.xps-fixeddocument+xml" : "application/vnd.ms-package.xps-fixedpage+xml";
            string root = document ? "FixedDocument" : "FixedPage Width='1' Height='1' xml:lang='en-US'";
            Stream = new(Encoding.UTF8.GetBytes($"<{root} xmlns='http://schemas.microsoft.com/xps/2005/06'/>"), stage == "dispose");
            if (stage is not Relationship and not RequiredResource)
            {
                return;
            }

            string relationshipType = stage == RequiredResource ? RequiredResource : "printticket";
            _ = GetPart(SourceUri).CreateRelationship(
                new("target.xml", UriKind.Relative),
                TargetMode.Internal,
                $"http://schemas.microsoft.com/xps/2005/06/{relationshipType}");
        }

        /// <summary>Gets the source part URI.</summary>
        public Uri SourceUri { get; }

        /// <summary>Gets the source stream.</summary>
        public ProbeStream Stream { get; }

        /// <summary>Gets the number of source stream openings.</summary>
        public int SourceOpenCount { get; private set; }

        /// <summary>Gets the number of relationship target lookups.</summary>
        public int TargetLookupCount { get; private set; }

        /// <summary>Gets the requested part paths.</summary>
        public List<string> RequestedUris { get; } = [];

        protected override PackagePart CreatePartCore(Uri partUri, string contentType, CompressionOption compressionOption) =>
            new ProbePart(this, partUri, contentType, static () => new MemoryStream());

        protected override void DeletePartCore(Uri partUri) => throw new NotSupportedException();

        protected override void FlushCore() { }

        protected override PackagePart? GetPartCore(Uri partUri)
        {
            RequestedUris.Add(partUri.OriginalString);
            if (partUri == SourceUri)
            {
                return new ProbePart(this, partUri, _contentType, OpenSource);
            }

            if (partUri.OriginalString != "/target.xml")
            {
                return null;
            }

            TargetLookupCount++;
            _ = MissingStream().ReadByte();
            return null;
        }

        protected override PackagePart[] GetPartsCore() => [GetPartCore(SourceUri)!];

        /// <summary>Opens the source stream, failing before acquisition when selected.</summary>
        /// <returns>The instrumented source stream.</returns>
        private ProbeStream OpenSource()
        {
            SourceOpenCount++;
            if (_stage == "getstream")
            {
                _ = MissingStream().ReadByte();
            }

            return Stream;
        }

        /// <summary>Forwards opening to the selected instrumented operation.</summary>
        /// <param name="package">The containing package.</param>
        /// <param name="uri">The part location.</param>
        /// <param name="contentType">The part MIME type.</param>
        /// <param name="open">The stream-opening operation.</param>
        private sealed class ProbePart(ProbePackage package, Uri uri, string contentType, Func<Stream> open) : PackagePart(package, uri, contentType)
        {
            protected override Stream GetStreamCore(FileMode mode, FileAccess access) => open();
        }
    }

    /// <summary>Can throw from stream disposal without interfering with package cleanup.</summary>
    /// <param name="bytes">The XML content.</param>
    /// <param name="throwOnDispose">Whether to fail during disposal.</param>
    private sealed class ProbeStream(byte[] bytes, bool throwOnDispose) : MemoryStream(bytes)
    {
        /// <summary>Gets or sets whether disposing throws the sentinel exception.</summary>
        public bool ThrowOnDispose { get; set; } = throwOnDispose;

        /// <summary>Gets the number of disposal calls.</summary>
        public int DisposeCount { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeCount++;
                if (ThrowOnDispose)
                {
                    _ = MissingStream().ReadByte();
                }
            }

            base.Dispose(disposing);
        }
    }
}
