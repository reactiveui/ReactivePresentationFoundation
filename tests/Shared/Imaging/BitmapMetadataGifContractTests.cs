// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Compares GIF metadata construction and query behavior with WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class BitmapMetadataGifContractTests
{
    /// <summary>The graphics-control delay query.</summary>
    private const string DelayQuery = "/grctlext/Delay";

    /// <summary>The graphics-control block query.</summary>
    private const string ControlQuery = "/grctlext";

    /// <summary>The delay query within a graphics-control block.</summary>
    private const string ChildDelayQuery = "/Delay";

    /// <summary>Known container names use WPF's canonical format and root location.</summary>
    /// <param name="input">The requested format name.</param>
    /// <param name="format">The canonical name.</param>
    /// <param name="location">The root location.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("JPG", "jpg", "/")]
    [Arguments("PNG", "png", "/")]
    [Arguments("tiff", "tiff", "/")]
    [Arguments("gif", "gif", "/")]
    [Arguments("bmp", "bmp", "/")]
    [Arguments("ico", "ico", "/")]
    [Arguments("exif", "exif", "/exif")]
    [Arguments("ifd", "ifd", "/ifd")]
    [Arguments("xmp", "xmp", "/xmp")]
    public async Task ConstructorRecognizesWpfFormatNames(string input, string format, string location)
    {
        var metadata = new BitmapMetadata(input);
        string actualFormat = metadata.Format;
        string actualLocation = metadata.Location;
        await Assert.That(actualFormat).IsEqualTo(format);
        await Assert.That(actualLocation).IsEqualTo(location);
    }

    /// <summary>Unrecognized format names fail the constructor.</summary>
    /// <param name="input">The invalid name.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("")]
    [Arguments("jpeg")]
    [Arguments("tif")]
    [Arguments("wmp")]
    public async Task ConstructorRejectsUnknownFormatNames(string input)
    {
        var error = await Assert.That(() => new BitmapMetadata(input)).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsNull();
    }

    /// <summary>A null format identifies the constructor argument.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorRejectsNullFormat()
    {
        var error = await Assert.That(static () => new BitmapMetadata(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("containerFormat");
    }

    /// <summary>A new GIF metadata writer starts empty and mutable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyGifMetadataHasWpfIdentity()
    {
        var metadata = new BitmapMetadata("GIF");
        string format = metadata.Format;
        string location = metadata.Location;
        bool isReadOnly = metadata.IsReadOnly;
        bool isFixedSize = metadata.IsFixedSize;
        bool hasDelay = metadata.ContainsQuery(DelayQuery);
        object? delay = metadata.GetQuery(DelayQuery);
        string[] names = [.. (IEnumerable<string>)metadata];
        await Assert.That(format).IsEqualTo("gif");
        await Assert.That(location).IsEqualTo("/");
        await Assert.That(isReadOnly).IsFalse();
        await Assert.That(isFixedSize).IsFalse();
        await Assert.That(hasDelay).IsFalse();
        await Assert.That(delay).IsNull();
        await Assert.That(names.Length).IsEqualTo(0);
    }

    /// <summary>Unset common metadata policies return WPF's empty values.</summary>
    /// <param name="format">The bitmap container format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("jpg")]
    [Arguments("png")]
    [Arguments("tiff")]
    public async Task UnsetCommonPropertiesUseWpfDefaults(string format)
    {
        var metadata = new BitmapMetadata(format);
        string? title = metadata.Title;
        string? comment = metadata.Comment;
        var author = metadata.Author;
        var keywords = metadata.Keywords;
        int rating = metadata.Rating;
        await Assert.That(title).IsNull();
        await Assert.That(comment).IsNull();
        await Assert.That(author).IsNull();
        await Assert.That(keywords).IsNull();
        await Assert.That(rating).IsEqualTo(0);
    }

    /// <summary>Setting a graphics-control field creates its typed schema and retains the value across cloning.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GraphicsControlSchemaIsTypedAndCloneIsIndependent()
    {
        const ushort InitialDelay = 21;
        const ushort ChangedDelay = 45;
        var metadata = new BitmapMetadata("gif");
        metadata.SetQuery(DelayQuery, InitialDelay);
        object? initial = metadata.GetQuery("/grctlext/delay");
        var child = (BitmapMetadata)metadata.GetQuery(ControlQuery);
        string childFormat = child.Format;
        string childLocation = child.Location;
        string[] names = [.. (IEnumerable<string>)child];
        var clone = metadata.Clone();
        clone.SetQuery(DelayQuery, ChangedDelay);
        object? originalAfterClone = metadata.GetQuery(DelayQuery);
        object? cloned = clone.GetQuery(DelayQuery);
        await Assert.That(initial).IsEqualTo(InitialDelay);
        await Assert.That(childFormat).IsEqualTo("grctlext");
        await Assert.That(childLocation).IsEqualTo(ControlQuery);
        await Assert.That(string.Join(",", names)).IsEqualTo("/Disposal,/UserInputFlag,/TransparencyFlag,/Delay,/TransparentColorIndex");
        await Assert.That(originalAfterClone).IsEqualTo(InitialDelay);
        await Assert.That(cloned).IsEqualTo(ChangedDelay);
    }

    /// <summary>Nested query objects are distinct views of the same metadata block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedViewsShareStateAndFreezeIndependently()
    {
        const ushort Initial = 21;
        const ushort Updated = 22;
        const ushort AfterFreeze = 23;
        var parent = new BitmapMetadata("gif");
        parent.SetQuery(DelayQuery, Initial);
        var first = (BitmapMetadata)parent.GetQuery(ControlQuery);
        var second = (BitmapMetadata)parent.GetQuery(ControlQuery);
        bool sameReference = ReferenceEquals(first, second);
        first.SetQuery(ChildDelayQuery, Updated);
        object? siblingValue = second.GetQuery(ChildDelayQuery);
        parent.Freeze();
        bool existingFrozen = first.IsFrozen;
        first.SetQuery(ChildDelayQuery, AfterFreeze);
        object? parentValue = parent.GetQuery(DelayQuery);
        var frozenView = (BitmapMetadata)parent.GetQuery(ControlQuery);
        bool newViewFrozen = frozenView.IsFrozen;
        await Assert.That(sameReference).IsFalse();
        await Assert.That(siblingValue).IsEqualTo(Updated);
        await Assert.That(existingFrozen).IsFalse();
        await Assert.That(parentValue).IsEqualTo(AfterFreeze);
        await Assert.That(newViewFrozen).IsTrue();
    }

    /// <summary>Checks validation and frozen-state precedence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifQueryValidationMatchesWpf()
    {
        var metadata = new BitmapMetadata("gif");
        await Assert.That(() => metadata.GetQuery(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => metadata.SetQuery(DelayQuery, 1)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => metadata.GetQuery("bad")).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metadata.GetQuery("/foo")).ThrowsExactly<IOException>();
        await Assert.That(metadata.ContainsQuery("/foo")).IsFalse();
        metadata.Freeze();
        await Assert.That(() => metadata.SetQuery(null!, null!)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => metadata.RemoveQuery(null!)).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>A failed field type conversion still creates the containing GIF schema.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidFieldTypeCreatesDefaultSchema()
    {
        var metadata = new BitmapMetadata("gif");
        var error = await Assert.That(() => metadata.SetQuery(DelayQuery, 1)).ThrowsExactly<ArgumentException>();
        bool hasSchema = metadata.ContainsQuery(ControlQuery);
        object? delay = metadata.GetQuery(DelayQuery);
        await Assert.That(error!.ParamName).IsNull();
        await Assert.That(hasSchema).IsTrue();
        await Assert.That(delay).IsEqualTo((ushort)0);
    }

    /// <summary>Native GIF schema initialization and field removal follow WPF's writer behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifSchemaInitializationAndRemoval()
    {
        const int GraphicsFieldCount = 5;
        var descriptor = new BitmapMetadata("imgdesc");
        var control = new BitmapMetadata("grctlext");
        string[] descriptorEntries = [.. (IEnumerable<string>)descriptor];
        string[] controlEntries = [.. (IEnumerable<string>)control];
        object? width = descriptor.GetQuery("/Width");
        var parent = new BitmapMetadata("gif");
        parent.RemoveQuery(DelayQuery);
        parent.SetQuery(DelayQuery, (ushort)1);
        await Assert.That(descriptorEntries.Length).IsEqualTo(0);
        await Assert.That(controlEntries.Length).IsEqualTo(GraphicsFieldCount);
        await Assert.That(width).IsNull();
        await Assert.That(() => parent.RemoveQuery(DelayQuery)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => parent.GetQuery("/grctlext/foo")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => parent.SetQuery("/grctlext/foo", (ushort)1)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => parent.SetQuery(ControlQuery, (ushort)1)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Image descriptor defaults appear after a valid field write, but not a rejected write.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescriptorFieldsMaterializeAfterValidWrite()
    {
        const ushort Width = 5;
        const int FieldCount = 8;
        var metadata = new BitmapMetadata("gif");
        await Assert.That(() => metadata.SetQuery("/imgdesc/Width", 1)).ThrowsExactly<ArgumentException>();
        var descriptor = (BitmapMetadata)metadata.GetQuery("/imgdesc");
        string[] empty = [.. (IEnumerable<string>)descriptor];
        metadata.SetQuery("/imgdesc/Width", Width);
        object? width = descriptor.GetQuery("/Width");
        object? height = descriptor.GetQuery("/Height");
        string[] fields = [.. (IEnumerable<string>)descriptor];
        await Assert.That(empty.Length).IsEqualTo(0);
        await Assert.That(fields.Length).IsEqualTo(FieldCount);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo((ushort)0);
    }
}
