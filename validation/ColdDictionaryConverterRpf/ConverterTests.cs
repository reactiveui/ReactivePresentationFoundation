// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Net;
using System.Windows;
using System.Windows.Media;

namespace ColdDictionaryConverterRpf;

/// <summary>Exercises converter registration in a process dedicated to one scenario.</summary>
public sealed class ConverterTests
{
    /// <summary>Markup used to populate the source dictionary.</summary>
    private const string Markup = "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
        "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><SolidColorBrush x:Key='loaded' Color='Red'/></ResourceDictionary>";

    /// <summary>The package source location selector.</summary>
    private const string PackageLocation = "package";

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
        await Assert.That(format is "xaml" or "baml").IsTrue();
        await Assert.That(location is "file" or PackageLocation).IsTrue();
        await Assert.That(Directory.Exists(directory)).IsTrue();

        await using var storage = new MemoryStream();
        using Package? package = location == PackageLocation ? Package.Open(storage, FileMode.Create, FileAccess.ReadWrite) : null;
        var packageUri = new Uri($"file:///rpf-converter-{Guid.NewGuid():N}.xps");
        Uri source = await CreateSourceAsync(package, packageUri, directory, format, missing);

        try
        {
            InitializeApplicationIfRequested(initialized);

            var merged = new ResourceDictionary { ["merged"] = "merged value" };
            var dictionary = new ResourceDictionary { ["local"] = "local value" };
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
            await Assert.That(dictionary.Contains("local")).IsFalse();
            if (!missing && initialized && format == "xaml")
            {
                await Assert.That(failure).IsNull();
                await Assert.That(dictionary.Count).IsEqualTo(1);
                await Assert.That(dictionary["loaded"]).IsTypeOf<SolidColorBrush>();
                await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(0);
                return;
            }

            await VerifyFailureAsync(failure, missing, initialized, format, source);
            await Assert.That(dictionary.Count).IsEqualTo(0);
            await Assert.That(dictionary.Contains("loaded")).IsFalse();
            await Assert.That(dictionary.Contains("merged")).IsTrue();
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
}
