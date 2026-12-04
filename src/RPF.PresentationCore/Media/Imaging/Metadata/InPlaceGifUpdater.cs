// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Rewrites the extension blocks and descriptors of a GIF file in place without changing its length.</summary>
internal static class InPlaceGifUpdater
{
    /// <summary>The extension introducer.</summary>
    private const byte ExtensionIntroducer = 0x21;

    /// <summary>The comment extension label.</summary>
    private const byte CommentLabel = 0xFE;

    /// <summary>The application extension label.</summary>
    private const byte ApplicationLabel = 0xFF;

    /// <summary>The size of the application identifier and authentication code.</summary>
    private const int ApplicationSize = 11;

    /// <summary>The size of the payload of a graphic control extension.</summary>
    private const int ControlSize = 4;

    /// <summary>The largest data sub-block.</summary>
    private const int MaxSubBlock = 255;

    /// <summary>The offset of the graphic control payload from the introducer.</summary>
    private const int ControlPayloadOffset = 3;

    /// <summary>The disposal method shift in the graphic control packed field.</summary>
    private const int DisposalShift = 2;

    /// <summary>The mask of the graphic control flags that are replaced.</summary>
    private const int ControlFlagMask = 0x1F;

    /// <summary>The user input flag of the graphic control packed field.</summary>
    private const int InputBit = 0x02;

    /// <summary>The transparency flag of the graphic control packed field.</summary>
    private const int TransparencyBit = 0x01;

    /// <summary>The offset of the image position from the separator.</summary>
    private const int PositionOffset = 1;

    /// <summary>The mask of a three-bit field.</summary>
    private const int ThreeBits = 0x07;

    /// <summary>The size of a 16-bit field.</summary>
    private const int Word = 2;

    /// <summary>The offset of the width of the logical screen descriptor.</summary>
    private const int SizeOffset = 6;

    /// <summary>The offset of the packed field of the logical screen descriptor.</summary>
    private const int ScreenPackedOffset = 10;

    /// <summary>The number of bits the color resolution is shifted in the packed field of the logical screen descriptor.</summary>
    private const int ResolutionShift = 4;

    /// <summary>The sort flag of the packed field of the logical screen descriptor.</summary>
    private const int SortBit = 0x08;

    /// <summary>The name of the image descriptor block.</summary>
    private const string DescriptorName = "imgdesc";

    /// <summary>The name of the logical screen block.</summary>
    private const string ScreenName = "logscrdesc";

    /// <summary>Writes new metadata into the existing blocks of the GIF file in a stream.</summary>
    /// <param name="stream">The writable, seekable stream that holds the file.</param>
    /// <param name="start">The position of the file within the stream.</param>
    /// <param name="frameIndex">The index of the frame, or -1 for the container metadata.</param>
    /// <param name="edited">The new metadata root block.</param>
    /// <returns>Whether the new metadata fits the existing space; the stream is unchanged when it does not.</returns>
    internal static bool TrySave(Stream stream, long start, int frameIndex, MetadataNode edited)
    {
        var file = InPlaceStreamFile.Read(stream, start);
        if (!GifMetadataReader.TryRead(file, out var container, out var frames) || GifLayout.Parse(file) is not { } layout)
        {
            return false;
        }

        if (Select(frameIndex, container, frames) is not { } before)
        {
            return false;
        }

        var result = (byte[])file.Clone();
        var patched = frameIndex < 0 ? PatchContainer(result, layout, before, edited) : PatchFrame(result, layout.Images[frameIndex], before, edited);
        if (!patched || !GifMetadataReader.TryRead(result, out var rereadContainer, out var rereadFrames))
        {
            return false;
        }

        if (Select(frameIndex, rereadContainer, rereadFrames) is not { } reread || !MetadataEquality.NodesEqual(reread, edited))
        {
            return false;
        }

        InPlaceStreamFile.Write(stream, start, result);
        return true;
    }

    /// <summary>Selects the block that a writer edits.</summary>
    /// <param name="frameIndex">The index of the frame, or -1 for the container metadata.</param>
    /// <param name="container">The container block.</param>
    /// <param name="frames">The frame blocks.</param>
    /// <returns>The block, or null when the frame does not exist.</returns>
    private static MetadataNode? Select(int frameIndex, MetadataNode container, List<MetadataNode> frames)
    {
        if (frameIndex < 0)
        {
            return container;
        }

        return frameIndex < frames.Count ? frames[frameIndex] : null;
    }

    /// <summary>Rewrites the logical screen, the first comment and the application extensions.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="layout">The layout of the file.</param>
    /// <param name="before">The container block read from the original file.</param>
    /// <param name="after">The edited container block.</param>
    /// <returns>Whether every change fits.</returns>
    private static bool PatchContainer(byte[] file, GifLayout layout, MetadataNode before, MetadataNode after) =>
        PatchScreen(file, before, after) && PatchComment(file, layout, before, after) && PatchApplications(file, layout, before, after);

    /// <summary>Rewrites the graphic control extension and the image position of a frame.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="image">The image.</param>
    /// <param name="before">The frame block read from the original file.</param>
    /// <param name="after">The edited frame block.</param>
    /// <returns>Whether every change fits.</returns>
    private static bool PatchFrame(byte[] file, GifImage image, MetadataNode before, MetadataNode after) =>
        PatchControl(file, image, before, after) && PatchDescriptor(file, image, before, after);

    /// <summary>Gets a nested block.</summary>
    /// <param name="root">The parent block.</param>
    /// <param name="name">The block name.</param>
    /// <returns>The block, or null.</returns>
    private static MetadataNode? Block(MetadataNode root, string name) => root.Values.GetValueOrDefault(name) as MetadataNode;

    /// <summary>Gets a field of a block.</summary>
    /// <typeparam name="T">The expected value type.</typeparam>
    /// <param name="block">The block.</param>
    /// <param name="name">The field name.</param>
    /// <param name="value">The value.</param>
    /// <returns>Whether the field exists and has the type.</returns>
    private static bool TryGet<T>(MetadataNode block, string name, out T value)
    {
        if (block.Values.GetValueOrDefault(name) is T typed)
        {
            value = typed;
            return true;
        }

        value = default!;
        return false;
    }

    /// <summary>Checks that fields which must not change are the same in both blocks.</summary>
    /// <param name="before">The original block.</param>
    /// <param name="after">The edited block.</param>
    /// <param name="names">The field names.</param>
    /// <returns>Whether every field is equal.</returns>
    private static bool Unchanged(MetadataNode before, MetadataNode after, params string[] names)
    {
        foreach (var name in names)
        {
            if (!MetadataEquality.AreEqual(before.Values.GetValueOrDefault(name), after.Values.GetValueOrDefault(name)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Builds an extension block.</summary>
    /// <param name="label">The label.</param>
    /// <param name="header">A fixed header written as the first sub-block, or empty.</param>
    /// <param name="data">The data written as sub-blocks of at most 255 bytes.</param>
    /// <returns>The block bytes.</returns>
    private static byte[] Extension(byte label, byte[] header, byte[] data)
    {
        var bytes = new List<byte> { ExtensionIntroducer, label };
        if (header.Length > 0)
        {
            bytes.Add((byte)header.Length);
            bytes.AddRange(header);
        }

        for (var offset = 0; offset < data.Length; offset += MaxSubBlock)
        {
            var length = Math.Min(MaxSubBlock, data.Length - offset);
            bytes.Add((byte)length);
            bytes.AddRange(data.AsSpan(offset, length).ToArray());
        }

        bytes.Add(0);
        return [.. bytes];
    }

    /// <summary>Replaces an extension with a block of the same total size, filling a difference with filler extensions.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="extension">The extension to replace.</param>
    /// <param name="replacement">The new block, or null to remove the extension.</param>
    /// <returns>Whether the new block fits.</returns>
    private static bool Replace(byte[] file, GifExtension extension, byte[]? replacement)
    {
        var size = extension.End - extension.Offset;
        var content = replacement ?? [];
        if (content.Length > size || GifExtensionFiller.Build(size - content.Length) is not { } filler)
        {
            return false;
        }

        content.CopyTo(file, extension.Offset);
        filler.CopyTo(file, extension.Offset + content.Length);
        return true;
    }

    /// <summary>Rewrites the color resolution, sort flag, background color index and pixel aspect ratio of the logical screen.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="before">The original container block.</param>
    /// <param name="after">The edited container block.</param>
    /// <returns>Whether the logical screen can be written: the signature and the global color table flag and size must stay the same, because they fix the layout of the file.</returns>
    private static bool PatchScreen(byte[] file, MetadataNode before, MetadataNode after)
    {
        if (Block(before, ScreenName) is not { } old || Block(after, ScreenName) is not { } edited)
        {
            return false;
        }

        if (MetadataEquality.NodesEqual(old, edited))
        {
            return true;
        }

        return Unchanged(old, edited, "Signature", "GlobalColorTableFlag", "GlobalColorTableSize") && WriteScreenSize(file, edited) && WriteScreenFlags(file, edited);
    }

    /// <summary>Rewrites the width and height of the logical screen.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="edited">The edited logical screen block.</param>
    /// <returns>Whether both items are present as <see cref="ushort"/>.</returns>
    private static bool WriteScreenSize(byte[] file, MetadataNode edited)
    {
        if (!TryGet(edited, "Width", out ushort width) || !TryGet(edited, "Height", out ushort height))
        {
            return false;
        }

        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(SizeOffset), width);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(SizeOffset + Word), height);
        return true;
    }

    /// <summary>Rewrites the color resolution, sort flag, background color index and pixel aspect ratio of the logical screen.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="edited">The edited logical screen block.</param>
    /// <returns>Whether every item is present with its type.</returns>
    private static bool WriteScreenFlags(byte[] file, MetadataNode edited)
    {
        if (!TryGet(edited, "ColorResolution", out byte resolution) || !TryGet(edited, "SortFlag", out bool sorted)
            || !TryGet(edited, "BackgroundColorIndex", out byte background) || !TryGet(edited, "PixelAspectRatio", out byte aspect))
        {
            return false;
        }

        var packed = file[ScreenPackedOffset] & ~((ThreeBits << ResolutionShift) | SortBit);
        packed |= (resolution & ThreeBits) << ResolutionShift;
        packed |= sorted ? SortBit : 0;
        file[ScreenPackedOffset] = (byte)packed;
        file[ScreenPackedOffset + 1] = background;
        file[ScreenPackedOffset + Word] = aspect;
        return true;
    }

    /// <summary>Rewrites or removes the first comment extension.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="layout">The layout of the file.</param>
    /// <param name="before">The original container block.</param>
    /// <param name="after">The edited container block.</param>
    /// <returns>Whether the change fits.</returns>
    private static bool PatchComment(byte[] file, GifLayout layout, MetadataNode before, MetadataNode after)
    {
        if (Block(before, "commentext") is not { } old || FindFirst(layout, CommentLabel) is not { } extension)
        {
            return true;
        }

        var edited = Block(after, "commentext");
        if (edited is null)
        {
            return Replace(file, extension, null);
        }

        if (MetadataEquality.NodesEqual(old, edited))
        {
            return true;
        }

        return edited.Values.GetValueOrDefault("TextEntry") is string text && Replace(file, extension, Extension(CommentLabel, [], Encoding.Latin1.GetBytes(text)));
    }

    /// <summary>Finds the first extension with a label.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="label">The label.</param>
    /// <returns>The extension, or null.</returns>
    private static GifExtension? FindFirst(GifLayout layout, byte label)
    {
        foreach (var extension in layout.Extensions)
        {
            if (extension.Label == label)
            {
                return extension;
            }
        }

        return null;
    }

    /// <summary>Rewrites or removes the application extensions.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="layout">The layout of the file.</param>
    /// <param name="before">The original container block.</param>
    /// <param name="after">The edited container block.</param>
    /// <returns>Whether every change fits.</returns>
    private static bool PatchApplications(byte[] file, GifLayout layout, MetadataNode before, MetadataNode after)
    {
        var index = 0;
        foreach (var extension in layout.Extensions)
        {
            if (extension.Label != ApplicationLabel || extension.DataLength < ApplicationSize)
            {
                continue;
            }

            var key = index == 0 ? "appext" : string.Create(CultureInfo.InvariantCulture, $"appext[{index}]");
            index++;
            if (!PatchApplication(file, extension, Block(before, key), Block(after, key)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Rewrites or removes one application extension.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="extension">The extension.</param>
    /// <param name="old">The original block.</param>
    /// <param name="edited">The edited block, or null when it was removed.</param>
    /// <returns>Whether the change fits.</returns>
    private static bool PatchApplication(byte[] file, GifExtension extension, MetadataNode? old, MetadataNode? edited)
    {
        if (old is null)
        {
            return true;
        }

        if (edited is null)
        {
            return Replace(file, extension, null);
        }

        if (MetadataEquality.NodesEqual(old, edited))
        {
            return true;
        }

        var data = edited.Values.GetValueOrDefault("Data") as byte[] ?? [];
        return edited.Values.GetValueOrDefault("Application") is byte[] { Length: ApplicationSize } application
            && Replace(file, extension, Extension(ApplicationLabel, application, data));
    }

    /// <summary>Rewrites or removes the graphic control extension of a frame.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="image">The image.</param>
    /// <param name="before">The original frame block.</param>
    /// <param name="after">The edited frame block.</param>
    /// <returns>Whether the change fits.</returns>
    private static bool PatchControl(byte[] file, GifImage image, MetadataNode before, MetadataNode after)
    {
        if (Block(before, "grctlext") is not { } old || image.Control is not { } control)
        {
            return true;
        }

        if (Block(after, "grctlext") is not { } edited)
        {
            return Replace(file, control, null);
        }

        if (MetadataEquality.NodesEqual(old, edited))
        {
            return true;
        }

        if (file[control.Offset + Word] != ControlSize || !TryGetControl(edited, out var fields))
        {
            return false;
        }

        var payload = control.Offset + ControlPayloadOffset;
        var flags = (file[payload] & ~ControlFlagMask) | ((fields.Disposal & ThreeBits) << DisposalShift);
        flags |= (fields.Input ? InputBit : 0) | (fields.Transparency ? TransparencyBit : 0);
        file[payload] = (byte)flags;
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(payload + 1), fields.Delay);
        file[payload + Word + 1] = fields.Index;
        return true;
    }

    /// <summary>Reads the graphics control fields that can be written.</summary>
    /// <param name="block">The graphics control block.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field is present with its type.</returns>
    private static bool TryGetControl(MetadataNode block, out (byte Disposal, bool Input, bool Transparency, ushort Delay, byte Index) fields)
    {
        fields = default;
        if (!TryGet<byte>(block, "Disposal", out var disposal) || !TryGet<bool>(block, "UserInputFlag", out var input) || !TryGet<bool>(block, "TransparencyFlag", out var transparency))
        {
            return false;
        }

        if (!TryGet<ushort>(block, "Delay", out var delay) || !TryGet<byte>(block, "TransparentColorIndex", out var index))
        {
            return false;
        }

        fields = (disposal, input, transparency, delay, index);
        return true;
    }

    /// <summary>Rewrites the position of an image; its size and flags have to stay as they are.</summary>
    /// <param name="file">The file bytes that are edited.</param>
    /// <param name="image">The image.</param>
    /// <param name="before">The original frame block.</param>
    /// <param name="after">The edited frame block.</param>
    /// <returns>Whether the change is allowed.</returns>
    private static bool PatchDescriptor(byte[] file, GifImage image, MetadataNode before, MetadataNode after)
    {
        if (Block(before, DescriptorName) is not { } old || Block(after, DescriptorName) is not { } edited)
        {
            return Block(before, DescriptorName) is null;
        }

        if (!Unchanged(old, edited, "Width", "Height", "LocalColorTableFlag", "InterlaceFlag", "SortFlag", "LocalColorTableSize")
            || !TryGet<ushort>(edited, "Left", out var left)
            || !TryGet<ushort>(edited, "Top", out var top))
        {
            return false;
        }

        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(image.Offset + PositionOffset), left);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(image.Offset + PositionOffset + Word), top);
        return true;
    }
}
