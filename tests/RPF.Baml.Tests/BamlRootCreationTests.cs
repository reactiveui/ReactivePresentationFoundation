// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Text;
using System.Windows.Documents;

namespace RPF.Baml.Tests;

/// <summary>Checks that the loader creates the root of a compiled resource, as WPF does for a page that a PageContent names.</summary>
[NotInParallel]
public sealed class BamlRootCreationTests
{
    /// <summary>The record type of the document start.</summary>
    private const byte DocumentStart = 1;

    /// <summary>The record type of the document end.</summary>
    private const byte DocumentEnd = 2;

    /// <summary>The record type of an element start.</summary>
    private const byte ElementStart = 3;

    /// <summary>The record type of an element end.</summary>
    private const byte ElementEnd = 4;

    /// <summary>The record type of a property value.</summary>
    private const byte Property = 5;

    /// <summary>The record type of an assembly declaration.</summary>
    private const byte AssemblyInfo = 28;

    /// <summary>The record type of a type declaration.</summary>
    private const byte TypeInfo = 29;

    /// <summary>The record type of a property declaration.</summary>
    private const byte AttributeInfo = 31;

    /// <summary>The number of version pairs in the header.</summary>
    private const int HeaderVersionPairs = 3;

    /// <summary>The minor version of the supported format.</summary>
    private const ushort VersionMinor = 96;

    /// <summary>The size of the signature in the header.</summary>
    private const int SignatureBytes = 12;

    /// <summary>The width that the compiled page declares.</summary>
    private const double PageWidth = 250D;

    /// <summary>The root and its property are created from a compiled page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreatesTheRootOfACompiledPage()
    {
        var source = PageUri();
        await using var stream = new MemoryStream(FixedPageBaml());

        var root = new BamlComponentLoader().LoadRoot(stream, source, null);

        var page = await Assert.That(root).IsTypeOf<FixedPage>();
        await Assert.That(page!.Width).IsEqualTo(PageWidth);
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(source);
    }

    /// <summary>A stream that cannot seek is read too.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsAStreamThatCannotSeek()
    {
        await using var stream = new ForwardOnlyStream(FixedPageBaml());

        var root = new BamlComponentLoader().LoadRoot(stream, PageUri(), null);

        await Assert.That(root).IsTypeOf<FixedPage>();
    }

    /// <summary>A document without a root element is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsADocumentWithoutARoot()
    {
        await using var stream = new MemoryStream(Header());

        await Assert.That(() => new BamlComponentLoader().LoadRoot(stream, PageUri(), null)).Throws<InvalidDataException>();
    }

    /// <summary>A PageContent whose source is a compiled file loads it with the BAML reader.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageContentLoadsACompiledFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.baml");
        await File.WriteAllBytesAsync(path, FixedPageBaml());
        var previous = RPF.Presentation.PresentationRuntime.ComponentLoader;
        RPF.Presentation.PresentationRuntime.ComponentLoader = new BamlComponentLoader();
        try
        {
            var source = new Uri(path);
            var page = new PageContent { Source = source }.GetPageRoot(false);

            await Assert.That(page.Width).IsEqualTo(PageWidth);
            await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(source);
        }
        finally
        {
            RPF.Presentation.PresentationRuntime.ComponentLoader = previous;
            File.Delete(path);
        }
    }

    /// <summary>Builds the pack URI that the tests give their roots.</summary>
    /// <returns>The pack URI.</returns>
    private static Uri PageUri() => PackUriHelper.Create(new("application://"), new("/Fixture;component/page.xaml", UriKind.Relative));

    /// <summary>Writes the header of a compiled document.</summary>
    /// <returns>The bytes of the header.</returns>
    private static byte[] Header()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, new UTF8Encoding(false), true))
        {
            writer.Write(SignatureBytes);
            writer.Write(Encoding.Unicode.GetBytes("MSBAML"));
            for (var index = 0; index < HeaderVersionPairs; index++)
            {
                writer.Write((ushort)0);
                writer.Write(VersionMinor);
            }
        }

        return stream.ToArray();
    }

    /// <summary>Writes a compiled page: a fixed page whose Width is set.</summary>
    /// <returns>The bytes of the document.</returns>
    private static byte[] FixedPageBaml()
    {
        using var stream = new MemoryStream();
        stream.Write(Header());
        using var writer = new BinaryWriter(stream, new UTF8Encoding(false), true);
        writer.Write(DocumentStart);
        writer.Write(false);
        writer.Write(false);
        writer.Write(0);
        WriteRecord(writer, AssemblyInfo, static w =>
        {
            w.Write((short)0);
            w.Write("PresentationFramework");
        });
        WriteRecord(writer, TypeInfo, static w =>
        {
            w.Write((short)0);
            w.Write((short)0);
            w.Write("System.Windows.Documents.FixedPage");
        });
        WriteRecord(writer, AttributeInfo, static w =>
        {
            w.Write((short)0);
            w.Write((short)0);
            w.Write((byte)0);
            w.Write("Width");
        });
        writer.Write(ElementStart);
        writer.Write((short)0);
        writer.Write((byte)0);
        WriteRecord(writer, Property, static w =>
        {
            w.Write((short)0);
            w.Write("250");
        });
        writer.Write(ElementEnd);
        writer.Write(DocumentEnd);
        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>Writes a record whose length precedes its payload and counts the length itself.</summary>
    /// <param name="writer">The writer of the document.</param>
    /// <param name="type">The record type.</param>
    /// <param name="payload">The writer of the payload.</param>
    private static void WriteRecord(BinaryWriter writer, byte type, Action<BinaryWriter> payload)
    {
        using var body = new MemoryStream();
        using (var bodyWriter = new BinaryWriter(body, new UTF8Encoding(false), true))
        {
            payload(bodyWriter);
        }

        var size = (int)body.Length + 1;
        writer.Write(type);
        writer.Write7BitEncodedInt(size);
        writer.Write(body.ToArray());
    }

    /// <summary>A readable stream that cannot seek.</summary>
    /// <param name="bytes">The content.</param>
    private sealed class ForwardOnlyStream(byte[] bytes) : Stream
    {
        /// <summary>The underlying content.</summary>
        private readonly MemoryStream _inner = new(bytes);

        /// <inheritdoc/>
        public override bool CanRead => true;

        /// <inheritdoc/>
        public override bool CanSeek => false;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc/>
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <inheritdoc/>
        public override void Flush()
        {
        }

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
