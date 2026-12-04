// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the cursor converter reads cursor files named by a path or URI, as the framework does.</summary>
public sealed class CursorConverterFileTests
{
    /// <summary>The name of the cursor file that the tests write.</summary>
    private const string HandFile = "hand.cur";

    /// <summary>A value that no converter recognizes.</summary>
    private static readonly object Plain = new();

    /// <summary>The smallest cursor directory: a reserved zero, the cursor type, one entry and a directory entry.</summary>
    private static readonly byte[] MinimalCursor =
    [
        0, 0, 2, 0, 1, 0,
        1, 1, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0,
    ];

    /// <summary>A minimal animated cursor container with the RIFF and ACON identifiers.</summary>
    private static readonly byte[] MinimalAnimatedCursor = "RIFF\0\0\0\0ACON"u8.ToArray();

    /// <summary>A path or file URI of a cursor file loads the cursor and names it by its path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsolutePathAndFileUriLoadTheCursorFile()
    {
        using var directory = new TempDirectory();
        var path = directory.Write(HandFile, MinimalCursor);
        var converter = new CursorConverter();
        var fromPath = (Cursor)converter.ConvertFromString(path)!;
        var fromUri = (Cursor)converter.ConvertFromString(new Uri(path).AbsoluteUri)!;
        await Assert.That(fromPath.ToString()).IsEqualTo(path);
        await Assert.That(fromUri.ToString()).IsEqualTo(path);
    }

    /// <summary>The extension is matched without regard to case, and an animated cursor file loads too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExtensionIsMatchedIgnoringCaseAndAnimatedCursorsLoad()
    {
        using var directory = new TempDirectory();
        var upper = directory.Write("HAND.CUR", MinimalCursor);
        var animated = directory.Write("spin.ani", MinimalAnimatedCursor);
        var converter = new CursorConverter();
        await Assert.That(((Cursor)converter.ConvertFromString(upper)!).ToString()).IsEqualTo(upper);
        await Assert.That(((Cursor)converter.ConvertFromString(animated)!).ToString()).IsEqualTo(animated);
    }

    /// <summary>A relative path is resolved against the base URI of the context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativePathUsesTheBaseUriOfTheContext()
    {
        using var directory = new TempDirectory();
        var path = directory.Write(HandFile, MinimalCursor);
        var context = new UriContext(new Uri(directory.Path + System.IO.Path.DirectorySeparatorChar));
        var cursor = (Cursor)new CursorConverter().ConvertFrom(context, CultureInfo.InvariantCulture, HandFile)!;
        await Assert.That(cursor.ToString()).IsEqualTo(path);
    }

    /// <summary>Text that is neither a cursor name nor a cursor file name is not convertible, and standard names still resolve.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherTextIsRejectedAndStandardNamesStillResolve()
    {
        var converter = new CursorConverter();
        await Assert.That(() => converter.ConvertFromString("picture.png")).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(Plain)).Throws<NotSupportedException>();
        await Assert.That(converter.ConvertFromString("  Hand ")).IsSameReferenceAs(Cursors.Hand);
        await Assert.That(() => converter.ConvertFromString("NoSuchCursor")).Throws<ArgumentException>();
    }

    /// <summary>A cursor file that does not hold a cursor is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FileThatIsNotACursorIsRejected()
    {
        using var directory = new TempDirectory();
        var path = directory.Write("fake.cur", [1, 1, 1, 1]);
        await Assert.That(() => new CursorConverter().ConvertFromString(path)).Throws<ArgumentException>();
    }

    /// <summary>Only text converts to a cursor and from a cursor, and a value that is not a cursor becomes the empty text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyTextConvertsAndOtherValuesGiveTheEmptyText()
    {
        var converter = new CursorConverter();
        await Assert.That(converter.CanConvertFrom(typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor))).IsFalse();
        await Assert.That(converter.CanConvertTo(typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor))).IsFalse();
        await Assert.That(converter.CanConvertTo(typeof(string))).IsTrue();
        await Assert.That(converter.ConvertTo(null, typeof(string))).IsEqualTo(string.Empty);
        await Assert.That(converter.ConvertTo(Plain, typeof(string))).IsEqualTo(string.Empty);
        await Assert.That(() => converter.ConvertTo(Cursors.Arrow, typeof(int))).Throws<NotSupportedException>();
    }

    /// <summary>Supplies a base URI to a conversion.</summary>
    /// <param name="baseUri">The base URI.</param>
    private sealed class UriContext(Uri baseUri) : ITypeDescriptorContext, IUriContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public Uri BaseUri { get; set; } = baseUri;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IUriContext) ? this : null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;
    }

    /// <summary>A directory that is deleted when the test ends.</summary>
    private sealed class TempDirectory : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="TempDirectory"/> class.</summary>
        internal TempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));
            _ = Directory.CreateDirectory(Path);
        }

        /// <summary>Gets the path of the directory.</summary>
        internal string Path { get; }

        /// <inheritdoc/>
        public void Dispose() => Directory.Delete(Path, true);

        /// <summary>Writes a file into the directory.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="content">The file content.</param>
        /// <returns>The path of the file.</returns>
        internal string Write(string name, byte[] content)
        {
            var file = System.IO.Path.Combine(Path, name);
            File.WriteAllBytes(file, content);
            return file;
        }
    }
}
