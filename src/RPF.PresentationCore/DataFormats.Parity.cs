// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows;

/// <summary>Predefined data format names and the format registry of <see cref="DataFormats"/>.</summary>
public static partial class DataFormats
{
    /// <summary>Device-independent bitmap format.</summary>
    public static readonly string Dib = "DeviceIndependentBitmap";

    /// <summary>Data interchange format.</summary>
    public static readonly string Dif = "DataInterchangeFormat";

    /// <summary>Enhanced metafile format.</summary>
    public static readonly string EnhancedMetafile = "EnhancedMetafile";

    /// <summary>File drop list format.</summary>
    public static readonly string FileDrop = "FileDrop";

    /// <summary>Culture data format.</summary>
    public static readonly string Locale = "Locale";

    /// <summary>Metafile picture format.</summary>
    public static readonly string MetafilePicture = "MetaFilePict";

    /// <summary>OEM text format.</summary>
    public static readonly string OemText = "OEMText";

    /// <summary>Color palette format.</summary>
    public static readonly string Palette = "Palette";

    /// <summary>Pen data format.</summary>
    public static readonly string PenData = "PenData";

    /// <summary>Resource Interchange File Format audio format.</summary>
    public static readonly string Riff = "RiffAudio";

    /// <summary>Persisted managed object format.</summary>
    public static readonly string Serializable = "PersistentObject";

    /// <summary>Managed string format.</summary>
    public static readonly string StringFormat = typeof(string).FullName;

    /// <summary>Symbolic link format.</summary>
    public static readonly string SymbolicLink = "SymbolicLink";

    /// <summary>Tagged image file format.</summary>
    public static readonly string Tiff = "TaggedImageFileFormat";

    /// <summary>Wave audio format.</summary>
    public static readonly string WaveAudio = "WaveAudio";

    /// <summary>Identifies the first identifier assigned to application-registered formats.</summary>
    private const int FirstRegisteredId = 0xC000;

    /// <summary>Guards the format registry.</summary>
    private static readonly object RegistryLock = new();

    /// <summary>Stores the registered formats.</summary>
    private static List<DataFormat> _registry;

    /// <summary>Gets the registry, created on first use so field initialization order across files is irrelevant.</summary>
    private static List<DataFormat> Registry => _registry ??= CreateRegistry();

    /// <summary>Gets a format by its numeric identifier.</summary>
    /// <param name="id">The format identifier.</param>
    /// <returns>The registered format, or a format named after the identifier.</returns>
    public static DataFormat GetDataFormat(int id)
    {
        lock (RegistryLock)
        {
            foreach (var format in Registry)
            {
                if (format.Id == id)
                {
                    return format;
                }
            }

            var created = new DataFormat($"Format{id}", id);
            Registry.Add(created);
            return created;
        }
    }

    /// <summary>Gets a format by name, registering it when it is new.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>The registered format.</returns>
    public static DataFormat GetDataFormat(string format)
    {
        ArgumentNullException.ThrowIfNull(format);
        if (format.Length == 0)
        {
            throw new ArgumentException("The format name cannot be empty.", nameof(format));
        }

        lock (RegistryLock)
        {
            foreach (var existing in Registry)
            {
                if (string.Equals(existing.Name, format, StringComparison.OrdinalIgnoreCase))
                {
                    return existing;
                }
            }

            var created = new DataFormat(format, NextRegisteredId());
            Registry.Add(created);
            return created;
        }
    }

    /// <summary>Builds the registry of the predefined formats with their operating system identifiers.</summary>
    /// <returns>The registry.</returns>
    private static List<DataFormat> CreateRegistry() =>
    [
        new(Text, (int)Predefined.Text),
        new(Bitmap, (int)Predefined.Bitmap),
        new(MetafilePicture, (int)Predefined.MetafilePicture),
        new(SymbolicLink, (int)Predefined.SymbolicLink),
        new(Dif, (int)Predefined.Dif),
        new(Tiff, (int)Predefined.Tiff),
        new(OemText, (int)Predefined.OemText),
        new(Dib, (int)Predefined.Dib),
        new(Palette, (int)Predefined.Palette),
        new(PenData, (int)Predefined.PenData),
        new(Riff, (int)Predefined.Riff),
        new(WaveAudio, (int)Predefined.WaveAudio),
        new(UnicodeText, (int)Predefined.UnicodeText),
        new(EnhancedMetafile, (int)Predefined.EnhancedMetafile),
        new(FileDrop, (int)Predefined.FileDrop),
        new(Locale, (int)Predefined.Locale),
    ];

    /// <summary>Finds the next free application format identifier.</summary>
    /// <returns>The identifier.</returns>
    private static int NextRegisteredId()
    {
        var next = FirstRegisteredId;
        foreach (var format in Registry)
        {
            if (format.Id >= next)
            {
                next = format.Id + 1;
            }
        }

        return next;
    }
}
