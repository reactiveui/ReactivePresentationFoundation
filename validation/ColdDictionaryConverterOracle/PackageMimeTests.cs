// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;

namespace ColdDictionaryConverterOracle;

/// <summary>Characterizes registered-package MIME dispatch in an isolated process.</summary>
public sealed class PackageMimeTests
{
    /// <summary>Checks the converter result and dictionary state for one MIME type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProbePackageMime()
    {
        const int InitializedConverterCount = 9;
        string mime = Environment.GetEnvironmentVariable("RPF_PROBE_MIME")!;
        bool initialized = Environment.GetEnvironmentVariable("RPF_PROBE_INITIALIZED") == "1";
        await Assert.That(mime is "application/baml+xml" or "text/html" or "application/x-ms-xbap" or "application/octet-stream").IsTrue();
        var factory = typeof(ResourceDictionary).Assembly.GetType("MS.Internal.AppModel.MimeObjectFactory")!;
        var field = factory.GetField("_objectConvertersCore", BindingFlags.NonPublic | BindingFlags.Static)!;
        var converters = (IDictionary)field.GetValue(null)!;
        await Assert.That(converters.Count).IsEqualTo(0);

        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var partUri = PackUriHelper.CreatePartUri(new("/source.data", UriKind.Relative));
        var part = package.CreatePart(partUri, mime);
        await using (var writer = new StreamWriter(part.GetStream(FileMode.Create, FileAccess.Write)))
        {
            await writer.WriteAsync("<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'/>");
        }

        var packageUri = new Uri("file:///rpf-cold-package-mime.xps");
        PackageStore.AddPackage(packageUri, package);
        try
        {
            if (initialized)
            {
                RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
            }

            await Assert.That(converters.Count).IsEqualTo(initialized ? InitializedConverterCount : 0);
            var merged = new ResourceDictionary { ["merged"] = "merged value" };
            var dictionary = new ResourceDictionary { ["local"] = "local value" };
            dictionary.MergedDictionaries.Add(merged);
            await Assert.That(converters.Count).IsEqualTo(initialized ? InitializedConverterCount : 0);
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

            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(failure!.Message).IsEqualTo(ExpectedMessage(initialized, mime, source));
            await Assert.That(failure.InnerException).IsNull();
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

    /// <summary>Returns the observed failure message for the selected converter.</summary>
    /// <param name="initialized">Whether application converters were initialized.</param>
    /// <param name="mime">The part MIME type.</param>
    /// <param name="source">The pack URI.</param>
    /// <returns>The exact failure message.</returns>
    private static string ExpectedMessage(bool initialized, string mime, Uri source)
    {
        if (initialized && mime == "application/baml+xml")
        {
            return "Navigation to BAML outside of the application is not supported.";
        }

        return initialized && mime is "text/html" or "application/x-ms-xbap"
            ? $"Cannot navigate to application resource '{source}' by using a WebBrowser control. " +
                "For URI navigation, the resource must be at the application's site of origin. " +
                "Use the pack://siteoforigin:,,,/ prefix to avoid hard-coding the URI."
            : $"ResourceDictionary LoadFrom operation failed with URI '{source}'.";
    }
}
