// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks that DocumentReference and PageContent load the compiled and loose resources that a pack://application source names.
/// The resources are the generated resource set of this test assembly (Fixtures/DocumentSourceResources.g.resources).
/// </summary>
[NotInParallel]
public sealed class ApplicationResourceSourceTests
{
    /// <summary>The name of a page resource.</summary>
    private const string PageName = "page.xaml";

    /// <summary>The name of a document resource.</summary>
    private const string DocumentName = "doc.xaml";

    /// <summary>The width that the loose page declares.</summary>
    private const double LoosePageWidth = 321D;

    /// <summary>The width that the stub loader gives its page.</summary>
    private const double CompiledPageWidth = 777D;

    /// <summary>The longest wait for an asynchronous request.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The bytes of the compiled page in the resource set.</summary>
    private static readonly byte[] CompiledBytes = [1, 0, 1, 0];

    /// <summary>A loose XAML resource loads as the page, with the pack URI as its base URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LooseXamlResourceLoadsAsPage()
    {
        var source = Source($"loose/{PageName}");

        var page = new PageContent { Source = source }.GetPageRoot(false);

        await Assert.That(page.Width).IsEqualTo(LoosePageWidth);
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(source);
    }

    /// <summary>A loose XAML resource loads as the document of a reference.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LooseXamlResourceLoadsAsDocument()
    {
        var reference = new DocumentReference { Source = Source($"loose/{DocumentName}") };

        var document = reference.GetDocument(false);

        await Assert.That(document).IsNotNull();
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
    }

    /// <summary>The compiled form of a XAML resource is loaded first, through the installed root loader, with the resource assembly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompiledResourceLoadsThroughTheRootLoader()
    {
        var source = Source($"both/{PageName}");
        var loader = new StubRootLoader(new FixedPage { Width = CompiledPageWidth });
        using var installed = new LoaderScope(loader);

        var page = new PageContent { Source = source }.GetPageRoot(false);

        await Assert.That(page.Width).IsEqualTo(CompiledPageWidth);
        await Assert.That(loader.Received).IsEquivalentTo(CompiledBytes);
        await Assert.That(loader.BaseUri).IsEqualTo(source);
        await Assert.That(loader.ResourceAssembly).IsSameReferenceAs(typeof(ApplicationResourceSourceTests).Assembly);
    }

    /// <summary>A resource path is matched without regard to its case, and a sub-folder is part of the resource name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResourcePathIgnoresCase()
    {
        using var installed = new LoaderScope(new StubRootLoader(new FixedPage { Width = CompiledPageWidth }));

        var page = new PageContent { Source = Source("CI/Pages/First.xaml") }.GetPageRoot(false);

        await Assert.That(page.Width).IsEqualTo(CompiledPageWidth);
    }

    /// <summary>A compiled document loads as the document of a reference.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompiledResourceLoadsAsDocument()
    {
        var root = new FixedDocument();
        using var installed = new LoaderScope(new StubRootLoader(root));
        var reference = new DocumentReference { Source = Source($"baml/{DocumentName}") };

        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(root);
    }

    /// <summary>The asynchronous page request completes with the compiled page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompiledResourceCompletesAsynchronousRequest()
    {
        using var installed = new LoaderScope(new StubRootLoader(new FixedPage { Width = CompiledPageWidth }));
        var content = new PageContent { Source = Source($"baml/{PageName}") };
        var completed = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        content.GetPageRootCompleted += (_, e) => completed.TrySetResult(e);

        content.GetPageRootAsync(false);
        var result = await completed.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));

        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Result.Width).IsEqualTo(CompiledPageWidth);
    }

    /// <summary>A request for the compiled form itself fails, as WPF does not serve .baml names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectRequestForCompiledNameFails()
    {
        var content = new PageContent { Source = Source("baml/page.baml") };

        await Assert.That(() => content.GetPageRoot(false)).Throws<IOException>();
    }

    /// <summary>A resource that the assembly does not have fails with an IOException for both loaders.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingResourceFails()
    {
        await Assert.That(static () => new PageContent { Source = Source($"none/{PageName}") }.GetPageRoot(false)).Throws<IOException>();
        await Assert.That(static () => new DocumentReference { Source = Source($"none/{DocumentName}") }.GetDocument(false)).Throws<IOException>();
    }

    /// <summary>With reflection discovery off, compiled content is not loaded and the root loader is not called.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompiledResourceNeedsReflectionDiscovery()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var loader = new StubRootLoader(new FixedPage { Width = CompiledPageWidth });
            using var installed = new LoaderScope(loader);
            var content = new PageContent { Source = Source($"both/{PageName}") };

            await Assert.That(() => content.GetPageRoot(false)).Throws<NotSupportedException>();
            await Assert.That(loader.Received).IsNull();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Compiled content cannot be loaded until a root loader is installed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompiledResourceNeedsARootLoader()
    {
        using var installed = new LoaderScope(null);
        var content = new PageContent { Source = Source($"baml/{PageName}") };

        await Assert.That(() => content.GetPageRoot(false)).Throws<NotSupportedException>();
    }

    /// <summary>A page source whose root is not a fixed page fails with the WPF exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageRootOfAnotherTypeFailsAsInWpf()
    {
        using var installed = new LoaderScope(new StubRootLoader(new FixedDocument()));

        await Assert.That(static () => new PageContent { Source = Source($"baml/{PageName}") }.GetPageRoot(false)).Throws<ApplicationException>();
    }

    /// <summary>A document source whose root is not a fixed document fails with a null reference, as WPF dereferences the cast result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentRootOfAnotherTypeFailsAsInWpf()
    {
        using var installed = new LoaderScope(new StubRootLoader(new FixedPage()));

        await Assert.That(static () => new DocumentReference { Source = Source($"baml/{DocumentName}") }.GetDocument(false)).Throws<NullReferenceException>();
    }

    /// <summary>A resource whose extension maps to no known content type is not a page or a document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResourceOfUnknownTypeIsRejected()
    {
        var pageError = await Assert.That(static () => new PageContent { Source = Source("unknown/page.bin") }.GetPageRoot(false)).Throws<ApplicationException>();
        var documentError = await Assert.That(static () => new DocumentReference { Source = Source("unknown/page.bin") }.GetDocument(false)).Throws<ApplicationException>();

        await Assert.That(pageError!.Message).IsEqualTo("PageContent.Source references an unrecognized type of page stream.");
        await Assert.That(documentError!.Message).IsEqualTo("DocumentReference.Source references an unrecognized type of document stream.");
    }

    /// <summary>Builds the pack URI of a resource of this test assembly.</summary>
    /// <param name="path">The resource path.</param>
    /// <returns>The pack URI.</returns>
    private static Uri Source(string path) => PackUriHelper.Create(new("application://"), new($"/RPF.Presentation.Tests;component/{path}", UriKind.Relative));

    /// <summary>Installs a component loader for the length of a scope.</summary>
    private sealed class LoaderScope : IDisposable
    {
        /// <summary>The loader that was installed before the scope.</summary>
        private readonly ICompiledComponentLoader? _previous = PresentationRuntime.ComponentLoader;

        /// <summary>Initializes a new instance of the <see cref="LoaderScope"/> class.</summary>
        /// <param name="loader">The loader to install, or null for none.</param>
        public LoaderScope(ICompiledComponentLoader? loader) => PresentationRuntime.ComponentLoader = loader;

        /// <inheritdoc/>
        public void Dispose() => PresentationRuntime.ComponentLoader = _previous;
    }

    /// <summary>A root loader that records what it is given and returns a prepared root.</summary>
    /// <param name="root">The root that it returns.</param>
    private sealed class StubRootLoader(object root) : ICompiledComponentLoader, ICompiledRootLoader
    {
        /// <summary>Gets the bytes of the compiled resource.</summary>
        public byte[]? Received { get; private set; }

        /// <summary>Gets the base URI that was passed.</summary>
        public Uri? BaseUri { get; private set; }

        /// <summary>Gets the assembly that was passed.</summary>
        public Assembly? ResourceAssembly { get; private set; }

        /// <inheritdoc/>
        public void LoadComponent(object component, Uri resourceLocator) => throw new NotSupportedException();

        /// <inheritdoc/>
        public object LoadRoot(Stream stream, Uri baseUri, Assembly? resourceAssembly)
        {
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            Received = copy.ToArray();
            BaseUri = baseUri;
            ResourceAssembly = resourceAssembly;
            return root;
        }
    }
}
