// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Net;
using System.Net.Sockets;
using RPF.FontOracle;

[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("multi/family.compositefont")]

namespace RPF.Media.Tests;

/// <summary>Checks that <c>Fonts</c> accepts every kind of location WPF's font source collection accepts.</summary>
[NotInParallel]
public sealed class FontsLocationKindTests
{
    /// <summary>Number of regular, oblique, bold and bold oblique enumerated faces.</summary>
    private const int SimulatedFaceCount = 4;

    /// <summary>Total application physical, synthetic and composite typefaces.</summary>
    private const int ApplicationTypefaceCount = 9;

    /// <summary>The name of the family of the first fixture font.</summary>
    private const string First = "Rpf Location First";

    /// <summary>The name of the family of the second fixture font.</summary>
    private const string Second = "Rpf Location Second";

    /// <summary>The name of the family of the fixture composite font.</summary>
    private const string Composite = "Rpf Location Composite";

    /// <summary>The relative location of the folder of the fixture fonts.</summary>
    private const string MultiFolder = "multi/";

    /// <summary>The location of the first fixture font below the base of a remote page.</summary>
    private const string RemoteFont = "fonts/first.ttf";

    /// <summary>The file name of the first fixture font.</summary>
    private const string FirstFile = "first.ttf";

    /// <summary>The face name of a regular face.</summary>
    private const string RegularFace = "Regular";

    /// <summary>The OpenType weight of a regular face.</summary>
    private const int RegularWeight = 400;

    /// <summary>The number of fonts in the folder of the fixture application.</summary>
    private const int ApplicationFonts = 3;

    /// <summary>The number of fonts in the fixture directory.</summary>
    private const int FolderFonts = 2;

    /// <summary>The baseline of the fixture composite font in em units.</summary>
    private const double CompositeBaseline = 0.75;

    /// <summary>The line spacing of the fixture composite font in em units.</summary>
    private const double CompositeLineSpacing = 1.4;

    /// <summary>The x-height supplied by the packaged composite face.</summary>
    private const double CompositeXHeight = 0.45;

    /// <summary>A fragment on a directory location is not part of it, and stays in the family references (FontSourceCollection, Util.GetUriExtension).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FragmentOfADirectoryLocationIsIgnored()
    {
        using var folder = LocationFolder.Create();

        var location = $"{folder.Uri.AbsoluteUri}#fragment";

        var families = Fonts.GetFontFamilies(location);

        await Assert.That(families.Count).IsEqualTo(FolderFonts);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{location}#{First}");
    }

    /// <summary>A fragment on a font file location is not part of it (FontSourceCollection single supported file).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FragmentOfAFileLocationIsIgnored()
    {
        using var folder = LocationFolder.Create();

        var location = $"{new Uri(folder.Uri, FirstFile).AbsoluteUri}#fragment";

        var withQuery = Fonts.GetFontFamilies(location);
        var withFragment = Fonts.GetTypefaces(location);

        await Assert.That(withQuery.Count).IsEqualTo(1);
        await Assert.That(withFragment.Count).IsEqualTo(SimulatedFaceCount);
        using var enumerator = withQuery.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{location}#{First}");
    }

    /// <summary>A directory that does not exist is reported by Directory.GetFiles, as in FontSourceCollection.SetFontSources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingDirectoryIsReported()
    {
        using var folder = LocationFolder.Create();

        await Assert.That(() => Fonts.GetFontFamilies(folder.Uri, "no-such-directory/")).ThrowsExactly<DirectoryNotFoundException>();
    }

    /// <summary>A font file that does not exist is reported by the file open of the font source (FontSource.GetUnmanagedStream).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingFontFileIsReported()
    {
        using var folder = LocationFolder.Create();

        await Assert.That(() => Fonts.GetFontFamilies(folder.Uri, "missing.ttf")).ThrowsExactly<FileNotFoundException>();
    }

    /// <summary>A family reference to a single font file whose family name differs falls back to the null font, as FamilyCollection.LookupFamily returns null for it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReferenceToAnUnknownFamilyInAFileUsesTheNullFont()
    {
        using var scope = SystemFontScope.CreateSample();
        using var folder = LocationFolder.Create();

        var wrong = new FontFamily(folder.Uri, "first.ttf#Rpf Wrong Family");
        var missing = new FontFamily(SystemFontScope.Missing);

        await Assert.That(wrong.Baseline).IsEqualTo(missing.Baseline);
        await Assert.That(wrong.LineSpacing).IsEqualTo(missing.LineSpacing);
    }

    /// <summary>A folder of an application lists every font content file of it, not only one (FontResourceCache.LookupFolder).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationFolderListsEveryFont()
    {
        using var content = ApplicationContent.Create();
        var baseUri = CreateDocumentUri();

        var families = Fonts.GetFontFamilies(baseUri, MultiFolder);
        var typefaces = Fonts.GetTypefaces(baseUri, MultiFolder);

        await Assert.That(families.Count).IsEqualTo(ApplicationFonts);
        await Assert.That(typefaces.Count).IsEqualTo(ApplicationTypefaceCount);
        var names = new List<string>();
        foreach (var family in families)
        {
            names.Add(family.Source!);
        }

        await Assert.That(names).Contains($"multi/#{First}");
        await Assert.That(names).Contains($"multi/#{Second}");
        await Assert.That(names).Contains($"multi/#{Composite}");
    }

    /// <summary>A folder of a referenced assembly is listed through its component segment (BaseUriHelper.GetAssemblyAndPartNameFromPackAppUri).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComponentFolderListsTheFontsOfTheAssembly()
    {
        using var content = ApplicationContent.Create();
        var assemblyName = typeof(FontsLocationKindTests).Assembly.GetName().Name;
        var baseUri = new Uri($"pack://application:,,,/{assemblyName};component/document.xaml");

        var families = Fonts.GetFontFamilies(baseUri, MultiFolder);

        await Assert.That(families.Count).IsEqualTo(ApplicationFonts);
        await Assert.That(Fonts.GetFontFamilies(baseUri, "multi/first.ttf").Count).IsEqualTo(1);
    }

    /// <summary>A query and a fragment on an application folder are not part of it (FontResourceCache.LookupFolder uses the path of the pack URI).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryAndFragmentOfAnApplicationFolderAreIgnored()
    {
        using var content = ApplicationContent.Create();
        var baseUri = CreateDocumentUri();

        await Assert.That(Fonts.GetFontFamilies(baseUri, "multi/?version=2").Count).IsEqualTo(ApplicationFonts);
        await Assert.That(Fonts.GetFontFamilies(baseUri, "multi/#fragment").Count).IsEqualTo(ApplicationFonts);
    }

    /// <summary>Family references into a folder with several fonts resolve to the font they name and report its metrics (FamilyCollection.LookupFamily).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyReferenceIntoAnApplicationFolderResolves()
    {
        using var content = ApplicationContent.Create();
        var baseUri = CreateDocumentUri();

        var second = new FontFamily(baseUri, $"multi/#{Second}");
        var composite = new FontFamily(baseUri, $"multi/#{Composite}");

        await Assert.That(second.GetTypefaces().Count).IsEqualTo(SimulatedFaceCount);
        await Assert.That(composite.Baseline).IsEqualTo(CompositeBaseline);
        await Assert.That(composite.LineSpacing).IsEqualTo(CompositeLineSpacing);
        await Assert.That(composite.FamilyMaps.Count).IsEqualTo(1);
        await Assert.That(composite.FamilyMaps[0].Target).IsEqualTo(First);
        var typeface = new Typeface(composite, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        await Assert.That(typeface.TryGetGlyphTypeface(out _)).IsFalse();
        await Assert.That(typeface.XHeight).IsEqualTo(CompositeXHeight);
    }

    /// <summary>A web location is a source of its own and is downloaded (FontSourceCollection with a non-enumerable scheme, WpfWebRequestHelper).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WebLocationIsDownloaded()
    {
        var bytes = CreateFont(First);
        await using var server = new FontServer(bytes);
        var baseUri = new Uri($"http://127.0.0.1:{server.Port}/page.xaml");

        var families = Fonts.GetFontFamilies(baseUri, RemoteFont);
        var typefaces = Fonts.GetTypefaces(baseUri, $"{RemoteFont}?version=2");

        await Assert.That(families.Count).IsEqualTo(1);
        await Assert.That(typefaces.Count).IsEqualTo(SimulatedFaceCount);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{RemoteFont}#{First}");
    }

    /// <summary>An ftp location is a source of its own and is downloaded, as the web request of WPF serves it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FtpLocationIsDownloaded()
    {
        using var server = new FakeFtpServer(new() { [RemoteFont] = CreateFont(First) });
        var baseUri = new Uri($"ftp://127.0.0.1:{server.Port}/page.xaml");

        var families = Fonts.GetFontFamilies(baseUri, RemoteFont);
        var typefaces = Fonts.GetTypefaces(baseUri, RemoteFont);

        await Assert.That(families.Count).IsEqualTo(1);
        await Assert.That(typefaces.Count).IsEqualTo(SimulatedFaceCount);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{RemoteFont}#{First}");
        await Assert.That(server.Commands).Contains($"RETR {RemoteFont}");
    }

    /// <summary>The fonts of a registered package part are read from the package (FontSource.GetUnmanagedStream through the pack web request).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackagePartInAFolderIsRead()
    {
        var packageUri = new Uri("application://");
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            await using (var stream = package.CreatePart(new("/multi/first.ttf", UriKind.Relative), "application/vnd.ms-opentype").GetStream(FileMode.Create, FileAccess.Write))
            {
                await stream.WriteAsync(CreateFont(First));
            }

            await using (var stream = package.CreatePart(new("/multi/second.otf", UriKind.Relative), "application/vnd.ms-opentype").GetStream(FileMode.Create, FileAccess.Write))
            {
                await stream.WriteAsync(CreateFont(Second));
            }

            var baseUri = PackUriHelper.Create(packageUri, new("/document.xaml", UriKind.Relative));

            await Assert.That(Fonts.GetFontFamilies(baseUri, MultiFolder).Count).IsEqualTo(FolderFonts);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Creates the base URI of a page of the fixture application.</summary>
    /// <returns>The pack URI.</returns>
    private static Uri CreateDocumentUri() => PackUriHelper.Create(new("application://"), new("/document.xaml", UriKind.Relative));

    /// <summary>Creates a regular face with a family name.</summary>
    /// <param name="family">The family name.</param>
    /// <returns>The font bytes.</returns>
    private static byte[] CreateFont(string family) => ControlledTrueTypeFont.CreateSystemFace(family, RegularFace, RegularWeight, italic: false);

    /// <summary>The fonts of an application folder: the content files of the entry assembly, written beside it.</summary>
    private sealed class ApplicationContent : IDisposable
    {
        /// <summary>The name of the folder of the fixture fonts.</summary>
        private const string Multi = "multi";

        /// <summary>The text of the fixture composite font file.</summary>
        private static readonly byte[] CompositeFontBytes = """
            <FontFamily xmlns="http://schemas.microsoft.com/winfx/2006/xaml/composite-font" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                        xmlns:s="clr-namespace:System;assembly=mscorlib" Baseline="0.75" LineSpacing="1.4">
              <FontFamily.FamilyNames>
                <s:String x:Key="en-US">Rpf Location Composite</s:String>
              </FontFamily.FamilyNames>
              <FontFamily.FamilyMaps>
                <FontFamilyMap Target="Rpf Location First" />
              </FontFamily.FamilyMaps>
              <FontFamily.FamilyTypefaces>
                <FamilyTypeface Weight="Normal" XHeight="0.45" />
              </FontFamily.FamilyTypefaces>
            </FontFamily>
            """u8.ToArray();

        /// <summary>The files written.</summary>
        private readonly List<string> _files;

        /// <summary>Initializes a new instance of the <see cref="ApplicationContent"/> class.</summary>
        /// <param name="files">The files written.</param>
        private ApplicationContent(List<string> files) => _files = files;

        /// <summary>Deletes the files.</summary>
        public void Dispose()
        {
            foreach (var file in _files)
            {
                File.Delete(file);
            }
        }

        /// <summary>Writes the fonts beside the assembly.</summary>
        /// <returns>The content.</returns>
        internal static ApplicationContent Create()
        {
            var directory = Path.GetDirectoryName(typeof(FontsLocationKindTests).Assembly.Location)!;
            var files = new List<string>();
            Write(files, Path.Combine(directory, Multi, FirstFile), CreateFont(First));
            Write(files, Path.Combine(directory, Multi, "second.otf"), CreateFont(Second));
            Write(files, Path.Combine(directory, Multi, "family.compositefont"), CompositeFontBytes);
            return new(files);
        }

        /// <summary>Writes a file and records it.</summary>
        /// <param name="files">The list of written files.</param>
        /// <param name="path">The path.</param>
        /// <param name="bytes">The content.</param>
        private static void Write(List<string> files, string path, byte[] bytes)
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes);
            files.Add(path);
        }
    }

    /// <summary>A temporary directory with two fonts.</summary>
    private sealed class LocationFolder : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="LocationFolder"/> class.</summary>
        /// <param name="path">The directory.</param>
        private LocationFolder(string path)
        {
            Path = path;
            Uri = new(path + System.IO.Path.DirectorySeparatorChar);
        }

        /// <summary>Gets the directory path.</summary>
        internal string Path { get; }

        /// <summary>Gets the directory URI, which ends with a separator.</summary>
        internal Uri Uri { get; }

        /// <summary>Deletes the directory.</summary>
        public void Dispose() => Directory.Delete(Path, recursive: true);

        /// <summary>Creates the directory with its files.</summary>
        /// <returns>The folder.</returns>
        internal static LocationFolder Create()
        {
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rpf-location-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(path);
            File.WriteAllBytes(System.IO.Path.Combine(path, FirstFile), CreateFont(First));
            File.WriteAllBytes(System.IO.Path.Combine(path, "second.ttf"), CreateFont(Second));
            return new(path);
        }
    }

    /// <summary>A loopback server that answers every request with a font.</summary>
    private sealed class FontServer : IAsyncDisposable
    {
        /// <summary>The listener.</summary>
        private readonly HttpListener _listener = new();

        /// <summary>The task that answers the requests.</summary>
        private readonly Task _serving;

        /// <summary>Initializes a new instance of the <see cref="FontServer"/> class.</summary>
        /// <param name="bytes">The font served.</param>
        internal FontServer(byte[] bytes)
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            Port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            _listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
            _listener.Start();
            _serving = Task.Run(() => ServeAsync(bytes));
        }

        /// <summary>Gets the port.</summary>
        internal int Port { get; }

        /// <summary>Stops the server.</summary>
        /// <returns>The completed task.</returns>
        public async ValueTask DisposeAsync()
        {
            _listener.Close();
            try
            {
                await _serving;
            }
            catch (HttpListenerException)
            {
                // The listener was closed while a request was pending.
            }
            catch (ObjectDisposedException)
            {
                // The listener was closed while a request was pending.
            }
        }

        /// <summary>Answers requests until the listener is closed.</summary>
        /// <param name="bytes">The font served.</param>
        /// <returns>The task.</returns>
        private async Task ServeAsync(byte[] bytes)
        {
            while (_listener.IsListening)
            {
                var context = await _listener.GetContextAsync();
                context.Response.ContentType = "font/ttf";
                context.Response.ContentLength64 = bytes.Length;
                await context.Response.OutputStream.WriteAsync(bytes);
                context.Response.Close();
            }
        }
    }
}
