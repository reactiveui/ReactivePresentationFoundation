// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Reads and writes the operating system clipboard.</summary>
public static partial class Clipboard
{
    /// <summary>Stores the installed OS transport.</summary>
    private static IClipboardBackend? _backend;

    /// <summary>Gets or sets the operating system transport.</summary>
    public static IClipboardBackend Backend
    {
        get => _backend ?? throw new InvalidOperationException("No operating system clipboard backend has been installed.");
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _backend = value;
        }
    }

    /// <summary>Clears the clipboard.</summary>
    public static void Clear()
    {
        Backend.Clear();
        _lastPublished = null;
    }

    /// <summary>Reads the clipboard representations.</summary>
    /// <returns>A snapshot of the clipboard.</returns>
    public static IDataObject GetDataObject() => Backend.GetDataObject();

    /// <summary>Publishes data until the owner exits.</summary>
    /// <param name="data">Text or an IDataObject.</param>
    public static void SetDataObject(object data) => SetDataObject(data, false);

    /// <summary>Publishes all representations together.</summary>
    /// <param name="data">Text or an IDataObject.</param>
    /// <param name="copy">Whether persistence after exit is required.</param>
    public static void SetDataObject(object data, bool copy)
    {
        ArgumentNullException.ThrowIfNull(data);
        IDataObject published = data as DataObject ?? new DataObject(data);
        Backend.SetDataObject(published, copy);
        _lastPublished = published;
    }

    /// <summary>Checks for a representation.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>Whether it is available.</returns>
    public static bool ContainsData(string format)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        return GetDataObject().GetDataPresent(format);
    }

    /// <summary>Reads a representation.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>The representation, or null.</returns>
    public static object? GetData(string format)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        return GetDataObject().GetData(format);
    }

    /// <summary>Publishes one representation.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="data">The representation.</param>
    public static void SetData(string format, object data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(format);
        ArgumentNullException.ThrowIfNull(data);
        SetDataObject(new DataObject(format, data), false);
    }

    /// <summary>Checks for Unicode text.</summary>
    /// <returns>Whether Unicode text is available.</returns>
    public static bool ContainsText() => ContainsText(TextDataFormat.UnicodeText);

    /// <summary>Checks for formatted text.</summary>
    /// <param name="format">The text representation.</param>
    /// <returns>Whether it is available.</returns>
    public static bool ContainsText(TextDataFormat format) => ContainsData(Format(format));

    /// <summary>Reads Unicode text.</summary>
    /// <returns>The text, or an empty string.</returns>
    public static string GetText() => GetText(TextDataFormat.UnicodeText);

    /// <summary>Reads formatted text.</summary>
    /// <param name="format">The text representation.</param>
    /// <returns>The text, or an empty string.</returns>
    public static string GetText(TextDataFormat format) => GetData(Format(format)) as string ?? string.Empty;

    /// <summary>Publishes Unicode text.</summary>
    /// <param name="text">The text.</param>
    public static void SetText(string text) => SetText(text, TextDataFormat.UnicodeText);

    /// <summary>Publishes formatted text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="format">The representation.</param>
    public static void SetText(string text, TextDataFormat format)
    {
        ArgumentNullException.ThrowIfNull(text);
        SetData(Format(format), text);
    }

    /// <summary>Checks for an image representation.</summary>
    /// <returns>Whether an image is available.</returns>
    public static bool ContainsImage() => ContainsData(DataFormats.Bitmap);

    /// <summary>Reads and decodes the clipboard image.</summary>
    /// <returns>The image, or null when absent.</returns>
    public static System.Windows.Media.Imaging.BitmapSource? GetImage() => GetDataObject().GetData(DataFormats.Bitmap, true) switch
    {
        System.Windows.Media.Imaging.BitmapSource image => image,
        byte[] bytes => System.Windows.Media.Imaging.BitmapSource.Decode(bytes),
        _ => null,
    };

    /// <summary>Publishes an image.</summary>
    /// <param name="image">The image.</param>
    public static void SetImage(System.Windows.Media.Imaging.BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        SetData(DataFormats.Bitmap, image);
    }

    /// <summary>Publishes the data of a copy or cut command, kept after exit where the platform can keep it.</summary>
    /// <param name="data">The data to publish.</param>
    internal static void SetCopiedData(IDataObject data) => SetDataObject(data, !OperatingSystem.IsLinux());

    /// <summary>Maps the text representation to its format name.</summary>
    /// <param name="format">The representation.</param>
    /// <returns>The format name.</returns>
    private static string Format(TextDataFormat format) => format switch
    {
        TextDataFormat.Text => DataFormats.Text,
        TextDataFormat.UnicodeText => DataFormats.UnicodeText,
        TextDataFormat.Rtf => DataFormats.Rtf,
        TextDataFormat.Html => DataFormats.Html,
        TextDataFormat.CommaSeparatedValue => DataFormats.CommaSeparatedValue,
        TextDataFormat.Xaml => DataFormats.Xaml,
        _ => throw new System.ComponentModel.InvalidEnumArgumentException(nameof(format), (int)format, typeof(TextDataFormat)),
    };
}
