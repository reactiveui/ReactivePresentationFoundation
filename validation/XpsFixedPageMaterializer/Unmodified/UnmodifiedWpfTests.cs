// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Resources;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Records the unmodified WPF first-load result in a dedicated process.</summary>
public sealed class UnmodifiedWpfTests
{
    /// <summary>The first XPS schema load fails when its embedded resource is missing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstLoadReportsMissingSchemaResource()
    {
        const string pageType = "application/vnd.ms-package.xps-fixedpage+xml";
        var framework = typeof(XamlReader).Assembly;
        var schema = framework.GetType("System.Windows.Documents.XpsS0Schema", true)!;
        var settings = schema.GetField("_xmlReaderSettings", BindingFlags.Static | BindingFlags.NonPublic)!;
        await Assert.That(settings.GetValue(null)).IsNull();
        await using var bytes = new MemoryStream();
        using Package package = Package.Open(bytes, FileMode.Create, FileAccess.ReadWrite);
        var partUri = new Uri("/Pages/page.fpage", UriKind.Relative);
        var packageUri = new Uri($"file:///unmodified-oracle-{Guid.NewGuid():N}.xps");
        var part = package.CreatePart(partUri, pageType);
        await using (var output = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            output.Write("<FixedPage xmlns='http://schemas.microsoft.com/xps/2005/06' Width='100' Height='200' xml:lang='en-US'/>"u8);
        }

        var preloaded = typeof(Visual).Assembly.GetType("MS.Internal.IO.Packaging.PreloadedPackages", true)!;
        _ = preloaded.GetMethod("AddPackage", BindingFlags.Static | BindingFlags.NonPublic, null, [typeof(Uri), typeof(Package)], null)!
            .Invoke(null, [packageUri, package]);
        try
        {
            var loaderType = framework.GetType("System.Windows.Documents.XpsValidatingLoader", true)!;
            var loader = Activator.CreateInstance(loaderType, true)!;
            _ = loaderType.GetMethod("AssertDocumentMode", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
            var contentType = typeof(DependencyObject).Assembly.GetType("MS.Internal.ContentType", true)!;
            var mime = Activator.CreateInstance(contentType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [pageType], null)!;
            var method = loaderType.GetMethod("Load", BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(Stream), typeof(Uri), typeof(ParserContext), contentType], null)!;
            var context = new ParserContext { BaseUri = PackUriHelper.Create(packageUri, partUri) };
            await using var stream = part.GetStream(FileMode.Open, FileAccess.Read);
            Exception? failure = null;
            try
            {
                _ = method.Invoke(loader, [stream, null, context, mime]);
            }
            catch (TargetInvocationException exception)
            {
                failure = exception.InnerException;
            }

            await Assert.That(failure).IsTypeOf<MissingManifestResourceException>();
            await Assert.That(failure?.Message).Contains("Schemas_S0.resources");
        }
        finally
        {
            _ = preloaded.GetMethod("RemovePackage", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [packageUri]);
        }
    }
}
