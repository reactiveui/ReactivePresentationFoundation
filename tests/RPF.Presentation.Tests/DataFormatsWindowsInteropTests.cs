// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using TUnit.Core.Exceptions;
using DataFormats = System.Windows.DataFormats;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the Windows clipboard format registry without using clipboard contents or a desktop.</summary>
public sealed partial class DataFormatsWindowsInteropTests
{
    /// <summary>The reason to skip format checks on other operating systems.</summary>
    private const string WindowsOnly = "Windows clipboard formats are verified only on Windows.";

    /// <summary>RPF registration and direct Win32 registration return the same identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedRegistrationUsesTheWin32Identifier()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new SkipTestException(WindowsOnly);
        }

        var name = UniqueName("RpfInterop");
        var format = DataFormats.GetDataFormat(name);
        var win32Id = NativeMethods.RegisterClipboardFormat(name);

        await Assert.That(win32Id).IsGreaterThan(0);
        await Assert.That(format.Id).IsEqualTo(win32Id);
    }

    /// <summary>A format registered directly with Win32 can be resolved by its identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Win32RegistrationCanBeResolvedByIdentifier()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new SkipTestException(WindowsOnly);
        }

        var name = UniqueName("Win32Interop");
        var win32Id = NativeMethods.RegisterClipboardFormat(name);
        var format = DataFormats.GetDataFormat(win32Id);

        await Assert.That(win32Id).IsGreaterThan(0);
        await Assert.That(format.Id).IsEqualTo(win32Id);
        await Assert.That(format.Name).IsEqualTo(name);
    }

    /// <summary>The predefined formats retain their documented Win32 identifiers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PredefinedFormatsKeepTheirWin32Identifiers()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new SkipTestException(WindowsOnly);
        }

        const int CfText = 1;
        const int CfBitmap = 2;
        const int CfMetafilePict = 3;
        const int CfSylk = 4;
        const int CfDif = 5;
        const int CfTiff = 6;
        const int CfOemText = 7;
        const int CfDib = 8;
        const int CfPalette = 9;
        const int CfPenData = 10;
        const int CfRiff = 11;
        const int CfWave = 12;
        const int CfUnicodeText = 13;
        const int CfEnhMetafile = 14;
        const int CfHDrop = 15;
        const int CfLocale = 16;
        (string Name, int Id)[] formats =
        [
            (DataFormats.Text, CfText),
            (DataFormats.Bitmap, CfBitmap),
            (DataFormats.MetafilePicture, CfMetafilePict),
            (DataFormats.SymbolicLink, CfSylk),
            (DataFormats.Dif, CfDif),
            (DataFormats.Tiff, CfTiff),
            (DataFormats.OemText, CfOemText),
            (DataFormats.Dib, CfDib),
            (DataFormats.Palette, CfPalette),
            (DataFormats.PenData, CfPenData),
            (DataFormats.Riff, CfRiff),
            (DataFormats.WaveAudio, CfWave),
            (DataFormats.UnicodeText, CfUnicodeText),
            (DataFormats.EnhancedMetafile, CfEnhMetafile),
            (DataFormats.FileDrop, CfHDrop),
            (DataFormats.Locale, CfLocale),
        ];

        foreach (var (name, id) in formats)
        {
            await Assert.That(DataFormats.GetDataFormat(name).Id).IsEqualTo(id);
            await Assert.That(DataFormats.GetDataFormat(id).Name).IsEqualTo(name);
        }
    }

    /// <summary>Format name lookup is case-insensitive and preserves the first registered spelling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedRegistrationMatchesWpfCaseBehavior()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new SkipTestException(WindowsOnly);
        }

        var name = UniqueName("RpfCase");
        var lowerName = name.ToLowerInvariant();
        var upperName = name.ToUpperInvariant();
        var first = DataFormats.GetDataFormat(lowerName);
        var second = DataFormats.GetDataFormat(upperName);
        var win32Id = NativeMethods.RegisterClipboardFormat(upperName);

        await Assert.That(second.Id).IsEqualTo(first.Id);
        await Assert.That(second.Name).IsEqualTo(lowerName);
        await Assert.That(win32Id).IsEqualTo(first.Id);
    }

    /// <summary>Creates a process-unique custom clipboard format name.</summary>
    /// <param name="prefix">The descriptive prefix.</param>
    /// <returns>The unique name.</returns>
    private static string UniqueName(string prefix) => $"{prefix}_{Guid.NewGuid():N}";

    /// <summary>Windows clipboard format registration entry points.</summary>
    [SupportedOSPlatform("windows")]
    private static partial class NativeMethods
    {
        /// <summary>Registers a named clipboard format with Windows.</summary>
        /// <param name="name">The format name.</param>
        /// <returns>The registered format identifier or zero on failure.</returns>
        [LibraryImport("user32.dll", EntryPoint = "RegisterClipboardFormatW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int RegisterClipboardFormat(string name);
    }
}
