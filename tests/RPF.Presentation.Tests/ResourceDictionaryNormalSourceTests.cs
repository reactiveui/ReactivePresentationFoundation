// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Net;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF 10.0.13 normal dictionary sources separately from restrictive page provenance.</summary>
[TestExecutor<DispatcherTestExecutor>]
public sealed class ResourceDictionaryNormalSourceTests
{
    /// <summary>The WPF presentation namespace.</summary>
    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The namespace for dictionary keys.</summary>
    private const string Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The generic XAML package response type.</summary>
    private const string XamlMime = "application/xaml+xml";

    /// <summary>A resource key used by the source fixtures.</summary>
    private const string ValueKey = "value";

    /// <summary>The resource discarded before a source is opened.</summary>
    private const string OldKey = "old";

    /// <summary>A resource whose prior merged scope survives failed source conversion.</summary>
    private const string MergedKey = "merged";

    /// <summary>The custom resource key that distinguishes unrestricted from restrictive readers.</summary>
    private const string CustomKey = "custom";

    /// <summary>A loose dictionary entry accepted by both reader policies.</summary>
    private const string Brush = "<SolidColorBrush x:Key='value' Color='Red'/>";

#if WPF_ORACLE
    /// <summary>The parent-owned directory for rejected loose sources retained by genuine WPF.</summary>
    private const string ChildDirectoryVariable = "RPF_NORMAL_SOURCE_ORACLE_DIRECTORY";

    /// <summary>The maximum duration of an isolated WPF oracle child.</summary>
    private const int ChildTimeoutSeconds = 60;
#endif

    /// <summary>Loads absolute source URIs from lazy and implicit resources without inheriting the page base URI.</summary>
    /// <param name="child">Whether the resources belong to the child canvas.</param>
    /// <param name="implicitResources">Whether the property contains implicit entries.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task PageResourcesLoadAbsoluteSourceWithoutChangingBaseUri(bool child, bool implicitResources)
    {
        using var fixture = new Fixture();
        ResourceDictionary dictionary = fixture.PageResources(child, implicitResources);
        Uri file = fixture.Write("with # marker.XAML", DictionaryMarkup(Brush));
        var source = new Uri($"{file.AbsoluteUri}?version=1#section");
        dictionary[OldKey] = new();
        dictionary.MergedDictionaries.Add(new() { [MergedKey] = new() });

        dictionary.Source = source;

        await Assert.That(((IUriContext)dictionary).BaseUri).IsNull();
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(((SolidColorBrush)dictionary[ValueKey]).Color).IsEqualTo(Colors.Red);
        await Assert.That(dictionary.Contains(OldKey)).IsFalse();
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(0);
        await using FileStream exclusive = File.Open(file.LocalPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        await Assert.That(exclusive.CanWrite).IsTrue();
    }

    /// <summary>Implicit and lazy page dictionaries load custom resources while explicit restrictive dictionaries filter them.</summary>
    /// <param name="implicitResources">Whether the normal dictionary has implicit entries.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NormalSourcesRetainUnrestrictedPolicy(bool implicitResources)
    {
        using var fixture = new Fixture();
        Uri source = fixture.Write("custom.xaml", DictionaryMarkup(CustomMarkup()));
        ResourceDictionary normal = fixture.PageResources(false, implicitResources);
        ResourceDictionary restrictive = fixture.ExplicitPageResources();
        Uri restrictiveBase = ((IUriContext)restrictive).BaseUri;

        normal.Source = source;
        restrictive.Source = source;

        await Assert.That(normal[CustomKey]).IsTypeOf<NormalDictionarySourceValue>();
        await Assert.That(restrictive.Contains(CustomKey)).IsFalse();
        await Assert.That(((IUriContext)normal).BaseUri).IsNull();
        await Assert.That(((IUriContext)restrictive).BaseUri).IsEqualTo(restrictiveBase);
    }

    /// <summary>Relative sources on normal page resources resolve from the application base instead of their containing page.</summary>
    /// <param name="implicitResources">Whether the normal dictionary has implicit entries.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RelativeSourceWithoutDictionaryBaseFailsAfterEagerMutation(bool implicitResources)
    {
        using var fixture = new Fixture();
        _ = fixture.Write("relative-only.xaml", DictionaryMarkup(Brush));
        ResourceDictionary dictionary = fixture.PageResources(false, implicitResources);
        dictionary[OldKey] = new();
        var merged = new ResourceDictionary { [MergedKey] = new() };
        dictionary.MergedDictionaries.Add(merged);
        var source = new Uri("relative-only.xaml", UriKind.Relative);

        IOException? error = await Assert.That(() => dictionary.Source = source).Throws<IOException>();

        await Assert.That(error!.Message).IsEqualTo("Cannot locate resource 'relative-only.xaml'.");
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(merged);
        await Assert.That(((IUriContext)dictionary).BaseUri).IsNull();
    }

    /// <summary>Manually supplied dictionary bases resolve nested sources without promoting loaded dictionaries to restrictive provenance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedSourcesRetainDocumentBasesAndNormalPolicy()
    {
        using var fixture = new Fixture();
        _ = fixture.Write("child.xaml", DictionaryMarkup(CustomMarkup()));
        Uri outer = fixture.Write("outer.xaml", DictionaryMarkup(
            "<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='child.xaml'/></ResourceDictionary.MergedDictionaries>" +
            "<ResourceDictionary x:Key='value'/>"));
        Uri baseUri = fixture.Write("base.xaml", string.Empty);
        var dictionary = new ResourceDictionary();
        ((IUriContext)dictionary).BaseUri = baseUri;

        dictionary.Source = new("outer.xaml", UriKind.Relative);
        var nested = (ResourceDictionary)dictionary[ValueKey];
        nested.Source = new("child.xaml", UriKind.Relative);

        await Assert.That(dictionary[CustomKey]).IsTypeOf<NormalDictionarySourceValue>();
        await Assert.That(nested[CustomKey]).IsTypeOf<NormalDictionarySourceValue>();
        await Assert.That(((IUriContext)dictionary).BaseUri).IsEqualTo(baseUri);
        await Assert.That(((IUriContext)nested).BaseUri).IsEqualTo(outer);
        await Assert.That(((IUriContext)dictionary.MergedDictionaries[0]).BaseUri).IsEqualTo(outer);
    }

    /// <summary>Non-XAML sources fail through dictionary root conversion after clearing local entries.</summary>
    /// <param name="extension">The existing file extension.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt")]
    [Arguments(".xml")]
    [Arguments(".baml")]
    public async Task UnsupportedFileConversionUsesDictionaryFailure(string extension)
    {
#if WPF_ORACLE
        if (await RunRejectedSourceInChild(nameof(UnsupportedFileConversionUsesDictionaryFailure)))
        {
            return;
        }

        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
#endif
        using var fixture = new Fixture();
        Uri source = fixture.Write($"existing{extension}", DictionaryMarkup(Brush));
        var dictionary = new ResourceDictionary { [OldKey] = new() };
        var merged = new ResourceDictionary { [MergedKey] = new() };
        dictionary.MergedDictionaries.Add(merged);

        InvalidOperationException? error = await Assert.That(() => dictionary.Source = source).Throws<InvalidOperationException>();

        string expected = extension == ".baml"
            ? "Navigation to BAML outside of the application is not supported."
            : $"ResourceDictionary LoadFrom operation failed with URI '{source}'.";
        await Assert.That(error!.Message).IsEqualTo(expected);
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(merged);
    }

    /// <summary>Missing files fail before extension conversion and retain the WPF file-response exception chain.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingFileFailsBeforeMimeConversion()
    {
        using var fixture = new Fixture();
        var source = new Uri(Path.Combine(fixture.DirectoryPath, "absent.txt"));
        var dictionary = new ResourceDictionary { [OldKey] = new() };

        WebException? error = await Assert.That(() => dictionary.Source = source).Throws<WebException>();

        await Assert.That(error!.InnerException).IsTypeOf<WebException>();
        await Assert.That(error.InnerException!.InnerException).IsTypeOf<FileNotFoundException>();
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>Malformed XML is wrapped while an unexpected root fails dictionary conversion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParserAndWrongRootFailuresRetainEagerState()
    {
#if WPF_ORACLE
        if (await RunRejectedSourceInChild(nameof(ParserAndWrongRootFailuresRetainEagerState)))
        {
            return;
        }

        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
#endif
        using var fixture = new Fixture();
        Uri malformed = fixture.Write("malformed.xaml", "<ResourceDictionary");
        Uri wrongRoot = fixture.Write("wrong.xaml", $"<Canvas xmlns='{Presentation}'/>");
        var dictionary = new ResourceDictionary { [OldKey] = new() };

        await Assert.That(() => dictionary.Source = malformed).Throws<XamlParseException>();
        await Assert.That(dictionary.Source).IsSameReferenceAs(malformed);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(() => dictionary.Source = wrongRoot).Throws<InvalidOperationException>();
        await Assert.That(dictionary.Source).IsSameReferenceAs(wrongRoot);
    }

    /// <summary>Registered generic package parts use the same unrestricted reader and nested relative URI resolution.</summary>
    /// <param name="contentType">The declared response MIME type, including WPF's extension fallback cases.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(XamlMime)]
    [Arguments("application/vnd.ms-package.xps-resourcedictionary+xml")]
    [Arguments("text/plain")]
    [Arguments("application/octet-stream")]
    public async Task RegisteredPackageSourcesLoadNormalNestedDictionaries(string contentType)
    {
        using var fixture = new PackageFixture();
        Uri source = fixture.Write("/outer.xaml", contentType, DictionaryMarkup(
            "<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='child.xaml'/></ResourceDictionary.MergedDictionaries>"));
        _ = fixture.Write("/child.xaml", XamlMime, DictionaryMarkup(CustomMarkup()));
        var dictionary = new ResourceDictionary { Source = source };

        await Assert.That(dictionary[CustomKey]).IsTypeOf<NormalDictionarySourceValue>();
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(((IUriContext)dictionary).BaseUri).IsNull();
        await Assert.That(((IUriContext)dictionary.MergedDictionaries[0]).BaseUri).IsEqualTo(source);
    }

    /// <summary>Explicit XML package MIME types do not receive the undetermined-type extension fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredPackageXmlMimeDoesNotFallBackToExtension()
    {
        using var fixture = new PackageFixture();
        Uri source = fixture.Write("/dictionary.xaml", "application/xml", DictionaryMarkup(Brush));
        var dictionary = new ResourceDictionary { [OldKey] = new() };

        await Assert.That(() => dictionary.Source = source).Throws<InvalidOperationException>();

        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>Normal URI conversion still enforces the package boundary supplied by a dictionary's explicit base URI.</summary>
    /// <param name="crossPackage">Whether the target is another package or a local file.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NormalSourceCannotEscapePackageBase(bool crossPackage)
    {
        using var local = new Fixture();
        using var origin = new PackageFixture();
        using var other = new PackageFixture();
        Uri packageBase = origin.Write("/base.xaml", XamlMime, DictionaryMarkup(Brush));
        Uri source = crossPackage
            ? other.Write("/external.xaml", XamlMime, DictionaryMarkup(Brush))
            : local.Write("external.xaml", DictionaryMarkup(Brush));
        var dictionary = new ResourceDictionary { [OldKey] = new() };
        ((IUriContext)dictionary).BaseUri = packageBase;

        await Assert.That(() => dictionary.Source = source).Throws<FileFormatException>();

        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        dictionary.Source = packageBase;
        await Assert.That(dictionary.Contains(ValueKey)).IsTrue();
    }

    /// <summary>Source adoption preserves its notification owner despite unrelated local scope replacements.</summary>
    /// <param name="foreign">Whether the unrelated owner belongs to another dispatcher.</param>
    /// <param name="content">Whether the unrelated owner is a content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task AdoptedMergedCollectionRetainsItsOriginalNotificationOwner(bool foreign, bool content)
    {
        const string OriginalKey = "original";
        const string InheritedKey = "inherited";
        using var fixture = new Fixture();
        Uri source = fixture.Write("shared.xaml", DictionaryMarkup(
            "<ResourceDictionary.MergedDictionaries><ResourceDictionary>" + Brush + "</ResourceDictionary></ResourceDictionary.MergedDictionaries>" +
            $"<local:{nameof(NormalDictionarySourceRootReference)} x:Key='{OriginalKey}'/>"));
        var consumer = new TextBlock { DataContext = new SolidColorBrush(Colors.Green) };
        ResourceDictionary receiver = consumer.Resources;
        consumer.SetResourceReference(TextBlock.ForegroundProperty, ValueKey);
        receiver.Source = source;
        var original = (ResourceDictionary)receiver[OriginalKey];
        Color initial = ((SolidColorBrush)consumer.Foreground).Color;
        var blue = new SolidColorBrush(Colors.Blue);
        var inherited = new SolidColorBrush();
        _ = BindingOperations.SetBinding(inherited, SolidColorBrush.ColorProperty, new Binding(nameof(SolidColorBrush.Color)));
        var added = new ResourceDictionary { [ValueKey] = blue, [InheritedKey] = inherited };

        receiver.MergedDictionaries.Add(added);
        ReplaceUnrelatedResourceScope(foreign, content);

        await Assert.That(initial).IsEqualTo(Colors.Red);
        await Assert.That(original).IsNotSameReferenceAs(receiver);
        await Assert.That(original.MergedDictionaries).IsSameReferenceAs(receiver.MergedDictionaries);
        await Assert.That(((SolidColorBrush)consumer.Foreground).Color).IsEqualTo(Colors.Red);
        await Assert.That(inherited.Color).IsEqualTo(Colors.Transparent);
        await Assert.That(receiver[ValueKey]).IsSameReferenceAs(blue);
        _ = receiver.MergedDictionaries.Remove(added);
        await Assert.That(((SolidColorBrush)consumer.Foreground).Color).IsEqualTo(Colors.Red);
    }

    /// <summary>Replaces an unrelated owner's resource scope on the requested dispatcher.</summary>
    /// <param name="foreign">Whether to use another dispatcher.</param>
    /// <param name="content">Whether to use a content element.</param>
    private static void ReplaceUnrelatedResourceScope(bool foreign, bool content)
    {
        if (!foreign)
        {
            ReplaceResourceScope(content);
            return;
        }

        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                ReplaceResourceScope(content);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        thread.Join();
        if (failure is null)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Changes a local resource dictionary without touching the consumer's scopes.</summary>
    /// <param name="content">Whether to use a content element.</param>
    private static void ReplaceResourceScope(bool content)
    {
        if (content)
        {
            var unrelated = new FrameworkContentElement { Resources = new() };
            unrelated.Resources = new();
        }
        else
        {
            var unrelated = new TextBlock { Resources = new() };
            unrelated.Resources = new();
        }
    }

    /// <summary>Wraps resource entries using a namespace identifying this test assembly's custom value.</summary>
    /// <param name="contents">The dictionary entries.</param>
    /// <returns>The XAML document.</returns>
    private static string DictionaryMarkup(string contents)
    {
        string? assemblyName = typeof(NormalDictionarySourceValue).Assembly.GetName().Name;
        return $"""
            <ResourceDictionary xmlns='{Presentation}' xmlns:x='{Xaml}'
                xmlns:local='clr-namespace:RPF.Presentation.Tests;assembly={assemblyName}'>
            {contents}
            </ResourceDictionary>
            """;
    }

    /// <summary>Creates a custom CLR value that the restrictive reader omits.</summary>
    /// <returns>The custom resource element.</returns>
    private static string CustomMarkup() => $"<local:{nameof(NormalDictionarySourceValue)} x:Key='{CustomKey}'/>";

#if WPF_ORACLE
    /// <summary>Isolates WPF's retained rejected-source handles until process termination.</summary>
    /// <param name="method">The test method to run in the isolated TUnit process.</param>
    /// <returns>Whether the parent process completed the assertions through its child.</returns>
    private static async Task<bool> RunRejectedSourceInChild(string method)
    {
        if (Environment.GetEnvironmentVariable(ChildDirectoryVariable) is not null)
        {
            return false;
        }

        string directory = Path.Combine(Path.GetTempPath(), $"rpf-normal-source-child-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            using var process = new System.Diagnostics.Process
            {
                StartInfo = new(Environment.ProcessPath!)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                },
            };
            if (string.Equals(Path.GetFileNameWithoutExtension(Environment.ProcessPath), "dotnet", StringComparison.OrdinalIgnoreCase))
            {
                process.StartInfo.ArgumentList.Add(typeof(ResourceDictionaryNormalSourceTests).Assembly.Location);
            }

            process.StartInfo.ArgumentList.Add("--treenode-filter");
            process.StartInfo.ArgumentList.Add($"/*/*/ResourceDictionaryNormalSourceTests/{method}");
            process.StartInfo.ArgumentList.Add("--minimum-expected-tests");
            process.StartInfo.ArgumentList.Add("1");
            process.StartInfo.ArgumentList.Add("--results-directory");
            process.StartInfo.ArgumentList.Add(Path.Combine(directory, "results"));
            process.StartInfo.Environment[ChildDirectoryVariable] = directory;
            _ = process.Start();
            Task<string> stdout = process.StandardOutput.ReadToEndAsync();
            Task<string> stderr = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(ChildTimeoutSeconds));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync(CancellationToken.None);
                }
            }

            string diagnostics = await stdout + await stderr;
            await Assert.That(process.ExitCode).IsEqualTo(0).Because(diagnostics);
            return true;
        }
        finally
        {
            // Process termination closes genuine WPF's rejected source streams before deletion.
            Directory.Delete(directory, true);
        }
    }
#endif

    /// <summary>Owns isolated loose files used by the shared WPF and RPF tests.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        public Fixture()
        {
            _ = Directory.CreateDirectory(DirectoryPath);
        }

        /// <summary>Gets the test-owned directory.</summary>
#if WPF_ORACLE
        internal string DirectoryPath { get; } = Path.Combine(Environment.GetEnvironmentVariable(ChildDirectoryVariable) ?? Path.GetTempPath(), $"rpf-normal-source-{Guid.NewGuid():N}");
#else
        internal string DirectoryPath { get; } = Path.Combine(Path.GetTempPath(), $"rpf-normal-source-{Guid.NewGuid():N}");
#endif

        /// <inheritdoc/>
        public void Dispose()
        {
#if WPF_ORACLE
            if (Environment.GetEnvironmentVariable(ChildDirectoryVariable) is not null)
            {
                // The parent deletes these files after the child exits and all WPF handles close.
                return;
            }
#endif
            Directory.Delete(DirectoryPath, true);
        }

        /// <summary>Writes one loose source document.</summary>
        /// <param name="name">The fixture-relative name.</param>
        /// <param name="markup">The complete document.</param>
        /// <returns>The absolute file URI.</returns>
        internal Uri Write(string name, string markup)
        {
            string path = Path.Combine(DirectoryPath, name);
            File.WriteAllText(path, markup);
            return new(path);
        }

        /// <summary>Gets a loose page's lazy or implicit resource dictionary.</summary>
        /// <param name="child">Whether to use the child canvas's resources.</param>
        /// <param name="implicitResources">Whether to provide implicit resource entries.</param>
        /// <returns>The normal resource dictionary.</returns>
        internal ResourceDictionary PageResources(bool child, bool implicitResources)
        {
            string owner = child ? "Canvas" : "FixedPage";
            string resources = implicitResources ? $"<{owner}.Resources>{Brush}</{owner}.Resources>" : string.Empty;
            string body = child ? $"<Canvas>{resources}</Canvas>" : resources;
            FixedPage page = LoadPage(body);
            return child ? ((Canvas)page.Children[0]).Resources : page.Resources;
        }

        /// <summary>Gets an explicit dictionary created by the restrictive page reader.</summary>
        /// <returns>The restrictive resource dictionary.</returns>
        internal ResourceDictionary ExplicitPageResources() => LoadPage("<FixedPage.Resources><ResourceDictionary/></FixedPage.Resources>").Resources;

        /// <summary>Loads a loose page through its public source path.</summary>
        /// <param name="body">The page's child markup.</param>
        /// <returns>The loaded page.</returns>
        private FixedPage LoadPage(string body)
        {
            Uri source = Write($"page-{Guid.NewGuid():N}.xaml", $"<FixedPage xmlns='{Presentation}' xmlns:x='{Xaml}' Width='100' Height='100'>{body}</FixedPage>");
            var content = new PageContent { Source = source };
            return content.GetPageRoot(false);
        }
    }

    /// <summary>Owns a registered package and removes its store entry before disposing the backing stream.</summary>
    private sealed class PackageFixture : IDisposable
    {
        /// <summary>The package's owned backing storage.</summary>
        private readonly MemoryStream _stream = new();

        /// <summary>The registered package.</summary>
        private readonly Package _package;

        /// <summary>The unique package store identity.</summary>
        private readonly Uri _uri = new($"file:///normal-dictionary-{Guid.NewGuid():N}.xps");

        /// <summary>Initializes a new instance of the <see cref="PackageFixture"/> class.</summary>
        public PackageFixture()
        {
            RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
            _package = Package.Open(_stream, FileMode.Create, FileAccess.ReadWrite);
            PackageStore.AddPackage(_uri, _package);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            PackageStore.RemovePackage(_uri);
            _package.Close();
            _stream.Dispose();
        }

        /// <summary>Creates one generic resource part.</summary>
        /// <param name="name">The package-relative part name.</param>
        /// <param name="contentType">The declared response content type.</param>
        /// <param name="markup">The complete document.</param>
        /// <returns>The absolute package part URI.</returns>
        internal Uri Write(string name, string contentType, string markup)
        {
            Uri partUri = PackUriHelper.CreatePartUri(new(name, UriKind.Relative));
            PackagePart part = _package.CreatePart(partUri, contentType);
            using var writer = new StreamWriter(part.GetStream(FileMode.Create, FileAccess.Write));
            writer.Write(markup);
            return PackUriHelper.Create(_uri, partUri);
        }
    }
}
